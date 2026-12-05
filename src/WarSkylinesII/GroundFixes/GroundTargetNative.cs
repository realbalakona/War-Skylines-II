using System;
using System.Numerics;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GroundInvasion;
using WarSkylinesII.Defense;
using WarSkylinesII.GroundIntegration;
using Game.Common;
using Unity.Entities;
using Host = WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using WarSkylinesII.Navigation;
using static GroundInvasion.InvasionWaveController;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem.GroundTargetNativeDriver;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
        static partial class GroundTargetNativeDriver
        {
            internal static class GroundTargetNative
            {
                sealed class Context
                {
                    public Host Host; public InvasionWaveController Wave; public int Revision = -1; public Func<object, IEnumerator<int>> Copy; public Func<int, GroundTargetFacts> GetFacts; public Func<GroundUnitMotion, Vector3, GroundApproachTarget, bool> See; public Func<int, bool> IsLive; public Func<GroundUnitMotion, float> TravelSpeed; public Dictionary<int, GroundTargetFacts> Cache = new Dictionary<int, GroundTargetFacts>();
                    public GroundTargetFacts Facts(int id)
                    {
                        var world = Host.environment; if (world == null) return null; if (Revision != world.Revision) { Revision = world.Revision; Cache.Clear(); }
                        GroundTargetFacts result; if (Cache.TryGetValue(id, out result)) return result;
                        GroundVehicle gun = Host.combat.FindVehicle(id); if (gun != null && gun.Team != GroundTeam.Invader) { long cost = 0; if (Host.visuals.TryGetValue(id, out var visual)) { var model = visual.ModelName; DefenseProfile profile; var kind = model == "M1134ATGM" ? 3 : model == "StationaryTOW" ? 1 : 2; var armored = GroundPlayerArmorCatalog.Kind(model); if (armored != 0) kind = armored; var playerEntry = GroundPlayerArmorCatalog.Get(armored); if (playerEntry != null) cost = playerEntry.Purchase; /* Fix55: BMP-3, Bradley and howitzers have no registry profile */ else if (DefenseRegistry.TryGet(Host.ProfileForKind(kind), out profile)) cost = profile.PurchaseCost; } result = new GroundTargetFacts { Kind = GroundStrategicKind.AntiTank, PurchaseCost = cost }; }
                        else { GroundWorldAdapter.Site site; if (!world.TryGetSite(id, out site)) return null; var em = Host.EntityManager; var c = Host.GroundTargetNativeDriver.Classify(em, site.Entity); result = new GroundTargetFacts { Kind = GroundTargetRouting.Kind(c) }; if (em.HasComponent<WarDefenseIdentity>(site.Entity)) { var identity = em.GetComponentData<WarDefenseIdentity>(site.Entity); DefenseProfile profile; if (DefenseRegistry.TryGet(identity.ProfileId.ToString(), out profile) && profile != null) { result.Kind = profile.Type == DefenseProfileType.Radar ? GroundStrategicKind.Radar : GroundStrategicKind.AirDefense; result.PurchaseCost = profile.PurchaseCost; } } }
                        if (Cache.Count >= 4096) Cache.Clear(); Cache[id] = result; return result;
                    }
                    public float SpeedFactor(GroundUnitMotion u) { return Speed(1, Wave, u); }
                    public IEnumerator<int> CopyRoads(object target) { return Host.environment.Roads.CopyGraph(target); }
                    public bool Exists(int id) { var v = Host.combat.FindVehicle(id); if (v != null) return v.Team != GroundTeam.Invader && v.Health > 0; GroundWorldAdapter.Site site; return Host.environment != null && Host.environment.TryGetSite(id, out site) && Host.GroundTargetNativeDriver.Targetable(Host.EntityManager, site) && (Host.EntityManager.HasComponent<WarDefenseIdentity>(site.Entity) || WarSkylinesII.Core.WarRuntimeSettings.CityDamageEnabled && Host.GroundTargetNativeDriver.PlayerBuilding(Host.EntityManager, site.Entity)); }
                    public bool Visible(GroundUnitMotion u, Vector3 origin, GroundApproachTarget t) { return Exists(t.Id) && Host.GroundTargetNativeDriver.Clear(Host, u.Vehicle, origin, t.Position, t.Id) && Host.combat.ClearLine(origin, t.Position, u.Vehicle.Id, t.Id); }
                }
                static readonly ConditionalWeakTable<InvasionWaveController, Context> Worlds = new ConditionalWeakTable<InvasionWaveController, Context>();
                static readonly ConditionalWeakTable<Host, Context> Contexts = new ConditionalWeakTable<Host, Context>();
                public static void Bind(Host host) { if (host.waves == null || host.environment == null || host.combat == null) return; Context c; if (!Contexts.TryGetValue(host, out c)) { c = new Context { Host = host }; c.Copy = c.CopyRoads; c.GetFacts = c.Facts; c.See = c.Visible; c.IsLive = c.Exists; c.TravelSpeed = c.SpeedFactor; Contexts.Add(host, c); } if (c.Wave != host.waves) { if (c.Wave != null) { GroundTargetRouting.Stop(c.Wave); Worlds.Remove(c.Wave); } c.Wave = host.waves; Worlds.Remove(c.Wave); Worlds.Add(c.Wave, c); c.Cache.Clear(); } GroundTargetRouting.Register(host.waves, c.Copy, c.GetFacts, c.See, c.IsLive, c.TravelSpeed); }
                public static void Stop(Host host) { Context c; if (Contexts.TryGetValue(host, out c) && c.Wave != null) { GroundTargetRouting.Stop(c.Wave); Worlds.Remove(c.Wave); } Contexts.Remove(host); }
                sealed class SpeedCache { public double Next; public float Factor = 1; public int Revision; }
                static readonly ConditionalWeakTable<GroundUnitMotion, SpeedCache> Speeds = new ConditionalWeakTable<GroundUnitMotion, SpeedCache>();
                public static float Speed(float original, InvasionWaveController wave, GroundUnitMotion unit) { var world = Worlds.TryGetValue(wave, out var context) ? context.Host.environment : null; if (world == null) return original; var s = Speeds.GetOrCreateValue(unit); double now = context.Host.combat.SimulationTime; if (now >= s.Next || now < s.Next - .251 || s.Revision != world.Revision) { s.Next = now + .25; s.Revision = world.Revision; float h; Vector3 n; s.Factor = world.Roads.TrySurface(unit.Vehicle.Mount.HullPosition, unit.Movement.Radius + .25f, .75f, out h, out n) && Math.Abs(h - unit.Vehicle.Mount.HullPosition.Y) < .8f ? 1f : .4f; } return original * s.Factor; }
            }
        }
    }
}
