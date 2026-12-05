using System;
using System.Collections.Generic;
using System.Numerics;
namespace GroundInvasion {
public sealed class RoadNetwork {
 private sealed class Node { internal Vector3 P; internal readonly List<int> Links=new List<int>(); }
 private struct Segment { internal int A,B; internal float HalfWidth; }
 private RoadNetwork published;
 public void Publish(object snapshot){var next=(RoadNetwork)snapshot;if(ReferenceEquals(next,this))throw new ArgumentException("self snapshot");published=next;}
 private readonly List<Node> nodes=new List<Node>();
 private readonly List<Segment> segments=new List<Segment>();
 private readonly Dictionary<long,List<int>> cells=new Dictionary<long,List<int>>();
 private readonly Dictionary<int,int> junctions=new Dictionary<int,int>();
 private readonly Dictionary<int,List<int>> junctionLayers=new Dictionary<int,List<int>>();
 public const float MaximumSurfaceSnap=.75f;
 public int LastExpandedNodes {get;private set;}
 public int LastConnectorChecks {get;private set;}
 public int LastEdgeChecks {get;private set;}
 public int LastSurfaceSegmentsVisited {get;private set;}
 public int LastSurfaceSegmentsOmitted {get;private set;}
 public int LastSurfaceLayersOmitted {get;private set;}
 public string LastFailure {get;private set;}
 public int Count {get{return published==null?nodes.Count:published.Count;}}
 public Vector3 Point(int index){return published==null?nodes[index].P:published.Point(index);}
 public void Clear(){published=null;nodes.Clear();segments.Clear();cells.Clear();junctions.Clear();junctionLayers.Clear();}
 private static long Key(int x,int z){return ((long)x<<32)^(uint)z;}
 private static double Horizontal(Vector3 a,Vector3 b){double x=(double)a.X-b.X,z=(double)a.Z-b.Z;return Math.Sqrt(x*x+z*z);}
 private static bool Finite(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}
 private static bool FiniteVector(Vector3 x){return Finite(x.X)&&Finite(x.Y)&&Finite(x.Z);}
 private int Junction(int id,Vector3 p){
  List<int> choices;
  if(junctionLayers.TryGetValue(id,out choices)){foreach(int candidate in choices)if(Vector3.DistanceSquared(nodes[candidate].P,p)<=.25f)return candidate;}
  else { choices=new List<int>();junctionLayers.Add(id,choices); }
  int index=nodes.Count;nodes.Add(new Node{P=p});choices.Add(index);if(!junctions.ContainsKey(id))junctions.Add(id,index);return index;
 }
 public void AddRoad(int start,int end,IList<Vector3> points,float halfWidth){
  if(points==null||points.Count<2||halfWidth<1||!Finite(halfWidth)||nodes.Count+points.Count>50000)return;
  foreach(var p in points)if(!FiniteVector(p))throw new ArgumentOutOfRangeException("points");
  int a=Junction(start,points[0]);
  for(int i=1;i<points.Count;i++){
   int b;if(i==points.Count-1)b=Junction(end,points[i]);else {b=nodes.Count;nodes.Add(new Node{P=points[i]});}
   if(a==b){a=b;continue;}
   nodes[a].Links.Add(b);nodes[b].Links.Add(a);
   int index=segments.Count;segments.Add(new Segment{A=a,B=b,HalfWidth=halfWidth});
   Vector3 lo=Vector3.Min(nodes[a].P,nodes[b].P)-new Vector3(halfWidth),hi=Vector3.Max(nodes[a].P,nodes[b].P)+new Vector3(halfWidth);
   for(int x=(int)Math.Floor(lo.X/64);x<=(int)Math.Floor(hi.X/64);x++)for(int z=(int)Math.Floor(lo.Z/64);z<=(int)Math.Floor(hi.Z/64);z++){
    long key=Key(x,z);List<int> list;if(!cells.TryGetValue(key,out list)){list=new List<int>();cells.Add(key,list);}list.Add(index);
   }
   a=b;
  }
 }
 // Compare actual published geometry in small steps. Order is part of the road snapshot.
 public static IEnumerator<int> ComparePublication(object current,object candidate,Action<bool> result)
 {
  var older=(RoadNetwork)current;
  var newer=(RoadNetwork)candidate;
  older=older.published??older;
  if(older.segments.Count!=newer.segments.Count||older.nodes.Count!=newer.nodes.Count){result(false);yield break;}
  for(int i=0;i<older.nodes.Count;i++)
  {
   if(older.nodes[i].P!=newer.nodes[i].P){result(false);yield break;}
   yield return 0;
  }
  for(int i=0;i<older.segments.Count;i++)
  {
   var a=older.segments[i];var b=newer.segments[i];
   if(a.A!=b.A||a.B!=b.B||a.HalfWidth!=b.HalfWidth){result(false);yield break;}
   yield return 0;
  }
  result(true);
 }
 // Fix49: exports the published geometry (node points, segment endpoints, half widths) for a ground snapshot.
 public IEnumerator<int> ExportSegments(List<Vector3> points,List<int> a,List<int> b,List<float> halfWidths){if(published!=null){var snapshot=published;using(var work=snapshot.ExportSegments(points,a,b,halfWidths))while(work.MoveNext())yield return 0;yield break;}
  int offset=points.Count;for(int i=0;i<nodes.Count;i++){points.Add(nodes[i].P);if(i%1024==1023)yield return 0;}
  for(int i=0;i<segments.Count;i++){a.Add(offset+segments[i].A);b.Add(offset+segments[i].B);halfWidths.Add(segments[i].HalfWidth);if(i%1024==1023)yield return 0;}
 }
 public IEnumerator<int> CopyGraph(object target){if(published!=null){var snapshot=published;using(var work=snapshot.CopyGraph(target))while(work.MoveNext())yield return 0;yield break;}var graph=(RoadSnapshot)target;
  for(int i=0;i<nodes.Count;i++){graph.Points.Add(nodes[i].P);graph.Links.Add(new List<int>());yield return 0;foreach(int j in nodes[i].Links){graph.Links[i].Add(j);yield return 0;}}
 }
 public bool TrySurface(Vector3 p,float radius,out float height,out Vector3 normal){return TrySurface(p,radius,MaximumSurfaceSnap,out height,out normal);}
 public void CollectSurfaces(Vector3 p,float radius,float verticalReach,List<GroundTerrainSample> results){if(published!=null){published.CollectSurfaces(p,radius,verticalReach,results);return;}
  if(results==null)throw new ArgumentNullException("results");
  LastSurfaceSegmentsVisited=LastSurfaceSegmentsOmitted=LastSurfaceLayersOmitted=0;
  if(!FiniteVector(p)||!Finite(radius)||radius<0||!Finite(verticalReach)||verticalReach<0)return;
  List<int> list;if(!cells.TryGetValue(Key((int)Math.Floor(p.X/64),(int)Math.Floor(p.Z/64)),out list))return;
  var heights=new List<GroundTerrainSample>();
  foreach(int index in list){
   if(!NavigationWorkBudget.Spend(1))return; 
   if(LastSurfaceSegmentsVisited>=2048){LastSurfaceSegmentsOmitted=list.Count-LastSurfaceSegmentsVisited;break;}
   LastSurfaceSegmentsVisited++;
   var s=segments[index];Vector3 a=nodes[s.A].P,d=nodes[s.B].P-a;float h2=d.X*d.X+d.Z*d.Z;if(h2<.001f)continue;
   float t=Math.Max(0,Math.Min(1,((p.X-a.X)*d.X+(p.Z-a.Z)*d.Z)/h2));Vector3 q=a+d*t;
   if(Horizontal(p,q)+radius>s.HalfWidth||Math.Abs(q.Y-p.Y)>verticalReach)continue;
   float slope=(float)(Math.Atan(Math.Abs(d.Y)/Math.Sqrt(h2))*180/Math.PI);
   bool duplicate=false;for(int j=0;j<heights.Count;j++)if(Math.Abs(heights[j].Height-q.Y)<.05f){duplicate=true;if(slope<heights[j].SlopeDegrees)heights[j]=new GroundTerrainSample{Height=q.Y,SlopeDegrees=slope};break;}
   if(duplicate)continue;
   heights.Add(new GroundTerrainSample{Height=q.Y,SlopeDegrees=slope});
   heights.Sort((x,y)=>{int c=Math.Abs(x.Height-p.Y).CompareTo(Math.Abs(y.Height-p.Y));return c!=0?c:x.Height.CompareTo(y.Height);});
   if(heights.Count>16){heights.RemoveAt(16);LastSurfaceLayersOmitted++;}
  }
  foreach(var sample in heights){bool duplicate=false;foreach(var existing in results)if(Math.Abs(existing.Height-sample.Height)<.05f){duplicate=true;break;}if(!duplicate)results.Add(sample);}
 }
 public bool TrySurface(Vector3 p,float radius,float maximumVerticalError,out float height,out Vector3 normal){if(published!=null){bool ok=published.TrySurface(p,radius,maximumVerticalError,out height,out normal);LastSurfaceSegmentsVisited=published.LastSurfaceSegmentsVisited;LastSurfaceSegmentsOmitted=published.LastSurfaceSegmentsOmitted;LastSurfaceLayersOmitted=published.LastSurfaceLayersOmitted;return ok;}
  height=0;normal=Vector3.UnitY;
  LastSurfaceSegmentsVisited=LastSurfaceSegmentsOmitted=0;
  if(!FiniteVector(p)||!Finite(radius)||radius<0||!Finite(maximumVerticalError)||maximumVerticalError<0)return false;
  List<int> list;if(!cells.TryGetValue(Key((int)Math.Floor(p.X/64),(int)Math.Floor(p.Z/64)),out list))return false;
  double bestVertical=double.MaxValue,bestHorizontal=double.MaxValue;bool found=false;
  foreach(int index in list){
   if(!NavigationWorkBudget.Spend(1))return false;
   if(LastSurfaceSegmentsVisited>=2048){LastSurfaceSegmentsOmitted=list.Count-LastSurfaceSegmentsVisited;break;}LastSurfaceSegmentsVisited++;
   var s=segments[index];Vector3 a=nodes[s.A].P,d=nodes[s.B].P-a;float h2=d.X*d.X+d.Z*d.Z;if(h2<.001f)continue;
   float t=Math.Max(0,Math.Min(1,((p.X-a.X)*d.X+(p.Z-a.Z)*d.Z)/h2));Vector3 q=a+d*t;double horizontal=Horizontal(p,q),vertical=Math.Abs((double)p.Y-q.Y);
   if(horizontal+radius>s.HalfWidth||vertical>maximumVerticalError)continue;
   if(vertical>bestVertical+1e-6||(Math.Abs(vertical-bestVertical)<=1e-6&&(horizontal>bestHorizontal+1e-6||(Math.Abs(horizontal-bestHorizontal)<=1e-6&&found&&q.Y>=height))))continue;
   bestVertical=vertical;bestHorizontal=horizontal;height=q.Y;normal=Vector3.Normalize(new Vector3(-d.X*d.Y/h2,1,-d.Z*d.Y/h2));found=true;
  }return found;
 }
 private bool DefaultConnection(Vector3 a,Vector3 b,float radius){
  // Conservative legacy API: do not infer a ramp from an X/Z overlap.
  double horizontal=Horizontal(a,b);if(horizontal<.001)return Math.Abs(a.Y-b.Y)<.01;
  if(Math.Abs(a.Y-b.Y)>horizontal*Math.Tan(25*Math.PI/180)+.01)return false;
  // Height-changing endpoint connectors need actual covered road continuation.
  // Flat off-road connectors still require the supplied native validator.
  if(Math.Abs(a.Y-b.Y)>MaximumSurfaceSnap){
   int steps=(int)Math.Ceiling(horizontal/2);if(steps>4096)return false;
   for(int k=1;k<steps;k++){float h;Vector3 normal;if(!TrySurface(Vector3.Lerp(a,b,(float)k/steps),radius,out h,out normal))return false;}
  }return true;
 }
 private List<int> Connectors(Vector3 p,float limit,float radius,Func<Vector3,Vector3,float,bool> valid,bool isStart){
  var candidates=new List<Tuple<double,int>>();
  for(int i=0;i<nodes.Count;i++){
   if(!NavigationWorkBudget.Spend(1))break;
   Vector3 q=nodes[i].P;double horizontal=Horizontal(p,q);if(horizontal>limit)continue;
   if(horizontal<.001?Math.Abs(p.Y-q.Y)>.01:Math.Abs(p.Y-q.Y)>horizontal*Math.Tan(25*Math.PI/180)+.01)continue;
   double distance=Vector3.Distance(p,q);if(candidates.Count==24&&distance>=candidates[23].Item1)continue;
   int at=candidates.Count;while(at>0&&candidates[at-1].Item1>distance)at--;
   candidates.Insert(at,Tuple.Create(distance,i));if(candidates.Count>24)candidates.RemoveAt(24);
  }
  var result=new List<int>();
  // Validate at most 24 candidates, retain 8; a rejected nearby stub cannot
  // consume an unlimited connector search or force one nearest-node failure.
  for(int j=0;j<candidates.Count&&j<24&&result.Count<8;j++){
   int i=candidates[j].Item2;LastConnectorChecks++;
   if(DefaultConnection(p,nodes[i].P,radius)&&valid(isStart?p:nodes[i].P,isStart?nodes[i].P:p,radius))result.Add(i);
  }return result;
 }
 public bool TryRoute(Vector3 start,Vector3 goal,out List<Vector3> route){return TryRoute(start,goal,0,DefaultConnection,out route,12000);}
 public bool TryRoute(Vector3 start,Vector3 goal,float radius,Func<Vector3,Vector3,float,bool> canTraverse,out List<Vector3> route,int workBudget=12000){if(published!=null){bool ok=published.TryRoute(start,goal,radius,canTraverse,out route,workBudget);LastExpandedNodes=published.LastExpandedNodes;LastConnectorChecks=published.LastConnectorChecks;LastEdgeChecks=published.LastEdgeChecks;LastFailure=published.LastFailure;return ok;}
  route=new List<Vector3>();LastExpandedNodes=LastConnectorChecks=LastEdgeChecks=0;LastFailure=null;
  if(!FiniteVector(start)||!FiniteVector(goal)||!Finite(radius)||radius<0||canTraverse==null||workBudget<1){LastFailure="InvalidInput";return false;}
  var starts=Connectors(start,80,radius,canTraverse,true);var ends=Connectors(goal,100,radius,canTraverse,false);
  if(starts.Count==0||ends.Count==0){LastFailure="NoValidatedConnector";return false;}
  var cost=new double[nodes.Count];var previous=new int[nodes.Count];var closed=new bool[nodes.Count];var endSet=new HashSet<int>(ends);
  for(int i=0;i<nodes.Count;i++){
   if(!NavigationWorkBudget.Spend(1))break;cost[i]=double.PositiveInfinity;previous[i]=-1;}
  var queue=new SortedSet<Tuple<double,int>>(Comparer<Tuple<double,int>>.Create((a,b)=>a.Item1==b.Item1?a.Item2.CompareTo(b.Item2):a.Item1.CompareTo(b.Item1)));
  foreach(int i in starts){double g=Vector3.Distance(start,nodes[i].P);cost[i]=g;queue.Add(Tuple.Create(g,i));}
  int best=-1;double total=double.PositiveInfinity;int iterations=0;bool exhausted=false;
  while(queue.Count>0){
   if(!NavigationWorkBudget.Spend(1)){exhausted=true;break;}
   if(iterations++>=workBudget){exhausted=true;break;}
   var first=queue.Min;queue.Remove(first);int current=first.Item2;if(closed[current]||first.Item1>cost[current])continue;
   if(first.Item1>=total)break;
   closed[current]=true;LastExpandedNodes++;
   if(endSet.Contains(current)){double c=cost[current]+Vector3.Distance(nodes[current].P,goal);if(c<total){total=c;best=current;}}
   foreach(int next in nodes[current].Links){
    if(!NavigationWorkBudget.Spend(1)){exhausted=true;break;}
    if(closed[next])continue;
    // Closed neighbors are skipped, so ordinary undirected edges are tested
    // only once. Avoid a redundant per-query cache/allocation here.
    if(LastEdgeChecks>=workBudget){exhausted=true;break;}
    LastEdgeChecks++;bool clear=canTraverse(nodes[current].P,nodes[next].P,radius)&&DefaultConnection(nodes[current].P,nodes[next].P,radius);
    if(!clear)continue;double g=cost[current]+Vector3.Distance(nodes[current].P,nodes[next].P);if(g>=cost[next])continue;
    cost[next]=g;previous[next]=current;queue.Add(Tuple.Create(g,next));
   }
   if(exhausted)break;
  }
  if(best<0){LastFailure=exhausted?"RoadBudgetExhausted":"DisconnectedOrBlocked";return false;}
  var reverse=new List<Vector3>();int cursor=best,guard=0;while(cursor>=0&&guard++<=nodes.Count){reverse.Add(nodes[cursor].P);cursor=previous[cursor];}
  if(cursor>=0){LastFailure="InvalidPredecessorChain";return false;}
  reverse.Reverse();route.Add(start);foreach(var point in reverse)if(Vector3.DistanceSquared(route[route.Count-1],point)>1e-8f)route.Add(point);
  if(Vector3.DistanceSquared(route[route.Count-1],goal)>1e-8f)route.Add(goal);
  if(route.Count<2){route.Add(goal);}return true;
 }
}
}
