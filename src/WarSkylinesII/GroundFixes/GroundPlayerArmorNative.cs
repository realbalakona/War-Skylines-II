using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using Game.Common;
using Unity.Entities;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.UI;
using Host = WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using WarSkylinesII.Navigation;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
        // Embedded under GroundInvasionSystem; uses the existing tool, save buffers and registered presentation.
        internal static class GroundPlayerArmorNative
        {
            sealed class Gate
            {
                public bool Busy;
            }

            static readonly ConditionalWeakTable<Host, Gate> Gates = new ConditionalWeakTable<Host, Gate>();
            public static void Profiles()
            {
                foreach (int kind in new[]
                {
                    4,
                    5,
                    6,
                    9,
                    10
                }

                )
                {
                    var e = GroundPlayerArmorCatalog.Get(kind);
                    DefenseRegistry.Register(new DefenseProfile { Id = e.Id, DisplayName = e.Name, ClassName = "Player armored unit", Tag = "GROUND_ARMOR", Type = DefenseProfileType.Gun, Tier = kind - 3, SourceModId = "WarSkylinesII", WeaponIds = new string[0], PurchaseCost = e.Purchase, AcquisitionCostHard = e.Research, AcquisitionPrerequisites = kind == 4 ? new string[0] : kind == 9 ? new[] { "btr82a_player" } : kind == 10 ? new[] { "bmp3_player" } : new[] { GroundPlayerArmorCatalog.Get(kind - 1).Id }, Description = "Uses the enemy-wave model, weapons and armor on the player's team. Defends its position or attacks an ordered enemy formation." });
                }
            }

            public static bool Limit(bool allowed, Host host, int kind, ref string reason)
            {
                var e = GroundPlayerArmorCatalog.Get(kind);
                if (!allowed || e == null)
                    return allowed;
                int count = 0, same = 0;
                foreach (var v in host.antiTanks)
                {
                    if (v.Health <= 0 || !host.visuals.ContainsKey(v.Id))
                        continue;
                    var other = GroundPlayerArmorCatalog.Find(host.visuals[v.Id].ModelName);
                    if (other == null)
                        continue;
                    count++;
                    if (other.Kind == kind)
                        same++;
                }

                return GroundPlayerArmorCatalog.Allowed(kind, e.Bit, host.antiTanks.Count, count, same, long.MaxValue, true, out reason);
            }

            public static bool Commit(Host host, int kind, Vector3 target, Quaternion rotation)
            {
                var e = GroundPlayerArmorCatalog.Get(kind);
                if (e == null)
                    return false;
                var gate = Gates.GetOrCreateValue(host);
                if (gate.Busy)
                    return false;
                gate.Busy = true;
                try
                {
                    Vector3 position = target;
                    string reason = "";
                    bool unlimited = WarEconomyService.IsUnlimited(host.EntityManager);
                    bool placed = GroundPlayerArmorPurchase.Commit(e, () => host.ValidateDefenseSite(kind, target, out position, out reason, true), () => Create(host, e, position, rotation), amount => WarEconomyService.TrySpendMilitaryFunds(host.EntityManager, amount, "Player armored unit", out _), amount =>
                    {
                        WarEconomyService.CreditMilitaryFunds(host.EntityManager, amount, "Failed armored placement");
                        host.PersistGroundFunds();
                    }, v => Remove(host, v), () =>
                    {
                        host.PersistDefenses();
                        host.PersistGroundFunds();
                    }, unlimited, out reason);
                    host.PlacementMessage = reason;
                    if (placed)
                    {
                        host.message = reason;
                        UiTelemetryRevision.MarkDefense();
                    }

                    return placed;
                }
                finally
                {
                    gate.Busy = false;
                }
            }

            public static void Remove(Host host, GroundVehicle v)
            {
                try
                {
                    host.RemoveAntiTank(v);
                }
                finally
                {
                    host.combat.RemoveVehicle(v.Id);
                    host.antiTanks.Remove(v);
                    try
                    {
                        host.RemoveVisual(v.Id);
                    }
                    catch
                    {
                    }

                    host.names.Remove(v.Id);
                    host.environment.Invalidate();
                }
            }

            static GroundVehicle Create(Host host, PlayerArmorEntry entry, Vector3 position, Quaternion rotation)
            {
                // Registration happens after the legacy factory's internal cleanup block. Clean this reserved ID
                // too if a late weapon/armor/visual registration throws before returning the vehicle.
                int id = host.nextDefenseId;
                try
                {
                    return host.CreateAntiTank(entry.Model, position, rotation);
                }
                catch
                {
                    var orphan = host.combat.FindVehicle(id);
                    if (orphan == null)
                        foreach (var v in host.antiTanks)
                            if (v.Id == id)
                            {
                                orphan = v;
                                break;
                            }

                    if (orphan != null)
                        Remove(host, orphan);
                    else
                        host.RemoveVisual(id);
                    throw;
                }
            }

            public static GroundVehicle Fit(GroundVehicle v, Host host)
            {
                if (v == null || !host.visuals.ContainsKey(v.Id))
                    return v;
                var e = GroundPlayerArmorCatalog.Find(host.visuals[v.Id].ModelName);
                if (e == null || v.Team != GroundTeam.Defender)
                    return v;
                try
                {
                    // Fix55: battery howitzers use the enemy howitzer's gun, ammunition and armor and a hull box from the model bounds.
                    if (GroundPlayerArmorCatalog.IsArtillery(e.Kind))
                    {
                        GroundArtilleryWeapons.Initialize(v, e.Model);
                        var visual = host.visuals[v.Id];
                        Vector3 lo = new Vector3(visual.BoundsMin.x, visual.BoundsMin.y, visual.BoundsMin.z), hi = new Vector3(visual.BoundsMax.x, visual.BoundsMax.y, visual.BoundsMax.z);
                        v.Hitboxes.Clear();
                        v.Hitboxes.Add(new VehicleHitbox { Part = HitPart.Hull, LocalCenter = (lo + hi) * .5f, HalfExtents = Vector3.Max((hi - lo) * .5f, new Vector3(.2f)) });
                        v.Target = null; v.Trigger = false; v.Mount.HullVelocity = Vector3.Zero;
                        return v;
                    }
                    GroundPlayerArmorCatalog.Configure(v, e.Model);
                    var wheels = new List<VehicleHitbox>();
                    foreach (var h in v.Hitboxes)
                        if (h.Part == HitPart.Track && e.Armor == ArmorClass.Light)
                            wheels.Add(h);
                    v.Hitboxes.Clear();
                    bool heavy = e.Armor == ArmorClass.Heavy;
                    float z = heavy ? 3.6f : 3.3f;
                    v.Hitboxes.Add(new VehicleHitbox { Part = HitPart.Hull, LocalCenter = new Vector3(0, 1.15f, 0), HalfExtents = new Vector3(heavy ? 1.55f : 1.35f, .8f, z) });
                    v.Hitboxes.Add(new VehicleHitbox { Part = HitPart.Turret, Space = HitboxSpace.Turret, LocalCenter = new Vector3(0, .3f, -.3f), HalfExtents = new Vector3(heavy ? 1.65f : 1, .55f, heavy ? 1.9f : 1.2f) });
                    // Fix54: tracked carriers (BMP-3, Bradley) get track boxes like the tanks; wheeled ones keep their wheels.
                    var armorState = GroundArmorRuntime.State(v);
                    bool tracked = heavy || armorState != null && !armorState.Profile.Wheeled;
                    if (tracked)
                        for (int side = -1; side <= 1; side += 2)
                            v.Hitboxes.Add(new VehicleHitbox { Part = HitPart.Track, LocalCenter = new Vector3(side * (heavy ? 1.6f : 1.4f), .5f, 0), HalfExtents = new Vector3(.3f, .45f, z) });
                    else
                        v.Hitboxes.AddRange(wheels);
                    return v;
                }
                catch
                {
                    Remove(host, v);
                    throw;
                }
            }
        }
    }
}
