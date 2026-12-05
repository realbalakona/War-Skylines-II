using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;

namespace GroundInvasion
{
    // Set only during one main-thread navigation primitive; never across an iterator yield.
    public static class GroundPlayerNavigationScope
    {
        [ThreadStatic] public static int IgnoredVehicle;
        [ThreadStatic] public static GroundVehicle MovingVehicle;
        // Fix55b: while direct drive probes the ground, the player's own armor is not "a building"; vehicle-to-vehicle spacing is handled by the controller's own clearance checks.
        [ThreadStatic] public static HashSet<int> IgnoredMobile;
        public static bool Ignore(GroundVehicle v) { return v != null && v.Team == GroundTeam.Defender && (IgnoredVehicle > 0 && v.Id == IgnoredVehicle || IgnoredMobile != null && IgnoredMobile.Contains(v.Id)); }
    }

    public sealed class GroundPlayerAttackUnit
    {
        public GroundVehicle Vehicle;
        public GroundMovementSettings Movement;
    }

    // Friendly-only commands. Does not add units to InvasionWaveController or create projectiles.
    public sealed class GroundPlayerAttackController : IDisposable
    {
        sealed class Unit
        {
            public GroundVehicle V, Target;
            public GroundMovementSettings Movement;
            public long Revision, Formation;
            public string Status, WaitingStatus;
            public List<Vector3> Route;
            public int Waypoint, PermitRevision, PermitEndIndex, NextPermitEndIndex, EngagedTarget;
            public List<Vector3> Permit, NextPermit;
            public int PermitPoint;
            public float Speed, Range;
            public double NextPlan, NextSight, EngagingSince, LastProgress, NextPermitAttempt;
            public Vector3? Destination;
            public Vector3 PlanTarget, SightOrigin, SightTarget, ProgressPosition;
            public bool Clear,MustReposition;
            public Vector3 BlockedFireOrigin;
            public PlanningScheduler.Ticket Ticket;
            public readonly TargetKinematics Aim = new TargetKinematics();
            public readonly Dictionary<int,double> Rejected = new Dictionary<int,double>();
        }
        readonly IGroundTerrain terrain;
        readonly RoutePlannerSettings settings;
        readonly GroundSimulation sim;
        readonly Func<object,IEnumerator<int>> copyRoads;
        readonly Func<GroundVehicle,Vector3,GroundVehicle,Vector3,bool> clear;
        readonly Func<GroundVehicle,float> surface;
        readonly Dictionary<int,Unit> units = new Dictionary<int,Unit>();
        readonly Dictionary<int,GroundVehicle> enemies = new Dictionary<int,GroundVehicle>();
        readonly List<GroundPlayerAttackUnit> players = new List<GroundPlayerAttackUnit>();
        readonly List<int> removed = new List<int>();
        readonly PlanningScheduler scheduler = new PlanningScheduler();
        PlanningScheduler.Ticket roadTicket;
        RoadSnapshot roads;
        int roadRevision = -1;
        GroundCommandState commands;
        double now, last;
        bool disposed;
        public int RouteRequests { get; private set; }
        public int MovementChecks { get; private set; }
        public int RoadCopies { get; private set; }
        public int BudgetFailures { get; private set; }
        public int AlternativeLimits { get; private set; }
        public int Pending { get { return scheduler.Pending; } }
        public bool HasUnits { get { return units.Count>0; } }

        public GroundPlayerAttackController(IGroundTerrain terrain, RoutePlannerSettings settings, GroundSimulation sim,
            Func<object,IEnumerator<int>> copyRoads, Func<GroundVehicle,Vector3,GroundVehicle,Vector3,bool> clear,
            Func<GroundVehicle,float> surface = null)
        {
            if (terrain == null || settings == null || sim == null || clear == null) throw new ArgumentNullException();
            this.terrain=terrain; this.settings=settings; this.sim=sim; this.copyRoads=copyRoads; this.clear=clear; this.surface=surface;
        }
        public string Status(int id) { Unit u; return units.TryGetValue(id,out u) ? u.Status : "Holding position"; }
        public int Target(int id) { Unit u; return units.TryGetValue(id,out u) && u.Target!=null ? u.Target.Id : 0; }
        public static float VisualSpeed(GroundVehicle v) { return v==null ? 0 : v.Mount.HullVelocity.Length(); }
        public static bool EngineOn(GroundVehicle v) { return VisualSpeed(v)>.05f; }
        static double Distance(Vector3 a,Vector3 b) { return IncrementalNavigation.Distance(a,b); }
        static float Range(GroundVehicle v) { return GroundWeaponRuntime.CompatibleRange(v.Definition.Projectile,v); }
        static Vector3 Center(GroundVehicle v) { var h=GroundArmorRuntime.Hull(v); return v.Mount.HullPosition+Vector3.Transform(h==null?Vector3.UnitY:h.LocalCenter,v.Mount.HullRotation); }
        bool Live(Unit u) { return !disposed && u.V.Team==GroundTeam.Defender && u.V.Health>0 && sim.FindVehicle(u.V.Id)==u.V && commands.Order(u.V.Id)!=null && commands.Order(u.V.Id).Revision==u.Revision && (u.Destination.HasValue||commands.Find(u.Formation)!=null); }
        bool TargetLive(Unit u) { GroundVehicle v; var g=commands.Find(u.Formation); return u.Target!=null && enemies.TryGetValue(u.Target.Id,out v) && v==u.Target && v.Health>0 && v.Team==GroundTeam.Invader && g!=null && g.Members.Contains(v.Id) && sim.FindVehicle(v.Id)==v; }
        void Disarm(Unit u) { u.V.Trigger=false; u.V.Target=null; u.EngagedTarget=0; }
        void Halt(Unit u,bool forgetRoute=false) { u.Speed=0; u.V.Mount.HullVelocity=Vector3.Zero; u.Permit=u.NextPermit=null; if(forgetRoute)u.Route=null; }
        void CancelWork(Unit u) { if(u.Ticket!=null)scheduler.Cancel(u.Ticket); u.Ticket=null; }
        void State(Unit u,string status) { u.Status=status; var o=commands.Order(u.V.Id); if(o!=null && o.Revision==u.Revision) { o.Status=status; o.TargetId=u.Target==null?0:u.Target.Id; } }
        void Forget(Unit u) { CancelWork(u); Halt(u,true); Disarm(u); }

        // Each MoveNext is one existing resumable primitive; thread-local exclusion is restored on every path.
        IEnumerator<int> Bounded(Unit u,IEnumerator<int> work,int maxSteps=500000)
        {
            long ticks=0; int steps=0;
            using(work) while(Live(u))
            {
                if(++steps>maxSteps || ticks*1000.0/Stopwatch.Frequency>550)
                {
                    BudgetFailures++; u.NextPlan=now+8; Halt(u,true); State(u,"Planning budget exhausted; retrying after cooldown"); yield break;
                }
                int prior=GroundPlayerNavigationScope.IgnoredVehicle;
                var priorMover=GroundPlayerNavigationScope.MovingVehicle;
                long began=Stopwatch.GetTimestamp(); bool more;
                try { GroundPlayerNavigationScope.IgnoredVehicle=u.V.Id; GroundPlayerNavigationScope.MovingVehicle=u.V; more=work.MoveNext(); }
                finally { GroundPlayerNavigationScope.IgnoredVehicle=prior; GroundPlayerNavigationScope.MovingVehicle=priorMover; ticks+=Stopwatch.GetTimestamp()-began; }
                if(!more)yield break;
                yield return 0;
            }
        }
        public void Update(GroundCommandState state,IList<GroundPlayerAttackUnit> friendly,IReadOnlyList<GroundUnitMotion> attackers,double time,float dt,bool paused=false)
        {
            if(disposed)throw new ObjectDisposedException("player attack controller");
            if(state==null || !PhysicsNumbers.Finite(dt) || dt<0 || double.IsNaN(time) || double.IsInfinity(time) || time<0)throw new ArgumentOutOfRangeException();
            if(paused || dt==0)return;
            commands=state; now=time;
            if(time<last) { foreach(var u in units.Values)Forget(u); units.Clear(); scheduler.Invalidate(); roads=null; roadTicket=null; roadRevision=-1; }
            last=time;
            players.Clear();
            if(friendly!=null) for(int i=0;i<Math.Min(12,friendly.Count);i++) { var p=friendly[i]; if(p!=null&&p.Vehicle!=null&&p.Movement!=null&&p.Vehicle.Team==GroundTeam.Defender&&p.Vehicle.Health>0&&sim.FindVehicle(p.Vehicle.Id)==p.Vehicle&&GroundPlayerArmorCatalog.Find(GroundWeaponRuntime.State(p.Vehicle)==null?null:GroundWeaponRuntime.State(p.Vehicle).Profile.Model)!=null)players.Add(p); }
            enemies.Clear();
            if(attackers!=null)for(int i=0;i<Math.Min(256,attackers.Count);i++){var e=attackers[i];if(e!=null&&e.Vehicle!=null&&e.Outcome==GroundUnitOutcome.Moving&&e.Vehicle.Team==GroundTeam.Invader&&e.Vehicle.Health>0&&sim.FindVehicle(e.Vehicle.Id)==e.Vehicle)enemies[e.Vehicle.Id]=e.Vehicle;}
            removed.Clear();
            foreach(var pair in units)
            {
                var u=pair.Value; var order=state.Order(pair.Key); bool exists=false;foreach(var p in players)if(p.Vehicle==u.V){exists=true;break;}
                if(!exists || order==null || order.Revision!=u.Revision || order.FormationId!=u.Formation)
                {
                    if(exists && order==null && !u.Destination.HasValue && state.Find(u.Formation)==null)state.Notify("Target formation cleared; attack order complete.");
                    Forget(u); removed.Add(pair.Key);
                }
            }
            foreach(int id in removed)units.Remove(id);
            foreach(var p in players)
            {
                var order=state.Order(p.Vehicle.Id); if(order==null)continue;
                Unit u;
                if(!units.TryGetValue(p.Vehicle.Id,out u))
                {
                    u=new Unit{V=p.Vehicle,Movement=p.Movement,Revision=order.Revision,Formation=order.FormationId,Range=Range(p.Vehicle),ProgressPosition=p.Vehicle.Mount.HullPosition,LastProgress=now,Destination=order.Destination};
                    units.Add(p.Vehicle.Id,u); Disarm(u); State(u,"Selecting enemy in ordered formation");
                }
                if(u.Destination.HasValue)
                {
                    if(u.Ticket!=null&&(u.Ticket.Done||u.Ticket.Cancelled))
                    {
                        if(u.Ticket.Error!=null){u.NextPlan=now+3;State(u,"Navigation error; retrying");}
                        u.Ticket=null;
                    }
                    if(Distance(u.V.Mount.HullPosition,u.Destination.Value)<.5)
                    {Forget(u);commands.CompleteMove(u.V.Id,u.Revision,"Move order complete.");continue;}
                    if(u.V.MobilityDisabled){Forget(u);State(u,"Immobilized");continue;}
                    if(u.Route!=null&&now-u.LastProgress>12){CancelWork(u);Halt(u,true);u.NextPlan=now+1;State(u,"Move route obstructed; replanning");}
                    if(u.Route==null)
                    {
                        if(u.Ticket==null&&now>=u.NextPlan){u.NextPlan=now+3;State(u,"Planning move order");u.Ticket=scheduler.Submit(Bounded(u,PlanMove(u)));}
                    }
                    else Step(u,dt);
                    continue;
                }
                float range=Range(u.V);
                if(!PhysicsNumbers.Finite(range)||range<=0){CancelWork(u);Halt(u,true);Disarm(u);State(u,"No usable weapon range");continue;}
                if(Math.Abs(range-u.Range)>.01f){CancelWork(u);Halt(u,true);u.Range=range;u.NextPlan=now;u.Clear=false;u.NextSight=0;u.Rejected.Clear();u.WaitingStatus=null;u.EngagedTarget=0;State(u,"Weapon range changed; updating approach");}
                if(!TargetLive(u))
                {
                    CancelWork(u); Halt(u,true); Disarm(u); u.Target=null;
                    var g=state.Find(u.Formation); double best=double.MaxValue;
                    if(g!=null)foreach(int id in g.Members){GroundVehicle e;double until;if(!enemies.TryGetValue(id,out e)||u.Rejected.TryGetValue(id,out until)&&until>now)continue;double score=Distance(u.V.Mount.HullPosition,e.Mount.HullPosition);if(score<best || score==best&&id<(u.Target==null?int.MaxValue:u.Target.Id)){best=score;u.Target=e;}}
                    u.Clear=false; u.MustReposition=false; u.NextSight=0; u.NextPlan=Math.Max(u.NextPlan,now); u.LastProgress=now; u.ProgressPosition=u.V.Mount.HullPosition;
                    if(u.Target==null) { State(u,u.WaitingStatus??"Formation currently unreachable; waiting for retry"); continue; }
                    u.WaitingStatus=null;
                    State(u,"Planning firing position");
                }
                if(u.Ticket!=null&&(u.Ticket.Done||u.Ticket.Cancelled)) { if(u.Ticket.Error!=null){Halt(u,true);u.NextPlan=now+8;State(u,"Navigation error; retrying after cooldown");}u.Ticket=null; }
                var origin=GroundArmorTargeting.Muzzle(u.V); var target=Center(u.Target);
                if(now>=u.NextSight || Vector3.DistanceSquared(origin,u.SightOrigin)>4 || Vector3.DistanceSquared(target,u.SightTarget)>16)
                {
                    u.NextSight=now+.25;u.SightOrigin=origin;u.SightTarget=target;
                    Vector3 point=Vector3.Zero; u.Clear=Vector3.Distance(origin,target)<=range*.9f && GroundArmorTargeting.Aim(sim,u.V,u.Target,out point) && clear(u.V,origin,u.Target,point);
                    if(u.Clear){u.Aim.Position=point;}
                }
                bool inRange=Vector3.Distance(origin,target)<=range*.9f && Vector3.Distance(origin,target)>=6;
                if(u.MustReposition&&Distance(origin,u.BlockedFireOrigin)>12)u.MustReposition=false;
                if(inRange&&u.Clear&&!u.MustReposition)
                {
                    if(u.EngagedTarget!=u.Target.Id){u.EngagedTarget=u.Target.Id;u.EngagingSince=now;}
                    if(now-u.EngagingSince>5 && u.V.Frame!=null && (!u.V.Frame.HasBallisticSolution || !u.V.Frame.TargetWithinElevationLimits || !u.V.Frame.TargetInRange))
                    {u.BlockedFireOrigin=origin;u.MustReposition=true;u.Clear=false;Disarm(u);u.NextPlan=now;State(u,"Repositioning for a usable firing angle");}
                    else
                    {
                    CancelWork(u);Halt(u,true);u.LastProgress=now;u.NextPlan=now+1;
                    u.Aim.EntityId=u.Target.Id;u.Aim.Velocity=u.Target.Mount.HullVelocity;
                    // Refresh the same armor-local point with target translation between LOS checks.
                    u.Aim.Position+=target-u.SightTarget; u.SightTarget=target;
                    u.V.Target=u.Aim;u.V.Trigger=now-u.EngagingSince>=.75;
                    var weapon=GroundWeaponRuntime.State(u.V);if(weapon!=null)weapon.TargetClass=GroundTargetClass.OtherDefense;
                    State(u,u.V.Trigger?"Engaging ordered formation":"Aiming at ordered formation");continue;
                    }
                }
                Disarm(u);
                if(u.V.MobilityDisabled){CancelWork(u);Halt(u,true);State(u,"Immobilized; target outside firing solution");continue;}
                if(u.Route!=null && (Vector3.DistanceSquared(u.Target.Mount.HullPosition,u.PlanTarget)>225 && Distance(u.Route[u.Route.Count-1],u.Target.Mount.HullPosition)>range*.8 || now-u.LastProgress>12))
                { CancelWork(u);Halt(u,true);u.NextPlan=Math.Max(u.NextPlan,now+1);u.LastProgress=now;State(u,"Target moved or approach blocked; replanning"); }
                if(u.Route==null)
                {
                    Halt(u);if(u.Ticket==null&&now>=u.NextPlan){u.NextPlan=now+8;State(u,"Planning safe road/off-road approach");u.Ticket=scheduler.Submit(Bounded(u,Plan(u)));}
                }
                else Step(u,dt);
            }
            if(units.Count==0){scheduler.Invalidate();roadTicket=null;roads=null;roadRevision=-1;}
            PlanningFrameBudget.Pump(scheduler);
        }

        bool Free(Unit u, Vector3 start, Vector3 end)
        {
            var extent = GroundVehicleClearance.Extent(u.V);
            foreach (var player in players)
                if (player.Vehicle != u.V && player.Vehicle.Health > 0 &&
                    GroundVehicleClearance.Conflicts(start, end, extent, player.Vehicle,
                        u.Movement.Radius + player.Movement.Radius + 1, true))
                    return false;

            foreach (var enemy in enemies.Values)
                if (GroundVehicleClearance.Conflicts(start, end, extent, enemy,
                    u.Movement.Radius + EnemyRadius(enemy) + 1, true))
                    return false;

            return true;
        }

        bool ReservedGoal(Unit u, Vector3 point)
        {
            var extent = GroundVehicleClearance.Extent(u.V);
            foreach (var other in units.Values)
            {
                if (other == u || other.Route == null)
                    continue;

                var goal = other.Route[other.Route.Count - 1];
                if (Distance(goal, point) < u.Movement.Radius + other.Movement.Radius + 2 &&
                    GroundVehicleClearance.LevelsOverlap(point.Y, extent, goal.Y, GroundVehicleClearance.Extent(other.V)))
                    return true;
            }

            return false;
        }

        static float EnemyRadius(GroundVehicle e){var h=GroundArmorRuntime.Hull(e);return h==null?4:new Vector2(h.HalfExtents.X,h.HalfExtents.Z).Length();}
        IEnumerator<int> CopyRoads(int revision,RoadSnapshot result)
        {
            if(copyRoads!=null){int steps=0;long ticks=0;using(var w=copyRoads(result))while(true){long began=Stopwatch.GetTimestamp();bool more=w.MoveNext();ticks+=Stopwatch.GetTimestamp()-began;if(!more)break;if(++steps>150000||ticks*1000.0/Stopwatch.Frequency>100){BudgetFailures++;yield break;}yield return 0;}}
            if(terrain.Revision==revision){roads=result;roadRevision=revision;RoadCopies++;}
        }
        IEnumerator<int> Plan(Unit u)
        {
            int revision=terrain.Revision,id=u.Target.Id;float range=u.Range;var target=u.Target.Mount.HullPosition;var start=u.V.Mount.HullPosition;
            if(roads==null||roadRevision!=revision)
            {
                if(roadTicket==null||roadTicket.Done||roadTicket.Cancelled)roadTicket=scheduler.Submit(CopyRoads(revision,new RoadSnapshot()));
                while(!roadTicket.Done&&!roadTicket.Cancelled)yield return 0;
                if(roadTicket.Error!=null||roadRevision!=revision){u.NextPlan=now+2;State(u,"Road snapshot changed; retrying");yield break;}
            }
            var nav=new IncrementalNavigation(terrain,settings){TravelWeighted=true};
            var delta=start-target;delta.Y=0;if(delta.LengthSquared()<.01f)delta=Vector3.UnitZ;delta=Vector3.Normalize(delta);
            int expanded=0;bool limited=false;
            for(int angle=0;angle<8;angle++)
            {
                if(!TargetLive(u)||u.Target.Id!=id||terrain.Revision!=revision||Math.Abs(u.Range-range)>.01f){u.NextPlan=now+1;yield break;}
                int bearing=angle%4;
                float turn=(bearing==0?0:bearing==1?45:bearing==2?-45:110)*(float)Math.PI/180;
                var direction=Vector3.Transform(delta,Quaternion.CreateFromAxisAngle(Vector3.UnitY,turn));
                var goal=target+direction*Math.Max(u.Movement.Radius+EnemyRadius(u.Target)+8,range*(angle<4?.72f:.42f));
                if(Distance(start,goal)<2 || u.MustReposition&&Distance(goal,u.BlockedFireOrigin)<14)continue;
                var sample=new NavigationSample();using(var w=nav.Sample(goal,u.Movement.Radius,sample))while(w.MoveNext())yield return 0;
                if(!nav.Passable(sample))continue;goal.Y=sample.Value.Height;
                if(!Free(u,goal,goal)||ReservedGoal(u,goal))continue;
                var muzzle=goal+Vector3.Transform(u.V.Mount.TurretPivotOffset+u.V.Mount.GunPivotOffset+u.V.Mount.MuzzleOffset,u.V.Mount.HullRotation);
                var aim=Center(u.Target);if(Vector3.Distance(muzzle,aim)>range*.9f||!clear(u.V,muzzle,u.Target,aim))continue;
                var result=new GroundTravelRoute.Result();RouteRequests++;
                // A validated direct/road incumbent can be used when comparison work is exhausted.
                // Do not discard a safe route merely because an alternate grid search is unfinished.
                int routeSteps=0;long routeTicks=0;
                using(var w=GroundTravelRoute.Find(nav,roads,start,goal,u.Movement.Radius,u.Movement.Speed,result,Math.Max(0,2048-expanded)))
                while(true){long began=Stopwatch.GetTimestamp();bool more=w.MoveNext();routeTicks+=Stopwatch.GetTimestamp()-began;if(!more)break;yield return 0;if(++routeSteps>=75000||routeTicks*1000.0/Stopwatch.Frequency>=100){AlternativeLimits++;limited=true;break;}}
                expanded+=result.Expanded;
                if(!result.Success){if(result.Failure=="WorldChanged"){u.NextPlan=now+1;yield break;}if(expanded>=2048)break;continue;}
                // Keep the validated profile; reducing it again would repeat physical work and remove road transitions.
                if(!TargetLive(u)||u.Target.Id!=id||terrain.Revision!=revision||Distance(u.V.Mount.HullPosition,start)>.01||Vector3.DistanceSquared(u.Target.Mount.HullPosition,target)>225){u.NextPlan=now+1;yield break;}
                if(ReservedGoal(u,goal))continue;
                u.Route=result.Route;u.Waypoint=1;u.PlanTarget=target;u.LastProgress=now;u.ProgressPosition=start;State(u,"Advancing to firing position ("+result.Mode+")");yield break;
            }
            bool exhausted=expanded>=2048||limited;u.Rejected[id]=now+(exhausted?8:30);u.Target=null;u.NextPlan=now+3;u.WaitingStatus=exhausted?"Route budget exhausted; trying another member after cooldown":"No safe firing position found; trying another member after cooldown";State(u,u.WaitingStatus);
        }
        bool OrderStillUsable(Unit u){return u.Destination.HasValue?Live(u):TargetLive(u);}
        IEnumerator<int> PlanMove(Unit u)
        {
            var start=u.V.Mount.HullPosition;
            var goal=u.Destination.Value;
            int revision=terrain.Revision;
            var nav=new IncrementalNavigation(terrain,settings);
            var ground=new NavigationSample();
            using(var work=nav.Sample(goal,u.Movement.Radius,ground))while(work.MoveNext())yield return 0;
            if(!nav.Passable(ground)){State(u,"Move destination blocked");yield break;}
            goal.Y=ground.Value.Height;
            if(!Free(u,goal,goal)||ReservedGoal(u,goal)){State(u,"Move destination occupied");yield break;}
            if(roads==null||roadRevision!=revision)
            {
                if(roadTicket==null||roadTicket.Done||roadTicket.Cancelled)roadTicket=scheduler.Submit(CopyRoads(revision,new RoadSnapshot()));
                while(!roadTicket.Done&&!roadTicket.Cancelled)yield return 0;
            }
            if(revision!=terrain.Revision)yield break;
            var result=new GroundTravelRoute.Result();
            RouteRequests++;
            using(var work=GroundTravelRoute.Find(nav,roadRevision==revision?roads:null,start,goal,u.Movement.Radius,u.Movement.Speed,result))
                while(work.MoveNext())yield return 0;
            if(!Live(u)||revision!=terrain.Revision)yield break;
            if(!result.Success){State(u,"No safe move route: "+result.Failure);yield break;}
            u.Route=result.Route;u.Waypoint=1;u.LastProgress=now;u.ProgressPosition=start;
            State(u,"Moving to ordered destination");
        }
        // A corridor may be prefetched, but remains scoped to this route, order and world revision.
        IEnumerator<int> Permit(Unit u,Vector3 from,Vector3 to,int endIndex,bool future)
        {
            int revision=terrain.Revision;var route=u.Route;var current=u.Permit;
            var nav=new IncrementalNavigation(terrain,settings);var result=new IncrementalNavigation.SegmentResult();MovementChecks++;
            using(var w=nav.Segment(from,to,u.Movement.Radius,result))while(w.MoveNext())yield return 0;
            if(!OrderStillUsable(u)||revision!=terrain.Revision||!ReferenceEquals(route,u.Route))yield break;
            if(future){if(!ReferenceEquals(current,u.Permit)||current==null||Distance(current[current.Count-1],from)>.01)yield break;}
            else if(Distance(from,u.V.Mount.HullPosition)>.01)yield break;
            bool clearProfile = result.Success;
            for (int i = 1; clearProfile && i < result.Profile.Count; i++)
            {
                clearProfile = Free(u, result.Profile[i - 1], result.Profile[i]);
                yield return 0;
            }
            if(!OrderStillUsable(u)||revision!=terrain.Revision||!ReferenceEquals(route,u.Route))yield break;
            if(future ? !ReferenceEquals(current,u.Permit) : Distance(from,u.V.Mount.HullPosition)>.01)yield break;
            if(clearProfile)
            {
                if(future){u.NextPermit=result.Profile;u.NextPermitEndIndex=endIndex;}
                else {u.Permit=result.Profile;u.PermitPoint=1;u.PermitRevision=revision;u.PermitEndIndex=endIndex;}
            }
            else if(future)u.NextPermitAttempt=now+.5;
            else {u.Route=null;u.NextPlan=now+3;State(u,"Approach obstructed; waiting to replan");}
        }
        static bool CorridorGoal(Unit u,Vector3 from,int index,out Vector3 goal,out int endIndex)
        {
            goal=from;endIndex=index;Vector3 heading=Vector3.Zero;
            for(int i=index;i<u.Route.Count;i++)
            {
                var d=u.Route[i]-from;d.Y=0;double distance=d.Length();
                if(distance<.04){endIndex=i+1;continue;}
                var direction=Vector3.Normalize(d);
                if(heading.LengthSquared()<.5f)heading=direction;
                else if(Vector3.Dot(heading,direction)<.995f)break;
                // Two contiguous permits cover normal braking distance. Bound the lookahead
                // so road speed does not collapse at arbitrary interpolation samples.
                float horizon=Math.Max(4,Math.Min(12,u.Movement.Speed*u.Movement.Speed/(4*u.Movement.Braking)+2));
                if(distance>horizon){goal=Vector3.Lerp(from,u.Route[i],(float)(horizon/distance));endIndex=i;return true;}
                goal=u.Route[i];endIndex=i+1;
            }
            return Distance(from,goal)>.04;
        }
        static double RemainingCorridor(Unit u,Vector3 from)
        {
            double remaining=0;var previous=from;
            for(int i=u.PermitPoint;i<u.Permit.Count;i++){remaining+=Distance(previous,u.Permit[i]);previous=u.Permit[i];}
            return remaining;
        }
        void Step(Unit u,float dt)
        {
            var p=u.V.Mount.HullPosition;
            if(Distance(p,u.ProgressPosition)>.5){u.LastProgress=now;u.ProgressPosition=p;}
            // Consuming a corridor can pass several stored profile samples. Keep route progress
            // before invalidating its permit; revalidation must not send the unit backward.
            while(u.Waypoint<u.Route.Count)
            {
                var previous=u.Route[Math.Max(0,u.Waypoint-1)];var leg=u.Route[u.Waypoint]-previous;leg.Y=0;
                var traveled=p-previous;traveled.Y=0;
                if(Distance(p,u.Route[u.Waypoint])<.15 || leg.LengthSquared()>.001f&&Vector3.Dot(traveled,leg)>=leg.LengthSquared())u.Waypoint++;
                else break;
            }
            if(u.PermitRevision!=terrain.Revision){u.Permit=u.NextPermit=null;u.Speed=0;u.V.Mount.HullVelocity=Vector3.Zero;}
            if(u.Permit!=null&&u.PermitPoint>=u.Permit.Count)
            {
                u.Waypoint=Math.Max(u.Waypoint,u.PermitEndIndex);
                if(u.NextPermit!=null){u.Permit=u.NextPermit;u.NextPermit=null;u.PermitPoint=1;u.PermitEndIndex=u.NextPermitEndIndex;}
                else u.Permit=null;
            }
            if(u.Permit==null)
            {
                while(u.Waypoint<u.Route.Count&&Distance(p,u.Route[u.Waypoint])<.15)u.Waypoint++;
                u.Speed=0;u.V.Mount.HullVelocity=Vector3.Zero;
                if(u.Waypoint>=u.Route.Count){Halt(u,true);u.NextPlan=now+2;State(u,"Firing position obstructed; updating approach");return;}
                Vector3 goal;int endIndex;
                if(u.Ticket==null&&CorridorGoal(u,p,u.Waypoint,out goal,out endIndex))u.Ticket=scheduler.Submit(Bounded(u,Permit(u,p,goal,endIndex,false),4096));
                return;
            }
            // Begin the next same-route check early; no movement may leave the current permit until it completes.
            if(u.NextPermit==null&&u.Ticket==null&&now>=u.NextPermitAttempt)
            {
                var from=u.Permit[u.Permit.Count-1];Vector3 goal;int endIndex;
                if(CorridorGoal(u,from,u.PermitEndIndex,out goal,out endIndex))
                {u.NextPermitAttempt=now+.25;u.Ticket=scheduler.Submit(Bounded(u,Permit(u,from,goal,endIndex,true),4096));}
            }
            var end=u.Permit[u.PermitPoint];var delta=end-p;delta.Y=0;double distance=delta.Length();
            if(distance<.001){u.PermitPoint++;return;}
            var dir=Vector3.Normalize(delta);var forward=Vector3.Transform(Vector3.UnitZ,u.V.Mount.HullRotation);float yaw=(float)Math.Atan2(forward.X,forward.Z),desired=(float)Math.Atan2(dir.X,dir.Z);
            float error=Wrap(desired-yaw),max=u.Movement.TurnRateDegrees*(float)Math.PI/180*dt;yaw=Wrap(yaw+Math.Max(-max,Math.Min(max,error)));
            u.V.Mount.HullRotation=Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitY,Wrap(yaw-(float)Math.Atan2(forward.X,forward.Z)))*u.V.Mount.HullRotation);
            // Fix50 (plan item 10): shared driving model. Units keep rolling through small heading corrections
            // instead of stopping for every one; they still pivot in place for larger turns. Position stays on
            // the checked permit line, so the allowed crab angle is kept small.
            float headingError=Wrap(desired-yaw);
            if(Math.Abs(headingError)>PlayerDriveRadians){u.Speed=0;u.V.Mount.HullVelocity=Vector3.Zero;State(u,"Turning toward safe approach");return;}
            double stoppingDistance=RemainingCorridor(u,p);
            if(u.NextPermit!=null&&u.NextPermit.Count>1)
            {
                var nextDirection=u.NextPermit[1]-u.NextPermit[0];nextDirection.Y=0;
                if(nextDirection.LengthSquared()>.001f&&Vector3.Dot(dir,Vector3.Normalize(nextDirection))>.995f)
                    stoppingDistance+=Distance(u.NextPermit[0],u.NextPermit[u.NextPermit.Count-1]);
            }
            float factor=surface==null?.4f:Math.Max(.1f,Math.Min(1,surface(u.V)));float speed=Math.Min(GroundLocalSteering.TurnSpeed(u.Movement.Speed*factor,headingError),(float)Math.Sqrt(2*u.Movement.Braking*stoppingDistance));
            speed=Math.Min(speed,FollowCap(u,p,dir));
            u.Speed+=Math.Max(-u.Movement.Braking*dt,Math.Min(u.Movement.Acceleration*dt,speed-u.Speed));
            float fraction=(float)Math.Min(1,u.Speed*dt/distance);var next=Vector3.Lerp(p,end,fraction);
            if(!Free(u,p,next))
            {
                // Creep up to the free distance instead of stopping a full step short.
                bool moved=false;
                for(float part=.5f;part>=.125f&&!moved;part*=.5f)
                {
                    var shorter=Vector3.Lerp(p,next,part);
                    if(Free(u,p,shorter)){next=shorter;fraction*=part;u.Speed*=part;moved=true;}
                }
                if(!moved){u.Speed=0;u.V.Mount.HullVelocity=Vector3.Zero;State(u,"Yielding to nearby vehicles");return;}
                fraction=Math.Min(fraction,.999f);
            }
            u.V.Mount.HullPosition=next;u.V.Mount.HullVelocity=(next-p)/dt;
            State(u,u.Destination.HasValue?"Moving to ordered destination":"Advancing to ordered formation");
            if(fraction>=1)u.PermitPoint++;
        }
        public const float PlayerDriveRadians=(float)(20*Math.PI/180);
        readonly List<SteeringNeighbor> neighbors=new List<SteeringNeighbor>(16);
        // Convoy spacing behind other player armor on the same line (no lane changes: permits are fixed lines).
        float FollowCap(Unit u,Vector3 p,Vector3 dir)
        {
            neighbors.Clear();var extent=GroundVehicleClearance.Extent(u.V);
            foreach(var player in players)
                if(player.Vehicle!=u.V&&player.Vehicle.Health>0&&
                   GroundVehicleClearance.LevelsOverlap(p.Y,extent,player.Vehicle.Mount.HullPosition.Y,GroundVehicleClearance.Extent(player.Vehicle)))
                    neighbors.Add(new SteeringNeighbor{Position=player.Vehicle.Mount.HullPosition,Velocity=player.Vehicle.Mount.HullVelocity,Radius=player.Movement.Radius,Id=player.Vehicle.Id});
            if(neighbors.Count==0)return float.MaxValue;
            var steer=GroundLocalSteering.Evaluate(p,dir,u.Movement.Radius,u.Speed,u.Movement.Speed,u.V.Id,1,neighbors,s=>false);
            return steer.Following||steer.Braking?steer.SpeedCap:float.MaxValue;
        }
        static float Wrap(float x){while(x>(float)Math.PI)x-=(float)(Math.PI*2);while(x<-(float)Math.PI)x+=(float)(Math.PI*2);return x;}
        public void Dispose(){if(disposed)return;foreach(var u in units.Values)Forget(u);scheduler.Dispose();units.Clear();disposed=true;}
    }
}
