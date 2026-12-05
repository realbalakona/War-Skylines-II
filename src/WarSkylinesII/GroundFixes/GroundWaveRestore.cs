using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using static GroundInvasion.InvasionWaveController;

namespace GroundInvasion
{
    partial class InvasionWaveController
    {
        // Fix51 (rewrite plan item 7). Nested into InvasionWaveController by the patcher: captures a live wave into a
        // WaveRecord and puts a saved wave back. Restore is a separate commit, because the deployment commit insists
        // on a full fresh formation, while a saved wave may have lost vehicles and stands wherever the fight left it.
        internal static class GroundWaveRestore
        {
            // A saved route is kept only if it still ends at the city; any other route (an approach to a target that
            // is no longer tracked, a retreat leg) is replaced by a fresh search after loading.
            public const float RouteEndToObjective = 60f;
            public const float MaxHeightError = 3f;

            sealed class Preset
            {
                public GroundVehicle FirstVehicle;
                public double DeployHours, CityHours;
                public bool Arrived;
                public int Exited;
                public readonly Dictionary<GroundUnitMotion, Vector3> Spawns = new Dictionary<GroundUnitMotion, Vector3>();
            }

            public sealed class Outcome { public int Restored, Skipped, RoutesKept, RoutesRequested; public string Skips = ""; }

            static readonly ConditionalWeakTable<InvasionWaveController, Preset> Presets = new ConditionalWeakTable<InvasionWaveController, Preset>();
            public static int ClocksApplied;

            // Artillery batteries are staged around fixed firing posts that a load cannot rebuild; they are not saved.
            public static bool Saveable(InvasionWaveController wave)
            {
                if (wave == null || wave.State != InvasionWaveState.Active) return false;
                int live = 0;
                foreach (var unit in wave.units)
                {
                    if (GroundArtilleryStaging.Contains(unit.Vehicle)) return false;
                    if (unit.Outcome == GroundUnitOutcome.Moving && unit.Vehicle.Health > 0) live++;
                }
                return live > 0;
            }

            static float Clamp(float x, float lo, float hi) { return float.IsNaN(x) || float.IsInfinity(x) ? lo : Math.Max(lo, Math.Min(hi, x)); }

            public static WaveRecord Capture(InvasionWaveController wave, Func<GroundVehicle, int> model)
            {
                if (!Saveable(wave)) return null;
                var record = new WaveRecord { Objective = wave.objective, WaveAge = Clamp(wave.waveAge, 0, 1e7f) };
                var session = GroundRaidRuntime.Session(wave);
                if (session != null) { record.Retreating = session.Retreating; record.Exited = Math.Max(0, Math.Min(1000, session.Exited)); }
                var clock = GroundArrivalDriver.Clock(wave);
                if (clock != null && session != null && clock.FirstVehicle == session.FirstVehicle)
                {
                    record.DeployHours = Math.Max(0, Math.Min(1e6, clock.DeployHours));
                    record.CityHours = Math.Max(0, Math.Min(1e6, clock.CityHours));
                    record.Arrived = clock.Arrived;
                }
                foreach (var unit in wave.units)
                {
                    if (unit.Outcome != GroundUnitOutcome.Moving || unit.Vehicle.Health <= 0) continue;
                    if (record.Units.Count >= GroundWaveSave.MaxUnits) break;
                    var v = unit.Vehicle;
                    var u = new WaveUnitRecord
                    {
                        Armor = v.Armor,
                        Model = model == null ? -1 : Math.Max(-1, Math.Min(15, model(v))),
                        Position = v.Mount.HullPosition,
                        Yaw = (float)Math.IEEERemainder(unit.Yaw, Math.PI * 2),
                        Speed = Clamp(unit.Speed, 0, 100),
                        Health = Clamp(v.Health, 0.001f, 100),
                        Reload = Clamp(v.Weapon.ReloadRemaining, 0, 120),
                        MobilityDisabled = v.MobilityDisabled
                    };
                    var raid = GroundRaidRuntime.State(unit);
                    u.Spawn = raid != null ? raid.Spawn : v.Mount.HullPosition;
                    var armor = GroundArmorRuntime.State(v);
                    if (armor != null)
                    {
                        u.HasArmorState = true;
                        u.Hits = Math.Max(0, Math.Min(100000, armor.Hits));
                        u.RunningGear = Clamp(armor.RunningGear, 0, 100); u.Engine = Clamp(armor.Engine, 0, 100);
                        u.Fuel = Clamp(armor.Fuel, 0, 100); u.Ammunition = Clamp(armor.Ammunition, 0, 100);
                        u.FireRemaining = Clamp(armor.FireRemaining, 0, 120); u.FireAge = Clamp(armor.FireAge, 0, 1200);
                        u.FuelIgnited = armor.FuelIgnited; u.AmmoIgnited = armor.AmmoIgnited;
                    }
                    if (!record.Retreating && unit.Route != null && unit.Route.Count >= 2 &&
                        GridRoutePlanner.HorizontalDistance(unit.Route[unit.Route.Count - 1], wave.objective) <= Math.Max(RouteEndToObjective, wave.settings.ArrivalRadius + 20))
                    {
                        for (int i = Math.Max(1, Math.Min(unit.Waypoint, unit.Route.Count - 1)); i < unit.Route.Count; i++)
                        {
                            if (u.Route.Count >= GroundWaveSave.MaxRoutePoints) { u.Truncated = true; break; }
                            u.Route.Add(unit.Route[i]);
                        }
                    }
                    record.Units.Add(u);
                }
                return record.Units.Count == 0 ? null : record;
            }

            // Puts a saved wave back into a Ready controller. beforeCreate runs before each factory call (the native
            // side uses it to pick the saved model). Ids of vehicles handed out by the factory are added to `created`,
            // so the caller can remove their visuals if anything throws.
            public static Outcome Commit(InvasionWaveController wave, WaveRecord record, Action<WaveUnitRecord> beforeCreate, List<int> created)
            {
                var outcome = new Outcome();
                if (wave == null || record == null || created == null || wave.State != InvasionWaveState.Ready || record.Units.Count == 0) return outcome;
                string problem = GroundWaveSave.Problem(record);
                if (problem != null) throw new InvalidOperationException("Saved wave is invalid: " + problem);
                var settings = wave.settings;
                var preset = new Preset { DeployHours = record.DeployHours, CityHours = record.CityHours, Arrived = record.Arrived, Exited = record.Exited };
                var needRoute = new List<GroundUnitMotion>();
                wave.units.Clear();
                try
                {
                    foreach (var rec in record.Units)
                    {
                        var movement = rec.Armor == ArmorClass.Heavy ? settings.HeavyMovement : settings.LightMovement;
                        var ground = rec.Position - Vector3.UnitY * movement.RideHeight;
                        GroundTerrainSample sample;
                        if (!wave.terrainForRoutes.TrySample(ground, movement.Radius, out sample) || !PhysicsNumbers.Finite(sample.Height) || sample.IsWater || Math.Abs(sample.Height - ground.Y) > MaxHeightError)
                        { outcome.Skipped++; outcome.Skips += " " + rec.Armor + "@" + rec.Position; continue; }
                        while (wave.nextId > 0 && wave.simulation.FindVehicle(wave.nextId) != null) wave.nextId = wave.nextId == int.MaxValue ? 0 : wave.nextId + 1;
                        if (wave.nextId <= 0) throw new InvalidOperationException("Vehicle identity space exhausted");
                        int id = wave.nextId; wave.nextId = id == int.MaxValue ? 0 : id + 1;
                        created.Add(id);
                        if (beforeCreate != null) beforeCreate(rec);
                        var vehicle = wave.factory(id, rec.Armor);
                        if (vehicle == null || vehicle.Id != id || vehicle.Armor != rec.Armor) throw new InvalidOperationException("Incompatible vehicle factory");
                        bool keepRoute = rec.Route.Count > 0 && !rec.Truncated && !record.Retreating;
                        var route = new List<Vector3>(rec.Route.Count + 1) { rec.Position };
                        if (keepRoute) route.AddRange(rec.Route); else route.Add(rec.Position);
                        var unit = new GroundUnitMotion { Vehicle = vehicle, Movement = movement, Route = route, Waypoint = 1, Outcome = GroundUnitOutcome.Moving };
                        unit.Yaw = rec.Yaw;
                        vehicle.Mount.HullPosition = rec.Position;
                        vehicle.Mount.HullRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, rec.Yaw);
                        unit.Speed = keepRoute && !rec.MobilityDisabled ? Math.Min(rec.Speed, movement.Speed) : 0f;
                        vehicle.Mount.HullVelocity = new Vector3((float)Math.Sin(rec.Yaw), 0, (float)Math.Cos(rec.Yaw)) * unit.Speed;
                        unit.ProgressPosition = rec.Position;
                        vehicle.RestoreCondition(rec.Health, rec.MobilityDisabled);
                        vehicle.Weapon.RestoreReload(rec.Reload);
                        var armor = rec.HasArmorState ? GroundArmorRuntime.State(vehicle) : null;
                        if (armor != null)
                        {
                            armor.Hits = rec.Hits; armor.RunningGear = rec.RunningGear; armor.Engine = rec.Engine; armor.Fuel = rec.Fuel; armor.Ammunition = rec.Ammunition;
                            armor.FireRemaining = rec.FireRemaining; armor.FireAge = rec.FireAge; armor.FuelIgnited = rec.FuelIgnited; armor.AmmoIgnited = rec.AmmoIgnited;
                        }
                        wave.simulation.AddVehicle(vehicle);
                        wave.units.Add(unit);
                        preset.Spawns[unit] = rec.Spawn;
                        if (keepRoute) outcome.RoutesKept++;
                        else if (record.Retreating) unit.MotionState = "Resuming retreat";
                        else if (!rec.MobilityDisabled) needRoute.Add(unit);
                    }
                    if (wave.units.Count == 0) return outcome;
                    wave.objective = record.Objective;
                    wave.waveAge = record.WaveAge;
                    wave.State = InvasionWaveState.Active;
                    preset.FirstVehicle = wave.units[0].Vehicle;
                    Presets.Remove(wave);
                    Presets.Add(wave, preset);
                    foreach (var unit in wave.units) InvasionWaveController.GroundSpawnEventBridge.Raise(wave, unit.Vehicle);
                }
                catch
                {
                    foreach (int id in created) wave.simulation.RemoveVehicle(id);
                    wave.units.Clear();
                    wave.State = InvasionWaveState.Ready;
                    Presets.Remove(wave);
                    throw;
                }
                outcome.Restored = wave.units.Count;
                foreach (var unit in needRoute)
                {
                    unit.MotionState = "Planning route after load";
                    if (GroundMotionDriver.RequestRoute(wave, unit, unit.Vehicle.Mount.HullPosition, GroundRaidRuntime.Goal(wave.objective, unit), null, u => { u.StallSeconds = 0; u.Repaths = 0; u.RecoverySeconds = 0; })) outcome.RoutesRequested++;
                }
                return outcome;
            }

            // Called from the Fix46 raid clock when the raid session first sees a wave. For a restored wave it puts back
            // the saved deployment and city clocks (so a retreat that was due resumes), the withdrawn count, and each
            // vehicle's original spawn point, which the retreat uses to pick its exit.
            public static void ApplyClock(InvasionWaveController wave, GroundRaidSession session, GroundArrivalDriver.RaidClock clock)
            {
                Preset preset;
                if (wave == null || session == null || clock == null || !Presets.TryGetValue(wave, out preset)) return;
                Presets.Remove(wave);
                if (preset.FirstVehicle == null || preset.FirstVehicle != session.FirstVehicle) return;
                clock.DeployHours = preset.DeployHours;
                clock.CityHours = preset.CityHours;
                clock.Arrived = preset.Arrived;
                session.Exited = preset.Exited;
                foreach (var raid in session.Units)
                {
                    Vector3 spawn;
                    if (raid != null && raid.Unit != null && preset.Spawns.TryGetValue(raid.Unit, out spawn)) raid.Spawn = spawn;
                }
                ClocksApplied++;
            }

            public static bool HasPreset(InvasionWaveController wave) { Preset p; return wave != null && Presets.TryGetValue(wave, out p); }
        }
    }
}
