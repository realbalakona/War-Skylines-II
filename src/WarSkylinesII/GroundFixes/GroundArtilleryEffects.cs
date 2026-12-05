using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GroundInvasion;
using UnityEngine;
using GroundInvasion.Unity;
using static GroundInvasion.Unity.UnityGroundPresenter;

namespace GroundInvasion.Unity
{
    partial class UnityGroundPresenter
    {
        // Fix53: initial hull angular rate (rad/s) a shot gives the drawn vehicle (see GroundVehicleVisual.Kick).
        public static float RecoilImpulse(GroundShotRecord record)
        {
            if (record == null) return 0;
            if (record.Kind == GroundArtilleryWeapons.Shell) return .30f;
            switch (record.Kind)
            {
                case GroundWeaponKind.TankShell: return .17f;
                case GroundWeaponKind.LightShell: return .05f;
                default: return 0;
            }
        }

        // Fix53 artillery and tank-gun effects. Everything here is presentation only: it reads shot, projectile and
        // impact events and never feeds back into the simulation. Particle motion is ballistic: debris and blast dust
        // are launched with real velocities, fall under gravity and slow with air drag; debris lifetimes are the
        // ballistic flight time back to launch height so pieces vanish where they land.
        internal static class GroundArtilleryEffects
        {
            public const float Gravity = 9.81f;
            public const float TrailPuffSpacing = 12f;
            public const float TracerTrailSeconds = 1.1f;
            public const float MissilePuffSpacing = 3f;

            internal sealed class Fx
            {
                internal ParticleSystem Dust, Smoke, Fire, Debris, Trail, Screen, Sparks, BlackSmoke, MissileTrail;
                internal Material DustMaterial, SmokeMaterial, FireMaterial, DebrisMaterial, ScreenMaterial, SparkMaterial, BlackSmokeMaterial, MissileSmokeMaterial;
                internal readonly HashSet<int> Shells = new HashSet<int>();
                internal readonly HashSet<int> Missiles = new HashSet<int>(); // Fix58: ATGMs drawing a particle smoke trail
                internal readonly List<GroundCombatFx.Event> Combat = new List<GroundCombatFx.Event>(GroundCombatFx.Capacity);
                internal readonly Dictionary<int, Vector3> LastPuff = new Dictionary<int, Vector3>();
                internal bool Failed;
            }

            static readonly ConditionalWeakTable<UnityGroundPresenter, Fx> States = new ConditionalWeakTable<UnityGroundPresenter, Fx>();

            static Vector3 Position(System.Numerics.Vector3 point)
            {return new Vector3(point.X,point.Y,point.Z);}

            internal static Fx Effects(UnityGroundPresenter presenter)
            {
                Fx fx;
                if (States.TryGetValue(presenter, out fx)) return fx.Failed ? null : fx;
                fx = new Fx();
                States.Add(presenter, fx);
                if (!presenter.PrepareMaterials()) { fx.Failed = true; return null; }
                var shader = GroundRuntimeMaterials.EffectShader();
                if (shader == null) { fx.Failed = true; return null; }
                fx.DustMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(.56f,.47f,.35f,.55f), "Artillery blast dust");
                fx.SmokeMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(.24f,.23f,.22f,.55f), "Artillery smoke");
                fx.FireMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(4f,1.7f,.42f,1f), "Artillery fireball");
                fx.DebrisMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(.17f,.13f,.09f,1f), "Artillery debris");
                fx.Dust = presenter.CreateEmitter("Artillery blast dust", fx.DustMaterial, false, 1200);
                Drag(fx.Dust, 1.4f);
                fx.Smoke = presenter.CreateEmitter("Artillery smoke", fx.SmokeMaterial, false, 500);
                Drag(fx.Smoke, .6f);
                fx.Fire = presenter.CreateEmitter("Artillery fireball", fx.FireMaterial, true, 700);
                var fireSize = fx.Fire.sizeOverLifetime;
                fireSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .55f, 1f, 1.35f));
                Drag(fx.Fire, 3f);
                fx.Debris = presenter.CreateEmitter("Artillery debris", fx.DebrisMaterial, false, 700);
                var debrisSize = fx.Debris.sizeOverLifetime;
                debrisSize.enabled = false;
                var debrisMain = fx.Debris.main;
                debrisMain.gravityModifier = 1f; // real gravity: 9.81 m/s^2
                var debrisRenderer = fx.Debris.GetComponent<ParticleSystemRenderer>();
                debrisRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                debrisRenderer.velocityScale = .04f;
                debrisRenderer.lengthScale = 1.2f;
                fx.Trail = presenter.CreateEmitter("Artillery shell smoke trail", fx.SmokeMaterial, false, 800);
                Drag(fx.Trail, .4f);
                var trailMain = fx.Trail.main;
                trailMain.gravityModifier = -.01f; // warm smoke drifts up slowly
                var smokeMain = fx.Smoke.main;
                smokeMain.gravityModifier = -.025f;
                // Fix57: smoke-grenade screens (light grey, slow, long-lived).
                fx.ScreenMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(.78f,.78f,.76f,.42f), "Smoke screen");
                fx.Screen = presenter.CreateEmitter("Smoke screen", fx.ScreenMaterial, false, 900);
                Drag(fx.Screen, .9f);
                var screenMain = fx.Screen.main;
                screenMain.gravityModifier = -.004f;
                // Fix58: hot metal sparks (stretched along their flight, falling under gravity).
                fx.SparkMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(6f,3.6f,1.3f,1f), "Combat sparks");
                fx.Sparks = presenter.CreateEmitter("Combat sparks", fx.SparkMaterial, true, 900);
                Drag(fx.Sparks, .8f);
                var sparkMain = fx.Sparks.main;
                sparkMain.gravityModifier = 1f;
                var sparkRenderer = fx.Sparks.GetComponent<ParticleSystemRenderer>();
                sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                sparkRenderer.velocityScale = .035f;
                sparkRenderer.lengthScale = 1.6f;
                // Fix58: thick black smoke from burning fuel, rubber and ammunition.
                fx.BlackSmokeMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(.07f,.065f,.06f,.72f), "Combat black smoke");
                fx.BlackSmoke = presenter.CreateEmitter("Combat black smoke", fx.BlackSmokeMaterial, false, 1600);
                Drag(fx.BlackSmoke, .55f);
                var blackMain = fx.BlackSmoke.main;
                blackMain.gravityModifier = -.04f; // hot smoke climbs
                // Fix58: light grey rocket-motor smoke left behind by guided missiles.
                fx.MissileSmokeMaterial = GroundRuntimeMaterials.Transparent(shader, presenter.puffTexture, new Color(.82f,.81f,.78f,.5f), "Missile smoke trail");
                fx.MissileTrail = presenter.CreateEmitter("Missile smoke trail", fx.MissileSmokeMaterial, false, 900);
                Drag(fx.MissileTrail, .7f);
                var missileMain = fx.MissileTrail.main;
                missileMain.gravityModifier = -.006f;
                return fx;
            }

            static void Drag(ParticleSystem system, float drag)
            {
                var limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = new ParticleSystem.MinMaxCurve(1000f);
                limit.drag = new ParticleSystem.MinMaxCurve(drag);
                limit.multiplyDragByParticleSize = false;
                limit.multiplyDragByParticleVelocity = false;
            }

            public static void Fired(UnityGroundPresenter presenter,ShotEvent shot)
            {
                try{LaunchEffects(presenter,shot);}
                catch(System.Exception error){WarSkylinesII.WarLog.Warn("ARTILLERY EFFECTS: "+error.GetBaseException().Message);}
            }

            static void LaunchEffects(UnityGroundPresenter presenter,ShotEvent shot)
            {
                var record=GroundWeaponRuntime.Shot(shot);
                if(presenter.paused||record==null)return;
                bool howitzer=record.Kind==GroundArtilleryWeapons.Shell;
                bool tankGun=record.Kind==GroundWeaponKind.TankShell;
                bool missile=record.Kind==GroundWeaponKind.GuidedMissile;
                if(!howitzer&&!tankGun&&!missile)return;
                var fx=Effects(presenter);
                if(fx==null)return;
                var muzzle=Position(shot.Position);
                var direction=Position(shot.Direction);
                if(direction.sqrMagnitude<1e-6f)direction=Vector3.forward;
                direction.Normalize();
                var flat=new Vector3(direction.x,0,direction.z);
                flat=flat.sqrMagnitude>1e-4f?flat.normalized:Vector3.forward;
                UnityGroundPresenter.Binding binding;
                presenter.bindings.TryGetValue(shot.OwnerId,out binding);
                var hull=binding!=null&&binding.Turret!=null&&binding.Turret.parent!=null?binding.Turret.parent.position:new Vector3(muzzle.x,muzzle.y-2.5f,muzzle.z);
                float ground=Mathf.Min(hull.y,muzzle.y)+.25f;

                if(howitzer)
                {
                    GameObject tracer;
                    if(presenter.tracers.TryGetValue(shot.ProjectileId,out tracer)&&tracer!=null)
                    {
                        // Glowing tracer with a long tapered trail that stays visible down the whole arc.
                        tracer.transform.localScale=new Vector3(.14f,.14f,2.2f);
                        var trail=tracer.GetComponent<TrailRenderer>();
                        if(trail==null)trail=tracer.AddComponent<TrailRenderer>();
                        trail.sharedMaterial=presenter.tracerMaterial;
                        trail.time=TracerTrailSeconds;
                        trail.widthMultiplier=.32f;
                        trail.widthCurve=new AnimationCurve(new Keyframe(0,1),new Keyframe(.35f,.45f),new Keyframe(1,0));
                        trail.startColor=new Color(1f,.75f,.38f,1f);
                        trail.endColor=new Color(1f,.45f,.15f,0);
                        trail.minVertexDistance=.6f;
                        trail.numCapVertices=2;
                        trail.autodestruct=false;
                        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                        trail.receiveShadows=false;
                        fx.Shells.Add(shot.ProjectileId);
                        fx.LastPuff[shot.ProjectileId]=muzzle;
                    }
                    // Muzzle fireball and flash.
                    for(int i=0;i<7;i++)
                        Emit(fx.Fire,muzzle+direction*(.6f+i*.45f),direction*Random.Range(6f,16f)+Random.insideUnitSphere*1.5f,Random.Range(1.6f,3.2f)*(1-i*.08f),Random.Range(.12f,.22f));
                    // Muzzle smoke ball pushed out along the bore, then hanging in the air.
                    for(int i=0;i<14;i++)
                        Emit(fx.Smoke,muzzle+direction*Random.Range(.5f,3f),direction*Random.Range(3f,11f)+Random.insideUnitSphere*1.6f+Vector3.up*.4f,Random.Range(1.4f,2.6f),Random.Range(2.8f,4.5f));
                    // Recoil / muzzle-blast dust: the blast hits the ground under and ahead of the muzzle and throws a ring of dust out.
                    var blastCentre=new Vector3(muzzle.x,ground,muzzle.z)+flat*1.5f;
                    for(int i=0;i<30;i++)
                    {
                        float angle=i*(2*Mathf.PI/30)+Random.Range(-.1f,.1f);
                        var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        float forwardness=Mathf.Max(0,Vector3.Dot(radial,flat));
                        float speed=Random.Range(4f,8f)+forwardness*7f;
                        Emit(fx.Dust,blastCentre+radial*Random.Range(.3f,1.4f),radial*speed+Vector3.up*Random.Range(.4f,2.2f),Random.Range(1.6f,3f),Random.Range(2.6f,4.2f));
                    }
                    // Ground shock under the hull lifts dust all around the vehicle.
                    var hullGround=new Vector3(hull.x,ground,hull.z);
                    for(int i=0;i<14;i++)
                    {
                        float angle=i*(2*Mathf.PI/14)+Random.Range(-.15f,.15f);
                        var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        Emit(fx.Dust,hullGround+radial*Random.Range(2.2f,3.6f),radial*Random.Range(1.5f,3.5f)+Vector3.up*Random.Range(.2f,.9f),Random.Range(1.2f,2.2f),Random.Range(1.8f,2.8f));
                    }
                    // Small grit kicked up by the blast, falling back ballistically.
                    for(int i=0;i<10;i++)
                    {
                        var radial=Random.insideUnitCircle.normalized;
                        var velocity=new Vector3(radial.x,0,radial.y)*Random.Range(1.5f,4f)+flat*Random.Range(1f,4f)+Vector3.up*Random.Range(2.5f,5.5f);
                        Emit(fx.Debris,blastCentre,velocity,Random.Range(.08f,.18f),Ballistic(velocity.y));
                    }
                }
                else if(missile)
                {
                    // Fix58: ATGM launch. Motor flash, backblast smoke and dust thrown out behind the launcher,
                    // then a particle smoke trail follows the missile (see Moved).
                    for(int i=0;i<4;i++)
                        Emit(fx.Fire,muzzle-direction*(.2f+i*.3f),-direction*Random.Range(6f,12f)+Random.insideUnitSphere,Random.Range(.7f,1.3f),Random.Range(.08f,.16f));
                    for(int i=0;i<12;i++)
                        Emit(fx.MissileTrail,muzzle-direction*Random.Range(.3f,2.5f),-direction*Random.Range(3f,10f)+Random.insideUnitSphere*1.4f+Vector3.up*.3f,Random.Range(.9f,1.8f),Random.Range(2.2f,3.6f));
                    var backCentre=new Vector3(muzzle.x,ground,muzzle.z)-flat*2f;
                    for(int i=0;i<10;i++)
                    {
                        var radial=(-flat+Random.insideUnitSphere*.7f);radial.y=0;radial=radial.sqrMagnitude>1e-4f?radial.normalized:-flat;
                        Emit(fx.Dust,backCentre+radial*Random.Range(.2f,1.2f),radial*Random.Range(3f,7f)+Vector3.up*Random.Range(.3f,1.2f),Random.Range(1f,1.9f),Random.Range(1.8f,2.8f));
                    }
                    if(fx.Missiles.Count<256){fx.Missiles.Add(shot.ProjectileId);fx.LastPuff[shot.ProjectileId]=muzzle;}
                }
                else
                {
                    // Tank main gun: smaller muzzle-blast dust ring in front of the vehicle.
                    var blastCentre=new Vector3(muzzle.x,ground,muzzle.z)+flat*1f;
                    for(int i=0;i<14;i++)
                    {
                        float angle=i*(2*Mathf.PI/14)+Random.Range(-.12f,.12f);
                        var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        float forwardness=Mathf.Max(0,Vector3.Dot(radial,flat));
                        Emit(fx.Dust,blastCentre+radial*Random.Range(.2f,.9f),radial*(Random.Range(2.5f,4.5f)+forwardness*4f)+Vector3.up*Random.Range(.3f,1.2f),Random.Range(1f,1.9f),Random.Range(1.8f,2.8f));
                    }
                    for(int i=0;i<5;i++)
                        Emit(fx.Fire,muzzle+direction*(.4f+i*.35f),direction*Random.Range(5f,12f)+Random.insideUnitSphere*.8f,Random.Range(1f,1.8f)*(1-i*.1f),Random.Range(.08f,.15f));
                    // Fix58: a proper muzzle smoke ball that hangs in front of the tank.
                    for(int i=0;i<9;i++)
                        Emit(fx.Smoke,muzzle+direction*Random.Range(.4f,2.2f),direction*Random.Range(2.5f,8f)+Random.insideUnitSphere*1.1f+Vector3.up*.3f,Random.Range(1f,1.9f),Random.Range(2f,3.4f));
                    for(int i=0;i<4;i++)
                        Emit(fx.Sparks,muzzle+direction*.5f,direction*Random.Range(14f,28f)+Random.insideUnitSphere*4f,Random.Range(.05f,.09f),Random.Range(.15f,.35f));
                }
            }

            static float Ballistic(float verticalSpeed)
            {
                // Time for a particle launched upward at verticalSpeed to come back to its launch height.
                return Mathf.Clamp(2*verticalSpeed/Gravity,.25f,4f);
            }

            public static void Moved(UnityGroundPresenter presenter,ProjectileSnapshot projectile)
            {
                Fx fx;
                if(presenter.paused||!States.TryGetValue(presenter,out fx)||fx.Failed)return;
                bool missile=fx.Missiles.Contains(projectile.Id);
                if(!missile&&!fx.Shells.Contains(projectile.Id))return;
                try
                {
                    var position=Position(projectile.Position);
                    Vector3 last;
                    if(!fx.LastPuff.TryGetValue(projectile.Id,out last)){fx.LastPuff[projectile.Id]=position;return;}
                    float travelled=Vector3.Distance(last,position);
                    float spacing=missile?MissilePuffSpacing:TrailPuffSpacing;
                    if(travelled<spacing)return;
                    int puffs=Mathf.Min(missile?10:6,(int)(travelled/spacing));
                    for(int i=1;i<=puffs;i++)
                    {
                        var at=Vector3.Lerp(last,position,i/(float)puffs);
                        if(missile)Emit(fx.MissileTrail,at,Random.insideUnitSphere*.35f,Random.Range(.35f,.6f),Random.Range(1.6f,2.6f));
                        else Emit(fx.Trail,at,Random.insideUnitSphere*.25f,Random.Range(.5f,.85f),Random.Range(2.2f,3.2f));
                    }
                    if(missile)Emit(fx.Fire,position,Vector3.zero,Random.Range(.35f,.55f),.06f); // motor glow
                    fx.LastPuff[projectile.Id]=position;
                }
                catch(System.Exception error){fx.Failed=true;WarSkylinesII.WarLog.Warn("ARTILLERY TRAIL EFFECTS: "+error.GetBaseException().Message);}
            }

            // Keeps a removed shell's tracer object until its trail has faded, so the streak visibly reaches the target.
            public static bool Linger(UnityGroundPresenter presenter,int projectileId,GameObject tracer)
            {
                Fx fx;
                if(!States.TryGetValue(presenter,out fx))return false;
                bool shell=fx.Shells.Remove(projectileId);
                fx.Missiles.Remove(projectileId);
                fx.LastPuff.Remove(projectileId);
                if(!shell||tracer==null||presenter.paused)return false;
                try
                {
                    var trail=tracer.GetComponent<TrailRenderer>();
                    if(trail==null)return false;
                    trail.emitting=false;
                    var renderer=tracer.GetComponent<MeshRenderer>();
                    if(renderer!=null)renderer.enabled=false;
                    Object.Destroy(tracer,trail.time+.05f);
                    return true;
                }
                catch{return false;}
            }

            public static bool Impacted(UnityGroundPresenter presenter,ImpactEvent impact)
            {
                try{return ImpactEffects(presenter,impact);}
                catch(System.Exception error)
                {WarSkylinesII.WarLog.Warn("ARTILLERY IMPACT EFFECTS: "+error.GetBaseException().Message);return false;}
            }

            static bool ImpactEffects(UnityGroundPresenter presenter,ImpactEvent impact)
            {
                var record=GroundWeaponRuntime.Impact(impact);
                if(record==null)return false;
                if(record.Kind!=GroundArtilleryWeapons.Shell)return CombatImpact(presenter,impact,record.Kind);
                if(presenter.paused||!presenter.PrepareMaterials())return true;
                var position=Position(impact.Hit.Point);
                // Bring the tracer down to the impact point so the trail ends on the target.
                GameObject tracer;
                if(presenter.tracers.TryGetValue(impact.ProjectileId,out tracer)&&tracer!=null)tracer.transform.position=position;
                var fx=Effects(presenter);
                if(fx==null)return true;
                var normal=Position(impact.Hit.Normal);
                if(normal.sqrMagnitude<1e-4f)normal=Vector3.up;
                normal.Normalize();
                // Fireball.
                for(int i=0;i<12;i++)
                    Emit(fx.Fire,position+Random.insideUnitSphere*1.2f+normal*.8f,(normal*Random.Range(2f,6f)+Random.insideUnitSphere*4f),Random.Range(3f,6f),Random.Range(.22f,.45f));
                // Dirt and debris thrown out ballistically; each piece lives exactly its flight time back to the ground.
                for(int i=0;i<28;i++)
                {
                    var radial=Random.insideUnitCircle;
                    var velocity=new Vector3(radial.x,0,radial.y)*Random.Range(3f,9f)+normal*Random.Range(7f,17f);
                    Emit(fx.Debris,position+normal*.3f,velocity,Random.Range(.18f,.5f),Ballistic(velocity.y));
                }
                // Ground-hugging blast dust ring.
                for(int i=0;i<24;i++)
                {
                    float angle=i*(2*Mathf.PI/24)+Random.Range(-.1f,.1f);
                    var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Emit(fx.Dust,position+radial*Random.Range(.5f,2f)+Vector3.up*.3f,radial*Random.Range(5f,11f)+Vector3.up*Random.Range(.4f,1.6f),Random.Range(2f,3.6f),Random.Range(3f,4.8f));
                }
                // Rising smoke column.
                for(int i=0;i<12;i++)
                    Emit(fx.Smoke,position+Random.insideUnitSphere*1.5f+Vector3.up*(1+i*.6f),Vector3.up*Random.Range(1.5f,4.5f)+Random.insideUnitSphere*.8f,Random.Range(2.4f,4.2f),Random.Range(6f,9.5f));
                return true;
            }

            // Fix58: hits from tank guns, light guns, autocannons, machine guns and missiles. The armour result decides
            // what is drawn: sparks for ricochets, a flash and spall for stopped rounds, fire and black smoke when a round
            // gets in, and a dirt plume for misses. Shared particle systems only; no per-impact objects are created.
            static bool CombatImpact(UnityGroundPresenter presenter,ImpactEvent impact,GroundWeaponKind kind)
            {
                if(presenter.paused||!presenter.PrepareMaterials())return true;
                var fx=Effects(presenter);
                if(fx==null||fx.Sparks==null)return false;
                var position=Position(impact.Hit.Point);
                var normal=Position(impact.Hit.Normal);
                if(normal.sqrMagnitude<1e-4f)normal=Vector3.up;
                normal.Normalize();
                var result=GroundArmorRuntime.Result(impact);
                bool vehicle=impact.Hit.EntityId>0&&result!=null;
                var shown=GroundArtilleryWeapons.PresentationKind(kind);
                bool mg=shown==GroundWeaponKind.MachineGun;
                bool cannon=shown==GroundWeaponKind.Autocannon25||shown==GroundWeaponKind.Autocannon30;
                bool heat=shown==GroundWeaponKind.GuidedMissile;
                float scale=mg?.25f:cannon?.5f:shown==GroundWeaponKind.LightShell?.75f:1f;

                if(!vehicle)
                {
                    // Miss: dirt plume and a spray of clods; heavier rounds also flash.
                    int dust=mg?2:cannon?5:12;
                    for(int i=0;i<dust;i++)
                        Emit(fx.Dust,position+Random.insideUnitSphere*.4f*scale,(normal*Random.Range(2f,6f)+Random.insideUnitSphere*2.5f)*scale+Vector3.up,Random.Range(.8f,1.6f)*(.5f+scale),Random.Range(1.2f,2.6f)*(.6f+scale*.6f));
                    int clods=mg?1:cannon?5:14;
                    for(int i=0;i<clods;i++)
                    {
                        var r=Random.insideUnitCircle;
                        var velocity=new Vector3(r.x,0,r.y)*Random.Range(1.5f,5f)*scale+normal*Random.Range(3f,10f)*Mathf.Max(.4f,scale);
                        Emit(fx.Debris,position+normal*.2f,velocity,Random.Range(.06f,.2f)*(.5f+scale),Ballistic(velocity.y));
                    }
                    if(!mg)
                        for(int i=0;i<(heat?6:cannon?1:3);i++)
                            Emit(fx.Fire,position+normal*.4f+Random.insideUnitSphere*.4f,normal*Random.Range(1f,4f)+Random.insideUnitSphere*2f,Random.Range(1f,2f)*scale*(heat?1.6f:1f),Random.Range(.1f,.22f));
                    if(!mg&&!cannon)
                        for(int i=0;i<(heat?7:4);i++)
                            Emit(fx.Smoke,position+Random.insideUnitSphere*.8f+Vector3.up*(.6f+i*.4f),Vector3.up*Random.Range(1f,2.5f)+Random.insideUnitSphere*.6f,Random.Range(1.6f,2.8f),Random.Range(3f,5f));
                    return true;
                }

                var tangent=Vector3.Cross(normal,Mathf.Abs(normal.y)<.9f?Vector3.up:Vector3.right).normalized;
                switch(result.Outcome)
                {
                    case GroundDamageOutcome.Ricochet:
                    case GroundDamageOutcome.Rejected:
                    {
                        // Glancing hit: a fan of sparks skipping off the plate.
                        int n=mg?3:cannon?10:24;
                        for(int i=0;i<n;i++)
                        {
                            var spray=(tangent*Random.Range(-1f,1f)+Vector3.Cross(normal,tangent)*Random.Range(-1f,1f)).normalized*Random.Range(.6f,1f)+normal*Random.Range(.15f,.6f);
                            Emit(fx.Sparks,position+normal*.05f,spray*Random.Range(12f,30f)*(.6f+scale*.4f),Random.Range(.04f,.08f)*(.7f+scale*.5f),Random.Range(.2f,.6f));
                        }
                        if(!mg)Emit(fx.Fire,position+normal*.15f,Vector3.zero,Random.Range(.5f,.9f)*scale,.06f);
                        break;
                    }
                    case GroundDamageOutcome.Stopped:
                    {
                        // Defeated by the armour: flash, sparks and a grey puff of burnt explosive or dust.
                        int n=mg?2:cannon?7:16;
                        for(int i=0;i<n;i++)
                            Emit(fx.Sparks,position+normal*.05f,(normal*Random.Range(.4f,1f)+Random.insideUnitSphere*.9f)*Random.Range(8f,20f),Random.Range(.04f,.08f)*(.7f+scale*.5f),Random.Range(.2f,.5f));
                        if(!mg)
                        {
                            for(int i=0;i<(heat?7:3);i++)
                                Emit(fx.Fire,position+normal*.3f+Random.insideUnitSphere*.3f,normal*Random.Range(1f,4f)+Random.insideUnitSphere*1.5f,Random.Range(.9f,1.7f)*scale*(heat?1.5f:1f),Random.Range(.08f,.18f));
                            for(int i=0;i<(heat?6:cannon?2:4);i++)
                                Emit(fx.Smoke,position+normal*.6f+Random.insideUnitSphere*.5f,normal*Random.Range(.6f,2f)+Vector3.up*.6f,Random.Range(1f,2f)*(.5f+scale*.6f),Random.Range(2f,3.6f));
                        }
                        break;
                    }
                    default:
                    {
                        // The round got in: flash, spall sparks thrown out, metal chips and dark smoke from the hole.
                        int n=mg?3:cannon?8:18;
                        for(int i=0;i<n;i++)
                            Emit(fx.Sparks,position,(normal*Random.Range(.2f,1f)+Random.insideUnitSphere)*Random.Range(10f,24f),Random.Range(.05f,.1f)*(.7f+scale*.5f),Random.Range(.25f,.7f));
                        if(mg)break;
                        for(int i=0;i<(heat?9:cannon?3:6);i++)
                            Emit(fx.Fire,position+normal*.3f+Random.insideUnitSphere*.4f,normal*Random.Range(1.5f,5f)+Random.insideUnitSphere*2f,Random.Range(1.1f,2.2f)*scale*(heat?1.5f:1f),Random.Range(.12f,.28f));
                        for(int i=0;i<(cannon?3:8);i++)
                        {
                            var velocity=normal*Random.Range(2f,6f)+Random.insideUnitSphere*3f+Vector3.up*Random.Range(2f,5f);
                            Emit(fx.Debris,position+normal*.2f,velocity,Random.Range(.06f,.16f),Ballistic(velocity.y));
                        }
                        for(int i=0;i<(heat?6:cannon?2:4);i++)
                            Emit(fx.BlackSmoke,position+normal*.5f+Random.insideUnitSphere*.4f,normal*Random.Range(.5f,1.5f)+Vector3.up*Random.Range(.8f,1.8f),Random.Range(1.2f,2.2f)*(.6f+scale*.5f),Random.Range(3f,5f));
                        break;
                    }
                }
                if(impact.VehicleDestroyed&&!mg)
                    for(int i=0;i<6;i++)
                        Emit(fx.BlackSmoke,position+Random.insideUnitSphere*1.2f+Vector3.up*(.8f+i*.5f),Vector3.up*Random.Range(1.5f,3f)+Random.insideUnitSphere*.6f,Random.Range(2.2f,3.6f),Random.Range(5f,8f));
                return true;
            }

            // Fix58: draw what the hull model queued since the last frame: burning vehicles, ammunition catching fire,
            // vented ammunition jetting out of blow-out panels, and cook-off explosions.
            public static void DrainCombat(UnityGroundPresenter presenter)
            {
                if(GroundCombatFx.Pending.Count==0)return;
                Fx fx=null;
                if(!presenter.paused&&presenter.PrepareMaterials())fx=Effects(presenter);
                if(fx==null||fx.BlackSmoke==null)
                {
                    lock(GroundCombatFx.Pending)GroundCombatFx.Pending.Clear(); // nothing can draw them: drop, do not pile up
                    return;
                }
                fx.Combat.Clear();
                GroundCombatFx.Drain(fx.Combat);
                try
                {
                    for(int e=0;e<fx.Combat.Count;e++)
                    {
                        var ev=fx.Combat[e];
                        var at=Position(ev.Position);
                        float s=Mathf.Clamp(ev.Size,.3f,2.5f);
                        switch(ev.Kind)
                        {
                            case GroundCombatFx.Kind.Fire:
                                for(int i=0;i<3;i++)
                                    Emit(fx.Fire,at+new Vector3(Random.Range(-.7f,.7f)*s,Random.Range(0f,.5f),Random.Range(-.7f,.7f)*s),Vector3.up*Random.Range(1.5f,3.5f)*s+Random.insideUnitSphere*.4f,Random.Range(1.1f,2.1f)*s,Random.Range(.45f,.85f));
                                for(int i=0;i<2;i++)
                                    Emit(fx.BlackSmoke,at+Vector3.up*(1f+Random.Range(0f,1f))*s+Random.insideUnitSphere*.5f*s,Vector3.up*Random.Range(1.8f,3.2f)+Random.insideUnitSphere*.5f,Random.Range(1.8f,3.2f)*s,Random.Range(4.5f,7f));
                                if(Random.value<.25f)
                                    Emit(fx.Sparks,at+Vector3.up*.5f*s,Vector3.up*Random.Range(3f,7f)+Random.insideUnitSphere*2f,Random.Range(.04f,.07f),Random.Range(.4f,.9f));
                                break;
                            case GroundCombatFx.Kind.Ignite:
                                for(int i=0;i<6;i++)
                                    Emit(fx.Fire,at+Random.insideUnitSphere*.6f*s,Vector3.up*Random.Range(1f,4f)+Random.insideUnitSphere*2f,Random.Range(1.3f,2.4f)*s,Random.Range(.25f,.5f));
                                for(int i=0;i<4;i++)
                                    Emit(fx.BlackSmoke,at+Vector3.up*(.6f+i*.5f)*s,Vector3.up*Random.Range(1.5f,3f)+Random.insideUnitSphere*.6f,Random.Range(1.6f,2.8f)*s,Random.Range(4f,6.5f));
                                break;
                            case GroundCombatFx.Kind.Vent:
                                // Blow-out panels: a roaring jet of flame straight up with sparks.
                                for(int i=0;i<12;i++)
                                    Emit(fx.Fire,at+Vector3.up*(.3f+i*.35f)*s,Vector3.up*Random.Range(8f,18f)*s+Random.insideUnitSphere*1.2f,Random.Range(1f,1.9f)*s,Random.Range(.3f,.6f));
                                for(int i=0;i<14;i++)
                                    Emit(fx.Sparks,at+Vector3.up*.6f*s,(Vector3.up*Random.Range(10f,22f)+Random.insideUnitSphere*6f)*s,Random.Range(.05f,.09f),Random.Range(.6f,1.4f));
                                for(int i=0;i<4;i++)
                                    Emit(fx.BlackSmoke,at+Vector3.up*(2f+i)*s,Vector3.up*Random.Range(3f,5f),Random.Range(2f,3f)*s,Random.Range(4f,6f));
                                break;
                            case GroundCombatFx.Kind.Explosion:
                            {
                                // Ammunition detonation: fireball, flame column, tumbling fragments, sparks and a black mushroom.
                                for(int i=0;i<16;i++)
                                    Emit(fx.Fire,at+Random.insideUnitSphere*1.3f*s,(Random.insideUnitSphere*6f+Vector3.up*Random.Range(2f,7f))*s,Random.Range(2.6f,5.2f)*s,Random.Range(.35f,.75f));
                                for(int i=0;i<8;i++)
                                    Emit(fx.Fire,at+Vector3.up*(1f+i*.8f)*s,Vector3.up*Random.Range(10f,20f)*s+Random.insideUnitSphere*1.5f,Random.Range(1.6f,2.8f)*s,Random.Range(.4f,.8f));
                                for(int i=0;i<24;i++)
                                {
                                    var velocity=(Random.insideUnitSphere*9f+Vector3.up*Random.Range(6f,16f))*Mathf.Sqrt(s);
                                    Emit(fx.Debris,at+Vector3.up*.5f,velocity,Random.Range(.12f,.4f),Ballistic(velocity.y));
                                }
                                for(int i=0;i<30;i++)
                                    Emit(fx.Sparks,at+Vector3.up*.5f,(Random.insideUnitSphere*14f+Vector3.up*Random.Range(6f,18f))*Mathf.Sqrt(s),Random.Range(.05f,.11f),Random.Range(.6f,1.6f));
                                for(int i=0;i<14;i++)
                                    Emit(fx.BlackSmoke,at+Random.insideUnitSphere*1.6f*s+Vector3.up*(1f+i*.7f)*s,Vector3.up*Random.Range(2.5f,6f)+Random.insideUnitSphere*1.4f,Random.Range(2.8f,4.8f)*s,Random.Range(6f,10f));
                                var ground=new Vector3(at.x,at.y-1.2f,at.z);
                                for(int i=0;i<18;i++)
                                {
                                    float angle=i*(2*Mathf.PI/18)+Random.Range(-.1f,.1f);
                                    var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                                    Emit(fx.Dust,ground+radial*Random.Range(1f,2.5f),radial*Random.Range(5f,10f)+Vector3.up*Random.Range(.4f,1.4f),Random.Range(2f,3.4f),Random.Range(2.6f,4f));
                                }
                                break;
                            }
                        }
                    }
                }
                catch(System.Exception error){WarSkylinesII.WarLog.Warn("COMBAT FIRE EFFECTS: "+error.GetBaseException().Message);}
                fx.Combat.Clear();
            }

            // Fix57: draw smoke screens the tactics layer has fired since the last frame.
            public static void DrainSmoke(UnityGroundPresenter presenter)
            {
                if(GroundTactics.PendingSmoke.Count==0||presenter.paused)return;
                GroundTactics.SmokeCloud[] clouds;
                lock(GroundTactics.PendingSmoke){clouds=GroundTactics.PendingSmoke.ToArray();GroundTactics.PendingSmoke.Clear();}
                try
                {
                    if(!presenter.PrepareMaterials())return;
                    var fx=Effects(presenter);
                    if(fx==null||fx.Screen==null)return;
                    foreach(var c in clouds)
                    {
                        var centre=Position(c.Center);
                        float life=(float)(c.Until-c.Born);
                        // Grenades burst in an arc, then the cloud spreads and thins.
                        // Fix59: thinner, lower screen so the player can still follow the fight.
                        for(int i=0;i<24;i++)
                        {
                            var offset=Random.insideUnitSphere*c.Radius*.75f;offset.y=Mathf.Abs(offset.y)*.35f;
                            Emit(fx.Screen,centre+offset,Random.insideUnitSphere*2f+Vector3.up*.3f,Random.Range(6f,11f),Random.Range(life*.7f,life));
                        }
                    }
                }
                catch(System.Exception error){WarSkylinesII.WarLog.Warn("SMOKE SCREEN EFFECTS: "+error.GetBaseException().Message);}
            }

            public static void Paused(UnityGroundPresenter presenter,bool value)
            {
                Fx fx;
                if(!States.TryGetValue(presenter,out fx)||fx.Failed)return;
                PauseEffect(fx.Dust,value);PauseEffect(fx.Smoke,value);PauseEffect(fx.Fire,value);PauseEffect(fx.Debris,value);PauseEffect(fx.Trail,value);if(fx.Screen!=null)PauseEffect(fx.Screen,value);
                PauseEffect(fx.Sparks,value);PauseEffect(fx.BlackSmoke,value);PauseEffect(fx.MissileTrail,value);
            }

            public static void Destroyed(UnityGroundPresenter presenter)
            {
                Fx fx;
                if(!States.TryGetValue(presenter,out fx))return;
                States.Remove(presenter);
                foreach(var system in new[]{fx.Dust,fx.Smoke,fx.Fire,fx.Debris,fx.Trail,fx.Screen,fx.Sparks,fx.BlackSmoke,fx.MissileTrail})
                    if(system!=null)Object.Destroy(system.gameObject);
                foreach(var material in new[]{fx.DustMaterial,fx.SmokeMaterial,fx.FireMaterial,fx.DebrisMaterial,fx.ScreenMaterial,fx.SparkMaterial,fx.BlackSmokeMaterial,fx.MissileSmokeMaterial})
                    if(material!=null)Object.Destroy(material);
            }

            static void Emit(ParticleSystem system,Vector3 origin,Vector3 velocity,float size,float lifetime)
            {
                if(system==null)return;
                system.Emit(new ParticleSystem.EmitParams
                {
                    position=origin,velocity=velocity,startSize=size,startLifetime=lifetime,startColor=Color.white
                },1);
            }
        }
    }
}
