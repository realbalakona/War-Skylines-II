using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
namespace GroundInvasion
{
 // Fix49: a real-map ground snapshot exported once from the game (terrain heights and water depths on a
 // regular grid, every indexed building/defense footprint box, city/protected site positions and the
 // published road graph), replayed offline through SnapshotTerrain so searches, routes and fitting can be
 // tested and timed on real maps without launching the game. Pure .NET; no Unity types.
 public sealed class GroundSnapshotBox{public Vector3 Center,HalfExtents;public Quaternion Rotation;public bool Defense;public bool City;}
 public sealed class GroundSnapshot
 {
  public const string Magic="WSGS";public const int Version=1;
  public string Label="",Created="",Source="";
  public float MinX,MinZ,Cell;public int NodesX,NodesZ;   // nodes = cells + 1 per axis
  public float[] Heights=new float[0],Depths=new float[0];  // row-major, index = x + z*NodesX
  public readonly List<GroundSnapshotBox> Boxes=new List<GroundSnapshotBox>();
  public readonly List<Vector3> City=new List<Vector3>(),Protected=new List<Vector3>();
  public readonly List<Vector3> RoadPoints=new List<Vector3>();public readonly List<int> RoadA=new List<int>(),RoadB=new List<int>();public readonly List<float> RoadHalfWidth=new List<float>();
  public float MaxX{get{return MinX+(NodesX-1)*Cell;}}public float MaxZ{get{return MinZ+(NodesZ-1)*Cell;}}
  public GroundRaidBounds Bounds{get{return new GroundRaidBounds{MinX=MinX,MaxX=MaxX,MinZ=MinZ,MaxZ=MaxZ};}}

  public void Write(Stream stream)
  {
   using(var w=new BinaryWriter(stream,Encoding.UTF8,true))
   {
    w.Write(Encoding.ASCII.GetBytes(Magic));w.Write(Version);w.Write(Label??"");w.Write(Created??"");w.Write(Source??"");
    w.Write(MinX);w.Write(MinZ);w.Write(Cell);w.Write(NodesX);w.Write(NodesZ);
    for(int i=0;i<Heights.Length;i++)w.Write(Heights[i]);for(int i=0;i<Depths.Length;i++)w.Write(Depths[i]);
    w.Write(Boxes.Count);foreach(var b in Boxes){V(w,b.Center);V(w,b.HalfExtents);w.Write(b.Rotation.X);w.Write(b.Rotation.Y);w.Write(b.Rotation.Z);w.Write(b.Rotation.W);w.Write((byte)((b.Defense?1:0)|(b.City?2:0)));}
    w.Write(City.Count);foreach(var p in City)V(w,p);w.Write(Protected.Count);foreach(var p in Protected)V(w,p);
    w.Write(RoadPoints.Count);foreach(var p in RoadPoints)V(w,p);
    w.Write(RoadA.Count);for(int i=0;i<RoadA.Count;i++){w.Write(RoadA[i]);w.Write(RoadB[i]);w.Write(RoadHalfWidth[i]);}
   }
  }
  public static GroundSnapshot Read(Stream stream)
  {
   using(var r=new BinaryReader(stream,Encoding.UTF8,true))
   {
    if(Encoding.ASCII.GetString(r.ReadBytes(4))!=Magic)throw new InvalidDataException("Not a ground snapshot");
    int version=r.ReadInt32();if(version!=Version)throw new InvalidDataException("Unsupported ground snapshot version "+version);
    var s=new GroundSnapshot{Label=r.ReadString(),Created=r.ReadString(),Source=r.ReadString()};
    s.MinX=r.ReadSingle();s.MinZ=r.ReadSingle();s.Cell=r.ReadSingle();s.NodesX=r.ReadInt32();s.NodesZ=r.ReadInt32();
    long nodes=(long)s.NodesX*s.NodesZ;if(s.NodesX<2||s.NodesZ<2||nodes>64L*1024*1024||!(s.Cell>0))throw new InvalidDataException("Invalid snapshot grid");
    s.Heights=new float[nodes];s.Depths=new float[nodes];
    for(long i=0;i<nodes;i++)s.Heights[i]=r.ReadSingle();for(long i=0;i<nodes;i++)s.Depths[i]=r.ReadSingle();
    int boxes=r.ReadInt32();for(int i=0;i<boxes;i++){var b=new GroundSnapshotBox{Center=V(r),HalfExtents=V(r),Rotation=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle())};byte flags=r.ReadByte();b.Defense=(flags&1)!=0;b.City=(flags&2)!=0;s.Boxes.Add(b);}
    int city=r.ReadInt32();for(int i=0;i<city;i++)s.City.Add(V(r));int prot=r.ReadInt32();for(int i=0;i<prot;i++)s.Protected.Add(V(r));
    int points=r.ReadInt32();for(int i=0;i<points;i++)s.RoadPoints.Add(V(r));
    int segments=r.ReadInt32();for(int i=0;i<segments;i++){s.RoadA.Add(r.ReadInt32());s.RoadB.Add(r.ReadInt32());s.RoadHalfWidth.Add(r.ReadSingle());}
    return s;
   }
  }
  static void V(BinaryWriter w,Vector3 v){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
  static Vector3 V(BinaryReader r){return new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());}

  // Terrain height and water depth at a point (bilinear between grid nodes); false outside the grid.
  public bool Surface(float x,float z,out float height,out float depth)
  {
   height=depth=0;
   float fx=(x-MinX)/Cell,fz=(z-MinZ)/Cell;
   if(!(fx>=0&&fz>=0&&fx<=NodesX-1&&fz<=NodesZ-1))return false;
   int ix=Math.Min(NodesX-2,(int)fx),iz=Math.Min(NodesZ-2,(int)fz);float tx=fx-ix,tz=fz-iz;
   int i00=ix+iz*NodesX,i10=i00+1,i01=i00+NodesX,i11=i01+1;
   height=(Heights[i00]*(1-tx)+Heights[i10]*tx)*(1-tz)+(Heights[i01]*(1-tx)+Heights[i11]*tx)*tz;
   depth=(Depths[i00]*(1-tx)+Depths[i10]*tx)*(1-tz)+(Depths[i01]*(1-tx)+Depths[i11]*tx)*tz;
   return true;
  }
 }

 // Offline terrain for a snapshot. Sample() follows GroundSurfaceDriver.Sample step by step (Fix47/48):
 // terrain surface -> road layer choice -> eight rim heights with deck substitution -> FootprintSlope
 // verdict -> building/defense box occupancy. Known differences: the native heightmap is sampled at its
 // own resolution (snapshot: bilinear on the export grid), and moving player armor is not exported.
 public sealed class SnapshotTerrain:IGroundTerrain,IIncrementalGroundTerrain,ISpawnFieldHost
 {
  public const float SurfaceSnap=.75f;
  public readonly GroundSnapshot Snapshot;public readonly RoadNetwork Roads=new RoadNetwork();
  readonly Dictionary<long,List<int>> cells=new Dictionary<long,List<int>>();
  readonly float maximumSlope=new RoutePlannerSettings().MaximumSlopeDegrees;
  public int Version,Samples;public int Revision{get{return Version;}}
  public object FieldKey{get{return this;}}
  struct Change{public int Revision;public bool Global;public Vector3 Min,Max;}
  readonly List<Change> changes=new List<Change>();
  public SnapshotTerrain(GroundSnapshot snapshot)
  {
   Snapshot=snapshot;
   // Rebuild the published road graph exactly as exported (one two-point road per segment, shared node ids).
   for(int i=0;i<snapshot.RoadA.Count;i++){int a=snapshot.RoadA[i],b=snapshot.RoadB[i];Roads.AddRoad(a,b,new[]{snapshot.RoadPoints[a],snapshot.RoadPoints[b]},snapshot.RoadHalfWidth[i]);}
   for(int i=0;i<snapshot.Boxes.Count;i++)Index(i);
  }
  void Index(int i)
  {
   var b=Snapshot.Boxes[i];float reach=Math.Max(b.HalfExtents.X,b.HalfExtents.Z)*1.42f;
   for(int x=(int)Math.Floor((b.Center.X-reach)/64);x<=(int)Math.Floor((b.Center.X+reach)/64);x++)
   for(int z=(int)Math.Floor((b.Center.Z-reach)/64);z<=(int)Math.Floor((b.Center.Z+reach)/64);z++)
   {long key=((long)x<<32)^(uint)z;List<int> list;if(!cells.TryGetValue(key,out list)){list=new List<int>();cells.Add(key,list);}list.Add(i);}
  }
  // Test hook: a building appears (regional change, like the native geometry epoch).
  public void AddBuilding(GroundSnapshotBox box){Snapshot.Boxes.Add(box);Index(Snapshot.Boxes.Count-1);Version++;float r=Math.Max(box.HalfExtents.X,box.HalfExtents.Z)*1.42f;changes.Add(new Change{Revision=Version,Min=box.Center-new Vector3(r,0,r),Max=box.Center+new Vector3(r,0,r)});}
  public bool ChangedRegionsSince(int revision,List<Vector3> mins,List<Vector3> maxs){foreach(var c in changes){if(c.Revision<=revision)continue;if(c.Global)return false;mins.Add(c.Min);maxs.Add(c.Max);}return true;}

  public IEnumerator<int> BeginSample(Vector3 p,float r,NavigationSample s){bool onRoad;s.Known=Sample(p,r,out s.Value,out onRoad);s.OnRoad=onRoad;yield return 0;}
  public bool TrySample(Vector3 p,float r,out GroundTerrainSample s){bool onRoad;return Sample(p,r,out s,out onRoad);}
  public bool Sample(Vector3 position,float clearanceRadius,out GroundTerrainSample sample,out bool road)
  {
   sample=default(GroundTerrainSample);road=false;Samples++;
   float height,depth;if(!Snapshot.Surface(position.X,position.Z,out height,out depth))return false;
   float rh;Vector3 rn;
   road=Roads.TrySurface(position,clearanceRadius+.25f,SurfaceSnap,out rh,out rn)&&rh>=height-1f&&rh>=height+depth-.1f&&Math.Abs(rh-position.Y)<=Math.Abs(height-position.Y)+.001f;
   if(road){height=rh;depth=0;}
   sample.Height=height;sample.IsWater=depth>.12f;
   float radius=Math.Max(.1f,clearanceRadius),reach=SurfaceSnap+radius*(float)Math.Tan(maximumSlope*Math.PI/180);
   var heights=new FootprintHeights{Centre=height};
   for(int i=0;i<8;i++)
   {
    double a=i*Math.PI/4;float ex=position.X+(float)Math.Cos(a)*radius,ez=position.Z+(float)Math.Sin(a)*radius;
    float eh,ed;if(!Snapshot.Surface(ex,ez,out eh,out ed))return false;
    if(road){float deck;Vector3 dn;if(Roads.TrySurface(new Vector3(ex,height,ez),.1f,reach,out deck,out dn)&&GroundVehicleClearance.DeckAboveGroundAndWater(deck,eh,ed)){eh=deck;ed=0;}}
    sample.IsWater|=ed>.12f;heights[i]=eh;
   }
   bool stepped;sample.SlopeDegrees=FootprintSlope.Evaluate(ref heights,radius,out stepped);
   // Building and defense footprints (same box test as the native sampler).
   for(int x=(int)Math.Floor((position.X-radius)/64);x<=(int)Math.Floor((position.X+radius)/64)&&!sample.IsBuilding;x++)
   for(int z=(int)Math.Floor((position.Z-radius)/64);z<=(int)Math.Floor((position.Z+radius)/64)&&!sample.IsBuilding;z++)
   {
    List<int> list;if(!cells.TryGetValue(((long)x<<32)^(uint)z,out list))continue;
    foreach(int i in list)
    {
     var b=Snapshot.Boxes[i];var local=Vector3.Transform(position-b.Center,Quaternion.Conjugate(b.Rotation));
     float dx=Math.Max(0,Math.Abs(local.X)-b.HalfExtents.X),dz=Math.Max(0,Math.Abs(local.Z)-b.HalfExtents.Z);
     if(dx*dx+dz*dz<radius*radius&&height<b.Center.Y+b.HalfExtents.Y+1){sample.IsBuilding=true;break;}
    }
   }
   return true;
  }
 }
}
