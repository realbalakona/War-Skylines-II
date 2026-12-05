using System;using System.Collections.Generic;using System.Numerics;
namespace GroundInvasion {
 public sealed class NavigationSample {public bool Known;public bool OnRoad;public GroundTerrainSample Value;}
 // A conservative global lower bound supplied only by the authoritative travel-surface provider.
 public interface IGroundTravelCostBounds {double MinimumTravelMultiplier();}
 public interface IIncrementalGroundTerrain {IEnumerator<int> BeginSample(Vector3 point,float radius,NavigationSample result);}
 // Every terrain primitive is delegated to a resumable sampler. No threads/native jobs.
 public sealed class IncrementalNavigation {
  public sealed class Result {public bool Success;public string Failure="";public List<Vector3> Route=new List<Vector3>();public int Expanded,Samples,CacheHits;}
  public sealed class SegmentResult {public bool Success;public List<Vector3> Profile=new List<Vector3>();}
  struct SampleKey:IEquatable<SampleKey>{public Vector3 P;public float R;public bool Equals(SampleKey b){return P==b.P&&R==b.R;}public override bool Equals(object b){return b is SampleKey&&Equals((SampleKey)b);}public override int GetHashCode(){return P.GetHashCode()*397^R.GetHashCode();}}
  struct Key:IEquatable<Key>{public int X,Z,H;public bool Equals(Key b){return X==b.X&&Z==b.Z&&H==b.H;}public override bool Equals(object b){return b is Key&&Equals((Key)b);}public override int GetHashCode(){return (X*397^Z)*397^H;}}
  sealed class Node {public Vector3 P;public double G;public int Parent;public bool Closed;}
  struct Entry {public int Index;public double G,F;}
  readonly IGroundTerrain terrain;readonly RoutePlannerSettings settings;readonly Dictionary<SampleKey,NavigationSample> cache=new Dictionary<SampleKey,NavigationSample>();int revision;
  // Fix47: planning navigators may share the persistent per-city sample cache of a SpawnGroundField.
  // The final proof never passes one, so it always samples fresh.
  readonly SpawnGroundField shared;public SpawnGroundField Field{get{return shared;}}
  public bool TravelWeighted; public const double OffRoadCost=2.5;
  public double MinimumTravelMultiplier {get{var bounds=terrain as IGroundTravelCostBounds;if(bounds==null)return 1;double value=bounds.MinimumTravelMultiplier();return double.IsNaN(value)||double.IsInfinity(value)||value<1||value>OffRoadCost?1:value;}}
  public int Revision{get{return terrain.Revision;}}
  public int Samples{get;private set;}public int CacheHits{get;private set;}public int Water{get;private set;}public int Slope{get;private set;}public int Occupied{get;private set;}public int Unknown{get;private set;}
  public IncrementalNavigation(IGroundTerrain terrain,RoutePlannerSettings settings){this.terrain=terrain;this.settings=settings;settings.Validate();revision=terrain.Revision;}
  public IncrementalNavigation(IGroundTerrain terrain,RoutePlannerSettings settings,SpawnGroundField shared):this(terrain,settings){this.shared=shared;}
  public static double Distance(Vector3 a,Vector3 b){double x=a.X-b.X,z=a.Z-b.Z;return Math.Sqrt(x*x+z*z);}
  public bool Passable(NavigationSample s){return s.Known&&PhysicsNumbers.Finite(s.Value.Height)&&PhysicsNumbers.Finite(s.Value.SlopeDegrees)&&s.Value.SlopeDegrees>=0&&s.Value.SlopeDegrees<=settings.MaximumSlopeDegrees&&!s.Value.IsWater&&!s.Value.IsBuilding;}
  bool TryCached(Vector3 p,float radius,out NavigationSample sample){if(shared!=null){shared.Sync(terrain);if(shared.TryGetSample(p,radius,out sample)){CacheHits++;return true;}return false;}if(revision!=terrain.Revision){cache.Clear();revision=terrain.Revision;}if(cache.TryGetValue(new SampleKey{P=p,R=radius},out sample)){CacheHits++;return true;}return false;}
  public IEnumerator<int> Sample(Vector3 point,float radius,NavigationSample result){
   PhysicsNumbers.Vector(point,"point");PhysicsNumbers.Nonnegative(radius,"radius");
   var key=new SampleKey{P=point,R=radius};NavigationSample saved;
   if(shared!=null){shared.Sync(terrain);if(shared.TryGetSample(point,radius,out saved)){CacheHits++;result.Known=saved.Known;result.Value=saved.Value;result.OnRoad=saved.OnRoad;yield return 0;yield break;}}
   else {if(revision!=terrain.Revision){cache.Clear();revision=terrain.Revision;}
   if(cache.TryGetValue(key,out saved)){CacheHits++;result.Known=saved.Known;result.Value=saved.Value;result.OnRoad=saved.OnRoad;yield return 0;yield break;}}
   var fresh=new NavigationSample();var incremental=terrain as IIncrementalGroundTerrain;
   if(incremental!=null){using(var work=incremental.BeginSample(point,radius,fresh))while(work.MoveNext())yield return 0;}
   else {fresh.Known=terrain.TrySample(point,radius,out fresh.Value);yield return 0;}
   Samples++;if(!Passable(fresh)){if(fresh.Value.IsWater)Water++;else if(fresh.Value.IsBuilding)Occupied++;else if(fresh.Value.SlopeDegrees>settings.MaximumSlopeDegrees)Slope++;else Unknown++;}
   if(shared!=null){if(shared.Revision==terrain.Revision)shared.PutSample(point,radius,fresh);}
   else {if(cache.Count>=settings.MaximumCachedSamples)cache.Clear();cache[key]=fresh;}result.Known=fresh.Known;result.Value=fresh.Value;result.OnRoad=fresh.OnRoad;
  }
  public IEnumerator<int> Segment(Vector3 a,Vector3 b,float radius,SegmentResult result){
   double distance=Distance(a,b);int count=Math.Max(1,(int)Math.Ceiling(distance/settings.SegmentSampleSpacing));if(count>=settings.MaximumSegmentSamples)yield break;count*=2;float height=a.Y;double spacing=distance/count,grade=Math.Tan(settings.MaximumSlopeDegrees*Math.PI/180);
   if(distance<.001&&Math.Abs(a.Y-b.Y)>.1)yield break;
   for(int i=0;i<=count;i++){var p=Vector3.Lerp(a,b,(float)i/count);if(i>0)p.Y=height+(b.Y-a.Y)/count;NavigationSample sample;float footprint=radius+(i%2==1?(float)spacing:0);if(TryCached(p,footprint,out sample)){yield return 0;}else{sample=new NavigationSample();using(var work=Sample(p,footprint,sample))while(work.MoveNext())yield return 0;}
    if(!Passable(sample))yield break;if((i==0&&Math.Abs(sample.Value.Height-a.Y)>.1)||(i==count&&Math.Abs(sample.Value.Height-b.Y)>.1))yield break;if(i>0&&Math.Abs(sample.Value.Height-height)>grade*spacing+.02)yield break;
    height=sample.Value.Height;p.Y=height;result.Profile.Add(p);yield return 0;
   }result.Success=true;
  }
  static void Push(List<Entry> heap,Entry e){heap.Add(e);int i=heap.Count-1;while(i>0){int p=(i-1)/2;if(heap[p].F<=e.F)break;heap[i]=heap[p];i=p;}heap[i]=e;}
  static Entry Pop(List<Entry> heap){var first=heap[0];var e=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);if(heap.Count==0)return first;int i=0;while(i*2+1<heap.Count){int c=i*2+1;if(c+1<heap.Count&&heap[c+1].F<heap[c].F)c++;if(heap[c].F>=e.F)break;heap[i]=heap[c];i=c;}heap[i]=e;return first;}
  static Key K(Vector3 p,float cell){return new Key{X=(int)Math.Floor(p.X/cell),Z=(int)Math.Floor(p.Z/cell),H=(int)Math.Round(p.Y*10)};}
  static void Add(List<Node> nodes,Dictionary<Key,int> index,List<Entry> heap,Vector3 p,float cell,double g,int parent,Vector3 goal){int i;Node n;var key=K(p,cell);if(index.TryGetValue(key,out i)){n=nodes[i];if(n.Closed||n.G<=g)return;n.G=g;n.Parent=parent;}else{i=nodes.Count;n=new Node{P=p,G=g,Parent=parent};nodes.Add(n);index[key]=i;}Push(heap,new Entry{Index=i,G=g,F=g+Distance(p,goal)});}
  public IEnumerator<int> Reduce(List<Vector3> input,float radius,Result result){
   if(input.Count<3){result.Route=input;result.Success=true;yield break;}var keep=new bool[input.Count];keep[0]=keep[input.Count-1]=true;var stack=new Stack<Tuple<int,int>>();int anchor=0;if(TravelWeighted){bool last=false;for(int i=0;i<input.Count;i++){var sample=new NavigationSample();using(var w=Sample(input[i],radius,sample))while(w.MoveNext())yield return 0;if(i>0&&sample.OnRoad!=last){keep[i-1]=keep[i]=true;if(i-1>anchor)stack.Push(Tuple.Create(anchor,i-1));anchor=i;}last=sample.OnRoad;}}if(anchor<input.Count-1)stack.Push(Tuple.Create(anchor,input.Count-1));
   while(stack.Count>0){var span=stack.Pop();var a=input[span.Item1];var b=input[span.Item2];var d=b-a;double worst=.05;int index=-1;for(int i=span.Item1+1;i<span.Item2;i++){float t=d.LengthSquared()<1e-8?0:Math.Max(0,Math.Min(1,Vector3.Dot(input[i]-a,d)/d.LengthSquared()));double error=Vector3.Distance(input[i],a+d*t);if(error>worst){worst=error;index=i;}yield return 0;}if(index>=0){keep[index]=true;stack.Push(Tuple.Create(span.Item1,index));stack.Push(Tuple.Create(index,span.Item2));}}
   var output=new List<Vector3>{input[0]};int previous=0;for(int i=1;i<input.Count;i++){yield return 0;if(!keep[i])continue;var segment=new SegmentResult();using(var w=Segment(input[previous],input[i],radius,segment))while(w.MoveNext())yield return 0;if(segment.Success)output.Add(input[i]);else for(int j=previous+1;j<=i;j++){output.Add(input[j]);yield return 0;}previous=i;}result.Route=output;result.Success=true;
  }
  public IEnumerator<int> Find(Vector3 start,Vector3 goal,float radius,Result result,int maximumExpanded,bool fitLongApproach=false){
   int initialSamples=Samples,initialHits=CacheHits;var a=new NavigationSample();var b=new NavigationSample();using(var w=Sample(start,radius,a))while(w.MoveNext())yield return 0;using(var w=Sample(goal,radius,b))while(w.MoveNext())yield return 0;
   if(!Passable(a)||!Passable(b)){result.Failure="EndpointBlocked";yield break;}if(Math.Abs(a.Value.Height-start.Y)>.75||Math.Abs(b.Value.Height-goal.Y)>.75){result.Failure="EndpointLayerMismatch";yield break;}start.Y=a.Value.Height;goal.Y=b.Value.Height;
   var direct=new SegmentResult();using(var w=Segment(start,goal,radius,direct))while(w.MoveNext())yield return 0;
   if(direct.Success&&!TravelWeighted){result.Route=direct.Profile;result.Success=true;yield break;}
   int remaining=Math.Min(maximumExpanded,settings.MaximumExpandedNodes);bool searched=false;
   for(int stage=0;stage<3&&remaining>0;stage++){
    float cell=settings.CellSize*(stage==2?4:1),padding=settings.SearchPadding*(1<<stage);int cap=stage==2?remaining:Math.Min(remaining,stage==0?128:384);
    if(fitLongApproach&&stage==2&&settings.MaximumGridSpan>3)
    {
     float span=Math.Max(Math.Abs(start.X-goal.X),Math.Abs(start.Z-goal.Z))+2*padding;
     cell=Math.Max(cell,span/(settings.MaximumGridSpan-2));
    }
    int minX=(int)Math.Floor((Math.Min(start.X,goal.X)-padding)/cell),maxX=(int)Math.Floor((Math.Max(start.X,goal.X)+padding)/cell),minZ=(int)Math.Floor((Math.Min(start.Z,goal.Z)-padding)/cell),maxZ=(int)Math.Floor((Math.Max(start.Z,goal.Z)+padding)/cell);
    if((long)maxX-minX+1>settings.MaximumGridSpan||(long)maxZ-minZ+1>settings.MaximumGridSpan){result.Failure="GridSpanLimit";yield return 0;continue;}
    searched=true;var nodes=new List<Node>();var index=new Dictionary<Key,int>();var heap=new List<Entry>();var sk=K(start,cell);int expanded=0;
    for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
     var p=new Vector3((sk.X+dx+.5f)*cell,start.Y,(sk.Z+dz+.5f)*cell);NavigationSample sample;if(TryCached(p,radius,out sample)){yield return 0;}else{sample=new NavigationSample();using(var w=Sample(p,radius,sample))while(w.MoveNext())yield return 0;}if(!Passable(sample))continue;p.Y=sample.Value.Height;
     var segment=new SegmentResult();using(var w=Segment(start,p,radius,segment))while(w.MoveNext())yield return 0;if(segment.Success)Add(nodes,index,heap,p,cell,Distance(start,p),-1,goal);
    }
    while(heap.Count>0&&expanded<cap){var e=Pop(heap);var n=nodes[e.Index];if(n.Closed||e.G>n.G){yield return 0;continue;}n.Closed=true;expanded++;result.Expanded++;remaining--;yield return 0;
     if(Distance(n.P,goal)<=cell*2){var tail=new SegmentResult();using(var w=Segment(n.P,goal,radius,tail))while(w.MoveNext())yield return 0;if(tail.Success){var raw=new List<Vector3>();int at=e.Index;while(at>=0){raw.Add(nodes[at].P);at=nodes[at].Parent;yield return 0;}raw.Reverse();raw.Insert(0,start);raw.Add(goal);bool valid=true;var profiled=new List<Vector3>{start};for(int i=1;i<raw.Count;i++){var leg=new SegmentResult();using(var w=Segment(raw[i-1],raw[i],radius,leg))while(w.MoveNext())yield return 0;if(!leg.Success){valid=false;break;}for(int j=1;j<leg.Profile.Count;j++){profiled.Add(leg.Profile[j]);yield return 0;}if(profiled.Count>4096){valid=false;break;}}if(valid){result.Route=profiled;result.Success=true;result.Samples=Samples-initialSamples;result.CacheHits=CacheHits-initialHits;yield break;}}}
     var nk=K(n.P,cell);
     for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
      if(dx==0&&dz==0)continue;int x=nk.X+dx,z=nk.Z+dz;if(x<minX||x>maxX||z<minZ||z>maxZ)continue;var p=new Vector3((x+.5f)*cell,n.P.Y,(z+.5f)*cell);NavigationSample sample;if(TryCached(p,radius,out sample)){yield return 0;}else{sample=new NavigationSample();using(var w=Sample(p,radius,sample))while(w.MoveNext())yield return 0;}if(!Passable(sample))continue;p.Y=sample.Value.Height;
      if(dx!=0&&dz!=0){NavigationSample c,d;var cp=new Vector3(p.X,(p.Y+n.P.Y)*.5f,n.P.Z);var dp=new Vector3(n.P.X,(p.Y+n.P.Y)*.5f,p.Z);if(TryCached(cp,radius,out c)){yield return 0;}else{c=new NavigationSample();using(var w=Sample(cp,radius,c))while(w.MoveNext())yield return 0;}if(TryCached(dp,radius,out d)){yield return 0;}else{d=new NavigationSample();using(var w=Sample(dp,radius,d))while(w.MoveNext())yield return 0;}if(!Passable(c)||!Passable(d))continue;}
      var leg=new SegmentResult();using(var w=Segment(n.P,p,radius,leg))while(w.MoveNext())yield return 0;if(!leg.Success)continue;if(nodes.Count>=Math.Min(40000,settings.MaximumCachedSamples)){result.Failure="StateBudget";yield break;}Add(nodes,index,heap,p,cell,n.G+Distance(n.P,p)*(TravelWeighted&&!sample.OnRoad?OffRoadCost:1),e.Index,goal);yield return 0;
     }
    }
   }if(direct.Success){result.Route=direct.Profile;result.Success=true;yield break;}result.Failure=!searched?"GridSpanLimit":remaining<=0?"ExpansionBudget":"SearchRegionsExhausted";result.Samples=Samples-initialSamples;result.CacheHits=CacheHits-initialHits;
  }
 }
}
