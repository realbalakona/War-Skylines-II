using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
namespace GroundInvasion
{
 // Fix47: optional terrain capabilities used by the persistent spawn field.
 public interface ISpawnFieldHost
 {
  // Identity the field is kept against (the city's world adapter, not a per-search wrapper).
  object FieldKey{get;}
  // Footprint boxes that changed after `revision` up to the current revision. False means the change
  // is unknown or global (road republish, log truncated): the field then resets completely.
  bool ChangedRegionsSince(int revision,List<Vector3> minimums,List<Vector3> maximums);
 }

 public struct SpawnSampleKey:IEquatable<SpawnSampleKey>
 {
  public Vector3 P;public float R;
  public bool Equals(SpawnSampleKey b){return P==b.P&&R==b.R;}
  public override bool Equals(object b){return b is SpawnSampleKey&&Equals((SpawnSampleKey)b);}
  public override int GetHashCode(){return P.GetHashCode()*397^R.GetHashCode();}
 }

 // Fix47 persistent per-city spawn knowledge, kept between waves:
 //  * a planning sample cache shared by every lane and every wave (planning only - the final proof
 //    always uses a fresh navigator), and
 //  * a coarse ground grid (one footprint sample per cell, sampled lazily) with a Dijkstra flood from
 //    the city outward that ranks spawn lanes by route distance and supplies their corridors.
 // Both are invalidated only where building/defense footprints actually changed; a road republish or an
 // unknown change resets everything. Main-thread cooperative work only.
 public sealed class SpawnGroundField
 {
  public const float MinimumCell=96f,SourceReach=200f,StepAllowance=1.5f,RoadFactor=.6f;
  public const int MaximumCellsPerAxis=192,SampleCapacity=250000,YieldInterval=64;
  static readonly ConditionalWeakTable<object,SpawnGroundField> Fields=new ConditionalWeakTable<object,SpawnGroundField>();

  public static SpawnGroundField For(IGroundTerrain terrain,GroundRaidBounds bounds,float radius)
  {
   var host=terrain as ISpawnFieldHost;object key=host!=null&&host.FieldKey!=null?host.FieldKey:terrain;
   SpawnGroundField field;
   if(Fields.TryGetValue(key,out field)&&field.Matches(bounds,radius))return field;
   if(field!=null)Fields.Remove(key);
   field=new SpawnGroundField(bounds,radius,terrain.Revision);Fields.Add(key,field);return field;
  }

  // ---- persistent state ----
  readonly Dictionary<SpawnSampleKey,NavigationSample> samples=new Dictionary<SpawnSampleKey,NavigationSample>();
  readonly float boundsMinX,boundsMaxX,boundsMinZ,boundsMaxZ,radius,grade;
  public readonly float Cell;public readonly int Width,Height;readonly float minX,minZ;
  readonly byte[] state;   // 0 unknown, 1 passable, 2 impassable, 3 blocked by a failed corridor
  readonly float[] height;readonly bool[] road;
  int revision;
  public int Revision{get{return revision;}}
  public int Resets,RegionalInvalidations,InvalidatedCells,InvalidatedSamples,CellSamples,CacheClears;
  public int SampleCount{get{return samples.Count;}}

  SpawnGroundField(GroundRaidBounds b,float radius,int revision)
  {
   boundsMinX=b.MinX;boundsMaxX=b.MaxX;boundsMinZ=b.MinZ;boundsMaxZ=b.MaxZ;this.radius=radius;this.revision=revision;
   grade=(float)Math.Tan(new RoutePlannerSettings().MaximumSlopeDegrees*Math.PI/180);
   float span=Math.Max(b.MaxX-b.MinX,b.MaxZ-b.MinZ);Cell=Math.Max(MinimumCell,span/MaximumCellsPerAxis);
   minX=b.MinX;minZ=b.MinZ;
   Width=Math.Max(1,(int)Math.Ceiling((b.MaxX-b.MinX)/Cell));Height=Math.Max(1,(int)Math.Ceiling((b.MaxZ-b.MinZ)/Cell));
   state=new byte[Width*Height];height=new float[Width*Height];road=new bool[Width*Height];
  }
  bool Matches(GroundRaidBounds b,float r){return b!=null&&b.MinX==boundsMinX&&b.MaxX==boundsMaxX&&b.MinZ==boundsMinZ&&b.MaxZ==boundsMaxZ&&r==radius;}

  // ---- shared planning sample cache ----
  public bool TryGetSample(Vector3 p,float r,out NavigationSample sample){return samples.TryGetValue(new SpawnSampleKey{P=p,R=r},out sample);}
  public void PutSample(Vector3 p,float r,NavigationSample sample){if(samples.Count>=SampleCapacity){samples.Clear();CacheClears++;}samples[new SpawnSampleKey{P=p,R=r}]=sample;}

  readonly List<Vector3> changedMin=new List<Vector3>(),changedMax=new List<Vector3>();
  // Brings cached knowledge up to the terrain's current geometry revision.
  public void Sync(IGroundTerrain terrain)
  {
   int current=terrain.Revision;if(current==revision)return;
   changedMin.Clear();changedMax.Clear();
   var host=terrain as ISpawnFieldHost;
   if(host!=null&&host.ChangedRegionsSince(revision,changedMin,changedMax))
   {
    RegionalInvalidations++;
    // A footprint affects samples whose footprint (plus Segment's widened in-between footprint) reaches it.
    float margin=radius+4f;
    for(int k=0;k<changedMin.Count;k++)
    {
     Vector3 lo=changedMin[k]-new Vector3(margin,0,margin),hi=changedMax[k]+new Vector3(margin,0,margin);
     int x0=Math.Max(0,(int)Math.Floor((lo.X-minX)/Cell)),x1=Math.Min(Width-1,(int)Math.Floor((hi.X-minX)/Cell));
     int z0=Math.Max(0,(int)Math.Floor((lo.Z-minZ)/Cell)),z1=Math.Min(Height-1,(int)Math.Floor((hi.Z-minZ)/Cell));
     for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++){int i=x+z*Width;if(state[i]!=0){state[i]=0;InvalidatedCells++;}}
    }
    if(changedMin.Count>0)
    {
     var stale=new List<SpawnSampleKey>();
     foreach(var pair in samples)
     {
      var p=pair.Key.P;float reach=pair.Key.R+margin;
      for(int k=0;k<changedMin.Count;k++)
       if(p.X>=changedMin[k].X-reach&&p.X<=changedMax[k].X+reach&&p.Z>=changedMin[k].Z-reach&&p.Z<=changedMax[k].Z+reach){stale.Add(pair.Key);break;}
     }
     foreach(var key in stale)samples.Remove(key);
     InvalidatedSamples+=stale.Count;
    }
   }
   else
   {
    Resets++;samples.Clear();Array.Clear(state,0,state.Length);
   }
   revision=current;
  }

  // ---- grid ----
  public int CellOf(Vector3 p){int x=(int)Math.Floor((p.X-minX)/Cell),z=(int)Math.Floor((p.Z-minZ)/Cell);if(x<0||z<0||x>=Width||z>=Height)return -1;return x+z*Width;}
  public Vector3 Centre(int cell){int x=cell%Width,z=cell/Width;return new Vector3(minX+(x+.5f)*Cell,height[cell],minZ+(z+.5f)*Cell);}
  public bool Known(int cell){return state[cell]!=0;}
  public bool Passable(int cell){return state[cell]==1;}
  public void Block(int cell){if(cell>=0&&cell<state.Length)state[cell]=3;}

  // Samples one cell at its centre (or at an exact representative point) through the navigator.
  public IEnumerator<int> Ensure(IncrementalNavigation nav,int cell,float hint,Vector3? exact=null)
  {
   if(state[cell]!=0)yield break;
   var p=exact??new Vector3(minX+(cell%Width+.5f)*Cell,hint,minZ+(cell/Width+.5f)*Cell);
   var sample=new NavigationSample();
   using(var w=nav.Sample(p,radius,sample))while(w.MoveNext())yield return 0;
   CellSamples++;
   if(state[cell]!=0)yield break;
   state[cell]=nav.Passable(sample)?(byte)1:(byte)2;height[cell]=sample.Value.Height;road[cell]=sample.OnRoad;
   if(exact.HasValue)height[cell]=sample.Value.Height;
  }

  // ---- flood from the city ----
  public sealed class Flood
  {
   public readonly float[] Distance;public readonly int[] Parent;public readonly bool[] Source;
   public readonly Dictionary<int,Vector3> Exact=new Dictionary<int,Vector3>();
   public int Expanded,Sources;public bool Exhausted;public long Ticks,SampleTicks;
   internal readonly List<Entry> Heap=new List<Entry>();internal readonly bool[] Closed;
   internal Flood(int cells){Distance=new float[cells];Parent=new int[cells];Source=new bool[cells];Closed=new bool[cells];}
  }
  internal struct Entry{public int Cell;public float D;}
  static void Push(List<Entry> heap,Entry e){heap.Add(e);int i=heap.Count-1;while(i>0){int p=(i-1)/2;if(heap[p].D<=e.D)break;heap[i]=heap[p];i=p;}heap[i]=e;}
  static Entry Pop(List<Entry> heap){var first=heap[0];var e=heap[heap.Count-1];heap.RemoveAt(heap.Count-1);if(heap.Count==0)return first;int i=0;while(i*2+1<heap.Count){int c=i*2+1;if(c+1<heap.Count&&heap[c+1].D<heap[c].D)c++;if(heap[c].D>=e.D)break;heap[i]=heap[c];i=c;}heap[i]=e;return first;}

  // Starts a flood: source cells are cells whose centre lies within SourceReach of a city site (so a
  // corridor ending there satisfies the final proof's 220 m city rule). Target cells (lane starts) are
  // represented by the lane's own validated start point.
  public IEnumerator<int> Begin(IncrementalNavigation nav,IList<Vector3> city,IList<Vector3> targets,Flood[] output)
  {
   long began=Stopwatch.GetTimestamp();
   var flood=new Flood(state.Length);output[0]=flood;
   for(int i=0;i<state.Length;i++){flood.Distance[i]=float.PositiveInfinity;flood.Parent[i]=-1;if(i%4096==4095){flood.Ticks+=Stopwatch.GetTimestamp()-began;yield return 0;began=Stopwatch.GetTimestamp();}}
   foreach(var t in targets){int c=CellOf(t);if(c>=0)flood.Exact[c]=t;}
   int reach=(int)Math.Ceiling(SourceReach/Cell);var seeds=new List<int>();
   for(int s=0;s<city.Count;s++)
   {
    var site=city[s];int cx=(int)Math.Floor((site.X-minX)/Cell),cz=(int)Math.Floor((site.Z-minZ)/Cell);
    for(int z=cz-reach;z<=cz+reach;z++)for(int x=cx-reach;x<=cx+reach;x++)
    {
     if(x<0||z<0||x>=Width||z>=Height)continue;int i=x+z*Width;if(flood.Source[i])continue;
     float px=minX+(x+.5f)*Cell-site.X,pz=minZ+(z+.5f)*Cell-site.Z;if(px*px+pz*pz>SourceReach*SourceReach)continue;
     flood.Source[i]=true;seeds.Add(i);
    }
    if(s%256==255){flood.Ticks+=Stopwatch.GetTimestamp()-began;yield return 0;began=Stopwatch.GetTimestamp();}
   }
   flood.Ticks+=Stopwatch.GetTimestamp()-began;
   float hint=city.Count>0?city[0].Y:0;
   foreach(int i in seeds)
   {
    long t0=Stopwatch.GetTimestamp();
    using(var w=Ensure(nav,i,hint))while(w.MoveNext()){long d=Stopwatch.GetTimestamp()-t0;flood.SampleTicks+=d;flood.Ticks+=d;yield return 0;t0=Stopwatch.GetTimestamp();}
    long last=Stopwatch.GetTimestamp()-t0;flood.SampleTicks+=last;flood.Ticks+=last;
    if(state[i]==1){flood.Distance[i]=0;Push(flood.Heap,new Entry{Cell=i,D=0});flood.Sources++;}
   }
  }

  // Advances the flood until `wanted` of the target cells are closed (or it runs dry).
  public IEnumerator<int> Advance(IncrementalNavigation nav,Flood flood,ICollection<int> targetCells,int wanted,List<int> reachedOrder)
  {
   long began=Stopwatch.GetTimestamp();int work=0;
   while(reachedOrder.Count<wanted&&flood.Heap.Count>0)
   {
    var e=Pop(flood.Heap);if(flood.Closed[e.Cell]||e.D>flood.Distance[e.Cell])continue;
    flood.Closed[e.Cell]=true;flood.Expanded++;
    if(targetCells.Contains(e.Cell)&&!reachedOrder.Contains(e.Cell))reachedOrder.Add(e.Cell);
    int x=e.Cell%Width,z=e.Cell/Width;var here=Point(flood,e.Cell);
    for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)
    {
     if(dx==0&&dz==0)continue;int ax=x+dx,az=z+dz;if(ax<0||az<0||ax>=Width||az>=Height)continue;
     int n=ax+az*Width;if(flood.Closed[n])continue;
     if(!SampledOrQueued(nav,flood,n,here.Y,out var pending)){flood.Ticks+=Stopwatch.GetTimestamp()-began;long t0=Stopwatch.GetTimestamp();using(pending)while(pending.MoveNext()){long d=Stopwatch.GetTimestamp()-t0;flood.SampleTicks+=d;flood.Ticks+=d;yield return 0;t0=Stopwatch.GetTimestamp();}long tail=Stopwatch.GetTimestamp()-t0;flood.SampleTicks+=tail;flood.Ticks+=tail;began=Stopwatch.GetTimestamp();}
     if(state[n]!=1)continue;
     if(dx!=0&&dz!=0)
     {
      int c1=ax+z*Width,c2=x+az*Width;bool corners=true;
      foreach(int c in new[]{c1,c2})
      {
       if(!SampledOrQueued(nav,flood,c,here.Y,out var cornerWork)){flood.Ticks+=Stopwatch.GetTimestamp()-began;long t0=Stopwatch.GetTimestamp();using(cornerWork)while(cornerWork.MoveNext()){long d=Stopwatch.GetTimestamp()-t0;flood.SampleTicks+=d;flood.Ticks+=d;yield return 0;t0=Stopwatch.GetTimestamp();}long tail=Stopwatch.GetTimestamp()-t0;flood.SampleTicks+=tail;flood.Ticks+=tail;began=Stopwatch.GetTimestamp();}
       if(state[c]!=1)corners=false;
      }
      if(!corners)continue;
     }
     var there=Point(flood,n);double d2=IncrementalNavigation.Distance(here,there);
     if(Math.Abs(there.Y-here.Y)>grade*d2+StepAllowance)continue;
     float cost=e.D+(float)(d2*(road[n]&&road[e.Cell]?RoadFactor:1));
     if(cost>=flood.Distance[n])continue;
     flood.Distance[n]=cost;flood.Parent[n]=e.Cell;Push(flood.Heap,new Entry{Cell=n,D=cost});
    }
    if(++work%YieldInterval==0){flood.Ticks+=Stopwatch.GetTimestamp()-began;yield return 0;began=Stopwatch.GetTimestamp();}
   }
   if(flood.Heap.Count==0)flood.Exhausted=true;
   flood.Ticks+=Stopwatch.GetTimestamp()-began;
  }
  bool SampledOrQueued(IncrementalNavigation nav,Flood flood,int cell,float hint,out IEnumerator<int> work)
  {
   work=null;if(state[cell]!=0)return true;
   Vector3 exact;work=flood.Exact.TryGetValue(cell,out exact)?Ensure(nav,cell,hint,exact):Ensure(nav,cell,hint);return false;
  }
  public Vector3 Point(Flood flood,int cell){Vector3 exact;if(flood.Exact.TryGetValue(cell,out exact))return exact;return Centre(cell);}

  // Cell path from a reached target cell to its source (target first).
  public List<int> PathFrom(Flood flood,int cell)
  {
   var path=new List<int>();int guard=0;
   for(int at=cell;at>=0&&guard++<state.Length;at=flood.Parent[at])path.Add(at);
   return path;
  }
 }
}
