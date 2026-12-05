using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using static GroundInvasion.InvasionWaveController;
namespace GroundInvasion
{
    public enum GroundStrategicKind { Unknown, AntiTank, Radar, AirDefense, OtherDefense, Utility, Civilian, Car }
    public sealed class GroundTargetFacts { public GroundStrategicKind Kind; public long PurchaseCost; }
}

namespace GroundInvasion
{
    partial class InvasionWaveController
    {
        internal static class GroundTargetRouting
        {
            public const int Finalists = 3, ExpansionLimit = 4096; public const double RefreshSeconds = 8, FailureBackoff = 30;
            public static double Utility(GroundStrategicKind kind, long value, double seconds, int claims, bool committed) { double basis = kind == GroundStrategicKind.AntiTank ? 160 : kind == GroundStrategicKind.Radar ? 125 : kind == GroundStrategicKind.AirDefense ? 110 : kind == GroundStrategicKind.OtherDefense ? 95 : kind == GroundStrategicKind.Utility ? 65 : kind == GroundStrategicKind.Civilian ? 30 : 2; return basis + Math.Min(12, Math.Log10(1.0 + Math.Max(0, value)) * 2) - Math.Max(0, seconds) * .3 - Math.Min(40, Math.Max(0, claims) * 15) + (committed ? 15 : 0); }
            public static GroundStrategicKind Kind(GroundTargetClass c) { return c == GroundTargetClass.AirDefense ? GroundStrategicKind.AirDefense : c == GroundTargetClass.OtherDefense ? GroundStrategicKind.OtherDefense : c == GroundTargetClass.PowerOrWater ? GroundStrategicKind.Utility : c == GroundTargetClass.Car ? GroundStrategicKind.Car : GroundStrategicKind.Civilian; }
            sealed class Slot { public GroundUnitMotion Unit; public PlanningScheduler.Ticket Ticket; public double Next; public Func<Vector3, GroundApproachTarget, bool> Clear; public IList<GroundApproachTarget> Candidates; public float Range; public bool Restore, BlockedObserved; public double RetryAfter; public GroundTargetClass CurrentClass; }
            sealed class Session { public PlanningScheduler Scheduler = new PlanningScheduler(); public Dictionary<GroundUnitMotion, Slot> Slots = new Dictionary<GroundUnitMotion, Slot>(); public Func<object, IEnumerator<int>> CopyRoads; public RoadSnapshot Snapshot; public int SnapshotRevision = -1; public Func<int, GroundTargetFacts> Facts; public Func<GroundUnitMotion, Vector3, GroundApproachTarget, bool> Visible; public Func<int, bool> Exists; public Func<GroundUnitMotion, float> Surface; public double Last; public GroundUnitMotion Owner; }
            static readonly GroundTargetFacts[] Defaults={new GroundTargetFacts{Kind=GroundStrategicKind.AirDefense},new GroundTargetFacts{Kind=GroundStrategicKind.OtherDefense},new GroundTargetFacts{Kind=GroundStrategicKind.Utility},new GroundTargetFacts{Kind=GroundStrategicKind.Civilian},new GroundTargetFacts{Kind=GroundStrategicKind.Car}};
            static readonly ConditionalWeakTable<GroundVehicle, InvasionWaveController> Owners = new ConditionalWeakTable<GroundVehicle, InvasionWaveController>();
            static readonly ConditionalWeakTable<InvasionWaveController, Session> Sessions = new ConditionalWeakTable<InvasionWaveController, Session>();
            public static void Register(InvasionWaveController wave, Func<object, IEnumerator<int>> copyRoads, Func<int, GroundTargetFacts> facts, Func<GroundUnitMotion, Vector3, GroundApproachTarget, bool> visible, Func<int, bool> exists, Func<GroundUnitMotion, float> surface = null) { var s = Sessions.GetOrCreateValue(wave); s.CopyRoads = copyRoads; s.Facts = facts; s.Visible = visible; s.Exists = exists; s.Surface = surface; foreach (var u in wave.Units) { InvasionWaveController owner; if (!Owners.TryGetValue(u.Vehicle, out owner)) Owners.Add(u.Vehicle, wave); else if (owner != wave) { Owners.Remove(u.Vehicle); Owners.Add(u.Vehicle, wave); } } }
            public static GroundTargetFacts Facts(InvasionWaveController wave, int id, GroundTargetClass c) { Session s; var f = Sessions.TryGetValue(wave, out s) && s.Facts != null ? s.Facts(id) : null; return f ?? Defaults[Math.Max(0,Math.Min(4,(int)c))]; }
            public static float SurfaceSpeed(float original, InvasionWaveController wave, GroundUnitMotion unit) { Session s; return Sessions.TryGetValue(wave, out s) && s.Surface != null ? original * s.Surface(unit) : original; }
            public static double CombatScore(GroundVehicle v, GroundAttackTarget t, double now) { if(t.Class==GroundTargetClass.Car)return -IncrementalNavigation.Distance(v.Mount.HullPosition,t.Position); InvasionWaveController wave; if (!Owners.TryGetValue(v, out wave)) { return Utility(Kind(t.Class), 0, IncrementalNavigation.Distance(v.Mount.HullPosition, t.Position) / 8, 0, v.Target != null && v.Target.EntityId == t.Id); } var f = Facts(wave, t.Id, t.Class); int claims = 0; foreach (var u in wave.Units) if (u.Vehicle != v && u.Vehicle.Target != null && u.Vehicle.Target.EntityId == t.Id) claims++; return Utility(f.Kind, f.PurchaseCost, IncrementalNavigation.Distance(v.Mount.HullPosition, t.Position) / 8, claims, v.Target != null && v.Target.EntityId == t.Id) + GroundTactics.ThreatScore(v, wave.simulation.FindVehicle(t.Id), now); /* Fix57: threat first */ }
            // Fix50: one road snapshot per wave and terrain revision, shared with the motion driver's repaths.
            internal static IEnumerator<int> SharedRoads(InvasionWaveController wave, RoadSnapshot[] output) { Session s; if (wave == null || output == null || !Sessions.TryGetValue(wave, out s) || s.CopyRoads == null) yield break; int revision = wave.terrainForRoutes.Revision; if (s.Snapshot == null || s.SnapshotRevision != revision) { var graph = new RoadSnapshot(); using (var work = s.CopyRoads(graph)) while (work.MoveNext()) yield return 0; if (revision != wave.terrainForRoutes.Revision) yield break; s.Snapshot = graph; s.SnapshotRevision = revision; } output[0] = s.Snapshot; }
            public static void Stop(InvasionWaveController wave) { if (wave == null) return; GroundMotionDriver.Stop(wave); Session s; if (Sessions.TryGetValue(wave, out s)) s.Scheduler.Dispose(); Sessions.Remove(wave); }
            public static void Pump(InvasionWaveController wave) { Session s; if (wave == null || !Sessions.TryGetValue(wave, out s) || s.Visible == null) return; if (s.Owner != null && !Live(wave, s.Owner)) { Slot slot; if (s.Slots.TryGetValue(s.Owner, out slot) && slot.Ticket != null) s.Scheduler.Cancel(slot.Ticket); s.Owner = null; } PlanningFrameBudget.Pump(s.Scheduler); }
            static bool Live(InvasionWaveController w, GroundUnitMotion u) { return !GroundArtilleryStaging.Contains(u.Vehicle) && w.State == InvasionWaveState.Active && !GroundRaidRuntime.Retreating(w) && u.Outcome == GroundUnitOutcome.Moving && u.Vehicle.Team == GroundTeam.Invader && u.Vehicle.Health > 0 && !u.Vehicle.MobilityDisabled; }
            static int Claims(InvasionWaveController w, GroundUnitMotion u, int id) { int n = 0; foreach (var other in w.Units) if (other != u && other.Outcome == GroundUnitOutcome.Moving && other.Vehicle.Health > 0) { var st = GroundApproachRuntime.State(other); if (st.Active && st.TargetId == id || other.Vehicle.Target != null && other.Vehicle.Target.EntityId == id) n++; } return n; }
            static bool Occupied(InvasionWaveController w, GroundUnitMotion u, Vector3 goal) { foreach (var other in w.Units) { if (other == u || other.Outcome != GroundUnitOutcome.Moving || other.Vehicle.Health <= 0) continue; var st = GroundApproachRuntime.State(other); if (st.Active && IncrementalNavigation.Distance(st.Goal, goal) < u.Movement.Radius + other.Movement.Radius + 3) return true; } return false; }
            public static void Update(InvasionWaveController wave, GroundUnitMotion unit, IList<GroundApproachTarget> candidates, double now, float firingRange, GroundTargetClass currentClass, Func<Vector3, GroundApproachTarget, bool> clear, IList<Vector3> roadPoints)
            {
                if (wave == null || unit == null || candidates == null || clear == null || double.IsNaN(now) || double.IsInfinity(now) || now < 0 || firingRange <= 0 || float.IsNaN(firingRange) || float.IsInfinity(firingRange)) return;
                var s = Sessions.GetOrCreateValue(wave); if (now < s.Last) { s.Scheduler.Invalidate(); s.Slots.Clear(); s.Owner = null; s.Snapshot = null; }
                s.Last = now;
                if (!Live(wave, unit)) { Slot old; if (s.Slots.TryGetValue(unit, out old) && old.Ticket != null) s.Scheduler.Cancel(old.Ticket); if (s.Owner == unit) s.Owner = null; return; }
                Slot slot; if (!s.Slots.TryGetValue(unit, out slot)) { slot = new Slot { Unit = unit }; s.Slots.Add(unit, slot); }
                // Input changes cancel before pumping; an iterator must never mix two weapon envelopes.
                bool rangeChanged = Math.Abs(slot.Range - firingRange) > .001f;
                if (rangeChanged && slot.Ticket != null && !slot.Ticket.Done && !slot.Ticket.Cancelled)
                {
                    s.Scheduler.Cancel(slot.Ticket);
                    slot.Ticket = null;
                    if (s.Owner == unit) s.Owner = null;
                }
                if (rangeChanged) { slot.Next = now; slot.RetryAfter = 0; }
                slot.Clear = clear; slot.Candidates = candidates; slot.Range = firingRange; slot.CurrentClass = currentClass;
                var blockedState = GroundRaidRuntime.State(unit);
                bool blocked = blockedState != null && blockedState.AttackBlocked;
                // Only a newly observed blockage accelerates review. Repeated observations
                // cannot erase a failed attempt's independent retry deadline.
                if (blocked && !slot.BlockedObserved && now >= slot.RetryAfter) slot.Next = Math.Min(slot.Next, now);
                slot.BlockedObserved = blocked;
                foreach (var item in s.Slots.Values) if (item.Ticket != null && !item.Ticket.Done && (!Live(wave, item.Unit))) { s.Scheduler.Cancel(item.Ticket); if (s.Owner == item.Unit) s.Owner = null; item.Next = now + 1; }
                // Only the current unit's fallback callback may be used; native registration supplies stable explicit-unit callbacks.
                if (s.Visible != null || s.Owner == unit) PlanningFrameBudget.Pump(s.Scheduler);
                if (slot.Ticket != null) { if (!slot.Ticket.Done && !slot.Ticket.Cancelled) return; if (slot.Ticket.Error != null) { slot.Next = now + FailureBackoff; slot.RetryAfter = slot.Next; } slot.Ticket = null; if (s.Owner == unit) s.Owner = null; }
                var state = GroundApproachRuntime.State(unit);
                if (state.Active) { bool present = false; foreach (var t in candidates) if (t.Id == state.TargetId && Vector3.DistanceSquared(t.Position, state.TargetPosition) <= 16 && Math.Abs(GroundWeaponEligibility.ActiveApproachRange(firingRange, unit) - state.FiringRange) <= 5) { present = true; break; } if (!present) { state.Active = false; state.TargetId = 0; slot.Next = now; slot.Restore = true; } else { if (unit.Vehicle.Target != null && unit.Vehicle.Target.EntityId == state.TargetId && unit.HoldPosition) { state.LastProgress = now; if (now < slot.Next) return; } if (unit.HoldPosition && currentClass == GroundTargetClass.Car) { unit.Vehicle.Target = null; unit.Vehicle.Trigger = false; wave.SetHold(unit.Vehicle.Id, false); } double d = IncrementalNavigation.Distance(unit.Vehicle.Mount.HullPosition, state.Goal); if (d < state.BestDistance - .5) { state.BestDistance = (float)d; state.LastProgress = now; } if (!unit.HoldPosition && (now - state.LastProgress > 15 || now - state.Started > 90)) { GroundApproachRuntime.Reject(state, state.TargetId, now); state.Active = false; slot.Next = now + 1; slot.Restore = true; } } }
                if (now < slot.Next || now < slot.RetryAfter || s.Owner != null || PlanningFrameBudget.Remaining <= 0) return;
                slot.Next = now + RefreshSeconds; s.Owner = unit; slot.Ticket = s.Scheduler.Submit(Plan(wave, s, slot)); PlanningFrameBudget.Pump(s.Scheduler);
            }
            static IEnumerator<int> Restore(InvasionWaveController wave, Session session, Slot slot) { var unit = slot.Unit; var state = GroundApproachRuntime.State(unit); var start = unit.Vehicle.Mount.HullPosition; var nav = new IncrementalNavigation(wave.terrainForRoutes, wave.settings.Navigation) { TravelWeighted = true }; var end = wave.objective; var previous = state.PreviousRoute; if (previous != null && previous.Count > 0) end = previous[previous.Count - 1]; var r = new GroundTravelRoute.Result(); int revision = nav.Revision; using (var w = GroundTravelRoute.Find(nav, session.Snapshot, start, end, unit.Movement.Radius, unit.Movement.Speed, r, 2048)) while (w.MoveNext()) yield return 0; if (r.Success) { var reduced = new IncrementalNavigation.Result(); using (var w = nav.Reduce(r.Route, unit.Movement.Radius, reduced)) while (w.MoveNext()) yield return 0; r.Route = reduced.Route; } if (r.Success && Live(wave, unit) && revision == nav.Revision && IncrementalNavigation.Distance(start, unit.Vehicle.Mount.HullPosition) < .5) { unit.Route = r.Route; unit.Waypoint = 1; unit.ShortcutWaypoint = -1; state.PreviousRoute = null; slot.Restore = false; } }
            sealed class Choice { public GroundApproachTarget Target; public GroundTargetFacts Facts; public double Score; }
            static bool Visible(Session s, Slot slot, Vector3 p, GroundApproachTarget t) { return s.Visible != null ? s.Visible(slot.Unit, p, t) : slot.Clear(p, t); }
            static IEnumerator<int> Plan(InvasionWaveController wave, Session session, Slot slot)
            {
                var unit = slot.Unit; float requestedRange = slot.Range; var start = unit.Vehicle.Mount.HullPosition; int revision = wave.terrainForRoutes.Revision; var shortlist = new List<Choice>(); var state = GroundApproachRuntime.State(unit); float awareness = GroundApproachRuntime.AwarenessRange(requestedRange); int inspected = 0;
                // Native inputs are a fresh nearby-candidate list, not a whole-map scan. Keep only three entries, no full sort.
                foreach (var target in slot.Candidates) { yield return 0; if (++inspected > 4096) break; if (!GroundApproachRuntime.Eligible(target, unit.Vehicle, awareness)) continue; double until; if (state.Rejected.TryGetValue(target.Id, out until) && until > wave.simulation.SimulationTime) continue; var facts = Facts(wave, target.Id, target.Class); double distance = IncrementalNavigation.Distance(start, target.Position); double score = Utility(facts.Kind, facts.PurchaseCost, Math.Max(0, distance - requestedRange * .76) / unit.Movement.Speed, Claims(wave, unit, target.Id), state.Active && state.TargetId == target.Id); if (unit.HoldPosition && unit.Vehicle.Target != null && unit.Vehicle.Target.EntityId != target.Id && slot.Candidates != null && slot.CurrentClass != GroundTargetClass.Car) { var existing = new GroundAttackTarget { Id = unit.Vehicle.Target.EntityId, Class = slot.CurrentClass, Position = unit.Vehicle.Target.Position }; if (score <= CombatScore(unit.Vehicle, existing, wave.simulation.SimulationTime) + 20) continue; } var c = new Choice { Target = new GroundApproachTarget { Id = target.Id, Position = target.Position, Class = target.Class }, Facts = facts, Score = score }; int i = 0; while (i < shortlist.Count && (shortlist[i].Score > score || shortlist[i].Score == score && shortlist[i].Target.Id < target.Id)) i++; if (i < Finalists) { shortlist.Insert(i, c); if (shortlist.Count > Finalists) shortlist.RemoveAt(Finalists); } }
                if (shortlist.Count == 0) { if (slot.Restore) { using (var restore = Restore(wave, session, slot)) while (restore.MoveNext()) yield return 0; } yield break; }
                var activity = GroundRaidRuntime.State(unit); if (!slot.Restore && state.Active && shortlist[0].Target.Id == state.TargetId && (activity == null || !activity.AttackBlocked)) yield break;
                if (unit.HoldPosition && unit.Vehicle.Target != null && shortlist[0].Target.Id == unit.Vehicle.Target.EntityId) yield break;
                if (session.CopyRoads != null && (session.Snapshot == null || session.SnapshotRevision != revision)) { var graph = new RoadSnapshot(); using (var work = session.CopyRoads(graph)) while (work.MoveNext()) yield return 0; session.Snapshot = graph; session.SnapshotRevision = revision; }
                var nav = new IncrementalNavigation(wave.terrainForRoutes, wave.settings.Navigation) { TravelWeighted = true }; Choice best = null; List<Vector3> route = null; Vector3 goal = Vector3.Zero; double bestScore = double.NegativeInfinity; int remaining = ExpansionLimit;
                foreach (var choice in shortlist)
                {
                    bool candidateFound = false, incomplete = false; for (int angle = 0; angle < 4; angle++)
                    {
                        if (remaining <= 0) break; yield return 0; var target = choice.Target; float range = GroundWeaponEligibility.ApproachRange(requestedRange, unit, target); var delta = start - target.Position; delta.Y = 0; if (delta.LengthSquared() < .001f) delta = Vector3.UnitZ; delta = Vector3.Normalize(delta); delta = Vector3.Transform(delta, Quaternion.CreateFromAxisAngle(Vector3.UnitY, (angle == 0 ? 0 : angle == 1 ? 35 : angle == 2 ? -35 : 180) * (float)Math.PI / 180)); delta = GroundTactics.ApproachDirection(wave, unit, target.Id, delta, angle); /* Fix57: flankers come in from the side */ var p = target.Position + delta * range * .76f;
                        var sample = new NavigationSample(); using (var work = nav.Sample(p, unit.Movement.Radius, sample)) while (work.MoveNext()) yield return 0; if (!nav.Passable(sample)) continue; p.Y = sample.Value.Height; if (Occupied(wave, unit, p)) continue; var muzzle = p + Vector3.Transform(unit.Vehicle.Mount.TurretPivotOffset + unit.Vehicle.Mount.GunPivotOffset, unit.Vehicle.Mount.HullRotation); if (Vector3.Distance(muzzle, target.Position) > range * .9f || !Visible(session, slot, muzzle, target)) continue;
                        GroundApproachRuntime.Session(wave).RouteCalls++; var result = new GroundTravelRoute.Result(); using (var work = GroundTravelRoute.Find(nav, session.Snapshot, start, p, unit.Movement.Radius, unit.Movement.Speed, result, Math.Min(1536, remaining))) while (work.MoveNext()) yield return 0; remaining -= Math.Max(1, result.Expanded); GroundApproachRuntime.Session(wave).ExpandedNodes += result.Expanded;
                        if (!result.Success) { incomplete |= result.Failure == "ExpansionBudget" || result.Failure == "GridSpanLimit" || result.Failure == "StateBudget"; if (result.Failure == "WorldChanged") { slot.Next = wave.simulation.SimulationTime + 1; yield break; } continue; }
                        candidateFound = true; double score = Utility(choice.Facts.Kind, choice.Facts.PurchaseCost, result.Seconds, Claims(wave, unit, target.Id), state.Active && state.TargetId == target.Id); if (score > bestScore) { bestScore = score; best = choice; route = result.Route; goal = p; }
                        break;
                    }
                    if (!candidateFound && !incomplete && remaining > 0) { state.FailedPlans++; GroundApproachRuntime.Reject(state, choice.Target.Id, wave.simulation.SimulationTime); }
                    if (remaining <= 0) break;
                }
                double now = wave.simulation.SimulationTime;
                if (best == null) { slot.Next = now + FailureBackoff; slot.RetryAfter = slot.Next; if (slot.Restore) { using (var restore = Restore(wave, session, slot)) while (restore.MoveNext()) yield return 0; } yield break; }
                if (!Live(wave, unit) || revision != nav.Revision || (session.Exists != null && !session.Exists(best.Target.Id))) { slot.Next = now + 1; yield break; }
                // A moving unit can keep progressing while planning. Reconnect its current position and revalidate before commit.
                var reduced = new IncrementalNavigation.Result(); using (var work = nav.Reduce(route, unit.Movement.Radius, reduced)) while (work.MoveNext()) yield return 0;
                var current = unit.Vehicle.Mount.HullPosition; int nearest = 0; double nearestDistance = double.MaxValue; for (int i = 0; i < reduced.Route.Count; i++) { double distance = IncrementalNavigation.Distance(current, reduced.Route[i]); if (distance < nearestDistance) { nearest = i; nearestDistance = distance; } yield return 0; }
                var connector = new IncrementalNavigation.SegmentResult(); using (var work = nav.Segment(current, reduced.Route[nearest], unit.Movement.Radius, connector)) while (work.MoveNext()) yield return 0; if (!connector.Success) { slot.Next = now + 1; yield break; }
                var joined = connector.Profile; for (int i = nearest + 1; i < reduced.Route.Count; i++) { joined.Add(reduced.Route[i]); yield return 0; }
                if (!Live(wave, unit) || revision != nav.Revision || IncrementalNavigation.Distance(current, unit.Vehicle.Mount.HullPosition) > .5 || Occupied(wave, unit, goal) || (session.Exists != null && !session.Exists(best.Target.Id))) { slot.Next = wave.simulation.SimulationTime + 1; yield break; }
                var from = goal + Vector3.Transform(unit.Vehicle.Mount.TurretPivotOffset + unit.Vehicle.Mount.GunPivotOffset, unit.Vehicle.Mount.HullRotation); if (!Visible(session, slot, from, best.Target)) { slot.Next = wave.simulation.SimulationTime + 3; yield break; }
                if (unit.HoldPosition && unit.Vehicle.Target != null && unit.Vehicle.Target.EntityId == best.Target.Id) yield break;
                if (unit.HoldPosition && unit.Vehicle.Target != null && slot.CurrentClass < GroundTargetClass.Car) { var existing = new GroundAttackTarget { Id = unit.Vehicle.Target.EntityId, Class = slot.CurrentClass, Position = unit.Vehicle.Target.Position }; if (bestScore <= CombatScore(unit.Vehicle, existing, wave.simulation.SimulationTime) + 20) yield break; }
                if (state.Active && state.TargetId == best.Target.Id && now - state.LastProgress < 15 && (GroundRaidRuntime.State(unit) == null || !GroundRaidRuntime.State(unit).AttackBlocked)) yield break;
                float commitRange = GroundWeaponEligibility.ApproachRange(slot.Range, unit, best.Target);
                if (Math.Abs(slot.Range - requestedRange) > .001f || !PhysicsNumbers.Finite(commitRange) || commitRange <= 0 || Vector3.Distance(from, best.Target.Position) > commitRange * .9f)
                {
                    slot.Next = wave.simulation.SimulationTime + 1;
                    yield break;
                }
                // A replacement is still part of the same excursion, even if invalidation
                // temporarily set Active=false. Only restoration consumes the city fallback.
                if (state.PreviousRoute == null) { state.PreviousRoute = unit.Route; state.PreviousWaypoint = unit.Waypoint; }
                slot.RetryAfter = 0;
                state.Active = true; state.TargetId = best.Target.Id; state.Class = best.Target.Class; state.TargetPosition = best.Target.Position; state.Goal = goal; state.FiringRange = commitRange; state.Started = state.LastProgress = wave.simulation.SimulationTime; state.BestDistance = (float)IncrementalNavigation.Distance(current, goal); state.Plans++; slot.Restore = false; unit.Route = joined; unit.Waypoint = 1; unit.ShortcutWaypoint = -1; unit.StallSeconds = unit.RecoverySeconds = unit.RepathSeconds = 0; unit.Vehicle.Target = null; unit.Vehicle.Trigger = false; wave.SetHold(unit.Vehicle.Id, false); unit.MotionState = "Approaching " + best.Facts.Kind; var raid = GroundRaidRuntime.State(unit); if (raid != null) raid.AttackBlocked = false;
            }

        }
    }
}
