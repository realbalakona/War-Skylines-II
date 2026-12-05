using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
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
            // Embedded in GroundTargetNativeDriver: shares authoritative eligibility and native impact bookkeeping.
            internal static class GroundArtilleryCombatNative
            {
                sealed class Context
                {
                    public Host Host;
                    public InvasionWaveController Wave;
                    public int Cursor;
                    public Func<Action<GroundAttackTarget>, IEnumerator<int>> Collector;
                    public Func<int, bool> Exists;
                    public Func<GroundAttackTarget, GroundAttackTarget> Refresh;
                    public Func<GroundUnitMotion, Vector3, Vector3, int, float, bool> Clear;
                    public Func<GroundUnitMotion,Vector3,Vector3,bool> EscortClear;
                    public bool EscortPathClear(GroundUnitMotion mover,Vector3 start,Vector3 end)
                    {
                        var extent=GroundVehicleClearance.Extent(mover.Vehicle);
                        foreach(var defender in Host.antiTanks)
                        {
                            if(defender.Health<=0)continue;
                            var hull=GroundArmorRuntime.Hull(defender);
                            float radius=hull==null?4:new Vector2(hull.HalfExtents.X,hull.HalfExtents.Z).Length();
                            if(GroundVehicleClearance.Conflicts(start,end,extent,defender,mover.Movement.Radius+radius+1,true))
                                return false;
                        }
                        return true;
                    }
                    public bool Live(int id)
                    {
                        var v = Host.combat.FindVehicle(id);
                        if (v != null)
                            return v.Team != GroundTeam.Invader && v.Health > 0;
                        WarSkylinesII.GroundIntegration.GroundWorldAdapter.Site site;
                        return Host.environment.TryGetSite(id, out site) && EligibleSite(Host,site);
                    }

                    public GroundAttackTarget Resolve(GroundAttackTarget t)
                    {
                        if (!Live(t.Id))
                            return null;
                        var v = Host.combat.FindVehicle(t.Id);
                        if (v != null)
                        {
                            t.Position = v.Mount.HullPosition + Vector3.UnitY;
                            t.Velocity = v.Mount.HullVelocity;
                        }
                        else
                        {
                            WarSkylinesII.GroundIntegration.GroundWorldAdapter.Site site;
                            if (Host.environment.TryGetSite(t.Id, out site))
                                t.Position = site.Position;
                        }

                        return t;
                    }

                    public bool Segment(GroundUnitMotion u, Vector3 a, Vector3 b, int target, float radius)
                    {
                        return Host.combat.ClearLine(a, b, u.Vehicle.Id, target, radius);
                    }

                    public IEnumerator<int> Collect(Action<GroundAttackTarget> add)
                    {
                        var world = Host.environment;
                        int revision = world.Revision;
                        int invaderLimit = Math.Min(256, Host.antiTanks.Count);
                        for (int i = 0; i < invaderLimit && i < Host.antiTanks.Count; i++)
                        {
                            var v = Host.antiTanks[i];
                            if (v.Team != GroundTeam.Invader && v.Health > 0)
                                add(new GroundAttackTarget { Id = v.Id, Class = GroundTargetClass.OtherDefense, Position = v.Mount.HullPosition + Vector3.UnitY, Velocity = v.Mount.HullVelocity, Exists = true, Targetable = true, PlayerAsset = true, DamageAllowed = true });
                            yield return 0;
                        }

                        int total = world.Defenses.Count + world.CitySites.Count, limit = Math.Min(total, 4096);
                        for (int n = 0; n < limit; n++)
                        {
                            if (world.Revision != revision || total != world.Defenses.Count + world.CitySites.Count)
                                yield break;
                            int index = (Cursor + n) % total;
                            var site = index < world.Defenses.Count ? world.Defenses[index] : world.CitySites[index - world.Defenses.Count];
                            if (Live(site.Id))
                                add(new GroundAttackTarget { Id = site.Id, Class = Host.GroundTargetNativeDriver.Classify(Host.EntityManager, site.Entity), Position = site.Position, Exists = true, Targetable = true, PlayerAsset = true, DamageAllowed = true });
                            yield return 0;
                        }

                        if (total > 0)
                            Cursor = (Cursor + limit) % total;
                    }
                }

                public static bool EligibleSite(Host host,WarSkylinesII.GroundIntegration.GroundWorldAdapter.Site site)
                {
                    return Host.GroundTargetNativeDriver.Targetable(host.EntityManager,site)&&
                      (host.EntityManager.HasComponent<WarDefenseIdentity>(site.Entity)||
                       WarRuntimeSettings.CityDamageEnabled&&Host.GroundTargetNativeDriver.PlayerBuilding(host.EntityManager,site.Entity));
                }

                static readonly ConditionalWeakTable<Host, Context> Contexts = new ConditionalWeakTable<Host, Context>();
                public static void Stop(Host host)
                {
                    Context c;
                    if (Contexts.TryGetValue(host, out c))
                    {
                        if (c.Wave != null)
                            GroundArtilleryCombat.Stop(c.Wave);
                        Contexts.Remove(host);
                    }
                }

                public static bool Update(Host host)
                {
                    if (host.waves == null || host.environment == null || host.combat == null || host.waves.State != InvasionWaveState.Active || !GroundArtilleryStaging.Group(host.waves))
                        return false;
                    Context c;
                    if (!Contexts.TryGetValue(host, out c))
                    {
                        c = new Context
                        {
                            Host = host
                        };
                        c.Collector = c.Collect;
                        c.Exists = c.Live;
                        c.Clear = c.Segment;
                        c.Refresh = c.Resolve;
                        c.EscortClear=c.EscortPathClear;
                        Contexts.Add(host, c);
                    }

                    if (c.Wave != host.waves)
                    {
                        if (c.Wave != null)
                            GroundArtilleryCombat.Stop(c.Wave);
                        c.Wave = host.waves;
                        c.Cursor = 0;
                    }

                    if (GroundArtilleryCombat.Trace == null) GroundArtilleryCombat.Trace = text => WarSkylinesII.WarLog.Info(text);
                    GroundArtilleryCombat.Enable(host.waves, c.Collector, c.Exists, c.Clear);
                    GroundArtilleryCombat.Resolver(host.waves, c.Refresh);
                    GroundArtilleryCombat.BindEscortClearance(host.waves,c.EscortClear);
                    return true;
                }
            }
        }
    }
}
