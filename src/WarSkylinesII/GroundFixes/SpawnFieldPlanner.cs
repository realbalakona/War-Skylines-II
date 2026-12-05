using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
namespace GroundInvasion
{
 public sealed class SpawnFieldResult
 {
  public IncrementalWavePlan Accepted;public int AcceptedLane=-1;
  public readonly List<int> Ranked=new List<int>();public readonly List<double> RankedDistance=new List<double>();
  public readonly List<string> Rejections=new List<string>();
  public int LanesChecked,LanesReached,Floods,FloodExpanded,FloodSources,CorridorRepairs,BlockedCells,FallbackLanes;
  public long FieldTicks,FieldSampleTicks;public bool FellBack;public string Phase="Preparing",Failure;
 }

 // Fix47 spawn planner: one flood from the city ranks the accepted map-edge lanes by route distance;
 // lanes are tried in that order (with a variety rule) and the first complete formation that passes the
 // caller's final verification is deployed. Lanes the coarse field cannot reach fall back to the
 // per-lane Fix46 search. Final verification (SpawnFinalValidation) remains the only safety proof.
 public static class SpawnFieldPlanner
 {
  public const int LanesPerFlood=3,MaximumCorridorRetries=4,RepairExpansions=8000;
  public const float MaximumLeg=1000f;

  public static IEnumerator<int> Run(IncrementalNavigation nav,SpawnGroundField field,SpawnPlacementResult placements,IList<Vector3> city,
   InvasionWaveSettings settings,int waveNumber,SpawnFieldResult result,Func<IncrementalWavePlan,IEnumerator<int>> verify,Func<bool> verified,
   Func<RoadSnapshot,IEnumerator<int>> copyRoads=null)
  {
   if(placements==null||!placements.Success||placements.Accepted.Count==0){result.Failure="No placement candidates";yield break;}
   var lanes=placements.Accepted;var starts=new List<Vector3>();foreach(var c in lanes)starts.Add(c.Position);
   var cellLane=new Dictionary<int,int>();
   for(int i=0;i<lanes.Count;i++){int cell=field.CellOf(lanes[i].Position);if(cell>=0&&!cellLane.ContainsKey(cell))cellLane[cell]=i;}
   var tried=new HashSet<int>();bool reflood=true;SpawnGroundField.Flood flood=null;var reached=new List<int>();
   for(int round=0;round<64;round++)
   {
    if(reflood)
    {
     result.Phase="Building ground map";var holder=new SpawnGroundField.Flood[1];
     using(var w=field.Begin(nav,city,starts,holder))while(w.MoveNext()){result.Phase="Building ground map ("+field.CellSamples+" cells)";yield return 0;}
     flood=holder[0];result.Floods++;reached.Clear();reflood=false;result.FloodSources=flood.Sources;
    }
    // Reach the next few untried lanes in route-distance order.
    int wanted=Math.Min(cellLane.Count,reached.Count+LanesPerFlood);
    while(reached.Count<wanted&&!flood.Exhausted)
    {
     using(var w=field.Advance(nav,flood,cellLane.Keys,wanted,reached))while(w.MoveNext()){result.Phase="Building ground map ("+field.CellSamples+" cells, "+reached.Count+"/"+wanted+" approaches reached)";yield return 0;}
     if(flood.Heap.Count==0)break;
    }
    result.FieldTicks+=flood.Ticks;result.FieldSampleTicks+=flood.SampleTicks;flood.Ticks=flood.SampleTicks=0;result.FloodExpanded=flood.Expanded;
    var order=new List<int>();foreach(int cell in reached){int lane=cellLane[cell];if(!tried.Contains(lane))order.Add(cell);}
    if(order.Count==0)break;
    result.LanesReached=Math.Max(result.LanesReached,reached.Count);
    // Variety: consecutive waves start from different lanes among the best three of this batch.
    int first=waveNumber%Math.Min(LanesPerFlood,order.Count);if(first>0){int pick=order[first];order.RemoveAt(first);order.Insert(0,pick);}
    bool needReflood=false;
    foreach(int cell in order)
    {
     int lane=cellLane[cell];var candidate=lanes[lane];if(tried.Contains(lane))continue;
     result.Ranked.Add(candidate.Id);result.RankedDistance.Add(flood.Distance[cell]);
     result.Phase="Checking approach "+(result.LanesChecked+1)+" (lane "+(candidate.Id+1)+")";
     var corridor=new List<Vector3>();var goal=new Vector3[1];int blocked=-1;string failure=null;
     using(var w=Corridor(nav,field,flood,cell,settings,corridor,goal,result,b=>blocked=b,f=>failure=f))while(w.MoveNext())yield return 0;
     if(blocked>=0){field.Block(blocked);result.BlockedCells++;needReflood=true;result.Rejections.Add(candidate.Id+": corridor blocked at a field cell; reflooding");break;}
     tried.Add(lane);result.LanesChecked++;
     if(failure!=null){result.Rejections.Add(candidate.Id+": "+failure);continue;}
     var formation=new SpawnApproachPlanner.FormationResult();var scratch=new SpawnApproachResult();
     using(var w=SpawnApproachPlanner.Formation(nav,candidate,settings,goal[0],corridor,scratch,formation))while(w.MoveNext())yield return 0;
     if(formation.Plan==null){result.Rejections.Add(candidate.Id+": formation connectors ("+formation.Why+")");continue;}
     formation.Plan.Success=true;formation.Plan.ValidatedRevision=int.MinValue;
     result.Phase="Final check of approach "+result.LanesChecked+" (lane "+(candidate.Id+1)+")";
     using(var w=verify(formation.Plan))while(w.MoveNext())yield return 0;
     if(verified()){result.Accepted=formation.Plan;result.AcceptedLane=candidate.Id;result.Phase="Approach "+result.LanesChecked+" verified";yield break;}
     result.Rejections.Add(candidate.Id+": final verification rejected");
    }
    if(needReflood){reflood=true;continue;}
    if(flood.Exhausted&&reached.Count>=cellLane.Count)break;
    if(flood.Exhausted&&order.Count==0)break;
   }
   // Lanes the coarse field did not reach (or did not succeed through) get the per-lane Fix46 search.
   var rest=new SpawnPlacementResult{Success=true,Revision=placements.Revision};
   foreach(var c in lanes)if(!tried.Contains(lanes.IndexOf(c)))rest.Accepted.Add(c);
   if(rest.Accepted.Count==0){result.Failure="No approach passed final verification";yield break;}
   result.FellBack=true;result.FallbackLanes=rest.Accepted.Count;result.Phase="Checking remaining approaches individually";
   var roads=new RoadSnapshot();if(copyRoads!=null)using(var w=copyRoads(roads))while(w.MoveNext())yield return 0;
   var legacy=new SpawnApproachResult();
   using(var w=SpawnApproachPlanner.Build(nav,roads,rest,settings,SpawnApproachPlanner.ExpansionsPerApproach,waveNumber,legacy,true))while(w.MoveNext()){result.Phase="Checking remaining approaches individually: "+legacy.Phase;yield return 0;}
   foreach(var r in legacy.Rejections)result.Rejections.Add(r);
   for(int i=0;i<legacy.Plans.Count;i++)
   {
    using(var w=verify(legacy.Plans[i]))while(w.MoveNext())yield return 0;
    if(verified()){result.Accepted=legacy.Plans[i];result.AcceptedLane=legacy.CandidateIds[i];yield break;}
   }
   result.Failure=legacy.Failure??"No approach passed final verification";
  }

  // Corridor from a lane start along the field's parent pointers to a city source cell: straight runs
  // merge into legs (<= MaximumLeg), every leg is proven with Segment; a failing leg is repaired locally
  // with the fine raster search; if that fails the leg's far cell is reported as blocked.
  static IEnumerator<int> Corridor(IncrementalNavigation nav,SpawnGroundField field,SpawnGroundField.Flood flood,int cell,InvasionWaveSettings settings,
   List<Vector3> corridor,Vector3[] goal,SpawnFieldResult result,Action<int> block,Action<string> fail)
  {
   float radius=Math.Max(settings.HeavyMovement.Radius,settings.LightMovement.Radius);
   var cells=field.PathFrom(flood,cell);
   if(cells.Count==0||!flood.Source[cells[cells.Count-1]]){fail("field path does not reach the city");yield break;}
   // Waypoints: lane start, turning points of the cell path, source cell centre (within 200 m of a city site).
   var points=new List<Vector3>();var owners=new List<int>();
   for(int i=0;i<cells.Count;i++)
   {
    bool keep=i==0||i==cells.Count-1;
    if(!keep)
    {
     int a=cells[i-1],b=cells[i],c=cells[i+1];
     int d1x=b%field.Width-a%field.Width,d1z=b/field.Width-a/field.Width,d2x=c%field.Width-b%field.Width,d2z=c/field.Width-b/field.Width;
     keep=d1x!=d2x||d1z!=d2z||IncrementalNavigation.Distance(points[points.Count-1],field.Point(flood,b))>=MaximumLeg;
    }
    if(keep){points.Add(field.Point(flood,cells[i]));owners.Add(cells[i]);}
    if(i%64==63)yield return 0;
   }
   goal[0]=points[points.Count-1];
   corridor.Add(points[0]);
   for(int i=1;i<points.Count;i++)
   {
    var a=corridor[corridor.Count-1];var b=points[i];
    var leg=new IncrementalNavigation.SegmentResult();
    using(var w=nav.Segment(a,b,radius,leg))while(w.MoveNext())yield return 0;
    if(leg.Success){Append(corridor,a,b,leg.Profile);continue;}
    result.CorridorRepairs++;
    var repair=new IncrementalNavigation.Result();
    using(var w=SpawnRasterRoute.Find(nav,settings.Navigation,a,b,radius,repair,RepairExpansions))while(w.MoveNext())yield return 0;
    if(repair.Success&&repair.Route.Count>=2){for(int k=1;k<repair.Route.Count;k++)corridor.Add(repair.Route[k]);continue;}
    // Unreachable at fine resolution: block the far cell (never the city source end) and reflood.
    int far=owners[i];if(flood.Source[far])far=owners[i-1];
    if(far==cell){fail("lane start cannot leave its cell ("+repair.Failure+")");yield break;}
    block(far);yield break;
   }
  }

  static void Append(List<Vector3> route,Vector3 a,Vector3 b,List<Vector3> profile)
  {
   bool planar=true;
   for(int j=1;j<profile.Count-1&&planar;j++)if(Math.Abs(profile[j].Y-Vector3.Lerp(a,b,(float)j/(profile.Count-1)).Y)>.05f)planar=false;
   if(planar||profile.Count<2)route.Add(profile.Count>0?profile[profile.Count-1]:b);
   else for(int j=1;j<profile.Count;j++)route.Add(profile[j]);
  }
 }
}
