using System;using System.Collections.Generic;using System.Numerics;using System.Runtime.CompilerServices;using System.Diagnostics;
using GroundInvasion;
using static GroundInvasion.GridRoutePlanner;
namespace GroundInvasion {
public interface IGroundNavigationLayers {void SampleLayers(Vector3 position,float radius,float verticalReach,List<GroundTerrainSample> results);}
}

namespace GroundInvasion
{
    partial class GridRoutePlanner
    {
    internal static class GroundGridNavigation {
     public const float SurfaceSnap=.75f;
     public sealed class Work {public int Remaining,Queries,CacheHits,Layers,ExternalRemaining=2000000,ExternalOperations;public bool Exhausted,ExternalExhausted;}
     [ThreadStatic] public static Work CurrentWork;
     struct CacheKey:IEquatable<CacheKey>{public Vector3 P;public float R;public bool Equals(CacheKey b){return P==b.P&&R==b.R;}public override bool Equals(object b){return b is CacheKey&&Equals((CacheKey)b);}public override int GetHashCode(){return ((P.GetHashCode()*397)^R.GetHashCode());}}
     struct Sample {public bool Known;public GroundTerrainSample V;}
     struct Key:IEquatable<Key>{public int X,Z,H;public bool Equals(Key b){return X==b.X&&Z==b.Z&&H==b.H;}public override bool Equals(object b){return b is Key&&Equals((Key)b);}public override int GetHashCode(){return ((X*397)^Z)*397^H;}}
     sealed class Node{public Vector3 P;public int Parent;public double G;public bool Closed;}
     struct Open{public int I;public double G,F;}
     sealed class State {public int Revision=int.MinValue;public readonly Dictionary<CacheKey,Sample> Cache=new Dictionary<CacheKey,Sample>();public readonly List<Node> Nodes=new List<Node>();public readonly Dictionary<Key,int> Index=new Dictionary<Key,int>();public readonly List<Open> Heap=new List<Open>();public readonly List<GroundTerrainSample> Layers=new List<GroundTerrainSample>();public string Failure="";public int Expanded,Stages,Requests,MovementRejects;public Vector3 LastMoveStart,LastMoveEnd;public string LastMoveFailure="none";public long Elapsed,PeakElapsed;public Work LastWork;}
     static readonly ConditionalWeakTable<GridRoutePlanner,State> States=new ConditionalWeakTable<GridRoutePlanner,State>();
     static State Get(GridRoutePlanner p){var s=States.GetOrCreateValue(p);if(s.Revision!=p.terrain.Revision){s.Cache.Clear();s.Revision=p.terrain.Revision;}return s;}
     public static string Status(GridRoutePlanner p){var s=Get(p);return "requests="+s.Requests+" failure="+s.Failure+" expanded="+s.Expanded+" stages="+s.Stages+" elapsedTicks="+s.Elapsed+" peakTicks="+s.PeakElapsed+" moveRejects="+s.MovementRejects+" lastMoveCheck="+s.LastMoveStart+"->"+s.LastMoveEnd+" reason="+s.LastMoveFailure+" probes="+(s.LastWork==null?0:s.LastWork.Queries)+" nativeRoadOperations="+(s.LastWork==null?0:s.LastWork.ExternalOperations)+" cacheHits="+(s.LastWork==null?0:s.LastWork.CacheHits);}
     public static string Failure(GridRoutePlanner p){return Get(p).Failure;}
     public static int Count(GridRoutePlanner p){return Get(p).Cache.Count;}
     public static void Clear(GridRoutePlanner p){var s=Get(p);s.Cache.Clear();s.Revision=p.terrain.Revision;}
     public static bool ChargeExternal(int cost){var w=CurrentWork;if(w==null)return true;if(w.ExternalRemaining<cost){w.Exhausted=w.ExternalExhausted=true;return false;}w.ExternalRemaining-=cost;w.ExternalOperations+=cost;return true;}
     static bool Charge(){var w=CurrentWork;if(w==null)return true;if(w.Remaining--<=0){w.Exhausted=true;return false;}w.Queries++;return true;}
     public static bool SamplePassable(GridRoutePlanner p,Vector3 point,float radius,out GroundTerrainSample result){
      PhysicsNumbers.Vector(point,"position");PhysicsNumbers.Nonnegative(radius,"radius");result=default(GroundTerrainSample);var s=Get(p);var key=new CacheKey{P=point,R=radius};Sample value;
      if(!s.Cache.TryGetValue(key,out value)){if(!Charge())return false;value.Known=p.terrain.TrySample(point,radius,out value.V);if(CurrentWork!=null&&CurrentWork.Exhausted)return false;if(s.Cache.Count>=p.settings.MaximumCachedSamples)s.Cache.Clear();s.Cache.Add(key,value);}else if(CurrentWork!=null){CurrentWork.CacheHits++;CurrentWork.Queries++;}
      result=value.V;return value.Known&&PhysicsNumbers.Finite(result.Height)&&PhysicsNumbers.Finite(result.SlopeDegrees)&&result.SlopeDegrees>=0&&result.SlopeDegrees<=p.settings.MaximumSlopeDegrees&&!result.IsWater&&!result.IsBuilding;
     }
     public static bool MovementSegment(GridRoutePlanner p,Vector3 a,Vector3 b,float radius){bool ok=Segment(p,a,b,radius);if(!ok){var s=Get(p);s.MovementRejects++;s.LastMoveStart=a;s.LastMoveEnd=b;s.LastMoveFailure=s.Failure;}return ok;}
     public static bool Segment(GridRoutePlanner p,Vector3 start,Vector3 end,float radius){
      PhysicsNumbers.Vector(start,"start");PhysicsNumbers.Vector(end,"end");PhysicsNumbers.Nonnegative(radius,"radius");var prior=CurrentWork;var priorGuard=NavigationWorkBudget.Guard;if(prior==null){NavigationWorkBudget.Guard=ChargeExternal;}if(prior==null)CurrentWork=new Work{Remaining=Math.Min(18000,p.settings.MaximumSegmentSamples*4+32)};
      try{bool ok=SegmentCore(p,start,end,radius);if(!ok&&CurrentWork.Exhausted)Get(p).Failure=CurrentWork.ExternalExhausted?"SurfaceRoadWorkBudget":"ProbeBudget";return ok;}finally{if(prior==null){CurrentWork=null;NavigationWorkBudget.Guard=priorGuard;}}
     }
     static bool SegmentCore(GridRoutePlanner p,Vector3 start,Vector3 end,float radius){
      var s=Get(p);double distance=GridRoutePlanner.HorizontalDistance(start,end);int steps=(int)Math.Ceiling(distance/p.settings.SegmentSampleSpacing);if(steps>=p.settings.MaximumSegmentSamples){s.Failure="SegmentSampleLimit";return false;}steps=Math.Max(1,steps)*2;
      if(distance<.001&&Math.Abs(start.Y-end.Y)>.1){s.Failure="VerticalTransfer";return false;}
      float previous=start.Y;double spacing=distance/steps;double grade=Math.Tan(p.settings.MaximumSlopeDegrees*Math.PI/180);
      for(int i=0;i<=steps;i++){
       var query=Vector3.Lerp(start,end,(float)i/steps);
       // Follow the previously established surface rather than a straight vertical
       // interpolation that would reject ordinary hills between sparse waypoints.
       if(i>0)query.Y=previous+(end.Y-start.Y)/steps;
       GroundTerrainSample sample;float footprint=radius+((i%2)==1?(float)spacing:0);
       if(!SamplePassable(p,query,footprint,out sample)){s.Failure=CurrentWork!=null&&CurrentWork.Exhausted?"ProbeBudget":sample.IsWater?"Water":sample.IsBuilding?"Building":sample.SlopeDegrees>p.settings.MaximumSlopeDegrees?"Slope":"UnknownSurface";return false;}
       if(i==0&&Math.Abs(sample.Height-start.Y)>.1||i==steps&&Math.Abs(sample.Height-end.Y)>.1){s.Failure="SurfaceLayerMismatch";return false;}
       if(i>0&&Math.Abs(sample.Height-previous)>grade*spacing+.02){s.Failure="Discontinuity";return false;}previous=sample.Height;
      }
      return true;
     }
     static bool Profile(GridRoutePlanner p,ref List<Vector3> route,float radius){
      var output=new List<Vector3>();output.Add(route[0]);
      for(int leg=1;leg<route.Count;leg++){
       Vector3 a=route[leg-1],b=route[leg];int steps=Math.Max(1,(int)Math.Ceiling(Dist(a,b)/p.settings.SegmentSampleSpacing));
       if(steps>=p.settings.MaximumSegmentSamples){Get(p).Failure="SegmentSampleLimit";return false;}
       var raw=new List<Vector3>(steps+1);raw.Add(a);float height=a.Y;
       for(int i=1;i<steps;i++){var q=Vector3.Lerp(a,b,(float)i/steps);q.Y=height+(b.Y-a.Y)/steps;GroundTerrainSample sample;if(!SamplePassable(p,q,radius,out sample)){Get(p).Failure="ProfileBlockedOrBudget";return false;}q.Y=sample.Height;height=q.Y;raw.Add(q);}raw.Add(b);
       var keep=new bool[raw.Count];keep[0]=keep[raw.Count-1]=true;var pending=new Stack<Tuple<int,int>>();pending.Push(Tuple.Create(0,raw.Count-1));
       while(pending.Count>0){var span=pending.Pop();int index=-1;double worst=.10;var first=raw[span.Item1];var last=raw[span.Item2];double distance=Dist(first,last);
        for(int i=span.Item1+1;i<span.Item2;i++){double t=distance<.001?0:Dist(first,raw[i])/distance;double delta=Math.Abs(raw[i].Y-(first.Y+(last.Y-first.Y)*t));if(delta>worst){worst=delta;index=i;}}
        if(index>=0){keep[index]=true;pending.Push(Tuple.Create(span.Item1,index));pending.Push(Tuple.Create(index,span.Item2));}
       }
       for(int i=1;i<raw.Count;i++)if(keep[i]){if(!Segment(p,output[output.Count-1],raw[i],radius)){Get(p).Failure="ProfileValidation";return false;}output.Add(raw[i]);if(output.Count>4096){Get(p).Failure="RoutePointBudget";return false;}}
      }
      route=output;return true;
     }
     static Key K(Vector3 p,float cell){return new Key{X=(int)Math.Floor(p.X/cell),Z=(int)Math.Floor(p.Z/cell),H=(int)Math.Round(p.Y*10)};}
     static double Dist(Vector3 a,Vector3 b){return GridRoutePlanner.HorizontalDistance(a,b);}
     static void Push(List<Open> h,Open n){h.Add(n);int i=h.Count-1;while(i>0){int parent=(i-1)/2;if(h[parent].F<=n.F)break;h[i]=h[parent];i=parent;}h[i]=n;}
     static Open Pop(List<Open> h){Open result=h[0],n=h[h.Count-1];h.RemoveAt(h.Count-1);if(h.Count==0)return result;int i=0;while(i*2+1<h.Count){int c=i*2+1;if(c+1<h.Count&&h[c+1].F<h[c].F)c++;if(h[c].F>=n.F)break;h[i]=h[c];i=c;}h[i]=n;return result;}
     static void Add(State s,Vector3 point,float cell,double g,int parent,Vector3 goal){var k=K(point,cell);int index;Node n;if(s.Index.TryGetValue(k,out index)){n=s.Nodes[index];if(g>=n.G||n.Closed)return;n.G=g;n.Parent=parent;}else{index=s.Nodes.Count;n=new Node{P=point,G=g,Parent=parent};s.Nodes.Add(n);s.Index.Add(k,index);}Push(s.Heap,new Open{I=index,G=g,F=g+Dist(point,goal)});}
     static void Layers(GridRoutePlanner p,State s,Vector3 query,float radius,float reach){s.Layers.Clear();var layered=p.terrain as IGroundNavigationLayers;if(layered!=null){if(!Charge())return;layered.SampleLayers(query,radius,reach,s.Layers);if(s.Layers.Count>17)s.Layers.RemoveRange(17,s.Layers.Count-17);}else{GroundTerrainSample sample;if(SamplePassable(p,query,radius,out sample))s.Layers.Add(sample);}if(CurrentWork!=null)CurrentWork.Layers+=s.Layers.Count;}
     public static bool Find(GridRoutePlanner p,Vector3 start,Vector3 goal,float radius,out List<Vector3> route,int expansionBudget){
      long began=Stopwatch.GetTimestamp();long performance=GroundPerformanceRuntime.Start();var previous=CurrentWork;var previousGuard=NavigationWorkBudget.Guard;int limit=expansionBudget==0?p.settings.MaximumExpandedNodes:Math.Min(expansionBudget,p.settings.MaximumExpandedNodes);if(expansionBudget<0)throw new ArgumentOutOfRangeException("expansionBudget");
      p.settings.Validate();PhysicsNumbers.Vector(start,"start");PhysicsNumbers.Vector(goal,"goal");PhysicsNumbers.Nonnegative(radius,"radius");route=new List<Vector3>();var s=Get(p);s.Requests++;s.Expanded=0;s.Stages=0;s.Failure="";p.LastExpandedNodes=0;
      if(previous==null){NavigationWorkBudget.Guard=ChargeExternal;}if(previous==null)CurrentWork=new Work{Remaining=Math.Max(512,Math.Min(60000,limit*32))};s.LastWork=CurrentWork;
      try{
       GroundTerrainSample a,b;if(!SamplePassable(p,start,radius,out a)||!SamplePassable(p,goal,radius,out b)){s.Failure="EndpointBlocked";return false;}
       if(Math.Abs(a.Height-start.Y)>SurfaceSnap||Math.Abs(b.Height-goal.Y)>SurfaceSnap){s.Failure="EndpointLayerMismatch";return false;}
       start.Y=a.Height;goal.Y=b.Height;
       var preferred=p.terrain as IGroundPreferredRoutes;List<Vector3> roads;
       if(preferred!=null&&preferred.TryPreferredRoute(start,goal,radius,out roads)&&roads!=null&&roads.Count>=2&&roads.Count<=4096){bool valid=Dist(start,roads[0])<.01&&Math.Abs(start.Y-roads[0].Y)<.05&&Dist(goal,roads[roads.Count-1])<.01&&Math.Abs(goal.Y-roads[roads.Count-1].Y)<.05;for(int i=1;valid&&i<roads.Count;i++)valid=Segment(p,roads[i-1],roads[i],radius);if(valid){route=roads;s.Failure="";return true;}}
       if(CurrentWork.Exhausted){s.Failure="ProbeBudget";return false;}
       if(Segment(p,start,goal,radius)){route.Add(start);route.Add(goal);if(!Profile(p,ref route,radius))return false;s.Failure="";return true;}
       int remaining=limit;
       for(int stage=0;stage<3&&remaining>0&&!CurrentWork.Exhausted;stage++){
        s.Stages=stage+1;float padding=p.settings.SearchPadding*(1<<stage);int stageLimit=stage==2?remaining:Math.Min(remaining,Math.Max(16,Math.Min(stage==0?128:384,limit*(stage==0?1:2)/8)));int used;
        if(Search(p,s,start,goal,radius,padding,stageLimit,stage==2?4:1,out route,out used)){s.Expanded+=used;p.LastExpandedNodes=s.Expanded;if(!Profile(p,ref route,radius))return false;s.Failure="";return true;}
        remaining-=used;s.Expanded+=used;p.LastExpandedNodes=s.Expanded;
       }
       s.Failure=CurrentWork.Exhausted?(CurrentWork.ExternalExhausted?"SurfaceRoadWorkBudget":"ProbeBudget"):s.Failure=="GridSpanLimit"||s.Failure=="StateBudget"?s.Failure:s.Expanded>=limit?"ExpansionBudget":"SearchRegionsExhausted";return false;
      }finally{if(CurrentWork!=null&&CurrentWork.Exhausted)s.Failure=CurrentWork.ExternalExhausted?"SurfaceRoadWorkBudget":"ProbeBudget";GroundPerformanceRuntime.Record(0,performance,p.LastExpandedNodes);s.Elapsed=Stopwatch.GetTimestamp()-began;s.PeakElapsed=Math.Max(s.PeakElapsed,s.Elapsed);if(previous==null){CurrentWork=null;NavigationWorkBudget.Guard=previousGuard;}}
     }
     static bool Search(GridRoutePlanner p,State s,Vector3 start,Vector3 goal,float radius,float padding,int limit,int resolution,out List<Vector3> route,out int expanded){
      route=new List<Vector3>();expanded=0;s.Index.Clear();s.Nodes.Clear();s.Heap.Clear();float cell=p.settings.CellSize*resolution;int minX=(int)Math.Floor((Math.Min(start.X,goal.X)-padding)/cell),maxX=(int)Math.Floor((Math.Max(start.X,goal.X)+padding)/cell),minZ=(int)Math.Floor((Math.Min(start.Z,goal.Z)-padding)/cell),maxZ=(int)Math.Floor((Math.Max(start.Z,goal.Z)+padding)/cell);
      if((long)maxX-minX+1>p.settings.MaximumGridSpan||(long)maxZ-minZ+1>p.settings.MaximumGridSpan){s.Failure="GridSpanLimit";return false;}
      double grade=Math.Tan(p.settings.MaximumSlopeDegrees*Math.PI/180);int sx=(int)Math.Floor(start.X/cell),sz=(int)Math.Floor(start.Z/cell);
      for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
       Vector3 q=new Vector3((sx+dx+.5f)*cell,start.Y,(sz+dz+.5f)*cell);double reach=Dist(start,q)*grade+SurfaceSnap;Layers(p,s,q,radius,(float)reach);var layers=s.Layers;
       foreach(var sample in layers){if(sample.IsWater||sample.IsBuilding||sample.SlopeDegrees>p.settings.MaximumSlopeDegrees||Math.Abs(sample.Height-start.Y)>reach)continue;q.Y=sample.Height;if(Segment(p,start,q,radius))Add(s,q,cell,Dist(start,q),-1,goal);}
      }
      while(s.Heap.Count>0&&expanded<limit&&!CurrentWork.Exhausted){var open=Pop(s.Heap);var n=s.Nodes[open.I];if(n.Closed||open.G>n.G)continue;n.Closed=true;expanded++;
       if(Dist(n.P,goal)<=cell*2&&Segment(p,n.P,goal,radius)){var rev=new List<Vector3>();int at=open.I;while(at>=0){rev.Add(s.Nodes[at].P);at=s.Nodes[at].Parent;}rev.Reverse();route.Add(start);route.AddRange(rev);route.Add(goal);return true;}
       var key=K(n.P,cell);
       for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
        if(dx==0&&dz==0)continue;int x=key.X+dx,z=key.Z+dz;if(x<minX||x>maxX||z<minZ||z>maxZ)continue;Vector3 q=new Vector3((x+.5f)*cell,n.P.Y,(z+.5f)*cell);double reach=Dist(n.P,q)*grade+SurfaceSnap;Layers(p,s,q,radius,(float)reach);var layers=s.Layers;
        foreach(var sample in layers){if(sample.IsWater||sample.IsBuilding||!PhysicsNumbers.Finite(sample.Height)||sample.SlopeDegrees>p.settings.MaximumSlopeDegrees||Math.Abs(sample.Height-n.P.Y)>reach)continue;q.Y=sample.Height;
         if(dx!=0&&dz!=0){GroundTerrainSample c,d;var cpos=new Vector3(q.X,(n.P.Y+q.Y)*.5f,n.P.Z);var dpos=new Vector3(n.P.X,(n.P.Y+q.Y)*.5f,q.Z);if(!SamplePassable(p,cpos,radius,out c)||!SamplePassable(p,dpos,radius,out d)||Math.Abs(c.Height-cpos.Y)>reach||Math.Abs(d.Height-dpos.Y)>reach)continue;}
         if(!Segment(p,n.P,q,radius))continue;if(s.Nodes.Count>=Math.Min(40000,p.settings.MaximumCachedSamples)){s.Failure="StateBudget";return false;}Add(s,q,cell,n.G+Dist(n.P,q)+Math.Abs(q.Y-n.P.Y)*.02,open.I,goal);
        }
       }
      }
      s.Failure=CurrentWork.Exhausted?"ProbeBudget":expanded>=limit?"StageExpansionBudget":"NoRouteInRegion";return false;
     }
    }
    }
}
