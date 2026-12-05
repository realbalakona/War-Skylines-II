using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
    // Fix57 tactics for both sides, layered over the existing movement and targeting:
    // - gun dispersion that grows when the shooter moves, so tanks halt briefly to fire;
    // - tanks turn their front armor toward the enemy they are fighting;
    // - targets are chosen by threat (what can kill me, what can I kill), not only by distance;
    // - enemy waves in contact cover each other (one half fires from a halt while the other moves),
    //   carriers stay behind the tanks, and some units approach a target from its side;
    // - vehicles fire smoke when hit or when a guided missile is coming, which blocks sight and guidance;
    // - a vehicle that can no longer fight is abandoned after a while.
    public static class GroundTactics
    {
        public const float ContactRange = 1500f, HaltSeconds = 2.5f, HaltCooldown = 5f, BoundSeconds = 15f;
        public const float SmokeRadius = 15f, SmokeSeconds = 24f, SmokeDistance = 22f;
        // Fix59: one screen covers its neighbours; nobody else in the group fires grenades while it hangs there.
        public const float SmokeSpacing = 160f;
        public static bool SmokeEnabled = true; // tests can switch smoke off to check other behaviour

        sealed class VehicleTactics
        {
            public uint Rng;
            public double HaltUntil = -1, NextHalt;
            public int Smoke = 2;
            public double SmokeReady;
            public string Reason = "";
        }

        sealed class WaveTactics
        {
            public double Phase, NextContactCheck;
            public int Moving;
            public bool Contact;
        }

        public sealed class SmokeCloud
        {
            public Vector3 Center;
            public float Radius;
            public double Born, Until;
            public bool Shown;
            public GroundTeam Team;
        }

        sealed class SimTactics
        {
            public readonly List<SmokeCloud> Smoke = new List<SmokeCloud>();
        }

        static readonly ConditionalWeakTable<GroundVehicle, VehicleTactics> Vehicles = new ConditionalWeakTable<GroundVehicle, VehicleTactics>();
        static readonly ConditionalWeakTable<InvasionWaveController, WaveTactics> Waves = new ConditionalWeakTable<InvasionWaveController, WaveTactics>();
        static readonly ConditionalWeakTable<GroundSimulation, SimTactics> Sims = new ConditionalWeakTable<GroundSimulation, SimTactics>();
        static readonly ConditionalWeakTable<GroundVehicle, GroundSimulation> Owners = new ConditionalWeakTable<GroundVehicle, GroundSimulation>();

        // Smoke clouds waiting to be drawn (the presenter drains this each frame).
        public static readonly List<SmokeCloud> PendingSmoke = new List<SmokeCloud>();

        static VehicleTactics Of(GroundVehicle v)
        {
            return Vehicles.GetValue(v, x => new VehicleTactics { Rng = (uint)(x.Id * 0x9E3779B1u) ^ 0x85EBCA6Bu | 1u });
        }

        static float Uniform(VehicleTactics t)
        {
            t.Rng ^= t.Rng << 13; t.Rng ^= t.Rng >> 17; t.Rng ^= t.Rng << 5;
            return ((t.Rng & 0xFFFFFF) + .5f) / 16777216f;
        }

        static float Gaussian(VehicleTactics t)
        {
            double u1 = Uniform(t), u2 = Uniform(t);
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }

        // ------------------------------------------------------------------ gunnery

        // One standard deviation of the shot's angular error, in radians.
        public static float Sigma(GroundVehicle v, GroundWeaponKind kind, Vector3 targetVelocity)
        {
            float speed = v.Mount.HullVelocity.Length();
            float moving = Math.Min(1f, speed / 8f);
            float sigma;
            switch (kind)
            {
                case GroundWeaponKind.TankShell: sigma = .00025f + .0006f * moving; break;       // stabilized, but far better from a halt
                case GroundWeaponKind.LightShell: sigma = .0012f + .0025f * moving; break;      // low-velocity 100 mm
                case GroundWeaponKind.Autocannon25:
                case GroundWeaponKind.Autocannon30: sigma = .001f + .0015f * moving; break;
                case GroundWeaponKind.MachineGun: sigma = .002f + .002f * moving; break;
                default: return 0f;
            }
            // Lead on a crossing target is never perfect.
            sigma += .0003f * Math.Min(1f, targetVelocity.Length() / 10f);
            // Wounded gunner, commander on the gun, wrecked sight or turret drive.
            sigma /= Math.Max(.5f, GroundHullSystem.Efficiency(v) <= 0f ? 1f : GroundHullSystem.Efficiency(v));
            return sigma;
        }

        public static void Disperse(GroundVehicle v, ShotRequest shot, GroundShotRecord record)
        {
            if (v == null || shot == null || record == null) return;
            var velocity = DisperseVelocity(v, shot.Velocity, record.Kind, record.Target != null ? record.Target.Velocity : Vector3.Zero);
            if (velocity == shot.Velocity) return;
            shot.Velocity = velocity;
            shot.Direction = Vector3.Normalize(velocity - v.Mount.HullVelocity);
        }

        public static Vector3 DisperseVelocity(GroundVehicle v, Vector3 velocity, GroundWeaponKind kind, Vector3 targetVelocity)
        {
            float sigma = Sigma(v, kind, targetVelocity);
            if (sigma <= 0f) return velocity;
            Vector3 relative = velocity - v.Mount.HullVelocity;
            float speed = relative.Length();
            if (speed < 1e-3f) return velocity;
            Vector3 d = relative / speed;
            Vector3 up = Math.Abs(d.Y) < .95f ? Vector3.UnitY : Vector3.UnitX;
            Vector3 right = Vector3.Normalize(Vector3.Cross(up, d)), lift = Vector3.Cross(d, right);
            var t = Of(v);
            Vector3 nd = Vector3.Normalize(d + right * (Gaussian(t) * sigma) + lift * (Gaussian(t) * sigma));
            return v.Mount.HullVelocity + nd * speed;
        }

        // ------------------------------------------------------------------ threat

        static RoundClass BestRound(GroundVehicle v, out GroundWeaponKind kind, out string model)
        {
            var w = GroundWeaponRuntime.State(v);
            kind = w != null ? w.Profile.MainKind : GroundWeaponKind.TankShell;
            model = w != null ? w.Profile.Model : null;
            if (w != null && w.Profile.Missile != null && GroundHullSystem.CanFireMissile(v)) kind = GroundWeaponKind.GuidedMissile;
            return GroundHullSystem.Classify(kind, model);
        }

        // Rough "can this shooter kill that target from here".
        public static bool CanDefeat(GroundVehicle shooter, GroundVehicle target)
        {
            if (shooter == null || target == null || GroundArmorRuntime.State(target) == null) return true;
            GroundWeaponKind kind; string model;
            var round = BestRound(shooter, out kind, out model);
            float distance = Vector3.Distance(shooter.Mount.HullPosition, target.Mount.HullPosition);
            float pen = GroundHullSystem.Penetration(kind, model, distance);
            return pen >= GroundHullSystem.ArmorToward(target, shooter.Mount.HullPosition, round) * .9f;
        }

        // Multiplier on a defender's distance-based target cost: below 1 is more urgent.
        public static float TargetWeight(GroundVehicle shooter, GroundVehicle target)
        {
            if (shooter == null || target == null) return 1f;
            float w = 1f;
            if (target.Health > 0f && CanDefeat(target, shooter)) w *= .7f;          // it can kill me: deal with it first
            if (!CanDefeat(shooter, target)) w *= 2.2f;                                // I can't hurt it: leave it to others
            var tw = GroundWeaponRuntime.State(target);
            if (shooter.Armor == ArmorClass.Heavy && tw != null && (tw.Profile.MainKind == GroundWeaponKind.GuidedMissile || tw.Profile.Missile != null)) w *= .85f;
            if (!GroundHullSystem.CanFireMain(target) && !GroundHullSystem.CanFireMissile(target)) w *= 1.8f; // already silenced
            return w;
        }

        // Fix58: targeting asks for the same shooter and target pair every simulation step. The answer only
        // changes when someone is hit or moves a long way, so it is kept for half a second of simulation time.
        const double CacheSeconds = .5;

        sealed class PairCache
        {
            public readonly Dictionary<int, KeyValuePair<double, double>> Map = new Dictionary<int, KeyValuePair<double, double>>();
        }

        static readonly ConditionalWeakTable<GroundVehicle, PairCache> Weights = new ConditionalWeakTable<GroundVehicle, PairCache>();
        static readonly ConditionalWeakTable<GroundVehicle, PairCache> Threats = new ConditionalWeakTable<GroundVehicle, PairCache>();

        static bool Cached(ConditionalWeakTable<GroundVehicle, PairCache> table, GroundVehicle shooter, int targetId, double now, out double value, out PairCache cache)
        {
            cache = table.GetValue(shooter, _ => new PairCache());
            KeyValuePair<double, double> e;
            if (cache.Map.TryGetValue(targetId, out e) && now >= e.Key && now < e.Key + CacheSeconds) { value = e.Value; return true; }
            value = 0;
            return false;
        }

        static void Store(PairCache cache, int targetId, double now, double value)
        {
            if (cache.Map.Count > 512) cache.Map.Clear();
            cache.Map[targetId] = new KeyValuePair<double, double>(now, value);
        }

        public static float TargetWeight(GroundVehicle shooter, GroundVehicle target, double now)
        {
            if (shooter == null || target == null) return 1f;
            double value; PairCache cache;
            if (Cached(Weights, shooter, target.Id, now, out value, out cache)) return (float)value;
            float w = TargetWeight(shooter, target);
            Store(cache, target.Id, now, w);
            return w;
        }

        public static double ThreatScore(GroundVehicle shooter, GroundVehicle target, double now)
        {
            if (shooter == null || target == null) return 0;
            double value; PairCache cache;
            if (Cached(Threats, shooter, target.Id, now, out value, out cache)) return value;
            double s = ThreatScore(shooter, target);
            Store(cache, target.Id, now, s);
            return s;
        }

        // Bonus added to an attacker's utility for a vehicle target.
        public static double ThreatScore(GroundVehicle shooter, GroundVehicle target)
        {
            if (shooter == null || target == null || target.Health <= 0f) return 0;
            double s = 0;
            if (CanDefeat(target, shooter)) s += 35;
            if (!CanDefeat(shooter, target)) s -= 70;
            if (!GroundHullSystem.CanFireMain(target) && !GroundHullSystem.CanFireMissile(target)) s -= 40;
            return s;
        }

        // ------------------------------------------------------------------ enemy movement

        static bool Mobile(GroundUnitMotion u)
        {
            return u.Outcome == GroundUnitOutcome.Moving && u.Vehicle.Health > 0f && !u.Vehicle.MobilityDisabled && !GroundArtilleryStaging.Contains(u.Vehicle);
        }

        static bool Armed(GroundVehicle v)
        {
            return v.Health > 0f && GroundWeaponRuntime.State(v) != null;
        }

        static void Contact(InvasionWaveController wave, WaveTactics w, double now)
        {
            if (now < w.NextContactCheck) return;
            w.NextContactCheck = now + 1;
            w.Contact = false;
            foreach (var u in wave.Units)
            {
                if (!Mobile(u)) continue;
                if (u.Vehicle.Target != null && wave.Simulation.FindVehicle(u.Vehicle.Target.EntityId) != null) { w.Contact = true; return; }
            }
            foreach (var d in wave.Simulation.AllVehicles)
            {
                if (d.Team == GroundTeam.Invader || !Armed(d)) continue;
                foreach (var u in wave.Units)
                    if (Mobile(u) && Vector3.DistanceSquared(u.Vehicle.Mount.HullPosition, d.Mount.HullPosition) < ContactRange * ContactRange) { w.Contact = true; return; }
            }
        }

        // Why SpeedCap held the unit back (for its status text).
        public static string Reason(GroundVehicle v)
        {
            VehicleTactics t;
            return v != null && Vehicles.TryGetValue(v, out t) ? t.Reason : "";
        }

        public static bool Halted(GroundUnitMotion unit, double now)
        {
            VehicleTactics t;
            return Vehicles.TryGetValue(unit.Vehicle, out t) && now < t.HaltUntil;
        }

        // Highest speed the unit may drive at this tick (float.MaxValue = no limit).
        public static float SpeedCap(InvasionWaveController wave, GroundUnitMotion unit, float dt)
        {
            var v = unit.Vehicle;
            if (v.Team != GroundTeam.Invader || GroundArtilleryStaging.Contains(v)) return float.MaxValue;
            double now = wave.Simulation.SimulationTime;
            var t = Of(v);
            var w = Waves.GetValue(wave, _ => new WaveTactics());
            Contact(wave, w, now);
            t.Reason = "Firing from a halt";
            if (now < t.HaltUntil) return 0f;
            var weapon = GroundWeaponRuntime.State(v);
            var frame = v.Frame;
            // Short halt: a gun tank or BMP-3 stops for the shot when the gun is loaded and on target.
            if (weapon != null && (weapon.Profile.MainKind == GroundWeaponKind.TankShell || weapon.Profile.MainKind == GroundWeaponKind.LightShell)
                && v.Target != null && frame != null && frame.TargetInRange && frame.ReloadRemainingSeconds < 1f && now >= t.NextHalt && GroundHullSystem.CanFireMain(v))
            {
                t.HaltUntil = now + HaltSeconds;
                t.NextHalt = t.HaltUntil + HaltCooldown;
                return 0f;
            }
            t.Reason = "";
            if (!w.Contact) return float.MaxValue;
            t.Reason = "Covering";
            // Bounding: the two halves of the formation take turns; the covering half stops while it has a target.
            if (now - w.Phase > BoundSeconds) { w.Phase = now; w.Moving ^= 1; }
            int group = 0, index = 0;
            foreach (var u in wave.Units) { if (u == unit) { group = index & 1; break; } if (Mobile(u)) index++; }
            if (group != w.Moving && v.Target != null && frame != null && frame.TargetInRange) return 0f;
            // Carriers keep behind the tanks while in contact.
            if (v.Armor == ArmorClass.Light)
            {
                GroundVehicle threat = null; float threatDistance = float.MaxValue;
                foreach (var d in wave.Simulation.AllVehicles)
                {
                    if (d.Team == GroundTeam.Invader || !Armed(d)) continue;
                    float dd = Vector3.Distance(v.Mount.HullPosition, d.Mount.HullPosition);
                    if (dd < threatDistance) { threatDistance = dd; threat = d; }
                }
                if (threat != null && threatDistance < 1500f)
                {
                    float tank = float.MaxValue; bool anyTank = false;
                    foreach (var u in wave.Units)
                        if (Mobile(u) && u.Vehicle.Armor == ArmorClass.Heavy) { anyTank = true; tank = Math.Min(tank, Vector3.Distance(u.Vehicle.Mount.HullPosition, threat.Mount.HullPosition)); }
                    // Fix59: a carrier that finds itself ahead of the tanks (the lead tank was knocked out) waits for them.
                    if (anyTank && threatDistance < tank) { t.Reason = "Keeping behind the tanks"; return 0f; }
                    if (anyTank && threatDistance < tank + 40f) { t.Reason = "Keeping behind the tanks"; return unit.Movement.Speed * .35f; }
                }
            }
            t.Reason = "";
            return float.MaxValue;
        }

        // A stopped tank swings its hull so the thick front faces the enemy it is fighting.
        public static bool FaceThreat(GroundVehicle v, out float yaw)
        {
            yaw = 0f;
            if (v == null || v.Armor != ArmorClass.Heavy || v.Target == null || v.Health <= 0f || v.MobilityDisabled) return false;
            if (v.Mount.HullVelocity.LengthSquared() > .25f) return false;
            var to = v.Target.Position - v.Mount.HullPosition; to.Y = 0;
            if (to.LengthSquared() < 25f) return false;
            yaw = (float)Math.Atan2(to.X, to.Z);
            return true;
        }

        static float Wrap(float a)
        {
            while (a > Math.PI) a -= (float)(2 * Math.PI);
            while (a < -Math.PI) a += (float)(2 * Math.PI);
            return a;
        }

        static float HullYaw(GroundVehicle v)
        {
            var f = Vector3.Transform(Vector3.UnitZ, v.Mount.HullRotation);
            return (float)Math.Atan2(f.X, f.Z);
        }

        // Stationary defending tanks (player armor without an order) also angle toward their target.
        public static void FaceDefenders(IList<GroundVehicle> defenses, float dt)
        {
            if (defenses == null || dt <= 0f) return;
            foreach (var v in defenses)
            {
                float want;
                if (v.Team == GroundTeam.Invader || !FaceThreat(v, out want)) continue;
                float yaw = HullYaw(v), error = Wrap(want - yaw);
                if (Math.Abs(error) < .26f) continue; // within 15 degrees is good enough
                float step = 25f * (float)Math.PI / 180f * dt;
                yaw += Math.Max(-step, Math.Min(step, error));
                v.Mount.HullRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
            }
        }

        // Approach direction (from the target out to where the attacker should stand). Every third unit,
        // and carriers going after a vehicle, swing out to the target's side instead of meeting its front.
        public static Vector3 ApproachDirection(InvasionWaveController wave, GroundUnitMotion unit, int targetId, Vector3 direct, int attempt)
        {
            if (attempt != 0 || wave == null || unit == null) return direct;
            var target = wave.Simulation.FindVehicle(targetId);
            if (target == null || target.Health <= 0f) return direct;
            bool flanker = unit.Vehicle.Id % 3 == 0 || unit.Vehicle.Armor == ArmorClass.Light && target.Armor == ArmorClass.Heavy;
            if (!flanker) return direct;
            var forward = Vector3.Transform(Vector3.UnitZ, target.Mount.HullRotation); forward.Y = 0;
            if (forward.LengthSquared() < 1e-4f) return direct;
            forward = Vector3.Normalize(forward);
            var right = new Vector3(forward.Z, 0, -forward.X);
            var side = Vector3.Dot(direct, right) >= 0 ? right : -right;
            // 70 degrees off the target's nose, on the side the attacker is already on.
            var d = Vector3.Normalize(side * .94f + forward * .34f * (Vector3.Dot(direct, forward) >= 0 ? 1 : -1));
            return d;
        }

        // ------------------------------------------------------------------ smoke

        public static void Register(GroundSimulation sim, GroundVehicle v)
        {
            if (sim == null || v == null) return;
            GroundSimulation owner;
            if (Owners.TryGetValue(v, out owner)) { if (owner == sim) return; Owners.Remove(v); }
            Owners.Add(v, sim);
        }

        static bool HasLaunchers(GroundVehicle v)
        {
            var a = GroundArmorRuntime.State(v);
            if (a == null) return false;
            switch (a.Profile.Model)
            {
                case "T90A": case "M1A2Abrams": case "BMP3": case "M2A3Bradley": case "BTR82A": case "M1134ATGM": return true;
            }
            return false;
        }

        public static bool PopSmoke(GroundSimulation sim, GroundVehicle v, Vector3 threat)
        {
            if (sim == null || v == null || v.Health <= 0f || !HasLaunchers(v) || !SmokeEnabled) return false;
            var t = Of(v);
            double now = sim.SimulationTime;
            if (t.Smoke <= 0 || now < t.SmokeReady) return false;
            var s = Sims.GetOrCreateValue(sim);
            foreach (var c in s.Smoke)
                if (c.Team == v.Team && now < c.Until && Vector3.DistanceSquared(c.Center, v.Mount.HullPosition) < SmokeSpacing * SmokeSpacing) return false;
            var dir = threat - v.Mount.HullPosition; dir.Y = 0;
            if (dir.LengthSquared() < 1f) dir = Vector3.Transform(Vector3.UnitZ, v.Mount.HullRotation);
            dir = Vector3.Normalize(dir);
            t.Smoke--; t.SmokeReady = now + 20;
            var cloud = new SmokeCloud { Center = v.Mount.HullPosition + dir * SmokeDistance + Vector3.UnitY * 3f, Radius = SmokeRadius, Born = now, Until = now + SmokeSeconds, Team = v.Team };
            s.Smoke.Add(cloud);
            lock (PendingSmoke) { PendingSmoke.Add(cloud); if (PendingSmoke.Count > 64) PendingSmoke.RemoveAt(0); }
            return true;
        }

        // Called when a round hits. Fix59: crews do not screen at every hit. Bullets, splinters and cannon rounds
        // bouncing off a tank are ignored; a crew whose armour was holed is likely to screen, one whose armour stopped
        // a tank round or missile sometimes does, and a glancing hit rarely makes anyone reach for the grenades.
        public static void OnHit(GroundVehicle v, Vector3 from, GroundWeaponKind kind, GroundArmorResult result)
        {
            GroundSimulation sim;
            if (v == null || result == null || !Owners.TryGetValue(v, out sim)) return;
            float chance = SmokeChance(v, kind, result.Outcome);
            if (chance <= 0f || Uniform(Of(v)) >= chance) return;
            PopSmoke(sim, v, from);
        }

        public static float SmokeChance(GroundVehicle v, GroundWeaponKind kind, GroundDamageOutcome outcome)
        {
            if (v == null) return 0f;
            bool heavy = v.Armor == ArmorClass.Heavy;
            bool cannon = kind == GroundWeaponKind.Autocannon25 || kind == GroundWeaponKind.Autocannon30;
            bool bigRound = kind == GroundWeaponKind.TankShell || kind == GroundWeaponKind.GuidedMissile;
            if (kind == GroundWeaponKind.MachineGun || kind == GroundWeaponKind.ArtilleryShell || kind == GroundArtilleryWeapons.Shell) return 0f; // smoke does not help against artillery
            if (cannon && heavy) return 0f;
            switch (outcome)
            {
                case GroundDamageOutcome.Penetrated:
                case GroundDamageOutcome.MobilityKill:
                case GroundDamageOutcome.FuelFire:
                case GroundDamageOutcome.AmmunitionFire:
                    return .6f;
                case GroundDamageOutcome.Stopped:
                    return bigRound ? .3f : cannon ? .12f : .05f;
                case GroundDamageOutcome.Ricochet:
                    return bigRound ? .1f : 0f;
                default:
                    return 0f;
            }
        }

        public static bool Obscured(GroundSimulation sim, Vector3 a, Vector3 b)
        {
            SimTactics s;
            if (sim == null || !Sims.TryGetValue(sim, out s) || s.Smoke.Count == 0) return false;
            double now = sim.SimulationTime;
            for (int i = s.Smoke.Count - 1; i >= 0; i--)
            {
                var c = s.Smoke[i];
                if (now > c.Until) { s.Smoke.RemoveAt(i); continue; }
                if (now < c.Born + 1.5) continue; // the screen takes a moment to build
                // Segment-sphere distance test.
                Vector3 ab = b - a; float len2 = ab.LengthSquared();
                float k = len2 < 1e-6f ? 0f : Math.Max(0f, Math.Min(1f, Vector3.Dot(c.Center - a, ab) / len2));
                if (Vector3.DistanceSquared(a + ab * k, c.Center) < c.Radius * c.Radius) return true;
            }
            return false;
        }

        // Only a vehicle with a missile warning system knows a guided missile is on its way before it hits:
        // the T-90A's Shtora sensors pick up the launcher's beam and fire the grenades on their own. The other
        // crews have no such sensors, so they screen themselves only after they have been hit (OnHit).
        public static bool HasMissileWarning(GroundVehicle v)
        {
            var a = GroundArmorRuntime.State(v);
            return a != null && a.Profile.Model == "T90A";
        }

        // Once per simulation step: warn vehicles a guided missile is flying at.
        public static void Step(GroundSimulation sim, IEnumerable<KeyValuePair<int, Vector3>> guidedTargets)
        {
            foreach (var g in guidedTargets)
            {
                var v = sim.FindVehicle(g.Key);
                if (v == null || v.Health <= 0f || !HasMissileWarning(v)) continue;
                Register(sim, v);
                if (Vector3.DistanceSquared(v.Mount.HullPosition, g.Value) < 2500f * 2500f) PopSmoke(sim, v, g.Value);
            }
        }

        // ------------------------------------------------------------------ morale

        // An enemy vehicle that can neither shoot nor be repaired is left by its crew after a while.
        public static bool ShouldAbandon(GroundVehicle v, float silencedSeconds)
        {
            return v != null && v.Team == GroundTeam.Invader && silencedSeconds > 20f;
        }
    }
}
