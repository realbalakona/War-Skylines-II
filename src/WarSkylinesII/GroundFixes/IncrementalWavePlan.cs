using System;using System.Collections.Generic;using System.Numerics;
using GroundInvasion;
using static GroundInvasion.InvasionWaveController;
namespace GroundInvasion {
 public sealed class PlannedGroundUnit {public string Model,Role;public ArmorClass Armor;public GroundMovementSettings Movement;public List<Vector3> Route;public Vector3? ForwardPost;}
 public sealed class IncrementalWavePlan {
  public bool ArtilleryStaging;public Func<int,PlannedGroundUnit,GroundVehicle> UnitFactory;public bool RequireRevisionMatch;public IList<Vector3> PlacementSeeds;public long ValidationTicks,FactoryTicks,WorstFactoryTicks;public Func<bool> IsCancelled;public readonly List<int> CreatedIds=new List<int>();public readonly List<PlannedGroundUnit> Units=new List<PlannedGroundUnit>();public bool Success;public string Failure="",LastRouteFailure="";public int RequestedHeavy,RequestedLight;public int RouteAttempts,RejectedSeparation,Expanded,ValidatedRevision;public Vector3 Objective;
  public IEnumerator<int> Build(IncrementalNavigation planner,RoadSnapshot roads,InvasionWaveSettings settings,Vector3 center,Vector3 objective){
   planner.TravelWeighted=true;Objective=objective;Units.Clear();Success=false;RequestedHeavy=settings.HeavyCount;RequestedLight=settings.LightCount;int requested=settings.HeavyCount+settings.LightCount;float step=2*Math.Max(settings.HeavyMovement.Radius,settings.LightMovement.Radius)+settings.SpawnSeparation;
   var candidates=new List<Vector3>{center};var direction=objective-center;direction.Y=0;if(direction.LengthSquared()<.01)direction=Vector3.UnitZ;direction=Vector3.Normalize(direction);
   // Nearby connected-road candidates are ranked incrementally, not by a full sort.
   if(PlacementSeeds==null){
   var nearest=new List<int>();for(int i=0;i<roads.Points.Count;i++){double d=IncrementalNavigation.Distance(center,roads.Points[i]);if(d<=settings.SpawnSearchRadius){int at=0;while(at<nearest.Count&&IncrementalNavigation.Distance(center,roads.Points[nearest[at]])<=d)at++;if(at<8){nearest.Insert(at,i);if(nearest.Count>8)nearest.RemoveAt(8);}}yield return 0;}
   foreach(int i in nearest){candidates.Add(roads.Points[i]);yield return 0;}
   var roadAxis=direction;if(nearest.Count>1){var tangent=roads.Points[nearest[1]]-roads.Points[nearest[0]];tangent.Y=0;if(tangent.LengthSquared()>1)roadAxis=Vector3.Normalize(tangent);}else if(nearest.Count==1&&roads.Links[nearest[0]].Count>0){var tangent=roads.Points[roads.Links[nearest[0]][0]]-roads.Points[nearest[0]];tangent.Y=0;if(tangent.LengthSquared()>1)roadAxis=Vector3.Normalize(tangent);}
   for(int i=1;i<=8;i++){float distance=((i+1)/2)*(i%2==1?1:-1)*step;candidates.Add(center+roadAxis*distance);if(Vector3.Dot(roadAxis,direction)<.98f)candidates.Add(center+direction*distance);yield return 0;}
   for(int i=0;candidates.Count<settings.MaximumSpawnCandidates;i++){double angle=i*2.399963229728653;float distance=step*.6f*(float)Math.Sqrt(i+1);candidates.Add(center+new Vector3((float)Math.Cos(angle)*distance,0,(float)Math.Sin(angle)*distance));yield return 0;}
   if(candidates.Count>settings.MaximumSpawnCandidates)candidates.RemoveRange(settings.MaximumSpawnCandidates,candidates.Count-settings.MaximumSpawnCandidates);
   }else{candidates.Clear();foreach(var position in PlacementSeeds){candidates.Add(position);yield return 0;}}
   int routesPerUnit=Math.Max(1,settings.MaximumRouteAttempts/requested),nodesPerUnit=Math.Max(1,settings.MaximumPlanningNodesPerWave/requested);
   for(int i=0;i<requested;i++){
    ArmorClass armor=i<settings.HeavyCount?ArmorClass.Heavy:ArmorClass.Light;var movement=armor==ArmorClass.Heavy?settings.HeavyMovement:settings.LightMovement;PlannedGroundUnit unit=null;int routeCalls=0,expanded=0;
    foreach(var candidate in candidates){
     yield return 0;if(IncrementalNavigation.Distance(candidate,center)>settings.SpawnSearchRadius||IncrementalNavigation.Distance(candidate,objective)<=settings.ArrivalRadius+movement.Radius)continue;
     bool clear=true;foreach(var prior in Units){if(IncrementalNavigation.Distance(candidate,prior.Route[0])<movement.Radius+prior.Movement.Radius+settings.SpawnSeparation){clear=false;break;}}if(!clear){RejectedSeparation++;continue;}
     var sample=new NavigationSample();using(var w=planner.Sample(candidate,movement.Radius,sample))while(w.MoveNext())yield return 0;if(!planner.Passable(sample))continue;var point=new Vector3(candidate.X,sample.Value.Height,candidate.Z);
     List<Vector3> route=null;
     foreach(var prior in Units){if(prior.Movement.Radius<movement.Radius||IncrementalNavigation.Distance(point,prior.Route[0])>80)continue;for(int j=1;j<Math.Min(prior.Route.Count,5);j++){var connector=new IncrementalNavigation.SegmentResult();using(var w=planner.Segment(point,prior.Route[j],movement.Radius,connector))while(w.MoveNext())yield return 0;if(connector.Success){route=connector.Profile;for(int k=j+1;k<prior.Route.Count;k++){route.Add(prior.Route[k]);yield return 0;}break;}}if(route!=null)break;}
     if(route==null&&routeCalls<routesPerUnit&&RouteAttempts<settings.MaximumRouteAttempts&&expanded<nodesPerUnit&&Expanded<settings.MaximumPlanningNodesPerWave){
      routeCalls++;RouteAttempts++;var travel=new GroundTravelRoute.Result();using(var w=GroundTravelRoute.Find(planner,roads,point,objective,movement.Radius,movement.Speed,travel,Math.Min(nodesPerUnit-expanded,settings.MaximumPlanningNodesPerWave-Expanded)))while(w.MoveNext())yield return 0;var result=new IncrementalNavigation.Result{Success=travel.Success,Route=travel.Route??new List<Vector3>(),Expanded=travel.Expanded,Failure=travel.Failure};
      if(!result.Success)LastRouteFailure=result.Failure;expanded+=result.Expanded;Expanded+=result.Expanded;if(result.Success)route=result.Route;
     }
     if(route!=null&&route.Count>1){var reduced=new IncrementalNavigation.Result();using(var w=planner.Reduce(route,movement.Radius,reduced))while(w.MoveNext())yield return 0;route=reduced.Route;unit=new PlannedGroundUnit{Armor=armor,Movement=movement,Route=route};break;}
    }
    if(unit==null){Failure="No complete safe formation: "+Units.Count+"/"+requested+" planned; routes="+RouteAttempts+" expanded="+Expanded+" lastRouteFailure="+LastRouteFailure;Units.Clear();yield break;}Units.Add(unit);
   }
   // A changing world cannot validate merely its first placement. Recheck every route.
   ValidatedRevision=planner.Revision;foreach(var unit in Units)for(int i=1;i<unit.Route.Count;i++){var segment=new IncrementalNavigation.SegmentResult();using(var w=planner.Segment(unit.Route[i-1],unit.Route[i],unit.Movement.Radius,segment))while(w.MoveNext())yield return 0;if(!segment.Success){Failure="Formation invalidated during final route validation";Units.Clear();yield break;}}
   for(int i=0;i<Units.Count;i++)for(int j=i+1;j<Units.Count;j++){if(IncrementalNavigation.Distance(Units[i].Route[0],Units[j].Route[0])<Units[i].Movement.Radius+Units[j].Movement.Radius+settings.SpawnSeparation){Failure="Formation separation changed during planning";Units.Clear();yield break;}yield return 0;}
   if(planner.Revision!=ValidatedRevision){Failure="World changed during final validation";Units.Clear();yield break;}Success=true;
  }
 }
}

namespace GroundInvasion
{
    partial class InvasionWaveController
    {
     internal static class GroundWaveDeployment {
      // Embed under InvasionWaveController. Called only on the simulation thread.
      public static bool Commit(InvasionWaveController wave,IncrementalWavePlan plan){
       if((plan.RequireRevisionMatch&&wave.terrainForRoutes.Revision!=plan.ValidatedRevision)||(plan.IsCancelled!=null&&plan.IsCancelled())||!plan.Success||wave.State!=InvasionWaveState.Ready||(plan.ArtilleryStaging?!GroundArtilleryStaging.Valid(plan,wave.settings.MaxUnits):(plan.RequestedHeavy!=wave.settings.HeavyCount||plan.RequestedLight!=wave.settings.LightCount||plan.Units.Count!=wave.settings.HeavyCount+wave.settings.LightCount)))return false;
       long validationStart=System.Diagnostics.Stopwatch.GetTimestamp();foreach(var slot in plan.Units){GroundTerrainSample sample;var point=slot.Route[0];if(!wave.terrainForRoutes.TrySample(point,slot.Movement.Radius,out sample)||!PhysicsNumbers.Finite(sample.Height)||!PhysicsNumbers.Finite(sample.SlopeDegrees)||sample.IsWater||sample.IsBuilding||sample.SlopeDegrees<0||sample.SlopeDegrees>wave.settings.Navigation.MaximumSlopeDegrees||Math.Abs(sample.Height-point.Y)>.1){wave.LastStartFailure="Placement changed before deployment";plan.ValidationTicks=System.Diagnostics.Stopwatch.GetTimestamp()-validationStart;return false;}}
       for(int i=0;i<plan.Units.Count;i++)for(int j=i+1;j<plan.Units.Count;j++)if(IncrementalNavigation.Distance(plan.Units[i].Route[0],plan.Units[j].Route[0])<plan.Units[i].Movement.Radius+plan.Units[j].Movement.Radius+wave.settings.SpawnSeparation){wave.LastStartFailure="Separation changed before deployment";plan.ValidationTicks=System.Diagnostics.Stopwatch.GetTimestamp()-validationStart;return false;}
       plan.ValidationTicks=System.Diagnostics.Stopwatch.GetTimestamp()-validationStart;wave.units.Clear();
       try{foreach(var slot in plan.Units){if(plan.IsCancelled!=null&&plan.IsCancelled())throw new OperationCanceledException("Wave search cancelled before model creation");while(wave.nextId>0&&wave.simulation.FindVehicle(wave.nextId)!=null)wave.nextId=wave.nextId==int.MaxValue?0:wave.nextId+1;if(wave.nextId<=0)throw new InvalidOperationException("Vehicle identity space exhausted");int id=wave.nextId;wave.nextId=id==int.MaxValue?0:id+1;plan.CreatedIds.Add(id);GroundVehicle vehicle;long factoryStart=System.Diagnostics.Stopwatch.GetTimestamp();try{vehicle=plan.UnitFactory==null?wave.factory(id,slot.Armor):plan.UnitFactory(id,slot);}finally{long elapsed=System.Diagnostics.Stopwatch.GetTimestamp()-factoryStart;plan.FactoryTicks+=elapsed;plan.WorstFactoryTicks=Math.Max(plan.WorstFactoryTicks,elapsed);}if(vehicle==null||vehicle.Id!=id||vehicle.Armor!=slot.Armor)throw new InvalidOperationException("Incompatible vehicle factory");var unit=new GroundUnitMotion{Vehicle=vehicle,Movement=slot.Movement,Route=slot.Route,Waypoint=1,Outcome=GroundUnitOutcome.Moving};vehicle.Mount.HullPosition=slot.Route[0]+Vector3.UnitY*slot.Movement.RideHeight;vehicle.Mount.HullVelocity=Vector3.Zero;var d=(plan.ArtilleryStaging?plan.Objective:slot.Route[1])-slot.Route[0];unit.Yaw=(float)Math.Atan2(d.X,d.Z);vehicle.Mount.HullRotation=Quaternion.CreateFromAxisAngle(Vector3.UnitY,unit.Yaw);unit.ProgressPosition=vehicle.Mount.HullPosition;if(plan.ArtilleryStaging){GroundArtilleryStaging.Mark(vehicle,slot.Role,slot.ForwardPost);GroundArtilleryStaging.Hold(unit);}wave.simulation.AddVehicle(vehicle);wave.units.Add(unit);}
        wave.objective=plan.Objective;wave.waveAge=0;wave.State=InvasionWaveState.Active;foreach(var unit in wave.units)InvasionWaveController.GroundSpawnEventBridge.Raise(wave,unit.Vehicle);return true;
       }catch{foreach(int id in plan.CreatedIds)wave.simulation.RemoveVehicle(id);wave.units.Clear();wave.State=InvasionWaveState.Ready;throw;}
      }
      public static InvasionWaveSettings Settings(InvasionWaveController wave){return wave.settings;}
     }
    }
}
