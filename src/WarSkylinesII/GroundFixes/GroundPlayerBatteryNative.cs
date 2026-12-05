using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using Host = WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using static GroundInvasion.InvasionWaveController;

namespace GroundInvasion
{
    // Fix55: pure target choice for a player howitzer (tested offline). Enemy howitzers first, then the nearest.
    // Fix55d: moving targets are engaged too; the gun aims where the target will be when the shell lands (Lead).
    public static class GroundBatteryTargeting
    {
        public const float BatteryRange = 3600f, MinimumRange = GroundArtilleryWeapons.MinimumEngagementRange, MaximumTargetSpeed = 25f, ReaimDistance = 15f;
        public const double ResupplySeconds = 15;

        public sealed class Candidate { public int Id; public Vector3 Position, Velocity; public bool Howitzer; }

        public static Candidate Choose(Vector3 origin, IList<Candidate> candidates, int current)
        {
            Candidate best = null; double bestScore = double.MinValue;
            foreach (var c in candidates)
            {
                double d = IncrementalNavigation.Distance(origin, c.Position);
                if (d < MinimumRange || d > BatteryRange || c.Velocity.Length() > MaximumTargetSpeed) continue;
                // Stationary targets are easier to hit: prefer them a little over equally near moving ones.
                double score = (c.Howitzer ? 1000 : 0) - d * .05 - c.Velocity.Length() * 4 + (c.Id == current ? 40 : 0);
                if (score > bestScore || score == bestScore && best != null && c.Id < best.Id) { best = c; bestScore = score; }
            }
            return best;
        }

        // Fix55d: where to aim at a moving target: its position after the shell's flight time (55 degree arc,
        // the same arc Charge uses), refined twice. A stationary target is aimed at directly.
        public static Vector3 Lead(Vector3 origin, Vector3 position, Vector3 velocity, Vector3 gravity)
        {
            var point = position;
            if (velocity.LengthSquared() < .01f) return point;
            for (int i = 0; i < 3; i++)
            {
                double t = FlightTime(origin, point, gravity);
                if (t <= 0) return position;
                var flat = new Vector3(velocity.X, 0, velocity.Z);
                point = position + flat * (float)t;
            }
            return point;
        }

        public static double FlightTime(Vector3 origin, Vector3 target, Vector3 gravity)
        {
            double d = IncrementalNavigation.Distance(origin, target), dy = target.Y - origin.Y, g = -gravity.Y, a = 55 * Math.PI / 180, den = 2 * Math.Cos(a) * Math.Cos(a) * (d * Math.Tan(a) - dy);
            if (d < 1 || g <= 0 || den <= 0) return 0;
            double speed = Math.Sqrt(g * d * d / den);
            return d / (speed * Math.Cos(a));
        }

        // Fix55d: a fire mission (the player clicked an enemy circle with the battery selected). Members of that
        // formation within range come first, moving or not; when none is in range the automatic choice applies.
        public static Candidate ChooseForced(Vector3 origin, IList<Candidate> candidates, int current, ICollection<int> forced)
        {
            if (forced != null && forced.Count > 0)
            {
                Candidate best = null; double bestScore = double.MinValue;
                foreach (var c in candidates)
                {
                    if (!forced.Contains(c.Id)) continue;
                    double d = IncrementalNavigation.Distance(origin, c.Position);
                    if (d < MinimumRange || d > BatteryRange) continue;
                    double score = (c.Howitzer ? 1000 : 0) - d * .05 - c.Velocity.Length() * 20 + (c.Id == current ? 40 : 0);
                    if (score > bestScore || score == bestScore && best != null && c.Id < best.Id) { best = c; bestScore = score; }
                }
                if (best != null) return best;
            }
            return Choose(origin, candidates, current);
        }
    }
}

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
        static partial class GroundTargetNativeDriver
        {
            // Fix55: drives the player's howitzers. Runs in the defender step (main thread) instead of the
            // anti-tank director: picks a target, charges the shell for the range, and authorizes one shot at a time
            // once the gun is laid (the same authorization the enemy batteries use, so shells, effects and damage
            // are the existing ones).
            internal static class GroundPlayerBatteryNative
            {
                sealed class Gun
                {
                    public int TargetId;
                    public Vector3 TargetPoint;
                    public double NextShot, LastFired, NextResupply;
                    public string Status = "Battery: no enemy in range";
                    public readonly TargetKinematics Aim = new TargetKinematics();
                    public int MaxAmmunition, Fired;
                }

                static readonly ConditionalWeakTable<GroundVehicle, Gun> Guns = new ConditionalWeakTable<GroundVehicle, Gun>();
                static readonly List<GroundBatteryTargeting.Candidate> Candidates = new List<GroundBatteryTargeting.Candidate>();
                static readonly HashSet<int> Forced = new HashSet<int>();
                static double nextTrace;

                public static bool Is(Host h, GroundVehicle v)
                {
                    GroundInvasion.Unity.GroundVehicleVisual visual;
                    return v.Team == GroundTeam.Defender && h.visuals.TryGetValue(v.Id, out visual) && GroundPlayerArmorCatalog.IsArtilleryModel(visual.ModelName) && GroundArtilleryWeapons.State(v) != null;
                }

                public static string Status(GroundVehicle v)
                {
                    Gun g;
                    if (!Guns.TryGetValue(v, out g)) return "Battery: ready";
                    var a = GroundArtilleryWeapons.State(v);
                    return g.Status + (a == null ? "" : " · " + a.Ammunition + " rounds");
                }

                public static void Update(Host h, GroundSimulation sim, IList<GroundVehicle> defenses, IReadOnlyList<GroundUnitMotion> attackers)
                {
                    Candidates.Clear();
                    if (attackers != null)
                        foreach (var u in attackers)
                            if (u.Outcome == GroundUnitOutcome.Moving && u.Vehicle.Health > 0 && u.Vehicle.Team == GroundTeam.Invader)
                                Candidates.Add(new GroundBatteryTargeting.Candidate { Id = u.Vehicle.Id, Position = u.Vehicle.Mount.HullPosition + Vector3.UnitY, Velocity = u.Vehicle.Mount.HullVelocity, Howitzer = GroundArtilleryStaging.GetRole(u.Vehicle) == "howitzer" });
                    double now = sim.SimulationTime;
                    var commands = GroundCommandsNative.Current(h);
                    // Fix55d: diagnostics every 15 s while there is an enemy (why a battery is or is not firing).
                    if (Candidates.Count > 0 && (now >= nextTrace || now < nextTrace - 60))
                    {
                        nextTrace = now + 15;
                        var b = new System.Text.StringBuilder("PLAYER BATTERY STATUS: enemies=").Append(Candidates.Count);
                        foreach (var v in defenses)
                        {
                            if (v.Health <= 0 || !Is(h, v)) continue;
                            Gun gun; Guns.TryGetValue(v, out gun); var st = GroundArtilleryWeapons.State(v);
                            b.Append(" | #").Append(v.Id).Append(' ').Append(gun == null ? "new" : gun.Status).Append(" ammo=").Append(st.Ammunition).Append(" fired=").Append(gun == null ? 0 : gun.Fired);
                            if (v.Frame != null) b.Append(" aligned=").Append(v.Frame.AimAligned).Append(" solution=").Append(v.Frame.HasBallisticSolution).Append(" inRange=").Append(v.Frame.TargetInRange);
                        }
                        WarSkylinesII.WarLog.Info(b.ToString());
                    }
                    foreach (var v in defenses)
                    {
                        if (v.Health <= 0 || !Is(h, v)) continue;
                        var a = GroundArtilleryWeapons.State(v);
                        var g = Guns.GetValue(v, _ => new Gun { MaxAmmunition = a.Ammunition, NextResupply = now + GroundBatteryTargeting.ResupplySeconds });
                        // Fix55d: a howitzer under a move order drives (direct drive moves it) and holds fire.
                        if (commands != null && commands.Order(v.Id) != null)
                        {
                            g.TargetId = 0; v.Target = null; v.Trigger = false; a.AuthorizedUntil = 0;
                            g.Status = "Battery: moving";
                            continue;
                        }
                        v.Mount.HullVelocity = Vector3.Zero;
                        Forced.Clear();
                        long mission = commands == null ? 0 : commands.FireMission(v.Id);
                        var circle = mission == 0 ? null : commands.Find(mission);
                        if (circle != null) foreach (int id in circle.Members) Forced.Add(id);
                        // Ammunition trickles back while the gun is not firing.
                        if (a.Ammunition < g.MaxAmmunition && now - g.LastFired > GroundBatteryTargeting.ResupplySeconds && now >= g.NextResupply)
                        { a.Ammunition++; g.NextResupply = now + GroundBatteryTargeting.ResupplySeconds; }
                        Vector3 origin = v.Frame != null ? v.Frame.MuzzleWorldPosition : v.Mount.HullPosition + Vector3.UnitY * 2;
                        var pick = a.Ammunition > 0 ? GroundBatteryTargeting.ChooseForced(origin, Candidates, g.TargetId, Forced) : null;
                        if (pick == null)
                        {
                            g.TargetId = 0; v.Target = null; v.Trigger = false; a.AuthorizedUntil = 0;
                            g.Status = a.Ammunition <= 0 ? "Battery: resupplying" : Candidates.Count == 0 ? "Battery: no enemy" : "Battery: no stationary enemy within 3.6 km";
                            continue;
                        }
                        // Fix55d: lead a moving target; re-lay only when the aim point has moved ReaimDistance (so the gun can settle and fire).
                        var aimPoint = GroundBatteryTargeting.Lead(origin, pick.Position, pick.Velocity, sim.Gravity);
                        if (pick.Id != g.TargetId || Vector3.DistanceSquared(aimPoint, g.TargetPoint) > GroundBatteryTargeting.ReaimDistance * GroundBatteryTargeting.ReaimDistance)
                        {
                            if (!GroundArtilleryWeapons.Charge(v.Definition, origin, aimPoint, sim.Gravity))
                            {
                                g.TargetId = 0; v.Target = null; v.Trigger = false;
                                g.Status = "Battery: target out of reach";
                                continue;
                            }
                            g.TargetId = pick.Id; g.TargetPoint = aimPoint; a.AuthorizedUntil = 0;
                        }
                        g.Aim.EntityId = pick.Id;
                        g.Aim.Position = g.TargetPoint;
                        g.Aim.Velocity = Vector3.Zero;
                        v.Target = g.Aim;
                        bool laid = v.Frame != null && v.Frame.AimAligned;
                        if (laid && now >= g.NextShot && !(a.AuthorizedTarget == pick.Id && now < a.AuthorizedUntil))
                        {
                            a.AuthorizedTarget = pick.Id;
                            a.AuthorizedMuzzle = v.Frame.MuzzleWorldPosition;
                            a.AuthorizedPoint = g.TargetPoint;
                            a.AuthorizedAt = now;
                            a.AuthorizedUntil = now + .4;
                            g.NextShot = now + .5;
                        }
                        v.Trigger = GroundArtilleryWeapons.MayFire(v, sim);
                        if (v.Trigger) { g.LastFired = now; g.Fired++; }
                        g.Status = (Forced.Contains(pick.Id) ? "Battery: fire mission on enemy #" + pick.Id + (laid ? "" : " (laying the gun)") : null) ?? (pick.Howitzer ?"Battery: counter-battery fire on enemy howitzer #" : "Battery: firing on enemy #") + pick.Id + (laid ? "" : " (laying the gun)");
                    }
                }
            }
        }
    }
}
