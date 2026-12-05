using System;using System.Collections.Generic;using System.Numerics;
namespace GroundInvasion {
 public sealed class RoadSnapshot {public readonly List<Vector3> Points=new List<Vector3>();public readonly List<List<int>> Links=new List<List<int>>();}
 public static class IncrementalRoadRoute {
  // Fix44: connector search radius is a parameter. Fix46: spawn planning, combat travel routes and the
  // artillery escort probe all pass SpawnRoadLimits.RoadSearchRadius (1000 m) with compact profiles.
  public const float DefaultSearchRadius=240f;
  const int ScanBatch=256;
  // Fix44 (spawn only): a level leg keeps one waypoint, like SpawnApproachPlanner.AcrossMap, so a
  // validated 9 km road corridor is not rejected by the 4096-point profile cap (~4 km at 1 point/m).
  static bool Planar(Vector3 a,Vector3 b,List<Vector3> profile){for(int j=1;j<profile.Count-1;j++)if(Math.Abs(profile[j].Y-Vector3.Lerp(a,b,(float)j/(profile.Count-1)).Y)>.05f)return false;return profile.Count>=2;}
  struct Entry {public int I,Sequence;public double Distance,Priority;}
  sealed class Order:IComparer<Entry>{public int Compare(Entry a,Entry b){int c=a.Priority.CompareTo(b.Priority);if(c!=0)return c;c=a.Distance.CompareTo(b.Distance);return c!=0?c:a.Sequence.CompareTo(b.Sequence);}}
  static void Nearest(List<int> list,List<double> distances,RoadSnapshot graph,int i,Vector3 point,float searchRadius){double d=IncrementalNavigation.Distance(graph.Points[i],point);if(d>searchRadius)return;int at=0;while(at<list.Count&&distances[at]<=d)at++;if(at<8){list.Insert(at,i);distances.Insert(at,d);if(list.Count>8){list.RemoveAt(8);distances.RemoveAt(8);}}}
  public static IEnumerator<int> Find(RoadSnapshot graph,IncrementalNavigation planner,Vector3 start,Vector3 goal,float radius,IncrementalNavigation.Result result,int maximumExpanded=12000){return Find(graph,planner,start,goal,radius,result,maximumExpanded,DefaultSearchRadius);}
  public static IEnumerator<int> Find(RoadSnapshot graph,IncrementalNavigation planner,Vector3 start,Vector3 goal,float radius,IncrementalNavigation.Result result,int maximumExpanded,float searchRadius,bool compactProfile=false){
   var starts=new List<int>();var ends=new List<int>();var startDistances=new List<double>();var endDistances=new List<double>();int count=graph.Points.Count;if(count==0)yield break;
   if(float.IsNaN(searchRadius)||searchRadius<=0)searchRadius=DefaultSearchRadius;
   for(int i=0;i<count;i++){Nearest(starts,startDistances,graph,i,start,searchRadius);Nearest(ends,endDistances,graph,i,goal,searchRadius);if(i%ScanBatch==ScanBatch-1)yield return 0;}
   var endSet=new HashSet<int>();foreach(int i in ends){var s=new IncrementalNavigation.SegmentResult();using(var w=planner.Segment(graph.Points[i],goal,radius,s))while(w.MoveNext())yield return 0;if(s.Success)endSet.Add(i);}if(endSet.Count==0)yield break;
   var distance=new double[count];var parent=new int[count];for(int i=0;i<count;i++){distance[i]=double.PositiveInfinity;parent[i]=-1;if(i%ScanBatch==ScanBatch-1)yield return 0;}
   // A* ordering (straight-line distance to the goal is a lower bound on road distance), so a
   // long map-edge approach does not expand the whole network radially.
   int sequence=0;var queue=new SortedSet<Entry>(new Order());foreach(int i in starts){var s=new IncrementalNavigation.SegmentResult();using(var w=planner.Segment(start,graph.Points[i],radius,s))while(w.MoveNext())yield return 0;if(s.Success){distance[i]=IncrementalNavigation.Distance(start,graph.Points[i]);queue.Add(new Entry{I=i,Distance=distance[i],Priority=distance[i]+IncrementalNavigation.Distance(graph.Points[i],goal),Sequence=sequence++});}}
   int expanded=0;
   while(queue.Count>0&&expanded<Math.Min(12000,maximumExpanded)){var e=queue.Min;queue.Remove(e);yield return 0;if(e.Distance>distance[e.I])continue;expanded++;result.Expanded++;
    if(endSet.Contains(e.I)){var route=new List<Vector3>{goal};int at=e.I;while(at>=0){route.Add(graph.Points[at]);at=parent[at];yield return 0;}route.Add(start);route.Reverse();var profile=new List<Vector3>{start};for(int i=1;i<route.Count;i++){var leg=new IncrementalNavigation.SegmentResult();using(var w=planner.Segment(route[i-1],route[i],radius,leg))while(w.MoveNext())yield return 0;if(!leg.Success)yield break;if(compactProfile&&Planar(route[i-1],route[i],leg.Profile))profile.Add(leg.Profile[leg.Profile.Count-1]);else for(int j=1;j<leg.Profile.Count;j++){profile.Add(leg.Profile[j]);yield return 0;}if(profile.Count>4096){result.Failure="RoadProfileLimit";yield break;}}result.Route=profile;result.Success=true;yield break;}
    foreach(int j in graph.Links[e.I]){yield return 0;if(j<0||j>=count)continue;double next=e.Distance+IncrementalNavigation.Distance(graph.Points[e.I],graph.Points[j]);if(next>=distance[j])continue;var leg=new IncrementalNavigation.SegmentResult();using(var w=planner.Segment(graph.Points[e.I],graph.Points[j],radius,leg))while(w.MoveNext())yield return 0;if(!leg.Success)continue;distance[j]=next;parent[j]=e.I;queue.Add(new Entry{I=j,Distance=next,Priority=next+IncrementalNavigation.Distance(graph.Points[j],goal),Sequence=sequence++});}
   }
   if(!result.Success&&string.IsNullOrEmpty(result.Failure))result.Failure=expanded>=Math.Min(12000,maximumExpanded)?"RoadExpansionBudget":"RoadDisconnected";
  }
 }
}
