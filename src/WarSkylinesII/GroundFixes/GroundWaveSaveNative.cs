using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using Host = WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using WarSkylinesII.Navigation;
using static GroundInvasion.InvasionWaveController;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
        // Fix51 (rewrite plan item 7). Nested into GroundInvasionSystem by the patcher; main thread only.
        //  - Capture (start of every Tick): refreshes the wave section written by the next save, every 0.5 s.
        //  - SessionStarted (end of InitializeSession): claims the wave decoded by the load that created this city.
        //  - TryRestore (start of every OnUpdate): once the city, defenses and terrain are ready, puts the wave back.
        //  - Reset (start of ResetBattle and ResetSession): forgets the live and the claimed wave.
        internal static class GroundWaveSaveNative
        {
            public const double CaptureSeconds = .5;
            // A wave decoded more than this long before the city session starts belongs to an older load.
            public const double PendingMaxAgeSeconds = 1800;

            sealed class Claim { public Unity.Entities.Entity City; public WaveRecord Record; public byte[] Bytes; }
            sealed class CaptureClock { public long Next; public bool Failed; }
            static readonly ConditionalWeakTable<Host, Claim> Claims = new ConditionalWeakTable<Host, Claim>();
            static readonly ConditionalWeakTable<Host, CaptureClock> Clocks = new ConditionalWeakTable<Host, CaptureClock>();

            public static bool Claimed(Host host) { Claim c; return host != null && Claims.TryGetValue(host, out c); }

            static int ModelIndex(Host host, GroundVehicle v)
            {
                GroundInvasion.Unity.GroundVehicleVisual visual;
                if (v == null || !host.visuals.TryGetValue(v.Id, out visual) || visual == null) return -1;
                var models = v.Armor == ArmorClass.Heavy ? Host.HeavyModels : Host.LightModels;
                int exact = Array.IndexOf(models, visual.ModelName);
                if (exact >= 0) return exact;
                // A model package may name the model slightly differently from its folder ("T-90A" for T90A).
                string name = Plain(visual.ModelName);
                for (int i = 0; i < models.Length; i++) if (Plain(models[i]) == name) return i;
                return -1;
            }

            static string Plain(string s)
            {
                if (string.IsNullOrEmpty(s)) return "";
                var chars = new System.Text.StringBuilder(s.Length);
                foreach (char c in s) if (char.IsLetterOrDigit(c)) chars.Append(char.ToUpperInvariant(c));
                return chars.ToString();
            }

            public static void Reset(Host host)
            {
                GroundWaveSave.Current = null;
                Claims.Remove(host);
            }

            public static void SessionStarted(Host host)
            {
                Claims.Remove(host);
                byte[] bytes;
                var record = GroundWaveSave.TakePending(PendingMaxAgeSeconds, out bytes);
                string error = GroundWaveSave.LastError;
                if (!string.IsNullOrEmpty(error)) { GroundWaveSave.LastError = ""; WarLog.Warn("GROUND WAVE SAVE: " + error); }
                if (record == null || bytes == null) return;
                Claims.Add(host, new Claim { City = host.sessionCity, Record = record, Bytes = bytes });
                // Until the wave is back on the map, a new save keeps writing the loaded section, so it is not lost.
                GroundWaveSave.Current = bytes;
                WarLog.Info("GROUND WAVE SAVE: found saved wave " + record.WaveNumber + " with " + record.Units.Count + " vehicles; it resumes once the city is ready.");
            }

            static void Drop(Host host, string why)
            {
                Claims.Remove(host);
                GroundWaveSave.Current = null;
                WarLog.Warn("GROUND WAVE SAVE: saved wave dropped: " + why);
            }

            public static void TryRestore(Host host)
            {
                Claim claim;
                if (host == null || !Claims.TryGetValue(host, out claim)) return;
                if (host.sessionCity != claim.City) { Drop(host, "a different city is loaded"); return; }
                if (!host.CityReady || host.waves == null || host.environment == null || host.presenter == null || !host.assetsReady) return;
                if (host.searching || host.startRequested || host.waves.State != InvasionWaveState.Ready) { Drop(host, "a new wave was started before the saved one was back"); return; }
                if (!host.environment.BeginFrame()) return;
                var created = new List<int>();
                GroundWaveRestore.Outcome outcome;
                try
                {
                    outcome = GroundWaveRestore.Commit(host.waves, claim.Record, rec =>
                    {
                        if (rec.Model < 0) return;
                        if (rec.Armor == ArmorClass.Heavy) host.heavySlot = rec.Model; else host.lightSlot = rec.Model;
                    }, created);
                }
                catch (Exception error)
                {
                    foreach (int id in created) host.RemoveVisual(id);
                    Claims.Remove(host);
                    GroundWaveSave.Current = null;
                    host.message = "The saved ground wave could not be restored: " + error.GetBaseException().Message;
                    WarLog.Error("GROUND WAVE SAVE RESTORE FAILED: " + error);
                    return;
                }
                finally { host.environment.EndFrame(); }
                Claims.Remove(host);
                if (outcome.Restored == 0)
                {
                    GroundWaveSave.Current = null;
                    host.message = "The saved ground wave no longer fits this map and was dropped.";
                    WarLog.Warn("GROUND WAVE SAVE: no saved vehicle could be placed:" + outcome.Skips);
                    return;
                }
                host.waveNumber = Math.Max(host.waveNumber, claim.Record.WaveNumber);
                host.targetCountdown = 0;
                host.message = "Wave " + host.waveNumber + " resumed from the save: " + outcome.Restored + " vehicle" + (outcome.Restored == 1 ? "" : "s") + (claim.Record.Retreating ? ", withdrawing." : ".");
                WarLog.Info("GROUND WAVE SAVE: restored wave " + host.waveNumber + " vehicles=" + outcome.Restored + " skipped=" + outcome.Skipped + " routesKept=" + outcome.RoutesKept + " routeSearches=" + outcome.RoutesRequested + " deployHours=" + claim.Record.DeployHours.ToString("F2") + " cityHours=" + claim.Record.CityHours.ToString("F2") + " retreating=" + claim.Record.Retreating + (outcome.Skipped > 0 ? " skippedAt:" + outcome.Skips : ""));
            }

            public static void Capture(Host host, float dt)
            {
                if (host == null || Claimed(host)) return;
                var wave = host.waves;
                if (wave == null || wave.State != InvasionWaveState.Active) { GroundWaveSave.Current = null; return; }
                var clock = Clocks.GetOrCreateValue(host);
                long now = Stopwatch.GetTimestamp();
                if (now < clock.Next && GroundWaveSave.Current != null) return;
                clock.Next = now + (long)(Stopwatch.Frequency * CaptureSeconds);
                try
                {
                    var record = GroundWaveRestore.Capture(wave, v => ModelIndex(host, v));
                    if (record != null) record.WaveNumber = Math.Max(0, host.waveNumber);
                    GroundWaveSave.Current = record == null ? null : GroundWaveSave.Write(record);
                    clock.Failed = false;
                }
                catch (Exception error)
                {
                    // Saving the wave must never stop the battle; the save simply carries no wave.
                    GroundWaveSave.Current = null;
                    if (!clock.Failed) WarLog.Warn("GROUND WAVE SAVE: capture failed: " + error.GetBaseException().Message);
                    clock.Failed = true;
                }
            }
        }
    }
}
