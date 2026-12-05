using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using Unity.Entities;
using Host=WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using WarSkylinesII.Navigation;
using static GroundInvasion.InvasionWaveController;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem.GroundTargetNativeDriver;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
        static partial class GroundTargetNativeDriver
        {
            // Embedded under the host. Existing tracked units and terrain only; main simulation thread.
            internal static class GroundPlayerOrdersNative
            {
                sealed class Context
                {
                    public Host Host;
                    public Entity City;
                    public GroundSimulation Simulation;
                    public GroundDirectDriveController Controller;
                    public bool Failed;
                    public double NextFit;
                    public readonly Dictionary<int,GroundPlayerAttackUnit> Descriptors=new Dictionary<int,GroundPlayerAttackUnit>();
                    public readonly List<GroundPlayerAttackUnit> Players=new List<GroundPlayerAttackUnit>();
                    public readonly List<GroundVehicle> Automatic=new List<GroundVehicle>();
                    public readonly HashSet<int> Live=new HashSet<int>();
                    public readonly List<int> Removed=new List<int>();
                    public readonly Dictionary<int,SpeedCache> Speeds=new Dictionary<int,SpeedCache>();
                    public IEnumerator<int> Copy(object result){/* Fix46: no 12000-point gate; Count is points, CopyGraph is incremental */using(var w=Host.environment.Roads.CopyGraph(result))while(w.MoveNext())yield return 0;}
                    public bool Clear(GroundVehicle v,Vector3 origin,GroundVehicle target,Vector3 point)
                    {return target.Team==GroundTeam.Invader && Host.combat.ClearLine(origin,point,v.Id,target.Id);}
                    public float Surface(GroundVehicle v)
                    {
                        SpeedCache s;if(!Speeds.TryGetValue(v.Id,out s)){s=new SpeedCache();Speeds[v.Id]=s;}
                        double now=Host.combat.SimulationTime;
                        if(now>=s.Next || s.Revision!=Host.environment.Revision || now<s.Next-.251)
                        {s.Next=now+.25;s.Revision=Host.environment.Revision;float h;Vector3 n;var d=Descriptors[v.Id];s.Factor=Host.environment.Roads.TrySurface(v.Mount.HullPosition,d.Movement.Radius+.25f,.75f,out h,out n)&&Math.Abs(h-v.Mount.HullPosition.Y)<.8f?1:.4f;}
                        return s.Factor;
                    }
                }
                sealed class SpeedCache {public double Next;public int Revision;public float Factor;}
                static readonly ConditionalWeakTable<Host,Context> Contexts=new ConditionalWeakTable<Host,Context>();
                public static void Stop(Host h){Context c;if(Contexts.TryGetValue(h,out c)){if(c.Controller!=null)c.Controller.Dispose();Contexts.Remove(h);}}
                public static bool NeedsWork(bool original,Host h)
                {
                    if(original)return true;
                    Context c;if(Contexts.TryGetValue(h,out c)){if(c.Failed)return false;if(c.Controller.HasUnits)return true;}
                    var commands=GroundCommandsNative.Current(h);foreach(var o in commands.Orders)return true;
                    return false;
                }
                public static void Step(Host h,float dt)
                {
                    if(!h.CityReady || h.environment==null || h.combat==null || h.waves==null){Stop(h);return;}
                    if(h.paused || dt<=0)return;
                    var commands=GroundCommandsNative.Current(h);Context c;
                    bool any=false;foreach(var o in commands.Orders){any=true;break;}
                    if(!Contexts.TryGetValue(h,out c))
                    {
                        if(!any)return;
                        c=new Context{Host=h,City=h.sessionCity,Simulation=h.combat};
                        // Fix54: direct driving replaces route planning for player armor (orders move on the same frame).
                        c.Controller=new GroundDirectDriveController(h.environment,h.combat,c.Clear,c.Surface);Contexts.Add(h,c);
                    }
                    if(c.City!=h.sessionCity || c.Simulation!=h.combat){Stop(h);return;}
                    c.Players.Clear();var live=c.Live;live.Clear();
                    foreach(var v in h.antiTanks)
                    {
                        if(v.Health<=0 || v.Team!=GroundTeam.Defender || !h.visuals.ContainsKey(v.Id))continue;
                        var e=GroundPlayerArmorCatalog.Find(h.visuals[v.Id].ModelName);if(e==null)continue;/* Fix55d: battery howitzers drive too (move orders only) */
                        GroundPlayerAttackUnit p;
                        if(!c.Descriptors.TryGetValue(v.Id,out p)||p.Vehicle!=v)
                        {
                            var settings=GroundWaveDeployment.Settings(h.waves);var m=e.Armor==ArmorClass.Heavy?settings.HeavyMovement:settings.LightMovement;
                            p=new GroundPlayerAttackUnit{Vehicle=v,Movement=GroundDirectDriveController.Boost(m,e.Armor==ArmorClass.Heavy,e.Radius)};c.Descriptors[v.Id]=p;
                        }
                        c.Players.Add(p);live.Add(v.Id);
                    }
                    var removed=c.Removed;removed.Clear();foreach(int id in c.Descriptors.Keys)if(!live.Contains(id))removed.Add(id);foreach(int id in removed){c.Descriptors.Remove(id);c.Speeds.Remove(id);}
                    PlanningFrameBudget.Begin(UnityEngine.Time.frameCount);
                    if(c.Failed){foreach(var o in commands.Orders){o.Status="Navigation unavailable; holding position";o.TargetId=0;}return;}
                    try
                    {
                        c.Controller.Update(commands,c.Players,h.waves.Units,h.combat.SimulationTime,dt);
                        // Fix55d: a unit back at base turns to its home heading.
                        foreach(var p in c.Players){System.Numerics.Quaternion home;if(commands.TakeFacing(p.Vehicle.Id,out home)){p.Vehicle.Mount.HullRotation=home;p.Vehicle.Mount.HullVelocity=Vector3.Zero;}}
                        // Fix54: moving armor is fitted to the ground every tick (4 height reads); fast units no longer float or dig in.
                        {
                            foreach(var p in c.Players)if(p.Vehicle.Mount.HullVelocity.LengthSquared()>.01f)
                            {int prior=GroundPlayerNavigationScope.IgnoredVehicle;
                                var priorMover=GroundPlayerNavigationScope.MovingVehicle;
                                long began=Stopwatch.GetTimestamp();
                                try
                                {
                                    GroundPlayerNavigationScope.IgnoredVehicle=p.Vehicle.Id;
                                    GroundPlayerNavigationScope.MovingVehicle=p.Vehicle;
                                    h.FitToTerrain(p.Vehicle);
                                }
                                finally
                                {
                                    GroundPlayerNavigationScope.IgnoredVehicle=prior;
                                    GroundPlayerNavigationScope.MovingVehicle=priorMover;
                                    PlanningFrameBudget.Charge(Stopwatch.GetTimestamp()-began);
                                }}
                        }
                    }
                    catch(Exception error)
                    {
                        c.Controller.Dispose();c.Failed=true;commands.Notify("Player attack navigation unavailable; units holding. See mod log.");
                        foreach(var o in commands.Orders){o.Status="Navigation unavailable; holding position";o.TargetId=0;}
                        WarSkylinesII.WarLog.Warn("PLAYER ATTACK ORDERS: "+error.GetBaseException().Message);
                    }
                }
                // Leave ordered armor out of automatic target selection; stationary defenses retain their original director.
                // Leave ordered armor out of automatic target selection; stationary defenses retain their original director.
                // Fix55: the player's howitzers are driven by the battery driver, never by the anti-tank director.
                static readonly List<GroundVehicle> Unordered=new List<GroundVehicle>();
                public static void Defenders(AntiTankDirector director,GroundSimulation sim,IList<GroundVehicle> defenses,IReadOnlyList<GroundUnitMotion> attackers,float dt,Host h)
                {
                    var commands=GroundCommandsNative.State(h);bool any=false;foreach(var o in commands.Orders){any=true;break;}
                    bool batteries=false;foreach(var v in defenses)if(GroundPlayerBatteryNative.Is(h,v)){batteries=true;break;}
                    if(!any&&!batteries){director.Update(sim,defenses,attackers,dt);return;}
                    Context c;bool failed=Contexts.TryGetValue(h,out c)&&c.Failed;
                    var automatic=Unordered;automatic.Clear();
                    foreach(var v in defenses)if(!GroundPlayerBatteryNative.Is(h,v)&&(failed||commands.Order(v.Id)==null))automatic.Add(v);
                    director.Update(sim,automatic,attackers,dt);
                    if(batteries)GroundPlayerBatteryNative.Update(h,sim,defenses,attackers);
                }
            }
        }
    }
}
