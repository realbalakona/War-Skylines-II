using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using static GroundInvasion.GridRoutePlanner;
using static GroundInvasion.InvasionWaveController;

namespace GroundInvasion
{
    partial class InvasionWaveController
    {
        // Fix50 (rewrite plan item 3): enemy wave driving.
        // Nested into InvasionWaveController by the patcher and replaces InvasionWaveController.Move.
        //  - Local steering from GroundLocalSteering: convoy spacing behind moving leaders,
        //    overtaking of slow or stopped vehicles on a side that is checked to be drivable,
        //    and sliding along a neighbour instead of stopping dead.
        //  - No route search ever runs inside the tick. Repaths are queued as bounded
        //    cooperative jobs (GroundTravelRoute: direct, road and grid on one cost) and applied
        //    when they finish. The vehicle keeps its current behaviour meanwhile.
        internal static class GroundMotionDriver
        {
            public const int RepathBudget = 2048;
            public const float CentreStep = .25f; public const int CentreSteps = 16; public static readonly float[] CentreFractions = { 1f, .5f, .25f, .125f }; public static int Centred;
            public const float SideCheckSeconds = .5f;

            public sealed class RouteRequest
            {
                public PlanningScheduler.Ticket Ticket;
                public GroundTravelRoute.Result Result = new GroundTravelRoute.Result();
                public Vector3? Prefix;
                public int Revision;
                public Action<GroundUnitMotion> Applied, Failed;
            }

            sealed class Lane { public float Checked = -1; public bool Open; }

            sealed class UnitState
            {
                public RouteRequest Request;
                public readonly Lane Left = new Lane(), Right = new Lane();
                public float Clock;
                public float AppliedAt = -1;
                public int Requests, Applied, Failed;
            }

            sealed class Session
            {
                public PlanningScheduler Scheduler = new PlanningScheduler();
                public readonly List<KeyValuePair<GroundUnitMotion, RouteRequest>> Active = new List<KeyValuePair<GroundUnitMotion, RouteRequest>>();
                public readonly List<SteeringNeighbor> Neighbors = new List<SteeringNeighbor>(16);
                public int Requests, Applied, Failed, Slides, Overtakes;
                public string LastFailure = "";
                public readonly List<string> Log = new List<string>();
            }

            static readonly ConditionalWeakTable<InvasionWaveController, Session> Sessions = new ConditionalWeakTable<InvasionWaveController, Session>();
            static readonly ConditionalWeakTable<GroundUnitMotion, UnitState> States = new ConditionalWeakTable<GroundUnitMotion, UnitState>();

            public static int RequestCount(InvasionWaveController wave) { Session s; return wave != null && Sessions.TryGetValue(wave, out s) ? s.Requests : 0; }
            public static int AppliedCount(InvasionWaveController wave) { Session s; return wave != null && Sessions.TryGetValue(wave, out s) ? s.Applied : 0; }
            public static string LastFailure(InvasionWaveController wave) { Session s; return wave != null && Sessions.TryGetValue(wave, out s) ? s.LastFailure : ""; }
            public static string[] Log(InvasionWaveController wave) { Session s; return wave != null && Sessions.TryGetValue(wave, out s) ? s.Log.ToArray() : new string[0]; }
            public static int SlideCount(InvasionWaveController wave) { Session s; return wave != null && Sessions.TryGetValue(wave, out s) ? s.Slides : 0; }
            public static int OvertakeCount(InvasionWaveController wave) { Session s; return wave != null && Sessions.TryGetValue(wave, out s) ? s.Overtakes : 0; }

            public static bool Pending(GroundUnitMotion unit)
            {
                UnitState st;
                return unit != null && States.TryGetValue(unit, out st) && st.Request != null && !st.Request.Ticket.Done && !st.Request.Ticket.Cancelled;
            }

            // Queues a bounded route search. Returns false when one is already pending for this unit.
            public static bool RequestRoute(InvasionWaveController wave, GroundUnitMotion unit, Vector3 start, Vector3 goal, Vector3? prefix, Action<GroundUnitMotion> applied = null, int budget = RepathBudget, Action<GroundUnitMotion> failed = null)
            {
                if (wave == null || unit == null || Pending(unit)) return false;
                var s = Sessions.GetOrCreateValue(wave);
                var st = States.GetOrCreateValue(unit);
                start.Y -= unit.Movement.RideHeight;
                var request = new RouteRequest { Prefix = prefix, Revision = wave.terrainForRoutes.Revision, Applied = applied, Failed = failed };
                // Local repair first: rejoin the current route a little way past the obstruction. Small searches
                // keep a fine grid; the whole-city search is only the fallback.
                List<Vector3> rejoin = null; int from = 0;
                if (unit.Route != null && unit.Route.Count >= 2 && unit.Waypoint < unit.Route.Count) { rejoin = new List<Vector3>(unit.Route); from = Math.Max(1, unit.Waypoint); }
                request.Ticket = s.Scheduler.Submit(Search(wave, unit, start, goal, budget, request.Result, rejoin, from));
                st.Request = request; st.Requests++; s.Requests++;
                s.Active.Add(new KeyValuePair<GroundUnitMotion, RouteRequest>(unit, request));
                return true;
            }

            public static readonly float[] RejoinDistances = { 120f, 250f, 500f };

            // Point `distance` metres along the route (from `start` through route[from..]) and the index of the
            // first route point after it. Returns false when the route ends before that distance.
            public static bool RejoinPoint(List<Vector3> route, int from, Vector3 start, float distance, out Vector3 point, out int next)
            {
                double travelled = 0; Vector3 previous = start; point = start; next = route.Count;
                for (int i = from; i < route.Count; i++)
                {
                    double leg = IncrementalNavigation.Distance(previous, route[i]);
                    if (travelled + leg >= distance && leg > 1e-3)
                    {
                        float t = (float)((distance - travelled) / leg);
                        point = Vector3.Lerp(previous, route[i], t); next = i;
                        return IncrementalNavigation.Distance(point, route[route.Count - 1]) > 1;
                    }
                    travelled += leg; previous = route[i];
                }
                return false;
            }

            static IEnumerator<int> Search(InvasionWaveController wave, GroundUnitMotion unit, Vector3 start, Vector3 goal, int budget, GroundTravelRoute.Result result, List<Vector3> rejoin, int from)
            {
                var roads = new RoadSnapshot[1];
                using (var work = GroundTargetRouting.SharedRoads(wave, roads)) while (work.MoveNext()) yield return 0;
                var nav = new IncrementalNavigation(wave.terrainForRoutes, wave.settings.Navigation) { TravelWeighted = true };
                float radius = unit.Movement.Radius;
                // Origins: the vehicle itself, then the nearest clear point on a small ring behind it. A vehicle
                // stopped by an obstacle sits right on its edge, so searches from the hull itself often fail.
                var origins = new List<Vector3>(2);
                var origin = new NavigationSample();
                using (var work = nav.Sample(start, radius, origin)) while (work.MoveNext()) yield return 0;
                if (nav.Passable(origin)) origins.Add(start);
                var away = start - goal; away.Y = 0;
                float baseAngle = away.LengthSquared() > 1e-4f ? (float)Math.Atan2(away.X, away.Z) : 0;
                bool found = false;
                foreach (var ring in new[] { 3f, 6f, 10f })
                {
                    for (int k = 0; k < 8 && !found; k++)
                    {
                        float angle = baseAngle + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * (float)Math.PI / 4;
                        var candidate = start + new Vector3((float)Math.Sin(angle), 0, (float)Math.Cos(angle)) * ring;
                        var probe = new NavigationSample();
                        using (var work = nav.Sample(candidate, radius, probe)) while (work.MoveNext()) yield return 0;
                        if (!nav.Passable(probe) || Math.Abs(probe.Value.Height - start.Y) > .75f) continue;
                        candidate.Y = probe.Value.Height;
                        var hopLeg = new IncrementalNavigation.SegmentResult();
                        using (var work = nav.Segment(origins.Count > 0 ? start : candidate, candidate, radius, hopLeg)) while (work.MoveNext()) yield return 0;
                        if (origins.Count > 0 && !hopLeg.Success) continue;
                        origins.Add(candidate); found = true;
                    }
                    if (found) break;
                }
                // Fix53: in a corridor barely wider than the vehicle, the grid search only starts from near the middle
                // of the free space. Add the centre of the passable span across the hull (and along it) as an origin.
                var hullRight = Vector3.Transform(Vector3.UnitX, unit.Vehicle.Mount.HullRotation); hullRight.Y = 0;
                var hullForward = Vector3.Transform(Vector3.UnitZ, unit.Vehicle.Mount.HullRotation); hullForward.Y = 0;
                int centred = 0;
                foreach (var axis in new[] { hullRight, hullForward, Vector3.UnitX, Vector3.UnitZ })
                {
                    if (centred >= 2 || axis.LengthSquared() < 1e-4f) continue;
                    var dir = Vector3.Normalize(axis); float low = 0, high = 0; bool lowOpen = true, highOpen = true;
                    for (int step = 1; step <= CentreSteps && (lowOpen || highOpen); step++)
                    {
                        float d = step * CentreStep;
                        if (highOpen) { var p = new NavigationSample(); using (var work = nav.Sample(start + dir * d, radius, p)) while (work.MoveNext()) yield return 0; if (nav.Passable(p) && Math.Abs(p.Value.Height - start.Y) <= .75f) high = d; else highOpen = false; }
                        if (lowOpen) { var p = new NavigationSample(); using (var work = nav.Sample(start - dir * d, radius, p)) while (work.MoveNext()) yield return 0; if (nav.Passable(p) && Math.Abs(p.Value.Height - start.Y) <= .75f) low = d; else lowOpen = false; }
                    }
                    float shift = (high - low) * .5f;
                    if (Math.Abs(shift) < .2f) continue;
                    // A vehicle pressed against a wall may not pass a straight segment check to the centre; a shorter step
                    // off the wall is enough for the grid search to start.
                    foreach (var fraction in CentreFractions)
                    {
                        var centre = start + dir * (shift * fraction); var cs = new NavigationSample();
                        using (var work = nav.Sample(centre, radius, cs)) while (work.MoveNext()) yield return 0;
                        if (!nav.Passable(cs)) continue; centre.Y = cs.Value.Height;
                        var leg = new IncrementalNavigation.SegmentResult();
                        using (var work = nav.Segment(start, centre, radius, leg)) while (work.MoveNext()) yield return 0;
                        if (!leg.Success) continue;
                        origins.Insert(Math.Min(1 + centred, origins.Count), centre); centred++; Centred++;
                        break;
                    }
                }
                if (origins.Count == 0) { result.Failure = "StartBlocked"; yield break; }
                foreach (var from0 in origins)
                {
                    bool hop = from0 != start;
                    if (rejoin != null)
                    {
                        foreach (var distance in RejoinDistances)
                        {
                            Vector3 point; int k;
                            if (!RejoinPoint(rejoin, from, from0, distance, out point, out k)) break;
                            var probe = new NavigationSample();
                            using (var work = nav.Sample(point, radius, probe)) while (work.MoveNext()) yield return 0;
                            if (!nav.Passable(probe)) continue;
                            point.Y = probe.Value.Height;
                            var local = new GroundTravelRoute.Result();
                            using (var work = GroundTravelRoute.Find(nav, roads[0], from0, point, radius, unit.Movement.Speed, local, budget / 2)) while (work.MoveNext()) yield return 0;
                            if (local.Failure == "WorldChanged") { result.Failure = "WorldChanged"; yield break; }
                            if (!local.Success || local.Route == null || local.Route.Count < 2) continue;
                            var stitched = new List<Vector3>(local.Route);
                            for (int i = k; i < rejoin.Count; i++) stitched.Add(rejoin[i]);
                            if (hop) stitched.Insert(0, start);
                            result.Success = true; result.Route = stitched; result.Mode = "rejoin " + local.Mode; result.Expanded = local.Expanded;
                            yield break;
                        }
                    }
                    var full = new GroundTravelRoute.Result();
                    using (var work = GroundTravelRoute.Find(nav, roads[0], from0, goal, radius, unit.Movement.Speed, full, budget)) while (work.MoveNext()) yield return 0;
                    if (full.Failure == "WorldChanged") { result.Failure = "WorldChanged"; yield break; }
                    if (!full.Success || full.Route == null || full.Route.Count < 2) { result.Failure = full.Failure; continue; }
                    var route = full.Route;
                    if (route.Count > 2)
                    {
                        var reduced = new IncrementalNavigation.Result();
                        using (var work = nav.Reduce(route, radius, reduced)) while (work.MoveNext()) yield return 0;
                        if (reduced.Success && reduced.Route != null && reduced.Route.Count >= 2) route = reduced.Route;
                    }
                    if (hop) route.Insert(0, start);
                    result.Success = true; result.Route = route; result.Mode = full.Mode; result.Expanded = full.Expanded;
                    yield break;
                }
            }

            // Runs queued searches inside the shared frame budget and applies finished routes.
            public static void Pump(InvasionWaveController wave)
            {
                Session s;
                if (wave == null || !Sessions.TryGetValue(wave, out s)) return;
                if (s.Active.Count == 0) return;
                PlanningFrameBudget.Pump(s.Scheduler);
                for (int i = s.Active.Count - 1; i >= 0; i--)
                {
                    var unit = s.Active[i].Key; var request = s.Active[i].Value;
                    bool live = unit.Outcome == GroundUnitOutcome.Moving && wave.State == InvasionWaveState.Active;
                    if (!live && !request.Ticket.Done && !request.Ticket.Cancelled) s.Scheduler.Cancel(request.Ticket);
                    if (!request.Ticket.Done && !request.Ticket.Cancelled) continue;
                    s.Active.RemoveAt(i);
                    UnitState st;
                    if (States.TryGetValue(unit, out st) && st.Request == request) st.Request = null;
                    var r = request.Result;
                    if (live && request.Ticket.Done && request.Ticket.Error == null && r.Success && r.Route != null && r.Route.Count >= 2 && request.Revision == wave.terrainForRoutes.Revision)
                    {
                        var route = new List<Vector3>(r.Route);
                        if (request.Prefix.HasValue) route.Insert(0, request.Prefix.Value);
                        unit.Route = route;
                        unit.Waypoint = 1;
                        unit.ShortcutWaypoint = -1;
                        if (st != null) st.AppliedAt = unit.DistanceTravelled;
                        s.Applied++; if (s.Log.Count < 64) s.Log.Add(unit.Vehicle.Id + " ok " + r.Mode + " n=" + route.Count); if (st != null) st.Applied++;
                        if (request.Applied != null) request.Applied(unit);
                    }
                    else { s.LastFailure = request.Ticket.Error != null ? request.Ticket.Error.GetType().Name + ": " + request.Ticket.Error.Message : !live ? "UnitGone" : request.Revision != wave.terrainForRoutes.Revision ? "WorldChanged" : (r.Failure ?? "NoRoute"); s.Failed++; if (s.Log.Count < 64) s.Log.Add(unit.Vehicle.Id + " fail " + s.LastFailure + " @" + unit.Vehicle.Mount.HullPosition); if (st != null) st.Failed++; if (live && request.Failed != null) request.Failed(unit); }
                }
            }

            public static void Stop(InvasionWaveController wave)
            {
                Session s;
                if (wave == null || !Sessions.TryGetValue(wave, out s)) return;
                s.Scheduler.Dispose();
                foreach (var pair in s.Active) { UnitState st; if (States.TryGetValue(pair.Key, out st)) st.Request = null; }
                s.Active.Clear();
                Sessions.Remove(wave);
            }

            static bool SideOpen(InvasionWaveController wave, GroundUnitMotion unit, UnitState st, Vector3 position, Vector3 forward, float clearance, int side)
            {
                var lane = side > 0 ? st.Right : st.Left;
                if (lane.Checked >= 0 && st.Clock - lane.Checked < SideCheckSeconds) return lane.Open;
                var target = position + GroundLocalSteering.Right(forward) * (side * clearance) + forward * clearance;
                lane.Open = GroundGridNavigation.MovementSegment(wave.planner, position, target, unit.Movement.Radius);
                lane.Checked = st.Clock;
                return lane.Open;
            }

            // True once the hull has moved past the end of the current leg (no need to touch the point).
            public static bool Passed(List<Vector3> route, int waypoint, Vector3 hull)
            {
                if (waypoint <= 0 || waypoint >= route.Count) return false;
                var a = route[waypoint - 1]; var leg = route[waypoint] - a; leg.Y = 0;
                float length = leg.LengthSquared();
                if (length < 1e-4f) return true;
                var along = hull - a; along.Y = 0;
                return Vector3.Dot(along, leg) >= length - .01f;
            }

            // The original braked to a stop at every waypoint, which made long routes crawl.
            // Brake only down to the speed the corner at the waypoint allows.
            public static float CornerLimit(GroundUnitMotion unit, Vector3 hull, Vector3 waypoint, Vector3 desired)
            {
                double distance = Math.Max(0, GridRoutePlanner.HorizontalDistance(hull, waypoint) - .25);
                float corner = 0;
                if (unit.Waypoint < unit.Route.Count - 1)
                {
                    var leg = unit.Route[unit.Waypoint + 1] - waypoint; leg.Y = 0;
                    if (leg.LengthSquared() > 1e-4f)
                    {
                        float angle = (float)Math.Acos(Math.Max(-1, Math.Min(1, Vector3.Dot(desired, Vector3.Normalize(leg)))));
                        corner = Math.Max(1.5f, Math.Min(GroundLocalSteering.TurnSpeed(unit.Movement.Speed, angle), unit.Movement.TurnRateDegrees * (float)Math.PI / 180f * unit.Movement.Radius * 1.5f));
                        if (angle > GroundLocalSteering.PivotRadians) corner = 1f;
                    }
                }
                return (float)Math.Sqrt(corner * corner + 2.0 * unit.Movement.Braking * distance);
            }

            static void Neighbors(InvasionWaveController wave, GroundUnitMotion unit, List<SteeringNeighbor> output)
            {
                output.Clear();
                foreach (var other in wave.units)
                {
                    if (other == unit || other.Outcome != GroundUnitOutcome.Moving) continue;
                    output.Add(new SteeringNeighbor { Position = other.Vehicle.Mount.HullPosition, Velocity = other.Vehicle.Mount.HullVelocity, Radius = other.Movement.Radius, Id = other.Vehicle.Id });
                }
            }

            public static void Move(InvasionWaveController wave, GroundUnitMotion unit, float dt)
            {
                InvasionWaveController.GroundApproachNavigator.BeforeMove(wave, unit, dt);
                Pump(wave);
                var settings = wave.settings;
                GroundVehicle vehicle = unit.Vehicle;
                unit.MotionState = unit.HoldPosition ? "Engaging" : "Advancing";
                if (vehicle.Health <= 0f || wave.simulation.FindVehicle(vehicle.Id) == null)
                {
                    wave.Remove(unit, GroundUnitOutcome.Destroyed);
                    return;
                }
                if (vehicle.MobilityDisabled)
                {
                    unit.MotionState = "Immobilized";
                    unit.Speed = 0f;
                    vehicle.Mount.HullVelocity = Vector3.Zero;
                    unit.StallSeconds = 0f;
                    return;
                }
                var st = States.GetOrCreateValue(unit);
                st.Clock += dt;
                var session = Sessions.GetOrCreateValue(wave);
                Vector3 hull = vehicle.Mount.HullPosition;
                if (!unit.HoldPosition && GridRoutePlanner.HorizontalDistance(hull, wave.objective) <= (double)GroundRaidRuntime.ArrivalRadius(InvasionWaveController.GroundApproachNavigator.ArrivalRadius(settings.ArrivalRadius, unit), unit))
                {
                    wave.Remove(unit, GroundUnitOutcome.Arrived);
                    return;
                }
                unit.RepathSeconds += dt;
                // The repath limit counts consecutive failures: once a detour has carried the vehicle 50 m, it is spent.
                if (unit.Repaths > 0 && st.AppliedAt >= 0 && unit.DistanceTravelled - st.AppliedAt > 50) { unit.Repaths = 0; st.AppliedAt = -1; }
                while (unit.Waypoint < unit.Route.Count - 1 && (GridRoutePlanner.HorizontalDistance(hull, unit.Route[unit.Waypoint]) <= 1.0 || Passed(unit.Route, unit.Waypoint, hull))) unit.Waypoint++;
                unit.ShortcutSeconds += dt;
                if (!(wave.terrainForRoutes is IGroundPreferredRoutes) && !unit.HoldPosition && (unit.ShortcutWaypoint != unit.Waypoint || unit.ShortcutSeconds >= 0.5f))
                {
                    for (int i = 0; i < 3 && unit.Waypoint < unit.Route.Count - 1; i++)
                    {
                        if (!GroundGridNavigation.MovementSegment(wave.planner, hull, unit.Route[unit.Waypoint + 1], unit.Movement.Radius)) break;
                        unit.Waypoint++;
                    }
                    unit.ShortcutWaypoint = unit.Waypoint;
                    unit.ShortcutSeconds = 0f;
                }
                Vector3 waypoint = unit.Route[Math.Min(unit.Waypoint, unit.Route.Count - 1)];
                Vector3 desired = new Vector3(waypoint.X - hull.X, 0f, waypoint.Z - hull.Z);
                desired = desired.LengthSquared() > 1E-06f ? Vector3.Normalize(desired) : new Vector3((float)Math.Sin(unit.Yaw), 0f, (float)Math.Cos(unit.Yaw));
                Vector3 right = GroundLocalSteering.Right(desired);

                var neighbors = session.Neighbors;
                Neighbors(wave, unit, neighbors);
                float surfaceSpeed = GroundTargetRouting.SurfaceSpeed(unit.Movement.Speed, wave, unit);
                float clearanceGuess = unit.Movement.Radius * 2 + settings.SpawnSeparation;
                var steer = GroundLocalSteering.Evaluate(hull, desired, unit.Movement.Radius, unit.Speed, surfaceSpeed, vehicle.Id, settings.SpawnSeparation, neighbors,
                    unit.HoldPosition ? (Func<int, bool>)null : side => SideOpen(wave, unit, st, hull, desired, clearanceGuess, side));
                if (steer.Overtaking) session.Overtakes++;
                float cap = Math.Min(surfaceSpeed, steer.SpeedCap);

                Vector3 steered = desired + right * steer.Lateral;
                float headingError = GroundLocalSteering.Wrap((float)Math.Atan2(steered.X, steered.Z) - unit.Yaw);
                // Fix57: halts to fire, bounding in contact, carriers behind the tanks.
                float tacticalCap = GroundTactics.SpeedCap(wave, unit, dt);
                bool halted = tacticalCap <= 0f;
                float threatYaw;
                if ((unit.HoldPosition || halted) && unit.Speed < .5f && GroundTactics.FaceThreat(vehicle, out threatYaw))
                {
                    // Fix57: a stopped tank keeps its front armor toward the enemy it is fighting.
                    float error = GroundLocalSteering.Wrap(threatYaw - unit.Yaw);
                    if (Math.Abs(error) > .26f)
                    {
                        unit.Yaw = GroundLocalSteering.Turn(unit.Yaw, unit.Yaw + error, unit.Movement.TurnRateDegrees * .5f, dt);
                        vehicle.Mount.HullRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, unit.Yaw);
                    }
                }
                else if (!unit.HoldPosition)
                {
                    unit.Yaw = GroundLocalSteering.Turn(unit.Yaw, unit.Yaw + headingError, unit.Movement.TurnRateDegrees, dt);
                    vehicle.Mount.HullRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, unit.Yaw);
                }
                float target = unit.HoldPosition ? 0f : GroundLocalSteering.TurnSpeed(unit.Movement.Speed, headingError);
                target = Math.Min(target, CornerLimit(unit, hull, waypoint, desired));
                target = Math.Min(target, cap);
                if (tacticalCap < target) { target = Math.Max(0f, tacticalCap); string why = GroundTactics.Reason(vehicle); if (why.Length > 0) unit.MotionState = why; }
                if (steer.Following) unit.MotionState = "Convoy";
                if (steer.Overtaking) unit.MotionState = "Overtaking";
                if (cap < unit.Movement.Speed * 0.5f && !steer.Following && !steer.Overtaking) unit.MotionState = "Yielding";
                if (unit.RecoverySeconds > 0f && !unit.HoldPosition)
                {
                    unit.RecoverySeconds = Math.Max(0f, unit.RecoverySeconds - dt);
                    target = -Math.Min(2f, unit.Movement.Speed * 0.25f);
                    unit.MotionState = "Reversing";
                }
                unit.Speed = GroundLocalSteering.Accelerate(unit.Speed, target, unit.Movement.Acceleration, unit.Movement.Braking, dt);
                Vector3 heading = new Vector3((float)Math.Sin(unit.Yaw), 0f, (float)Math.Cos(unit.Yaw));
                Vector3 next = hull + heading * unit.Speed * dt;
                GroundTerrainSample sample;
                bool terrainOk = GroundGridNavigation.MovementSegment(wave.planner, hull, next, unit.Movement.Radius) && wave.planner.TrySamplePassable(next, unit.Movement.Radius, out sample);
                if (!wave.planner.TrySamplePassable(next, unit.Movement.Radius, out sample)) terrainOk = false;
                bool clear = true;
                foreach (var other in neighbors)
                {
                    double before = GroundLocalSteering.Flat(hull, other.Position), after = GroundLocalSteering.Flat(next, other.Position);
                    if (after < unit.Movement.Radius + other.Radius + settings.SpawnSeparation && after < before) { clear = false; break; }
                }
                if (terrainOk && !clear && unit.Speed > 0 && !unit.HoldPosition)
                {
                    Vector3 slid;
                    GroundTerrainSample slideSample;
                    if (GroundLocalSteering.Slide(hull, heading, unit.Speed * dt, unit.Movement.Radius, settings.SpawnSeparation, neighbors, out slid) &&
                        GroundGridNavigation.MovementSegment(wave.planner, hull, slid, unit.Movement.Radius) && wave.planner.TrySamplePassable(slid, unit.Movement.Radius, out slideSample))
                    {
                        next = slid; sample = slideSample; clear = true; session.Slides++;
                        unit.Speed *= .5f;
                        unit.MotionState = "Sliding past";
                    }
                }
                if (terrainOk && clear)
                {
                    next.Y = sample.Height + unit.Movement.RideHeight;
                    vehicle.Mount.HullPosition = next;
                    vehicle.Mount.HullVelocity = dt > 0f ? (next - hull) / dt : Vector3.Zero;
                    unit.DistanceTravelled += (float)GridRoutePlanner.HorizontalDistance(hull, next);
                    if (!unit.HoldPosition) unit.StallSeconds += dt;
                }
                else
                {
                    unit.Speed = 0f;
                    vehicle.Mount.HullVelocity = Vector3.Zero;
                    if (!unit.HoldPosition) unit.StallSeconds += dt;
                    if (terrainOk && !clear) unit.MotionState = "Yielding";
                    if (!terrainOk && !unit.HoldPosition && unit.RepathSeconds >= settings.RepathIntervalSeconds && unit.Repaths < settings.MaximumRepathsPerUnit && !Pending(unit))
                    {
                        unit.Repaths++;
                        unit.RepathSeconds = 0f;
                        RequestRoute(wave, unit, hull, GroundRaidRuntime.Goal(InvasionWaveController.GroundApproachNavigator.Goal(wave, unit, wave.objective), unit), null);
                    }
                    if (Pending(unit)) unit.MotionState = "Planning detour";
                }
                unit.ProgressSeconds += dt;
                if (unit.ProgressSeconds >= Math.Min(0.5f, settings.StallTimeoutSeconds * 0.5f))
                {
                    if (RouteProgressMonitor.HasProgress(unit, unit.Route, unit.Waypoint, unit.ProgressPosition, unit.Movement.TurnRateDegrees)) unit.StallSeconds = 0f;
                    unit.ProgressPosition = vehicle.Mount.HullPosition;
                    unit.ProgressSeconds = 0f;
                }
                if (!unit.HoldPosition && unit.StallSeconds > 3f && unit.RecoverySeconds <= 0f && unit.RepathSeconds >= settings.RepathIntervalSeconds && unit.Repaths < settings.MaximumRepathsPerUnit && !Pending(unit))
                {
                    unit.Repaths++;
                    unit.RepathSeconds = 0f;
                    unit.RecoverySeconds = 1.25f;
                    Vector3 offset = hull + right * ((vehicle.Id % 2 == 0 ? 1 : -1) * (unit.Movement.Radius * 2f + 2f)) - desired * 2f;
                    if (GroundGridNavigation.MovementSegment(wave.planner, hull, offset, unit.Movement.Radius))
                        RequestRoute(wave, unit, offset, GroundRaidRuntime.Goal(InvasionWaveController.GroundApproachNavigator.Goal(wave, unit, wave.objective), unit), hull);
                    else
                        RequestRoute(wave, unit, hull, GroundRaidRuntime.Goal(InvasionWaveController.GroundApproachNavigator.Goal(wave, unit, wave.objective), unit), null);
                }
                if (unit.HoldPosition)
                {
                    unit.StallSeconds = 0f;
                    unit.RecoverySeconds = 0f;
                }
                // A pending search is progress in itself; never time a unit out while its answer is in flight.
                if (Pending(unit)) unit.StallSeconds = Math.Min(unit.StallSeconds, settings.StallTimeoutSeconds - dt);
                if (unit.StallSeconds >= settings.StallTimeoutSeconds) wave.Remove(unit, GroundUnitOutcome.Blocked);
            }
        }
    }
}
