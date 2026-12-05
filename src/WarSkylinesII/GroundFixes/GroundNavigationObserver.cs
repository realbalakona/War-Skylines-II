using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using Host=WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using WarSkylinesII.Navigation;
using static GroundInvasion.GridRoutePlanner;
using static GroundInvasion.InvasionWaveController;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using static WarSkylinesII.GroundIntegration.GroundWorldAdapter;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
     // Embed beneath GroundInvasionSystem. Observe after wave/combat movement, not per render.
     internal static class GroundNavigationObserver
     {
      public static readonly bool Enabled=string.Equals(Environment.GetEnvironmentVariable("WSII_NAV_DEBUG"),"1",StringComparison.Ordinal);
      private sealed class History{public Vector3 Last;public bool HasLast;public double LastTime;}
      private sealed class Session{public double Next,Last;public int Cursor;public readonly Dictionary<int,History> Units=new Dictionary<int,History>();}
      private static readonly ConditionalWeakTable<Host,Session> Sessions=new ConditionalWeakTable<Host,Session>();
      private static string F(float value){return value.ToString("F2",CultureInfo.InvariantCulture);}
      private static string V(Vector3 p){return F(p.X)+","+F(p.Y)+","+F(p.Z);}
      public static void Observe(Host host)
      {
       if(!Enabled||host.combat==null||host.waves==null)return;
       var session=Sessions.GetOrCreateValue(host);double now=host.combat.SimulationTime;
       if(now<session.Last){session.Next=now;session.Units.Clear();}session.Last=now;
       if(now<session.Next)return;session.Next=now+10;
       WarSkylinesII.WarLog.Info("GROUND NAV: t="+now.ToString("F2",CultureInfo.InvariantCulture)+" objective="+V(GroundArrivalDriver.CityObjective(host.waves))+" active="+host.waves.ActiveUnitCount+" roadNodes="+host.environment.Roads.Count+" terrainRevision="+host.environment.Revision+" plannerCache="+GroundArrivalDriver.Planner(host.waves).CachedSampleCount+" "+GroundGridNavigation.Status(GroundArrivalDriver.Planner(host.waves))+" "+GroundSurfaceDriver.RoadStatus(host.environment)+" optional diagnostics; not FPS measurements");
       int emitted=0,visited=0;int total=host.waves.Units.Count;
       for(int offset=0;offset<total;offset++)
       {
        var unit=host.waves.Units[(session.Cursor+offset)%total];visited=offset+1; if(unit.Outcome!=GroundUnitOutcome.Moving)continue;if(emitted++>=5){visited=offset;break;}
        var vehicle=unit.Vehicle;History history;
        if(!session.Units.TryGetValue(vehicle.Id,out history)){if(session.Units.Count>=16)session.Units.Clear();history=new History();session.Units[vehicle.Id]=history;}
        float displacement=history.HasLast?Vector3.Distance(history.Last,vehicle.Mount.HullPosition):0;
        double elapsed=history.HasLast?now-history.LastTime:0;history.Last=vehicle.Mount.HullPosition;history.HasLast=true;history.LastTime=now;
        int count=unit.Route==null?0:unit.Route.Count,waypoint=Math.Max(0,Math.Min(unit.Waypoint,Math.Max(0,count-1)));Vector3 next=count==0?vehicle.Mount.HullPosition:unit.Route[waypoint];
        double remaining=count==0?0:GridRoutePlanner.HorizontalDistance(vehicle.Mount.HullPosition,next);int inspected=0;
        for(int i=waypoint+1;i<count&&inspected++<256;i++)remaining+=GridRoutePlanner.HorizontalDistance(unit.Route[i-1],unit.Route[i]);
        var raid=GroundRaidRuntime.State(unit);var approach=GroundApproachRuntime.State(unit);
        WarSkylinesII.WarLog.Info("GROUND NAV UNIT: id="+vehicle.Id+" state="+unit.MotionState+" pos="+V(vehicle.Mount.HullPosition)+" next="+V(next)+" waypoint="+waypoint+"/"+count+" remaining="+remaining.ToString("F1",CultureInfo.InvariantCulture)+(inspected>=256?"+ capped":"")+" displacement="+F(displacement)+" sampleSeconds="+elapsed.ToString("F1",CultureInfo.InvariantCulture)+" travelled="+F(unit.DistanceTravelled)+" speed="+F(unit.Speed)+" hold="+unit.HoldPosition+" immobilized="+vehicle.MobilityDisabled+" health="+F(vehicle.Health)+" stall="+F(unit.StallSeconds)+" reverse="+F(unit.RecoverySeconds)+" repaths="+unit.Repaths+" approach="+approach.Active+" approachTarget="+approach.TargetId+" approachGoal="+V(approach.Goal)+" raidBlocked="+(raid!=null&&raid.AttackBlocked)+" nextRetry="+(raid==null?0:raid.NextRetry).ToString("F1",CultureInfo.InvariantCulture)+" retreat="+(raid!=null&&raid.Session.Retreating)+" "+GroundProgressDriver.Status(unit)+" "+GroundArrivalDriver.Status(unit));
       }
       if(total>0)session.Cursor=(session.Cursor+Math.Max(1,visited))%total;
      }
     }
    }
}
