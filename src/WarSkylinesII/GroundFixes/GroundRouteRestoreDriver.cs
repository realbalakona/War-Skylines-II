using System;using System.Collections.Generic;using System.Numerics;
using GroundInvasion;
using static GroundInvasion.GridRoutePlanner;
using static GroundInvasion.InvasionWaveController;

namespace GroundInvasion
{
    partial class InvasionWaveController
    {
    internal static class GroundRouteRestoreDriver {
     public static void Restore(InvasionWaveController wave,GroundUnitMotion unit,GroundApproachState state){
      var previous=state.PreviousRoute;var position=unit.Vehicle.Mount.HullPosition;state.Active=false;state.TargetId=0;state.PreviousRoute=null;
      var oldWork=GroundGridNavigation.CurrentWork;var oldGuard=NavigationWorkBudget.Guard;
      if(oldWork==null){GroundGridNavigation.CurrentWork=new GroundGridNavigation.Work{Remaining=12000,ExternalRemaining=250000};NavigationWorkBudget.Guard=GroundGridNavigation.ChargeExternal;}
      try{
       if(previous!=null&&previous.Count>1&&previous.Count<=4096){int closest=-1;double best=double.MaxValue;for(int i=Math.Max(1,state.PreviousWaypoint);i<previous.Count;i++){double d=GridRoutePlanner.HorizontalDistance(position,previous[i]);if(d<best){best=d;closest=i;}}
        for(int skip=0;closest>=1&&skip<4&&closest+skip<previous.Count;skip++){
         var route=new List<Vector3>{position};for(int i=closest+skip;i<previous.Count;i++)route.Add(previous[i]);bool clear=true;
         for(int i=1;i<route.Count;i++)if(!wave.planner.IsSegmentPassable(route[i-1],route[i],unit.Movement.Radius)){clear=false;break;}
         if(clear){unit.Route=route;unit.Waypoint=1;unit.ShortcutWaypoint=-1;return;}if(GroundGridNavigation.CurrentWork.Exhausted)break;
        }
       }
      }finally{if(oldWork==null){GroundGridNavigation.CurrentWork=null;NavigationWorkBudget.Guard=oldGuard;}}
      // Fix50: the return route is a queued bounded search; the unit holds position until it arrives.
      Vector3 goal=GroundRaidRuntime.Goal(wave.objective,unit);
      unit.Route=new List<Vector3>{position,position};unit.Waypoint=1;unit.Speed=0;unit.Vehicle.Mount.HullVelocity=Vector3.Zero;unit.MotionState="Planning return route";
      Action<GroundUnitMotion> blocked=u=>{u.MotionState="Approach recovery blocked; retrying";var raid=GroundRaidRuntime.State(u);if(raid!=null){raid.AttackBlocked=true;raid.NextRetry=wave.simulation.SimulationTime+5;}};
      if(!GroundMotionDriver.RequestRoute(wave,unit,position,goal,null,u=>{u.RecoverySeconds=0;u.Repaths=0;u.StallSeconds=0;},GroundMotionDriver.RepathBudget,blocked))blocked(unit);
     }
    }
    }
}
