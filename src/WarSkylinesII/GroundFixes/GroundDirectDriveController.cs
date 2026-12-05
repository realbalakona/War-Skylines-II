using System;
using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
    // Fix54: player armor drives without route planning. An order starts moving on the same frame:
    //  - the unit drives straight at its destination, or through the route points the player drew (Ctrl+click);
    //  - a short look-ahead (a few terrain samples a frame) finds buildings, water, steep ground or the map edge;
    //    the unit steers up to 105 degrees around it and, if every heading is blocked, stops and says why;
    //  - other vehicles are respected with the same swept hull check as before.
    // Attack orders drive at the nearest enemy of the ordered formation and stop to fire once it is in range
    // with a clear line, exactly as before. Friendly-only; never adds units to the wave or creates projectiles.
    public sealed class GroundDirectDriveController : IDisposable
    {
        public const float HeavySpeed = 13f, LightSpeed = 16f;           // m/s (47 and 58 km/h)
        public const float OffRoadFactor = .85f;                          // tracked armor loses little speed off road
        public const float WaypointPassRadius = 7f, StandoffExtra = 10f, PivotDegrees = 50f;
        public const float StuckSeconds = 8f, YieldGiveUpSeconds = 4f, FlankSeconds = 3f, MaxStepHeight = 1.6f;
        // Detour search when the way ahead is blocked: rays fanned out from the hull, 4 m sample spacing.
        public static readonly float[] DetourDegrees = { 15f, 30f, 45f, 60f, 75f, 90f, 110f };
        public const float RayStep = 4f, RayLength = 80f, CornerCheck = 160f, SubGoalReached = 5f;
        public const int MaxDetours = 8;

        public static GroundMovementSettings Boost(GroundMovementSettings m, bool heavy, float radius)
        {
            return new GroundMovementSettings
            {
                Speed = Math.Max(m == null ? 0 : m.Speed, heavy ? HeavySpeed : LightSpeed),
                Acceleration = heavy ? 3.5f : 4.5f,
                Braking = heavy ? 7f : 8f,
                TurnRateDegrees = heavy ? 60f : 80f,
                Radius = radius,
                RideHeight = 0
            };
        }

        sealed class Unit
        {
            public GroundVehicle V, Target;
            public GroundMovementSettings Movement;
            public long Revision, Formation;
            public string Status, WaitingStatus;
            public Vector3? Destination;
            public List<Vector3> Route;
            public int Leg, EngagedTarget, FlankSide, Flanks;
            public float Speed, Range;
            public double NextSight, EngagingSince, LastProgress, BlockedUntil, YieldSince, NoSightSince, SubGoalUntil;
            public Vector3? SubGoal; public int DetourCount; public float BestGoalDistance = float.MaxValue;
            public Vector3 SightOrigin, SightTarget, ProgressPosition, BlockedFireOrigin;
            public Vector3? Flank;
            public bool Clear, MustReposition, Yielding;
            // Look-ahead cache: reused for 0.1 s while the unit keeps its heading.
            public double ProbeTime = double.MinValue; public Vector3 ProbePosition, ProbeDirection; public bool ProbeBlocked; public string ProbeReason;
            public readonly TargetKinematics Aim = new TargetKinematics();
            public readonly Dictionary<int, double> Rejected = new Dictionary<int, double>();
            // Fix59: battle position (staggered line, carriers behind the tanks) and shoot-and-scoot state.
            public bool HasSlot; public GroundBattlePositions.Slot Slot; public double SlotAt, LastEngaged = double.MinValue, SlotRetry, ShiftAt = double.MinValue, SlotProgress; public float SlotBest = float.MaxValue;
            public readonly GroundBattlePositions.Scoot Scoot = new GroundBattlePositions.Scoot();
        }

        enum Drive { Moving, Arrived, Blocked, Waiting, Turning }

        readonly IGroundTerrain terrain;
        readonly GroundSimulation sim;
        readonly Func<GroundVehicle, Vector3, GroundVehicle, Vector3, bool> clear;
        readonly Func<GroundVehicle, float> surface;
        readonly Dictionary<int, Unit> units = new Dictionary<int, Unit>();
        readonly Dictionary<int, GroundVehicle> enemies = new Dictionary<int, GroundVehicle>();
        readonly List<GroundPlayerAttackUnit> players = new List<GroundPlayerAttackUnit>();
        readonly List<int> removed = new List<int>();
        readonly HashSet<int> mobile = new HashSet<int>();
        readonly List<SteeringNeighbor> neighbors = new List<SteeringNeighbor>(16);
        GroundCommandState commands;
        double now, last;
        bool disposed;

        public int Samples { get; private set; }
        public int Detours { get; private set; }
        public int RouteRequests { get { return 0; } }   // no route planning at all
        public int Pending { get { return 0; } }
        public bool HasUnits { get { return units.Count > 0; } }

        public GroundDirectDriveController(IGroundTerrain terrain, GroundSimulation sim, Func<GroundVehicle, Vector3, GroundVehicle, Vector3, bool> clear, Func<GroundVehicle, float> surface = null)
        {
            if (terrain == null || sim == null || clear == null) throw new ArgumentNullException();
            this.terrain = terrain; this.sim = sim; this.clear = clear; this.surface = surface;
        }

        public string Status(int id) { Unit u; return units.TryGetValue(id, out u) ? u.Status : "Holding position"; }
        public int Target(int id) { Unit u; return units.TryGetValue(id, out u) && u.Target != null ? u.Target.Id : 0; }
        public bool Moving(int id) { Unit u; return units.TryGetValue(id, out u) && u.Speed > .05f; }

        static float Flat(Vector3 a, Vector3 b) { var d = a - b; d.Y = 0; return d.Length(); }
        static float Range(GroundVehicle v) { return GroundWeaponRuntime.CompatibleRange(v.Definition.Projectile, v); }
        static Vector3 Center(GroundVehicle v) { var h = GroundArmorRuntime.Hull(v); return v.Mount.HullPosition + Vector3.Transform(h == null ? Vector3.UnitY : h.LocalCenter, v.Mount.HullRotation); }
        static float EnemyRadius(GroundVehicle e) { var h = GroundArmorRuntime.Hull(e); return h == null ? 4 : new Vector2(h.HalfExtents.X, h.HalfExtents.Z).Length(); }
        static float Wrap(float x) { while (x > (float)Math.PI) x -= (float)(Math.PI * 2); while (x < -(float)Math.PI) x += (float)(Math.PI * 2); return x; }
        static Vector3 Rotate(Vector3 dir, float degrees) { return Vector3.Transform(dir, Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees * (float)Math.PI / 180)); }

        bool Live(Unit u)
        {
            var o = commands.Order(u.V.Id);
            return !disposed && u.V.Team == GroundTeam.Defender && u.V.Health > 0 && sim.FindVehicle(u.V.Id) == u.V && o != null && o.Revision == u.Revision && (u.Destination.HasValue || commands.Find(u.Formation) != null);
        }
        bool TargetLive(Unit u)
        {
            GroundVehicle v; var g = commands.Find(u.Formation);
            return u.Target != null && enemies.TryGetValue(u.Target.Id, out v) && v == u.Target && v.Health > 0 && v.Team == GroundTeam.Invader && g != null && g.Members.Contains(v.Id) && sim.FindVehicle(v.Id) == v;
        }
        void Disarm(Unit u) { u.V.Trigger = false; u.V.Target = null; u.EngagedTarget = 0; }
        void Halt(Unit u) { u.Speed = 0; u.V.Mount.HullVelocity = Vector3.Zero; }
        void Forget(Unit u) { Halt(u); Disarm(u); }
        void State(Unit u, string status)
        {
            u.Status = status; var o = commands.Order(u.V.Id);
            if (o != null && o.Revision == u.Revision) { o.Status = status; o.TargetId = u.Target == null ? 0 : u.Target.Id; }
        }

        public void Update(GroundCommandState state, IList<GroundPlayerAttackUnit> friendly, IReadOnlyList<GroundUnitMotion> attackers, double time, float dt, bool paused = false)
        {
            if (disposed) throw new ObjectDisposedException("direct drive controller");
            if (state == null || !PhysicsNumbers.Finite(dt) || dt < 0 || double.IsNaN(time) || double.IsInfinity(time) || time < 0) throw new ArgumentOutOfRangeException();
            if (paused || dt == 0) return;
            commands = state; now = time;
            if (time < last) { foreach (var u in units.Values) Forget(u); units.Clear(); }
            last = time;
            players.Clear();
            if (friendly != null)
                for (int i = 0; i < Math.Min(12, friendly.Count); i++)
                {
                    var p = friendly[i];
                    if (p != null && p.Vehicle != null && p.Movement != null && p.Vehicle.Team == GroundTeam.Defender && p.Vehicle.Health > 0 && sim.FindVehicle(p.Vehicle.Id) == p.Vehicle &&
                        GroundPlayerArmorCatalog.Find(GroundWeaponRuntime.State(p.Vehicle) == null ? null : GroundWeaponRuntime.State(p.Vehicle).Profile.Model) != null)
                        players.Add(p);
                }
            enemies.Clear();
            if (attackers != null)
                for (int i = 0; i < Math.Min(256, attackers.Count); i++)
                {
                    var e = attackers[i];
                    if (e != null && e.Vehicle != null && e.Outcome == GroundUnitOutcome.Moving && e.Vehicle.Team == GroundTeam.Invader && e.Vehicle.Health > 0 && sim.FindVehicle(e.Vehicle.Id) == e.Vehicle)
                        enemies[e.Vehicle.Id] = e.Vehicle;
                }
            removed.Clear();
            foreach (var pair in units)
            {
                var u = pair.Value; var order = state.Order(pair.Key); bool exists = false;
                foreach (var p in players) if (p.Vehicle == u.V) { exists = true; break; }
                if (!exists || order == null || order.Revision != u.Revision || order.FormationId != u.Formation)
                {
                    if (exists && order == null && !u.Destination.HasValue && state.Find(u.Formation) == null) state.Notify("Target formation cleared; attack order complete.");
                    Forget(u); removed.Add(pair.Key);
                }
            }
            foreach (int id in removed) units.Remove(id);
            // Fix55b: probes ignore the player's own armor (its hull and its battalion mates read as buildings otherwise).
            var priorMobile = GroundPlayerNavigationScope.IgnoredMobile; var priorMover = GroundPlayerNavigationScope.MovingVehicle;
            mobile.Clear(); foreach (var p in players) mobile.Add(p.Vehicle.Id);
            GroundPlayerNavigationScope.IgnoredMobile = mobile;
            try { DriveUnits(state, dt); }
            finally { GroundPlayerNavigationScope.IgnoredMobile = priorMobile; GroundPlayerNavigationScope.MovingVehicle = priorMover; }
        }

        void DriveUnits(GroundCommandState state, float dt)
        {
            foreach (var p in players)
            {
                GroundPlayerNavigationScope.MovingVehicle = p.Vehicle;
                var order = state.Order(p.Vehicle.Id); if (order == null) continue;
                Unit u;
                if (!units.TryGetValue(p.Vehicle.Id, out u))
                {
                    u = new Unit { V = p.Vehicle, Movement = p.Movement, Revision = order.Revision, Formation = order.FormationId, Range = Range(p.Vehicle), Destination = order.Destination, Route = order.Waypoints, ProgressPosition = p.Vehicle.Mount.HullPosition, LastProgress = now };
                    units.Add(p.Vehicle.Id, u); Disarm(u); State(u, u.Destination.HasValue ? "Moving to ordered destination" : "Selecting enemy in ordered formation");
                }
                u.Movement = p.Movement;
                if (u.V.MobilityDisabled)
                {
                    Halt(u);
                    if (u.Destination.HasValue) { Disarm(u); State(u, "Immobilized"); continue; }
                }
                if (u.Destination.HasValue) { MoveOrder(u, dt); continue; }
                AttackOrder(u, state, dt);
            }
        }

        // Next route point still ahead of the unit, or null once the drawn route is done.
        Vector3? RoutePoint(Unit u)
        {
            while (u.Route != null && u.Leg < u.Route.Count)
            {
                if (Flat(u.V.Mount.HullPosition, u.Route[u.Leg]) > WaypointPassRadius) return u.Route[u.Leg];
                u.Leg++;
            }
            return null;
        }

        void MoveOrder(Unit u, float dt)
        {
            var leg = RoutePoint(u);
            bool final = !leg.HasValue;
            var goal = leg ?? u.Destination.Value;
            var result = DriveTo(u, goal, final, dt);
            if (result == Drive.Arrived && final)
            {
                Halt(u); commands.CompleteMove(u.V.Id, u.Revision, "Move order complete."); return;
            }
            // Next to the destination but another vehicle is parked on it: close enough.
            if (final && u.Yielding && now - u.YieldSince > YieldGiveUpSeconds && Flat(u.V.Mount.HullPosition, goal) < 40)
            {
                Halt(u); commands.CompleteMove(u.V.Id, u.Revision, "Move order complete (destination crowded)."); return;
            }
            if (result == Drive.Moving || result == Drive.Turning)
                State(u, final ? "Moving to ordered destination" : "Following your route (point " + (u.Leg + 1) + " of " + u.Route.Count + ")");
        }

        void AttackOrder(Unit u, GroundCommandState state, float dt)
        {
            float range = Range(u.V);
            if (!PhysicsNumbers.Finite(range) || range <= 0) { Halt(u); Disarm(u); State(u, "No usable weapon range"); return; }
            if (Math.Abs(range - u.Range) > .01f) { u.Range = range; u.Clear = false; u.NextSight = 0; u.Rejected.Clear(); u.WaitingStatus = null; u.EngagedTarget = 0; }
            if (!TargetLive(u))
            {
                Halt(u); Disarm(u); u.Target = null; u.Flank = null; u.Flanks = 0; u.NoSightSince = 0;
                var g = state.Find(u.Formation); double best = double.MaxValue;
                if (g != null)
                    foreach (int id in g.Members)
                    {
                        GroundVehicle e; double until;
                        if (!enemies.TryGetValue(id, out e) || u.Rejected.TryGetValue(id, out until) && until > now) continue;
                        double score = Flat(u.V.Mount.HullPosition, e.Mount.HullPosition);
                        if (score < best || score == best && id < (u.Target == null ? int.MaxValue : u.Target.Id)) { best = score; u.Target = e; }
                    }
                u.Clear = false; u.MustReposition = false; u.NextSight = 0; u.LastProgress = now; u.ProgressPosition = u.V.Mount.HullPosition;
                if (u.Target == null) { State(u, u.WaitingStatus ?? "No reachable enemy in the formation; waiting"); return; }
                u.WaitingStatus = null;
                State(u, "Advancing on enemy");
            }
            var origin = GroundArmorTargeting.Muzzle(u.V); var target = Center(u.Target);
            if (now >= u.NextSight || Vector3.DistanceSquared(origin, u.SightOrigin) > 4 || Vector3.DistanceSquared(target, u.SightTarget) > 16)
            {
                u.NextSight = now + .25; u.SightOrigin = origin; u.SightTarget = target;
                Vector3 point = Vector3.Zero;
                u.Clear = Vector3.Distance(origin, target) <= range * .9f && GroundArmorTargeting.Aim(sim, u.V, u.Target, out point) && clear(u.V, origin, u.Target, point);
                if (u.Clear) u.Aim.Position = point;
            }
            float distance = Vector3.Distance(origin, target);
            bool inRange = distance <= range * .9f && distance >= 6;
            if (u.MustReposition && Flat(origin, u.BlockedFireOrigin) > 12) u.MustReposition = false;
            var leg = RoutePoint(u);
            // The drawn route is driven first; the unit still fires if an enemy is clearly in range on the way.
            if (inRange && u.Clear && !u.MustReposition)
            {
                if (u.EngagedTarget != u.Target.Id) { u.EngagedTarget = u.Target.Id; u.EngagingSince = now; }
                u.LastEngaged = now;
                if (now - u.EngagingSince > 5 && u.V.Frame != null && (!u.V.Frame.HasBallisticSolution || !u.V.Frame.TargetWithinElevationLimits || !u.V.Frame.TargetInRange))
                { u.BlockedFireOrigin = origin; u.MustReposition = true; u.Clear = false; Disarm(u); State(u, "Repositioning for a usable firing angle"); }
                else if (!leg.HasValue && BattlePosition(u, target, range, dt))
                {
                    // Fix59: driving to its place in the battle line (or to its alternate position after firing):
                    // the turret stays on the target, the gun holds fire until the vehicle stops.
                    u.Aim.EntityId = u.Target.Id; u.Aim.Velocity = u.Target.Mount.HullVelocity;
                    u.Aim.Position += target - u.SightTarget; u.SightTarget = target;
                    // Held up by another vehicle on the way: it fires from where it stands meanwhile.
                    u.V.Target = u.Aim; u.V.Trigger = u.Speed < .3f && now - u.EngagingSince >= .75;
                    State(u, u.Scoot.OnAlternate ? "Shoot and scoot: moving to an alternate firing position" : "Moving to its battle position");
                    return;
                }
                else
                {
                    Halt(u); u.LastProgress = now; u.NoSightSince = 0; u.Flank = null;
                    u.Aim.EntityId = u.Target.Id; u.Aim.Velocity = u.Target.Mount.HullVelocity;
                    u.Aim.Position += target - u.SightTarget; u.SightTarget = target;
                    u.V.Target = u.Aim; u.V.Trigger = now - u.EngagingSince >= .75;
                    var weapon = GroundWeaponRuntime.State(u.V); if (weapon != null) weapon.TargetClass = GroundTargetClass.OtherDefense;
                    State(u, u.V.Trigger ? "Engaging ordered formation" : "Aiming at ordered formation");
                    return;
                }
            }
            Disarm(u);
            if (u.V.MobilityDisabled) { Halt(u); State(u, "Immobilized; target outside firing solution"); return; }
            // Fix59: a vehicle in the battle line that loses its shot (a friend or smoke in the way) first shifts to
            // its other firing position instead of driving at the enemy.
            if (u.HasSlot && !leg.HasValue && inRange && !u.MustReposition && now - u.LastEngaged < ShiftSeconds)
            {
                if (now - u.ShiftAt > ShiftSeconds + 2) { u.ShiftAt = now; u.Scoot.OnAlternate = !u.Scoot.OnAlternate; u.Scoot.Shots = 0; }
                if (now - u.ShiftAt < ShiftSeconds)
                {
                    var goal = GroundBattlePositions.Current(u.Slot, u.Scoot);
                    var r = Flat(u.V.Mount.HullPosition, goal) > SlotReached ? DriveTo(u, goal, true, dt) : Drive.Arrived;
                    if (r == Drive.Arrived) Halt(u);
                    if (r != Drive.Blocked) { State(u, "Shifting position for a clear shot"); return; }
                }
            }
            // Fix59: a carrier in the battle line whose missiles are reloading waits behind the tanks (turret on the
            // target) instead of closing to cannon range.
            if (u.HasSlot && !leg.HasValue && !u.MustReposition && now - u.LastEngaged < EngagedWindow && u.V.Armor != ArmorClass.Heavy && Reloading(u.V) && distance <= FullRange(u.V) * .9f)
            {
                u.LastEngaged = now;
                var goal = GroundBattlePositions.Current(u.Slot, u.Scoot);
                var r = Flat(u.V.Mount.HullPosition, goal) > SlotReached ? DriveTo(u, goal, true, dt) : Drive.Arrived;
                if (r == Drive.Arrived || r == Drive.Blocked) Halt(u);
                u.Aim.EntityId = u.Target.Id; u.Aim.Velocity = u.Target.Mount.HullVelocity; u.Aim.Position = target;
                u.V.Target = u.Aim; u.V.Trigger = false;
                State(u, "Reloading missiles behind the tanks");
                return;
            }
            if (leg.HasValue)
            {
                var r = DriveTo(u, leg.Value, false, dt);
                if (r == Drive.Moving || r == Drive.Turning) State(u, "Following your route to the enemy (point " + (u.Leg + 1) + " of " + u.Route.Count + ")");
                return;
            }
            float standoff = Math.Max(25f, u.Movement.Radius + EnemyRadius(u.Target) + StandoffExtra);
            float flat = Flat(u.V.Mount.HullPosition, u.Target.Mount.HullPosition);
            if (u.Flank.HasValue)
            {
                var r = DriveTo(u, u.Flank.Value, true, dt);
                if (r == Drive.Arrived || r == Drive.Blocked) { u.Flank = null; u.NoSightSince = now; }
                else State(u, "Flanking for a clear shot");
                return;
            }
            if (flat <= standoff || u.MustReposition && flat <= standoff * 1.5f)
            {
                Halt(u);
                if (u.NoSightSince == 0) u.NoSightSince = now;
                if (now - u.NoSightSince < FlankSeconds) { State(u, "Close to the enemy; looking for a clear shot"); return; }
                if (u.Flanks >= 2)
                {
                    u.Rejected[u.Target.Id] = now + 20; u.Target = null; u.WaitingStatus = "No clear shot at that vehicle; switching target";
                    State(u, u.WaitingStatus); return;
                }
                // Swing out to one side of the target, then the other.
                var away = u.V.Mount.HullPosition - u.Target.Mount.HullPosition; away.Y = 0;
                away = away.LengthSquared() < .01f ? Vector3.UnitZ : Vector3.Normalize(away);
                u.FlankSide = u.FlankSide == 0 ? 1 : -u.FlankSide; u.Flanks++;
                u.Flank = u.Target.Mount.HullPosition + Rotate(away, 70 * u.FlankSide) * Math.Max(standoff * 1.6f, Math.Min(range * .5f, 120f));
                State(u, "Flanking for a clear shot");
                return;
            }
            u.NoSightSince = 0;
            // Fix59: carriers attacking with tanks do not race ahead of them (they are faster): they wait until the
            // nearest tank of the same attack is at least CarrierGap metres closer to the enemy.
            if (u.V.Armor != ArmorClass.Heavy)
            {
                float mine = Flat(u.V.Mount.HullPosition, u.Target.Mount.HullPosition), lead = float.MaxValue;
                foreach (var o in units.Values)
                    if (o != u && o.Formation == u.Formation && o.V.Armor == ArmorClass.Heavy && !o.Destination.HasValue && o.V.Health > 0 && !o.V.MobilityDisabled && o.Target != null && Flat(o.V.Mount.HullPosition, u.V.Mount.HullPosition) <= LineRadius)
                        lead = Math.Min(lead, Flat(o.V.Mount.HullPosition, o.Target.Mount.HullPosition));
                if (lead < float.MaxValue && mine < lead + CarrierGap)
                {
                    // Slow down (stop if already ahead of the tanks) so the tanks lead.
                    float cap = mine < lead - 5f ? 0f : HeavySpeed * .7f;
                    if (cap == 0f) { Halt(u); u.LastProgress = now; State(u, "Keeping behind the tanks"); return; }
                    u.Speed = Math.Min(u.Speed, cap);
                    DriveTo(u, u.Target.Mount.HullPosition, false, dt, standoff);
                    if (u.Speed > cap) { u.Speed = cap; u.V.Mount.HullVelocity = Forward(u) * cap; }
                    if (u.Speed > .05f) State(u, "Advancing behind the tanks");
                    return;
                }
            }
            DriveTo(u, u.Target.Mount.HullPosition, false, dt, standoff);
            if (u.Speed > .05f) State(u, "Advancing on enemy");
        }

        // Fix59: battle positions. Vehicles of one attack (same formation, within LineRadius of each other) that are
        // in contact are given places in a staggered line facing the enemy, carriers set back behind the tanks
        // (GroundBattlePositions). After every couple of shots a vehicle moves to its alternate position and back.
        public const float LineRadius = 300f, SlotReached = 3f;
        public const float SlotAccept = 25f, CarrierGap = 25f;
        public const double ReplanSeconds = 45, EngagedWindow = 3, ShiftSeconds = 6, SlotPatience = 5;

        // The longest reach of the vehicle's weapons (missiles included even while the rack reloads), so the line is
        // not moved up every time a carrier has fired its missiles.
        static float FullRange(GroundVehicle v)
        {
            var w = GroundWeaponRuntime.State(v);
            if (w == null || w.Profile == null || w.Profile.Main == null) return Range(v);
            float r = w.Profile.Main.Projectile.MaxRange;
            if (w.Profile.Missile != null) r = Math.Max(r, w.Profile.Missile.Projectile.MaxRange);
            return r;
        }

        static bool Reloading(GroundVehicle v)
        {
            var w = GroundWeaponRuntime.State(v);
            return w != null && w.Rack != null && w.Rack.Ready <= 0 && w.Rack.Reserve > 0;
        }

        // About to engage: its target is within reach of its longest weapon.
        bool NearContact(Unit o)
        {
            return o.Target != null && !o.Destination.HasValue && !o.V.MobilityDisabled && o.V.Health > 0 && now >= o.SlotRetry && Flat(o.V.Mount.HullPosition, o.Target.Mount.HullPosition) <= FullRange(o.V) * .95f;
        }

        bool Engaged(Unit o) { return now - o.LastEngaged <= EngagedWindow && !o.Destination.HasValue && !o.V.MobilityDisabled && o.V.Health > 0; }

        // True while the unit is driving to its battle position (the caller holds fire); false when it is in place.
        bool BattlePosition(Unit u, Vector3 target, float range, float dt)
        {
            if (u.V.MobilityDisabled || now < u.SlotRetry) return false;
            if (!u.HasSlot || now - u.SlotAt > ReplanSeconds) PlanLine(u);
            if (!u.HasSlot) return false;
            var p = u.V.Mount.HullPosition;
            var goal = GroundBattlePositions.Current(u.Slot, u.Scoot);
            if (Flat(p, goal) <= SlotReached)
            {
                Halt(u);
                float reload = u.V.Frame == null ? 0 : u.V.Frame.ReloadRemainingSeconds;
                u.SlotBest = float.MaxValue; u.SlotProgress = now;
                if (GroundBattlePositions.Fired(u.Scoot, reload))
                {
                    // Only move if the other position still has the target in range and in sight.
                    var next = GroundBattlePositions.Current(u.Slot, u.Scoot);
                    if (!Sees(u, next, FullRange(u.V))) u.Scoot.OnAlternate = !u.Scoot.OnAlternate;
                    else return true;
                }
                return false;
            }
            u.Scoot.LastReload = u.V.Frame == null ? 0 : u.V.Frame.ReloadRemainingSeconds;
            float left = Flat(p, goal);
            if (left < u.SlotBest - 1f) { u.SlotBest = left; u.SlotProgress = now; }
            else if (now - u.SlotProgress > SlotPatience)
            {
                // Another vehicle is in the way: close enough becomes the new spot, otherwise fight from here.
                if (left <= SlotAccept) { var shift = p - goal; shift.Y = 0; u.Slot.Primary += shift; u.Slot.Alternate += shift; u.SlotBest = float.MaxValue; Halt(u); return false; }
                u.HasSlot = false; u.SlotRetry = now + 30; Halt(u); return false;
            }
            var result = DriveTo(u, goal, true, dt);
            if (result == Drive.Arrived) return false;
            if (result == Drive.Blocked) { u.HasSlot = false; u.SlotRetry = now + 20; Halt(u); return false; }
            return true;
        }

        bool Sees(Unit u, Vector3 at, float range)
        {
            if (u.Target == null) return false;
            var origin = GroundArmorTargeting.Muzzle(u.V) - u.V.Mount.HullPosition + at;
            var target = Center(u.Target);
            if (Vector3.Distance(origin, target) > range * .88f) return false; // a margin inside the .9 firing range
            GroundTerrainSample s; Samples++;
            if (!terrain.TrySample(at, Math.Max(1f, u.Movement.Radius * .6f), out s) || s.IsBuilding || s.IsWater || s.SlopeDegrees > 25f) return false;
            Vector3 point;
            return GroundArmorTargeting.Aim(sim, u.V, u.Target, out point) && clear(u.V, origin, u.Target, point);
        }

        void PlanLine(Unit u)
        {
            var circle = commands.Find(u.Formation);
            var group = new List<Unit>();
            foreach (var o in units.Values) if (o.Formation == u.Formation && (Engaged(o) || NearContact(o)) && Flat(o.V.Mount.HullPosition, u.V.Mount.HullPosition) <= LineRadius) group.Add(o);
            if (circle == null || group.Count == 0) { u.HasSlot = false; return; }
            var members = new List<GroundBattlePositions.Member>();
            foreach (var o in group) members.Add(new GroundBattlePositions.Member { Id = o.V.Id, Position = o.V.Mount.HullPosition, Tank = o.V.Armor == ArmorClass.Heavy, Reach = FullRange(o.V) * .85f });
            var threat = circle.Center;
            if (u.Target != null) threat = u.Target.Mount.HullPosition;
            foreach (var slot in GroundBattlePositions.Plan(members, threat))
            {
                Unit o; if (!units.TryGetValue(slot.Id, out o)) continue;
                var s = slot;
                // A place without a shot (out of range, behind a building) is not used: the vehicle stays where it fires from.
                if (!Sees(o, s.Primary, FullRange(o.V))) { var keep = o.V.Mount.HullPosition; s.Alternate = keep + (s.Alternate - s.Primary); s.Primary = keep; }
                bool same = o.HasSlot && Flat(o.Slot.Primary, s.Primary) <= GroundBattlePositions.Settle;
                if (!same) { o.Scoot.OnAlternate = false; o.Scoot.Shots = 0; }
                else s = new GroundBattlePositions.Slot { Id = s.Id, Primary = o.Slot.Primary, Alternate = o.Slot.Alternate };
                o.Slot = s; o.HasSlot = true; o.SlotAt = now;
            }
        }

        // Look-ahead along one heading. Two samples: just past the hull, and at braking distance.
        bool Blocked(Unit u, Vector3 p, Vector3 dir, float reach, out string reason)
        {
            reason = null;
            float r = Math.Max(1f, u.Movement.Radius * .6f);
            float near = u.Movement.Radius + 1.5f;
            foreach (float d in new[] { near, Math.Max(near + 2, reach) })
            {
                var probe = p + dir * d;
                GroundTerrainSample s; Samples++;
                if (!terrain.TrySample(probe, r, out s) || !PhysicsNumbers.Finite(s.Height)) { reason = "the map edge"; return true; }
                if (s.IsBuilding) { reason = "a building"; return true; }
                if (s.IsWater) { reason = "water"; return true; }
                if (s.SlopeDegrees > 25f || Math.Abs(s.Height - p.Y) > MaxStepHeight + d * .47f) { reason = "steep ground"; return true; }
            }
            return false;
        }

        bool BlockedCached(Unit u, Vector3 p, Vector3 dir, float reach, out string reason)
        {
            if (now - u.ProbeTime < .1 && Flat(p, u.ProbePosition) < 1 && Vector3.Dot(dir, u.ProbeDirection) > .996f)
            { reason = u.ProbeReason; return u.ProbeBlocked; }
            bool blocked = Blocked(u, p, dir, reach, out reason);
            u.ProbeTime = now; u.ProbePosition = p; u.ProbeDirection = dir; u.ProbeBlocked = blocked; u.ProbeReason = reason;
            return blocked;
        }

        // Clear distance along one direction (0 if the first step is blocked), stepping RayStep metres.
        float FreeLength(Unit u, Vector3 p, Vector3 dir, float max, out string reason)
        {
            reason = null; float r = Math.Max(1f, u.Movement.Radius * .7f), height = p.Y, free = 0;
            for (float d = RayStep; d <= max + .01f; d += RayStep)
            {
                var probe = p + dir * d; probe.Y = height;
                GroundTerrainSample s; Samples++;
                if (!terrain.TrySample(probe, r, out s) || !PhysicsNumbers.Finite(s.Height)) { reason = "the map edge"; break; }
                if (s.IsBuilding) { reason = "a building"; break; }
                if (s.IsWater) { reason = "water"; break; }
                if (s.SlopeDegrees > 25f || Math.Abs(s.Height - height) > MaxStepHeight + RayStep * .47f) { reason = "steep ground"; break; }
                height = s.Height; free = d;
            }
            return free;
        }

        // Picks a temporary point to drive to around whatever blocks the direct line to the goal.
        // Prefers a point from which the goal is in clear view (around a corner); otherwise a point that is
        // at least 5 m closer to the goal. Returns false when neither exists (a river, the map edge, a dead end).
        bool Detour(Unit u, Vector3 p, Vector3 goal, ref string why)
        {
            var toGoal = goal - p; toGoal.Y = 0; float goalDistance = toGoal.Length();
            if (goalDistance < .5f) return false;
            toGoal /= goalDistance;
            if (goalDistance < u.BestGoalDistance - 10) { u.BestGoalDistance = goalDistance; u.DetourCount = 0; }
            if (++u.DetourCount > MaxDetours) return false;
            float bestScore = float.MaxValue; Vector3? best = null;
            bool explore = why == "a building" || why == "steep ground";
            int first = Vector3.Cross(Forward(u), toGoal).Y >= 0 ? 1 : -1;
            foreach (float angle in DetourDegrees)
            {
                // The smallest turn that sees the goal wins; wider rays are only searched when it is needed.
                if (best.HasValue && bestScore < 1000) break;
                foreach (int sign in new[] { first, -first })
                {
                    var dir = Rotate(toGoal, angle * sign); string reason;
                    float free = FreeLength(u, p, dir, RayLength, out reason) - u.Movement.Radius;
                    if (free < 8) continue;
                    foreach (float fraction in new[] { .35f, .7f, 1f })
                    {
                        var c = p + dir * (free * fraction);
                        float rest = Flat(c, goal), score;
                        var view = goal - c; view.Y = 0;
                        string blocked; float look = Math.Min(rest, CornerCheck);
                        bool clearView = rest < 1 || FreeLength(u, c, Vector3.Normalize(view), look - RayStep * .5f, out blocked) >= look - RayStep * 1.5f;
                        if (clearView) score = free * fraction + rest;
                        // Without a view of the goal, only edge round buildings or steep ground, and only for real progress;
                        // water and the map edge are not explored (that is what drawn routes are for).
                        else if (explore && rest < goalDistance - 15) score = 1000 + rest;
                        else continue;
                        if (score < bestScore) { bestScore = score; best = c; }
                    }
                }
            }
            if (!best.HasValue) return false;
            u.SubGoal = best; u.SubGoalUntil = now + Flat(p, best.Value) / Math.Max(2f, u.Movement.Speed * .5f) + 4; Detours++;
            return true;
        }

        Drive DriveTo(Unit u, Vector3 goal, bool final, float dt, float stopShort = 0)
        {
            var p = u.V.Mount.HullPosition;
            if (Flat(p, u.ProgressPosition) > 1) { u.LastProgress = now; u.ProgressPosition = p; }
            var delta = goal - p; delta.Y = 0; float distance = delta.Length() - stopShort;
            float arrive = final ? 1.5f : 0;
            if (final && distance < arrive || !final && stopShort > 0 && distance <= 0) { Halt(u); u.SubGoal = null; return Drive.Arrived; }
            if (now < u.BlockedUntil) { Halt(u); u.LastProgress = now; return Drive.Blocked; }
            if (now - u.LastProgress > StuckSeconds)
            {
                Halt(u); u.LastProgress = now; u.BlockedUntil = now + 2; u.SubGoal = null;
                State(u, "Stuck. Ctrl+click a route around the obstacle; retrying");
                return Drive.Blocked;
            }
            if (u.SubGoal.HasValue && (Flat(p, u.SubGoal.Value) < SubGoalReached || now > u.SubGoalUntil)) u.SubGoal = null;
            var aim = u.SubGoal ?? goal;
            var aimDelta = aim - p; aimDelta.Y = 0;
            var dir = aimDelta.LengthSquared() < 1e-4f ? Forward(u) : Vector3.Normalize(aimDelta);
            float braking = u.Speed * u.Speed / (2 * u.Movement.Braking);
            float reach = Math.Min(braking + u.Movement.Radius + 3, aimDelta.Length() + u.Movement.Radius);
            string why;
            var heading = dir;
            if (BlockedCached(u, p, dir, reach, out why))
            {
                u.SubGoal = null;
                if (!Detour(u, p, goal, ref why))
                {
                    Halt(u); u.BlockedUntil = now + 2;
                    State(u, "Stopped by " + why + " ahead. Ctrl+click a route around it.");
                    return Drive.Blocked;
                }
                var d2 = u.SubGoal.Value - p; d2.Y = 0; heading = Vector3.Normalize(d2);
            }
            // Turn toward the heading; pivot in place for large corrections.
            var forward = Forward(u);
            float yaw = (float)Math.Atan2(forward.X, forward.Z), desired = (float)Math.Atan2(heading.X, heading.Z);
            float error = Wrap(desired - yaw), max = u.Movement.TurnRateDegrees * (float)Math.PI / 180 * dt;
            float turn = Math.Max(-max, Math.Min(max, error));
            u.V.Mount.HullRotation = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * u.V.Mount.HullRotation);
            error = Wrap(error - turn);
            if (Math.Abs(error) > PivotDegrees * Math.PI / 180)
            {
                u.Speed = Math.Max(0, u.Speed - u.Movement.Braking * dt); if (u.Speed < .5f) u.Speed = 0;
                u.V.Mount.HullVelocity = u.Speed > 0 ? Forward(u) * u.Speed : Vector3.Zero;
                if (u.Speed == 0) { u.LastProgress = now; State(u, "Turning"); return Drive.Turning; }
            }
            float factor = surface == null ? 1 : Math.Max(OffRoadFactor, Math.Min(1, surface(u.V)));
            float target = GroundLocalSteering.TurnSpeed(u.Movement.Speed * factor, error);
            if (Math.Abs(error) <= PivotDegrees * Math.PI / 180) target = Math.Max(target, u.Movement.Speed * factor * .35f);
            if (final || stopShort > 0) target = Math.Min(target, (float)Math.Sqrt(2 * u.Movement.Braking * Math.Max(0, distance - arrive)) + .5f);
            target = Math.Min(target, FollowCap(u, p, heading));
            u.Speed += Math.Max(-u.Movement.Braking * dt, Math.Min(u.Movement.Acceleration * dt, target - u.Speed));
            if (u.Speed <= 0) { u.Speed = 0; u.V.Mount.HullVelocity = Vector3.Zero; return Drive.Waiting; }
            // Move along the hull's facing (blend toward the wanted heading) so the tank never crabs sideways.
            var move = Vector3.Normalize(Forward(u) * 2 + heading);
            float step = u.Speed * dt;
            if (final || stopShort > 0) step = Math.Min(step, Math.Max(0, distance));
            var next = p + move * step;
            if (!Free(u, p, next))
            {
                bool moved = false;
                for (float part = .5f; part >= .125f && !moved; part *= .5f)
                {
                    var shorter = Vector3.Lerp(p, next, part);
                    if (Free(u, p, shorter)) { next = shorter; u.Speed *= part; moved = true; }
                }
                if (!moved)
                {
                    if (!u.Yielding) { u.Yielding = true; u.YieldSince = now; }
                    // Two vehicles nose to nose: after a short wait (staggered by id) one pulls aside.
                    else if (!u.SubGoal.HasValue && now - u.YieldSince > 1.5 + (u.V.Id % 4) * .4)
                    {
                        int side = u.V.Id % 2 == 0 ? 1 : -1; string ignore;
                        foreach (int sgn in new[] { side, -side })
                        {
                            var aside = Rotate(Forward(u), 75 * sgn);
                            if (FreeLength(u, p, aside, 16, out ignore) >= 12) { u.SubGoal = p + aside * 12; u.SubGoalUntil = now + 5; u.YieldSince = now; break; }
                        }
                    }
                    Halt(u); u.LastProgress = now;
                    State(u, "Waiting for vehicles ahead");
                    return Drive.Waiting;
                }
            }
            u.Yielding = false;
            GroundTerrainSample ground; Samples++;
            bool known = terrain.TrySample(next, Math.Max(1f, u.Movement.Radius * .5f), out ground) && PhysicsNumbers.Finite(ground.Height);
            // Last guard: never step onto a building or into water, whatever the look-ahead said.
            if (known && (ground.IsBuilding || ground.IsWater))
            {
                Halt(u); u.BlockedUntil = now + 1; u.ProbeTime = double.MinValue;
                State(u, "Stopped by " + (ground.IsWater ? "water" : "a building") + " ahead. Ctrl+click a route around it.");
                return Drive.Blocked;
            }
            if (known && Math.Abs(ground.Height - p.Y) <= MaxStepHeight + step) next.Y = ground.Height;
            else next.Y = p.Y;
            u.V.Mount.HullPosition = next; u.V.Mount.HullVelocity = (next - p) / dt;
            return Drive.Moving;
        }

        static Vector3 Forward(Unit u) { var f = Vector3.Transform(Vector3.UnitZ, u.V.Mount.HullRotation); f.Y = 0; return f.LengthSquared() < 1e-4f ? Vector3.UnitZ : Vector3.Normalize(f); }

        bool Free(Unit u, Vector3 start, Vector3 end)
        {
            var extent = GroundVehicleClearance.Extent(u.V);
            foreach (var player in players)
                if (player.Vehicle != u.V && player.Vehicle.Health > 0 && GroundVehicleClearance.Conflicts(start, end, extent, player.Vehicle, u.Movement.Radius + player.Movement.Radius + 1, true))
                    return false;
            foreach (var enemy in enemies.Values)
                if (GroundVehicleClearance.Conflicts(start, end, extent, enemy, u.Movement.Radius + EnemyRadius(enemy) + 1, true))
                    return false;
            return true;
        }

        // Convoy spacing behind other player armor heading the same way.
        float FollowCap(Unit u, Vector3 p, Vector3 dir)
        {
            neighbors.Clear(); var extent = GroundVehicleClearance.Extent(u.V);
            foreach (var player in players)
                if (player.Vehicle != u.V && player.Vehicle.Health > 0 && GroundVehicleClearance.LevelsOverlap(p.Y, extent, player.Vehicle.Mount.HullPosition.Y, GroundVehicleClearance.Extent(player.Vehicle)))
                    neighbors.Add(new SteeringNeighbor { Position = player.Vehicle.Mount.HullPosition, Velocity = player.Vehicle.Mount.HullVelocity, Radius = player.Movement.Radius, Id = player.Vehicle.Id });
            if (neighbors.Count == 0) return float.MaxValue;
            var steer = GroundLocalSteering.Evaluate(p, dir, u.Movement.Radius, u.Speed, u.Movement.Speed, u.V.Id, 1, neighbors, s => false);
            return steer.Following || steer.Braking ? steer.SpeedCap : float.MaxValue;
        }

        public void Dispose() { if (disposed) return; foreach (var u in units.Values) Forget(u); units.Clear(); disposed = true; }
    }
}
