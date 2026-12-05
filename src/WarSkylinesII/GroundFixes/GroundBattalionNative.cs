using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using Unity.Entities;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.UI;
using Host = WarSkylinesII.GroundIntegration.GroundInvasionSystem;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
        // Fix54: one purchase places a whole battalion (2 tanks + 3 carriers) and records it as a command group.
        // Main thread only. Units are ordinary player armor: same save records, weapons, armor and orders.
        internal static class GroundBattalionNative
        {
            sealed class Gate { public bool Busy; }
            static readonly ConditionalWeakTable<Host, Gate> Gates = new ConditionalWeakTable<Host, Gate>();

            static int Mask(Host h)
            {
                if (h.sessionCity == Entity.Null || !h.EntityManager.Exists(h.sessionCity) || !h.EntityManager.HasComponent<WarSavePreferences>(h.sessionCity)) return 0;
                return h.EntityManager.GetComponentData<WarSavePreferences>(h.sessionCity).AcquisitionMask;
            }

            static int Alive(Host h)
            {
                int n = 0;
                foreach (var v in h.antiTanks) if (v.Health > 0) n++;
                return n;
            }

            public static bool CanDeploy(Host h, int kind, out string reason)
            {
                var e = GroundBattalionCatalog.Get(kind);
                reason = "";
                if (e == null || !h.CityReady) { reason = "Ground defenses are not ready for this city."; return false; }
                foreach (var m in e.Members)
                    if (!GroundOptimizationDriver.FileExists(Path.Combine(h.assetRoot ?? "", m.Model, "model.json")))
                    { reason = "Ground-unit model package is missing (" + m.Model + ")."; return false; }
                long funds = 0; bool unlimited = false;
                WarState state; WarEconomyState economy;
                if (!WarEconomyService.TryGet(h.EntityManager, out state, out economy)) { reason = "Military budget is not ready."; return false; }
                funds = state.MilitaryFunds; unlimited = economy.Mode == WarEconomyMode.Unlimited;
                return GroundBattalionCatalog.Allowed(e, Mask(h), Alive(h), funds, unlimited, out reason);
            }

            static float ToolYaw(Host h)
            {
                var tool = h.World.GetExistingSystemManaged<GroundDefensePlacementTool>();
                return tool == null ? 0 : tool.Yaw;
            }

            static float Yaw(Quaternion q)
            {
                var f = Vector3.Transform(Vector3.UnitZ, q);
                return (float)(Math.Atan2(f.X, f.Z) * 180 / Math.PI);
            }

            // One slot site: the same rules as a single armored placement, plus spacing from every other unit.
            static bool SiteOk(Host h, Vector3 p, float radius, List<Vector3> taken, List<float> takenRadius, out float height, out string reason)
            {
                height = p.Y; reason = "";
                GroundTerrainSample sample;
                if (!h.environment.TrySample(p, radius, out sample)) { reason = "Point at clear ground inside the map."; return false; }
                if (sample.IsWater || sample.IsBuilding || sample.SlopeDegrees > 15f) { reason = "Not enough clear, level ground for every vehicle."; return false; }
                float rh; Vector3 rn;
                if (h.environment.Roads.TrySurface(p, 0f, out rh, out rn)) { reason = "Keep the vehicles beside roads, not on traffic lanes."; return false; }
                if (h.waves != null)
                    foreach (var u in h.waves.Units)
                        if (u.Outcome == GroundUnitOutcome.Moving && Distance2(p, u.Vehicle.Mount.HullPosition) < radius + 6f)
                        { reason = "An invasion vehicle occupies this location."; return false; }
                foreach (var v in h.antiTanks)
                {
                    if (v.Health <= 0) continue;
                    if (Distance2(p, v.Mount.HullPosition) < radius + 6f) { reason = "Too close to another ground unit."; return false; }
                }
                for (int i = 0; i < taken.Count; i++)
                    if (Distance2(p, taken[i]) < radius + takenRadius[i] + 1.5f) { reason = "Not enough room for every vehicle."; return false; }
                height = sample.Height;
                return true;
            }

            static float Distance2(Vector3 a, Vector3 b) { var d = a - b; d.Y = 0; return d.Length(); }

            // Finds a site for every member; slots shift up to 12 m to get off roads and obstacles.
            static bool Layout(Host h, GroundBattalionEntry e, Vector3 target, float yaw, List<Vector3> slots, out string reason)
            {
                slots.Clear(); reason = "";
                var radii = new List<float>();
                foreach (var m in e.Members)
                {
                    float radius = GroundPlayerArmorCatalog.Radius(4.5f, GroundPlayerArmorCatalog.Kind(m.Model));
                    var slot = GroundBattalionCatalog.SlotPosition(target, yaw, m.Offset);
                    bool found = false; string last = "";
                    foreach (var c in GroundBattalionCatalog.SlotCandidates(slot))
                    {
                        var candidate = c; candidate.Y = target.Y;
                        float height; string why;
                        if (SiteOk(h, candidate, radius, slots, radii, out height, out why))
                        { candidate.Y = height; slots.Add(candidate); radii.Add(radius); found = true; break; }
                        if (last.Length == 0) last = why;
                    }
                    if (!found) { reason = last.Length > 0 ? last : "Not enough clear ground for every vehicle."; return false; }
                }
                reason = "Valid site for all " + e.Members.Length + " vehicles. Click to purchase and place the " + e.Short.ToLowerInvariant() + ".";
                return true;
            }

            public static bool Validate(Host h, int kind, Vector3 target, out Vector3 position, out string reason, bool forceRefresh, List<Vector3> slots = null)
            {
                position = target;
                if (!CanDeploy(h, kind, out reason)) return false;
                if (!h.environment.BeginFrame()) { reason = h.environment.Failure; return false; }
                try
                {
                    if (forceRefresh || UnityEngine.Time.realtimeSinceStartup >= h.nextPlacementRefresh)
                    {
                        GroundOptimizationDriver.RefreshShared(h.environment, h);
                        h.nextPlacementRefresh = UnityEngine.Time.realtimeSinceStartup + 5f;
                    }
                    var list = slots ?? new List<Vector3>(GroundBattalionCatalog.Size);
                    GroundTerrainSample centre;
                    if (h.environment.TrySample(target, 1f, out centre)) position.Y = centre.Height;
                    var entry = GroundBattalionCatalog.Get(kind);
                    float yaw = ToolYaw(h);
                    bool ok = Layout(h, entry, target, yaw, list, out reason);
                    if (slots == null) Remember(h, entry, position, yaw, list, ok);
                    return ok;
                }
                finally { h.environment.EndFrame(); }
            }

            // Fix55: the placement tool shows every vehicle's spot (found spots, or the planned ones when refused).
            public sealed class Preview { public readonly List<Vector3> Slots = new List<Vector3>(); public readonly List<float> Radii = new List<float>(); public bool Ok; public int Frame; }
            static readonly ConditionalWeakTable<Host, Preview> Previews = new ConditionalWeakTable<Host, Preview>();
            static void Remember(Host h, GroundBattalionEntry e, Vector3 centre, float yaw, List<Vector3> found, bool ok)
            {
                var p = Previews.GetOrCreateValue(h);
                p.Slots.Clear(); p.Radii.Clear(); p.Ok = ok; p.Frame = UnityEngine.Time.frameCount;
                for (int i = 0; i < e.Members.Length; i++)
                {
                    var slot = ok && i < found.Count ? found[i] : GroundBattalionCatalog.SlotPosition(centre, yaw, e.Members[i].Offset);
                    if (!ok) slot.Y = centre.Y;
                    p.Slots.Add(slot);
                    p.Radii.Add(GroundPlayerArmorCatalog.Radius(4.5f, GroundPlayerArmorCatalog.Kind(e.Members[i].Model)));
                }
            }
            public static Preview LastPreview(Host h) { Preview p; return Previews.TryGetValue(h, out p) ? p : null; }

            // Fix55: buy back a group's destroyed members at ReinforceShare of their part of the price. They are
            // placed in their battalion slots around the survivors (same site rules as a new battalion).
            public static bool Reinforce(Host h, int group, out string message)
            {
                message = "";
                var info = GroundBattalionGroups.Describe(h, group);
                var entry = info == null ? null : GroundBattalionCatalog.Get(info.Kind);
                List<GroundVehicle> members = null;
                foreach (var pair in GroundBattalionGroups.List(h)) if (pair.Key == group) members = pair.Value;
                if (entry == null || members == null || members.Count == 0) { message = "This group cannot be reinforced."; return false; }
                var models = new List<string>();
                foreach (var v in members) models.Add(h.visuals[v.Id].ModelName);
                var missing = GroundBattalionCatalog.Missing(entry, models);
                if (missing.Count == 0) { message = entry.Short + " " + group + " is already at full strength."; return false; }
                if (Alive(h) + missing.Count > GroundPlayerArmorCatalog.SharedGroundLimit) { message = "Not enough free ground-unit slots (" + missing.Count + " needed)."; return false; }
                long cost = GroundBattalionCatalog.ReinforceCost(entry, missing.Count);
                WarState state; WarEconomyState economy;
                if (!WarEconomyService.TryGet(h.EntityManager, out state, out economy)) { message = "Military budget is not ready."; return false; }
                bool unlimited = economy.Mode == WarEconomyMode.Unlimited;
                if (!unlimited && state.MilitaryFunds < cost) { message = "Insufficient military funds: " + cost.ToString("N0") + " required."; return false; }
                var gate = Gates.GetOrCreateValue(h);
                if (gate.Busy) return false;
                gate.Busy = true;
                var created = new List<GroundVehicle>();
                long paid = 0;
                try
                {
                    // Lay the missing slots out around the survivors' centre, facing the first survivor's heading.
                    var centre = Vector3.Zero; foreach (var v in members) centre += v.Mount.HullPosition; centre /= members.Count;
                    var rotation = members[0].Mount.HullRotation;
                    float yaw = Yaw(rotation);
                    var slots = new List<Vector3>(); var radii = new List<float>();
                    if (!h.environment.BeginFrame()) { message = h.environment.Failure; return false; }
                    try
                    {
                        GroundOptimizationDriver.RefreshShared(h.environment, h);
                        foreach (int index in missing)
                        {
                            var m = entry.Members[index];
                            float radius = GroundPlayerArmorCatalog.Radius(4.5f, GroundPlayerArmorCatalog.Kind(m.Model));
                            var slot = GroundBattalionCatalog.SlotPosition(centre, yaw, m.Offset);
                            bool found = false; string last = "";
                            // The slot and rings around it, then the same 14 m and 28 m further out.
                            for (int ring = 0; ring < 3 && !found; ring++)
                                foreach (var c in GroundBattalionCatalog.SlotCandidates(slot))
                                {
                                    var candidate = c + (ring == 0 ? Vector3.Zero : new Vector3((float)Math.Sin(ring * 2.1), 0, (float)Math.Cos(ring * 2.1)) * (14f * ring));
                                    candidate.Y = centre.Y;
                                    float height; string why;
                                    if (SiteOk(h, candidate, radius, slots, radii, out height, out why)) { candidate.Y = height; slots.Add(candidate); radii.Add(radius); found = true; break; }
                                    if (last.Length == 0) last = why;
                                }
                            if (!found) { message = "No room beside " + entry.Short.ToLowerInvariant() + " " + group + ": " + (last.Length > 0 ? last : "move it to open ground first."); return false; }
                        }
                    }
                    finally { h.environment.EndFrame(); }
                    for (int i = 0; i < missing.Count; i++) created.Add(h.CreateAntiTank(entry.Members[missing[i]].Model, slots[i], rotation));
                    long after;
                    if (!WarEconomyService.TrySpendMilitaryFunds(h.EntityManager, cost, "Battalion reinforcement", out after))
                    {
                        foreach (var v in created) GroundPlayerArmorNative.Remove(h, v);
                        created.Clear();
                        message = "Funds changed; nothing purchased.";
                        return false;
                    }
                    paid = unlimited ? 0 : cost;
                    var ids = new List<int>(); foreach (var v in created) ids.Add(v.Id);
                    GroundBattalionGroups.Join(h, group, ids);
                    h.PersistDefenses();
                    h.PersistGroundFunds();
                    message = h.message = entry.Short + " " + group + " reinforced with " + missing.Count + (missing.Count == 1 ? " vehicle" : " vehicles") + " for " + cost.ToString("N0") + ".";
                    UiTelemetryRevision.MarkDefense();
                    return true;
                }
                catch (Exception error)
                {
                    foreach (var v in created) { try { GroundPlayerArmorNative.Remove(h, v); } catch { } }
                    try { if (paid > 0) { WarEconomyService.CreditMilitaryFunds(h.EntityManager, paid, "Failed reinforcement"); h.PersistGroundFunds(); } } catch { }
                    try { h.PersistDefenses(); } catch { }
                    message = "Reinforcement failed: " + error.GetBaseException().Message;
                    WarSkylinesII.WarLog.Error("GROUND REINFORCEMENT FAILED: " + error);
                    return false;
                }
                finally { gate.Busy = false; }
            }

            public static long ReinforceQuote(Host h, int group, out int missingCount)
            {
                missingCount = 0;
                var info = GroundBattalionGroups.Describe(h, group);
                var entry = info == null ? null : GroundBattalionCatalog.Get(info.Kind);
                if (entry == null) return -1;
                var models = new List<string>();
                foreach (var pair in GroundBattalionGroups.List(h)) if (pair.Key == group) foreach (var v in pair.Value) models.Add(h.visuals[v.Id].ModelName);
                if (models.Count == 0) return -1;
                missingCount = GroundBattalionCatalog.Missing(entry, models).Count;
                return GroundBattalionCatalog.ReinforceCost(entry, missingCount);
            }

            public static bool Commit(Host h, int kind, Vector3 target, Quaternion rotation)
            {
                var e = GroundBattalionCatalog.Get(kind);
                if (e == null) return false;
                var gate = Gates.GetOrCreateValue(h);
                if (gate.Busy) return false;
                gate.Busy = true;
                var created = new List<GroundVehicle>();
                long paid = 0;
                try
                {
                    var slots = new List<Vector3>();
                    Vector3 position; string reason;
                    if (!Validate(h, kind, target, out position, out reason, true, slots)) { h.PlacementMessage = reason; return false; }
                    bool unlimited = WarEconomyService.IsUnlimited(h.EntityManager);
                    for (int i = 0; i < e.Members.Length; i++)
                        created.Add(h.CreateAntiTank(e.Members[i].Model, slots[i], rotation));
                    long after;
                    if (!WarEconomyService.TrySpendMilitaryFunds(h.EntityManager, e.Purchase, "Player armored battalion", out after))
                    {
                        foreach (var v in created) GroundPlayerArmorNative.Remove(h, v);
                        created.Clear();
                        h.PlacementMessage = "Funds changed; nothing purchased.";
                        return false;
                    }
                    paid = unlimited ? 0 : e.Purchase;
                    var ids = new List<int>();
                    foreach (var v in created) ids.Add(v.Id);
                    int group = GroundBattalionGroups.Assign(h, ids, kind);
                    h.PersistDefenses();
                    h.PersistGroundFunds();
                    h.PlacementMessage = h.message = e.Battery ? e.Name + " " + group + " placed and saved. It fires on enemy formations within 3.6 km by itself." : e.Name + " " + group + " placed and saved. Select it in armored unit selection to give orders.";
                    UiTelemetryRevision.MarkDefense();
                    return true;
                }
                catch (Exception error)
                {
                    foreach (var v in created) { try { GroundPlayerArmorNative.Remove(h, v); } catch { } }
                    try { if (paid > 0) { WarEconomyService.CreditMilitaryFunds(h.EntityManager, paid, "Failed battalion placement"); h.PersistGroundFunds(); } } catch { }
                    try { h.PersistDefenses(); } catch { }
                    h.PlacementMessage = "Battalion placement failed: " + error.GetBaseException().Message;
                    WarSkylinesII.WarLog.Error("GROUND BATTALION PLACEMENT FAILED: " + error);
                    return false;
                }
                finally { gate.Busy = false; }
            }
        }

        // Fix54: which placed armor belongs to which battalion. Fix55: the group number is also written into the
        // saved defense record (as the length of its rotation quaternion, which every build normalizes on load),
        // so a saved battalion comes back as itself. Units without a saved number (older saves) are regrouped by
        // proximity (within 30 m, chained; howitzers and armor separately).
        internal static class GroundBattalionGroups
        {
            public const float RegroupDistance = 30f;
            // Fix55d: Attached = for a battery, the battalion group it travels with (0 = standalone); Detached = the
            // player detached it, so it is not re-attached automatically.
            public sealed class Info { public int Id, Kind, Size, Attached; public bool Hold, Detached; }
            sealed class Groups
            {
                public Entity City; public bool Regrouped; public int Next = 1;
                public readonly Dictionary<int, int> Unit = new Dictionary<int, int>();
                public readonly Dictionary<int, Info> Info = new Dictionary<int, Info>();
                public readonly Dictionary<int, int> Saved = new Dictionary<int, int>();
            }
            static readonly ConditionalWeakTable<Host, Groups> Table = new ConditionalWeakTable<Host, Groups>();

            static bool Armor(Host h, GroundVehicle v)
            {
                GroundInvasion.Unity.GroundVehicleVisual visual;
                return v.Health > 0 && v.Team == GroundTeam.Defender && h.visuals.TryGetValue(v.Id, out visual) && GroundPlayerArmorCatalog.Find(visual.ModelName) != null;
            }

            static string Model(Host h, GroundVehicle v)
            {
                GroundInvasion.Unity.GroundVehicleVisual visual;
                return h.visuals.TryGetValue(v.Id, out visual) ? visual.ModelName : "";
            }

            static Groups Table0(Host h)
            {
                var g = Table.GetOrCreateValue(h);
                if (g.City != h.sessionCity) { g.City = h.sessionCity; g.Regrouped = false; g.Unit.Clear(); g.Info.Clear(); g.Next = 1; }
                return g;
            }

            // Restore hook: remember the group number a loaded vehicle was saved with.
            public static void Restored(Host h, int vehicle, int savedGroup)
            {
                var g = Table0(h);
                // A load into an already grouped session (same city entity): start the grouping over.
                if (g.Regrouped) { g.Regrouped = false; g.Unit.Clear(); g.Info.Clear(); g.Next = 1; }
                if (savedGroup > 0) g.Saved[vehicle] = savedGroup;
            }

            // Encodes the group in a record rotation: length 1 = none, 1 + group otherwise. Older builds normalize it.
            public static float Scale(Host h, int vehicle) { int g = Of(h, vehicle); return g > 0 && g < 4096 ? 1 + g : 1; }
            public static int Decode(float length) { return length < 1.5f || float.IsNaN(length) || length > 5000 ? 0 : (int)Math.Round(length - 1); }

            static void Describe(Host h, Groups g, int id, List<GroundVehicle> members, int kind = 0)
            {
                Info info;
                if (!g.Info.TryGetValue(id, out info)) { info = new Info { Id = id }; g.Info[id] = info; }
                if (kind == 0)
                {
                    var models = new List<string>();
                    foreach (var v in members) models.Add(Model(h, v));
                    var e = GroundBattalionCatalog.Infer(models);
                    kind = e == null ? 0 : e.Kind;
                }
                info.Kind = kind;
                var entry = GroundBattalionCatalog.Get(kind);
                info.Size = entry == null ? Math.Max(info.Size, members.Count) : entry.Members.Length;
            }

            static Groups Ensure(Host h)
            {
                var g = Table0(h);
                if (!g.Regrouped && h.CityReady)
                {
                    g.Regrouped = true;
                    var armor = new List<GroundVehicle>();
                    foreach (var v in h.antiTanks) if (Armor(h, v) && !g.Unit.ContainsKey(v.Id)) armor.Add(v);
                    // Saved numbers first (renumbered from 1 in saved order).
                    var map = new Dictionary<int, int>();
                    var byGroup = new Dictionary<int, List<GroundVehicle>>();
                    foreach (var v in armor)
                    {
                        int saved;
                        if (!g.Saved.TryGetValue(v.Id, out saved)) continue;
                        int id;
                        if (!map.TryGetValue(saved, out id)) { id = g.Next++; map[saved] = id; byGroup[id] = new List<GroundVehicle>(); }
                        g.Unit[v.Id] = id; byGroup[id].Add(v);
                    }
                    foreach (var pair in byGroup) Describe(h, g, pair.Key, pair.Value);
                    g.Saved.Clear();
                    armor.RemoveAll(v => g.Unit.ContainsKey(v.Id));
                    var seen = new HashSet<int>();
                    foreach (var seed in armor)
                    {
                        if (seen.Contains(seed.Id)) continue;
                        bool artillery = GroundPlayerArmorCatalog.IsArtilleryModel(Model(h, seed));
                        var cluster = new List<GroundVehicle> { seed }; seen.Add(seed.Id);
                        for (int i = 0; i < cluster.Count; i++)
                            foreach (var other in armor)
                                if (!seen.Contains(other.Id) && GroundPlayerArmorCatalog.IsArtilleryModel(Model(h, other)) == artillery && IncrementalNavigation.Distance(cluster[i].Mount.HullPosition, other.Mount.HullPosition) <= RegroupDistance)
                                { seen.Add(other.Id); cluster.Add(other); }
                        if (cluster.Count < 2) continue;
                        int id = g.Next++;
                        foreach (var v in cluster) g.Unit[v.Id] = id;
                        Describe(h, g, id, cluster);
                    }
                }
                return g;
            }

            public static int Assign(Host h, IList<int> ids, int kind = 0)
            {
                var g = Ensure(h);
                int id = g.Next++;
                foreach (int unit in ids) g.Unit[unit] = id;
                var entry = GroundBattalionCatalog.Get(kind);
                g.Info[id] = new Info { Id = id, Kind = kind, Size = entry == null ? ids.Count : entry.Members.Length };
                return id;
            }

            // Fix55: reinforcements join an existing group.
            public static void Join(Host h, int group, IList<int> ids)
            {
                var g = Ensure(h);
                foreach (int unit in ids) g.Unit[unit] = group;
            }

            public static int Of(Host h, int unit)
            {
                var g = Ensure(h);
                int id;
                return g.Unit.TryGetValue(unit, out id) ? id : 0;
            }

            public static Info Describe(Host h, int group)
            {
                Info info;
                return Ensure(h).Info.TryGetValue(group, out info) ? info : null;
            }

            static bool IsBattery(Info i) { var e = GroundBattalionCatalog.Get(i.Kind); return e != null && e.Battery; }

            // Fix55d: each battery is attached to the nearest battalion that has no battery yet (rebuilt from
            // positions after a load; a battery placed before any battalion attaches once one exists).
            public static void Attach(Host h)
            {
                var g = Ensure(h);
                var centre = new Dictionary<int, Vector3>();
                foreach (var pair in List(h))
                {
                    var c = Vector3.Zero; foreach (var v in pair.Value) c += v.Mount.HullPosition;
                    centre[pair.Key] = c / pair.Value.Count;
                }
                var taken = new HashSet<int>();
                foreach (var i in g.Info.Values)
                {
                    if (!IsBattery(i)) continue;
                    Info lead;
                    if (i.Attached != 0 && (!centre.ContainsKey(i.Attached) || !g.Info.TryGetValue(i.Attached, out lead) || IsBattery(lead) || !taken.Add(i.Attached))) i.Attached = 0;
                }
                var batteries = new List<Info>();
                foreach (var i in g.Info.Values) if (IsBattery(i) && i.Attached == 0 && !i.Detached && centre.ContainsKey(i.Id)) batteries.Add(i);
                batteries.Sort((a, b) => a.Id.CompareTo(b.Id));
                foreach (var b in batteries)
                {
                    int best = 0; double d = double.MaxValue;
                    foreach (var i in g.Info.Values)
                    {
                        if (IsBattery(i) || taken.Contains(i.Id) || !centre.ContainsKey(i.Id)) continue;
                        double x = IncrementalNavigation.Distance(centre[b.Id], centre[i.Id]);
                        if (x < d || x == d && i.Id < best) { d = x; best = i.Id; }
                    }
                    if (best != 0) { b.Attached = best; taken.Add(best); }
                }
            }

            public static int AttachedTo(Host h, int battery) { var i = Describe(h, battery); return i == null ? 0 : i.Attached; }

            public static int BatteryOf(Host h, int battalion)
            {
                foreach (var i in Ensure(h).Info.Values) if (i.Attached == battalion && battalion != 0) return i.Id;
                return 0;
            }

            // DETACH / ATTACH button on a battery row.
            public static bool ToggleAttach(Host h, int battery)
            {
                var i = Describe(h, battery);
                if (i == null || !IsBattery(i)) return false;
                if (i.Attached != 0) { i.Attached = 0; i.Detached = true; }
                else { i.Detached = false; Attach(h); }
                return true;
            }

            public static bool Hold(Host h, int group) { var i = Describe(h, group); return i != null && i.Hold; }

            public static bool ToggleHold(Host h, int group)
            {
                var i = Describe(h, group);
                if (i == null) return false;
                i.Hold = !i.Hold;
                return true;
            }

            // Live groups with their vehicles, in group-number order.
            public static List<KeyValuePair<int, List<GroundVehicle>>> List(Host h)
            {
                var g = Ensure(h);
                var groups = new SortedDictionary<int, List<GroundVehicle>>();
                foreach (var v in h.antiTanks)
                {
                    int id;
                    if (v.Health <= 0 || !g.Unit.TryGetValue(v.Id, out id)) continue;
                    List<GroundVehicle> list;
                    if (!groups.TryGetValue(id, out list)) groups[id] = list = new List<GroundVehicle>();
                    list.Add(v);
                }
                return new List<KeyValuePair<int, List<GroundVehicle>>>(groups);
            }

            public static void Prune(Host h, ICollection<int> live)
            {
                var g = Ensure(h);
                List<int> dead = null;
                foreach (var k in g.Unit.Keys) if (!live.Contains(k)) (dead ?? (dead = new List<int>())).Add(k);
                if (dead != null) foreach (int k in dead) g.Unit.Remove(k);
                // Group info stays while a member lives (a group with no survivors cannot be reinforced).
                var alive = new HashSet<int>(g.Unit.Values);
                List<int> empty = null;
                foreach (var k in g.Info.Keys) if (!alive.Contains(k)) (empty ?? (empty = new List<int>())).Add(k);
                if (empty != null) foreach (int k in empty) g.Info.Remove(k);
            }
        }
    }
}
