using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using static GroundInvasion.GroundWeaponRuntime;

namespace GroundInvasion
{
    public sealed class ArtilleryWeaponState
    {
        public int Ammunition, Shots;
        public float Caliber;
        public double AuthorizedAt,AuthorizedUntil;
        public int AuthorizedTarget;
        public Vector3 AuthorizedMuzzle,AuthorizedPoint;
    }

    public static class GroundArtilleryWeapons
    {
        public const float MinimumEngagementRange=180,MaximumEngagementRange=2400;
        public const GroundWeaponKind Shell = (GroundWeaponKind)6;
        static readonly ConditionalWeakTable<GroundVehicle, ArtilleryWeaponState> States = new ConditionalWeakTable<GroundVehicle, ArtilleryWeaponState>();
        static readonly ConditionalWeakTable<WeaponDefinition, object> Definitions = new ConditionalWeakTable<WeaponDefinition, object>();
        public static bool IsModel(string model)
        {
            return Array.IndexOf(ArtilleryFallback.Models, model) >= 0;
        }

        public static ArtilleryWeaponState State(GroundVehicle v)
        {
            ArtilleryWeaponState s;
            return v != null && States.TryGetValue(v, out s) ? s : null;
        }

        public static GroundWeaponProfile Profile(string model)
        {
            // Game-scaled HE profiles, not real fire-control data or verified service ammunition capacities.
            if (!IsModel(model))
                return null;
            var gun = new WeaponDefinition
            {
                // Public peak-rate references, rounded to useful simulation intervals.
                ReloadSeconds = model == "PzH2000" ? 6 : model == "2S43Malva" ? 8.5f : 7.5f,
                TurretTurnSpeedDegrees = 24,
                ElevationSpeedDegrees = 18,
                MinElevationDegrees = 20,
                MaxElevationDegrees = 75,
                AimToleranceDegrees = .35f,
                RecoilDistance = .38f,
                RecoilKickSeconds = .08f,
                RecoilReturnSeconds = .75f,
                FlashSeconds = .09f,
                SmokeSeconds = .9f,
                Projectile = new ProjectileDefinition
                {
                    MuzzleSpeed = 100,
                    GravityScale = 1,
                    LinearDrag = 0,
                    Radius = model == "PzH2000" ? .0775f : .076f,
                    MaxRange = 5000,
                    MaxLifetime = 45,
                    Damage = 1.8f
                }
            };
            Definitions.Add(gun, new object ());
            return new GroundWeaponProfile
            {
                Model = model,
                MainKind = GroundArtilleryWeapons.Shell,
                Main = gun
            };
        }

        public static void Initialize(GroundVehicle v, string model)
        {
            // Reuse the damage modules with light vehicle protection; these are gameplay tuning values.
            if (!IsModel(model) || State(v) != null)
                return;
            GroundWeaponRuntime.Register(v, model);
            Definitions.Remove(v.Definition);
            Definitions.Add(v.Definition, new object ());
            States.Add(v, new ArtilleryWeaponState { Ammunition = model == "2S43Malva" ? 18 : model == "PzH2000" ? 30 : 24, Caliber = model == "PzH2000" ? 155 : 152 });
            var armor = GroundArmorRuntime.State(GroundArmorRuntime.Register(v, model)).Profile;
            armor.Front = model == "2S43Malva" ? 14 : 30;
            armor.Side = model == "2S43Malva" ? 10 : 20;
            armor.Rear = armor.Side;
            armor.Roof = 10;
            armor.Floor = 8;
            armor.Wheeled = model == "2S43Malva";
            armor.EngineForward = true;
            armor.TurretFactor = 1;
        }

        public static bool IsDefinition(WeaponDefinition d)
        {
            object o;
            return d != null && Definitions.TryGetValue(d, out o);
        }

        public static bool Charge(WeaponDefinition d, Vector3 origin, Vector3 target, Vector3 gravity)
        {
            double distance = IncrementalNavigation.Distance(origin, target), dy = target.Y - origin.Y, g = -gravity.Y, a = 55 * Math.PI / 180, den = 2 * Math.Cos(a) * Math.Cos(a) * (distance * Math.Tan(a) - dy);
            if (!IsDefinition(d) || distance < 1 || g <= 0 || Math.Abs(gravity.X) + Math.Abs(gravity.Z) > .001 || den <= 0)
                return false;
            double speed = Math.Sqrt(g * distance * distance / den);
            // Fix55d: 230 m/s reaches 3.6 km uphill (player batteries); the enemy keeps its 2.4 km pick range.
            if (double.IsNaN(speed) || speed < 20 || speed > 230)
                return false;
            d.Projectile.MuzzleSpeed = (float)speed;
            return true;
        }

        public static bool Solve(Vector3 origin, Vector3 target, Vector3 velocity, Vector3 inherited, float speed, Vector3 gravity, float drag, float maxTime, out Vector3 initial, out float time, WeaponDefinition definition)
        {
            if (!IsDefinition(definition))
                return Ballistics.TrySolveIntercept(origin, target, velocity, inherited, speed, gravity, drag, maxTime, out initial, out time);
            initial = Vector3.Zero;
            time = 0;
            double d = IncrementalNavigation.Distance(origin, target), dy = target.Y - origin.Y, g = -gravity.Y, v2 = speed * speed, disc = v2 * v2 - g * (g * d * d + 2 * dy * v2);
            if (d < 1 || g <= 0 || disc < 0 || drag != 0 || velocity.LengthSquared() > .01 || inherited.LengthSquared() > .01 || Math.Abs(gravity.X) + Math.Abs(gravity.Z) > .001)
                return false;
            double angle = Math.Atan((v2 + Math.Sqrt(disc)) / (g * d)), horizontal = speed * Math.Cos(angle);
            time = (float)(d / horizontal);
            if (float.IsNaN(time) || float.IsInfinity(time) || time <= 0 || time > maxTime)
                return false;
            var delta = target - origin;
            initial = new Vector3((float)(delta.X / d * horizontal), (float)(speed * Math.Sin(angle)), (float)(delta.Z / d * horizontal));
            return true;
        }

        public static bool MayFire(GroundVehicle v, GroundSimulation sim)
        {
            var s = State(v);
            return s!=null&&s.Ammunition>0&&v.Target!=null&&s.AuthorizedTarget==v.Target.EntityId&&
                sim.SimulationTime>=s.AuthorizedAt&&sim.SimulationTime<s.AuthorizedUntil&&
                Vector3.DistanceSquared(v.Target.Position,s.AuthorizedPoint)<.01f&&v.Mount.HullVelocity.LengthSquared()<.01f&&
                v.Frame!=null&&Vector3.DistanceSquared(v.Frame.MuzzleWorldPosition,s.AuthorizedMuzzle)<.0225f;
        }

        public static bool HasAmmunition(bool original, GroundVehicle v)
        {
            var s = State(v);
            return s == null ? original : s.Ammunition > 0;
        }

        public static bool Consumed(bool accepted, GroundVehicle v, GroundShotRecord record)
        {
            if (!accepted || record.Kind != GroundArtilleryWeapons.Shell)
                return accepted;
            var s = State(v);
            if (s == null || s.Ammunition <= 0)
                return false;
            s.Ammunition--;
            s.Shots++;
            s.AuthorizedUntil = 0;
            return true;
        }

        public static GroundWeaponKind PresentationKind(GroundWeaponKind k)
        {
            return k == GroundArtilleryWeapons.Shell ? GroundWeaponKind.LightShell : k;
        }

        public static float ImpactScale(float original, ImpactEvent impact)
        {
            var record = GroundWeaponRuntime.Impact(impact);
            return record != null && record.Kind == Shell ? .38f : original;
        }

        public static float AudioVolume(float volume, GroundShotRecord shot)
        {
            return shot.Kind==Shell?Math.Min(1,volume*1.45f):volume;
        }

        public static string AudioFile(string original, GroundShotRecord r)
        {
            return r.Kind == GroundArtilleryWeapons.Shell ? "M1A2Abrams_TankShell.wav" : original;
        }
    }
}

namespace GroundInvasion
{
    static partial class GroundWeaponRuntime
    {

        // Embedded in GroundWeaponRuntime to reuse its shot tagging rather than create a second projectile system.
        internal static class GroundArtilleryShotDriver
        {
            public static WeaponFrame Update(WeaponController controller, float dt, MountPose mount, TargetKinematics target, bool trigger, Vector3 gravity, GroundVehicle v, GroundSimulation sim)
            {
                var state = GroundWeaponRuntime.State(v);
                // Fix57: crew losses slow the gun; a wrecked gun or burning ammunition stops it.
                if (v.Health > 0f) dt *= GroundHullSystem.Efficiency(v);
                var frame = controller.Update(dt, mount, target, trigger && GroundHullSystem.CanFireMain(v) && GroundArtilleryWeapons.MayFire(v, sim), gravity);
                if (frame.Shot != null)
                    GroundWeaponRuntime.Tag(frame.Shot, state, v.Definition, GroundArtilleryWeapons.Shell, target, 0, -1);
                return frame;
            }
        }
    }
}
