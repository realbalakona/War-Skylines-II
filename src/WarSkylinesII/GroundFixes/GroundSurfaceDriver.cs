using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Numerics;
using System.Runtime.CompilerServices;
using Game.Net;
using Game.Prefabs;
using GroundInvasion;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WorldAdapter=WarSkylinesII.GroundIntegration.GroundWorldAdapter;
using WarSkylinesII.Navigation;
using static WarSkylinesII.GroundIntegration.GroundWorldAdapter;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundWorldAdapter
    {
     // Donor helper must be embedded under GroundWorldAdapter to retain private-field access.
     internal static class GroundSurfaceDriver
     {
      public const float SurfaceSnap=.75f;
      static readonly bool Profile=Environment.GetEnvironmentVariable("WSII_NAV_PROFILE")=="1";
      static readonly bool TraceSlope=Environment.GetEnvironmentVariable("WSII_SPAWN_DEBUG")=="1";
      private sealed class State
      {
       public readonly SpawnGeometryEpoch SpawnEpoch=new SpawnGeometryEpoch();
       public readonly List<GroundTerrainSample> Layers=new List<GroundTerrainSample>(16);
       public int RoadsQueried,RoadsEligible,RoadsCollected,RoadsOmitted,PointSamples,NodeCount; public GridRoutePlanner Validator;
       public IEnumerator<int> RoadBuild;public bool RoadRequested;public long BuildTicks,RoadWorstStep,TerrainCalls,TerrainTicks,TerrainPeak;public double LastCollectionMs,PeakCollectionMs;public long Samples,SlopeRejects;public readonly string[] SlopeHistory=new string[8];public int SlopeCursor;
      }
      private static readonly ConditionalWeakTable<WorldAdapter,State> States=new ConditionalWeakTable<WorldAdapter,State>();
      private static State Get(WorldAdapter w){return States.GetOrCreateValue(w);}
      public static void BeginObjectRefresh(WorldAdapter world)
      {if(world.Ready)Get(world).SpawnEpoch.Begin();}

      public static WorldAdapter.Site RecordObject(WorldAdapter.Site site,WorldAdapter world)
      {
       Get(world).SpawnEpoch.Record(site.Id,site.Position,site.Box.Center,site.Box.HalfExtents,site.Min,site.Max,site.Box.Rotation,site.Defense);
       return site;
      }

      public static void FinishObjectRefresh(WorldAdapter world)
      {if(world.Ready)Get(world).SpawnEpoch.Complete();}

      public static void InvalidateSpawnGeometry(WorldAdapter world){Get(world).SpawnEpoch.Invalidate();}

      public sealed class SpawnTerrain : IGroundTerrain, IIncrementalGroundTerrain, ISpawnFieldHost
      {
       readonly WorldAdapter world;
       public SpawnTerrain(WorldAdapter world){this.world=world;}
       // Fix47: the persistent spawn field belongs to the city world, and is invalidated by the epoch log.
       public object FieldKey{get{return world;}}
       public bool ChangedRegionsSince(int revision,List<Vector3> minimums,List<Vector3> maximums){return Get(world).SpawnEpoch.ChangedSince(revision,minimums,maximums);}
       public int Revision{get{return Get(world).SpawnEpoch.Revision;}}
       public bool TrySample(Vector3 point,float radius,out GroundTerrainSample sample){return Sample(world,point,radius,out sample);}
       public IEnumerator<int> BeginSample(Vector3 point,float radius,NavigationSample result){return SampleSteps(world,point,radius,result);}
      }

      private static bool TerrainSurface(WorldAdapter w,Vector3 p,out float h,out Vector3 n,out float depth){h=depth=0;n=Vector3.UnitY;if(!NavigationWorkBudget.Spend(1))return false;if(!Profile)return w.Surface(p,out h,out n,out depth);long start=Stopwatch.GetTimestamp();try{return w.Surface(p,out h,out n,out depth);}finally{var stats=Get(w);long elapsed=Stopwatch.GetTimestamp()-start;stats.TerrainCalls++;stats.TerrainTicks+=elapsed;stats.TerrainPeak=Math.Max(stats.TerrainPeak,elapsed);}}
      // Fix44: one slope limit, taken from the planner defaults (25 degrees), shared by
      // Sample, SampleSteps, telemetry and Fit.
      static readonly float MaximumSlope=new RoutePlannerSettings().MaximumSlopeDegrees;
      static readonly float FootprintGrade=(float)Math.Tan(MaximumSlope*Math.PI/180);
      static Vector3 Rim(Vector3 position,float height,float radius,int i){double a=i*Math.PI/4;return new Vector3(position.X+(float)Math.Cos(a)*radius,height,position.Z+(float)Math.Sin(a)*radius);}
      // Off the deck, the original terrain depth and deck-to-ground height remain authoritative.
      static void DeckRim(WorldAdapter w,Vector3 edge,float reach,ref float edgeHeight,ref Vector3 edgeNormal,ref float edgeDepth)
      {float deck;Vector3 deckNormal;if(w.Roads.TrySurface(edge,.1f,reach,out deck,out deckNormal)&&GroundVehicleClearance.DeckAboveGroundAndWater(deck,edgeHeight,edgeDepth)){edgeHeight=deck;edgeNormal=deckNormal;edgeDepth=0;}}
      static bool RoadLayer(WorldAdapter w,Vector3 position,float clearanceRadius,float height,float depth,out float roadHeight,out Vector3 roadNormal)
      {return w.Roads.TrySurface(position,clearanceRadius+.25f,SurfaceSnap,out roadHeight,out roadNormal)&&roadHeight>=height-1f&&roadHeight>=height+depth-.1f&&Math.Abs(roadHeight-position.Y)<=Math.Abs(height-position.Y)+.001f;}
      // Shared footprint verdict for Sample and SampleSteps: least-squares plane slope, step check.
      static float FootprintVerdict(State telemetry,ref FootprintHeights heights,float radius,Vector3 position,bool road,float clearanceRadius)
      {
       bool stepped;float spread;float plane=FootprintSlope.PlaneSlope(ref heights,radius,out spread);stepped=!(spread<=FootprintSlope.StepTolerance);
       float slope=stepped?FootprintSlope.SteppedSlope:plane;
       if(slope>MaximumSlope)
       {
        telemetry.SlopeRejects++;
        if(TraceSlope&&telemetry.SlopeRejects%16==1)
        {
         var log=new StringBuilder(768);log.Append("position=").Append(position).Append(" effectiveFootprintRadius=").Append(clearanceRadius).Append(" selected=").Append(road?"road":"terrain").Append(" planeSlope=").Append(plane).Append(" residualSpread=").Append(spread).Append(" stepTolerance=").Append(FootprintSlope.StepTolerance).Append(" limit=").Append(MaximumSlope).Append(" centre=").Append(heights.Centre);
         for(int k=0;k<8;k++)log.Append(" rim").Append(k).Append('=').Append(heights[k]);
         telemetry.SlopeHistory[telemetry.SlopeCursor++%8]=log.ToString();
        }
       }
       return slope;
      }
      // Iterates the adapter's own nearby list by index in one uninterrupted step (no copy; the
      // list cannot change underneath because nothing yields here). Returns false only when the
      // synchronous work budget refuses (Sample semantics).
      static bool SiteOccupancy(WorldAdapter w,Vector3 position,float height,float radius,bool budgeted,out bool occupied)
      {
       occupied=false;
       w.FindNearby(position-new Vector3(radius,0,radius),position+new Vector3(radius,0,radius));
       var nearby=w.nearby;
       for(int i=0;i<nearby.Count;i++)
       {
        if(budgeted&&!NavigationWorkBudget.Spend(1))return false;
        var box=nearby[i].Box;
        Vector3 local=Vector3.Transform(position-box.Center,Quaternion.Conjugate(box.Rotation));
        float dx=Math.Max(0,Math.Abs(local.X)-box.HalfExtents.X),dz=Math.Max(0,Math.Abs(local.Z)-box.HalfExtents.Z);
        if(dx*dx+dz*dz<radius*radius&&height<box.Center.Y+box.HalfExtents.Y+1){occupied=true;return true;}
       }
       return true;
      }
      public static bool Sample(WorldAdapter w,Vector3 position,float clearanceRadius,out GroundTerrainSample sample)
      {
       sample=default(GroundTerrainSample);
       float height,depth;Vector3 normal;
       if(!TerrainSurface(w,position,out height,out normal,out depth))return false;
       State telemetry=Get(w);telemetry.Samples++;
       float roadHeight;Vector3 roadNormal;
       bool road=RoadLayer(w,position,clearanceRadius,height,depth,out roadHeight,out roadNormal);
       if(road){height=roadHeight;normal=roadNormal;depth=0;}
       sample.Height=height;sample.IsWater=depth>.12f;
       float radius=Math.Max(.1f,clearanceRadius),footprintReach=SurfaceSnap+radius*FootprintGrade;
       var heights=new FootprintHeights{Centre=height};
       for(int i=0;i<8;i++)
       {
        // The footprint must follow the chosen layer, not the original hint's Y.
        Vector3 edge=Rim(position,height,radius,i);
        float edgeHeight,edgeDepth;Vector3 edgeNormal;
        if(!TerrainSurface(w,edge,out edgeHeight,out edgeNormal,out edgeDepth))return false;
        if(road)DeckRim(w,edge,footprintReach,ref edgeHeight,ref edgeNormal,ref edgeDepth);
        sample.IsWater|=edgeDepth>.12f;heights[i]=edgeHeight;
       }
       sample.SlopeDegrees=FootprintVerdict(telemetry,ref heights,radius,position,road,clearanceRadius);
       bool occupied;if(!SiteOccupancy(w,position,height,radius,true,out occupied))return false;
       sample.IsBuilding=occupied;
       var defenses=w.GroundDefenses;
       if(!occupied&&defenses!=null)for(int i=0;i<defenses.Count;i++)
       {
        if(!NavigationWorkBudget.Spend(1))return false;
        if(GroundVehicleClearance.DefenseOccupies(position,height,radius,defenses[i])){sample.IsBuilding=true;break;}
       }
       return true;
      }
      public static IEnumerator<int> SampleSteps(WorldAdapter w,Vector3 position,float clearanceRadius,NavigationSample result)
      {
       var telemetry=Get(w);telemetry.Samples++;float height,depth;Vector3 normal;if(!TerrainSurface(w,position,out height,out normal,out depth))yield break;yield return 0;
       float rh;Vector3 rn;bool road=RoadLayer(w,position,clearanceRadius,height,depth,out rh,out rn);
       if(road){height=rh;normal=rn;depth=0;}yield return 0;
       var sample=new GroundTerrainSample{Height=height,IsWater=depth>.12f};float radius=Math.Max(.1f,clearanceRadius),reach=SurfaceSnap+radius*FootprintGrade;
       var heights=new FootprintHeights{Centre=height};
       for(int i=0;i<8;i++){
        var edge=Rim(position,height,radius,i);float eh,ed;Vector3 en;
        if(!TerrainSurface(w,edge,out eh,out en,out ed))yield break;yield return 0;
        if(road)DeckRim(w,edge,reach,ref eh,ref en,ref ed);
        sample.IsWater|=ed>.12f;heights[i]=eh;
       }
       sample.SlopeDegrees=FootprintVerdict(telemetry,ref heights,radius,position,road,clearanceRadius);
       yield return 0;
       bool occupied;SiteOccupancy(w,position,height,radius,false,out occupied);sample.IsBuilding=occupied;
       // Same step as the check (no yield), so the live defense list is iterated without a copy.
       var defenses=w.GroundDefenses;
       if(!occupied&&defenses!=null)for(int i=0;i<defenses.Count;i++)
        if(GroundVehicleClearance.DefenseOccupies(position,height,radius,defenses[i])){sample.IsBuilding=true;break;}
       result.Value=sample;result.Known=true;result.OnRoad=road;
      }
      // This exact graph defines road classification in SampleSteps and native movement.
      // An empty snapshot from an arbitrary caller is NOT equivalent evidence.
      public static double MinimumTravelMultiplier(WorldAdapter w){return w.Roads.Count==0?IncrementalNavigation.OffRoadCost:1;}
      public static bool Preferred(WorldAdapter w,Vector3 start,Vector3 goal,float radius,out List<Vector3> route)
      {
       State state=Get(w);if(state.Validator==null)state.Validator=new GridRoutePlanner(w);
       return w.Roads.TryRoute(start,goal,radius,state.Validator.IsSegmentPassable,out route,12000);
      }
      private static float Slope(Vector3 n){return(float)(Math.Acos(Math.Max(-1f,Math.Min(1f,n.Y)))*180/Math.PI);}
      public static void Layers(WorldAdapter w,Vector3 p,float radius,float verticalReach,List<GroundTerrainSample> output)
      {
       if(output==null)throw new ArgumentNullException("output");
       State state=Get(w);state.Layers.Clear();
       float h,d;Vector3 normal;
       if(TerrainSurface(w,p,out h,out normal,out d)&&Math.Abs(h-p.Y)<=verticalReach)
        AddLayer(w,new Vector3(p.X,h,p.Z),radius,output);
       w.Roads.CollectSurfaces(p,radius+.25f,verticalReach,state.Layers);
       for(int i=0;i<state.Layers.Count;i++)AddLayer(w,new Vector3(p.X,state.Layers[i].Height,p.Z),radius,output);
      }
      private static void AddLayer(WorldAdapter w,Vector3 p,float radius,List<GroundTerrainSample> output)
      {
       GroundTerrainSample s;
       if(!Sample(w,p,radius,out s)||Math.Abs(s.Height-p.Y)>SurfaceSnap)return;
       for(int i=0;i<output.Count;i++)if(Math.Abs(output[i].Height-s.Height)<.05f)return;
       output.Add(s);
      }
      // Fix47: four-contact plane fit (GroundFit). Never uses the heightmap-space terrain normal (it
      // exaggerates slopes ~50x and rebuilt the hull's forward axis, rolling vehicles and spinning their
      // heading). Always follows the nearest surface layer, keeps yaw, smooths the pose.
      public static void Fit(WorldAdapter w,GroundVehicle vehicle)
      {
       var mount=vehicle.Mount;var position=mount.HullPosition;
       float halfLength=2.6f,halfWidth=1.4f;
       var boxes=vehicle.Hitboxes;
       if(boxes!=null)for(int i=0;i<boxes.Count;i++)if(boxes[i].Part==HitPart.Hull){halfWidth=Math.Max(1f,boxes[i].HalfExtents.X);halfLength=Math.Max(1.5f,boxes[i].HalfExtents.Z);break;}
       Vector3 fl,fr,rl,rr;GroundFit.Corners(position,mount.HullRotation,halfLength,halfWidth,out fl,out fr,out rl,out rr);
       float hfl,hfr,hrl,hrr;
       if(!Contact(w,fl,position.Y,out hfl)||!Contact(w,fr,position.Y,out hfr)||!Contact(w,rl,position.Y,out hrl)||!Contact(w,rr,position.Y,out hrr))return;
       Vector3 fitted;Quaternion rotation;
       GroundFit.Solve(position,mount.HullRotation,halfLength,halfWidth,hfl,hfr,hrl,hrr,out fitted,out rotation);
       mount.HullRotation=rotation;mount.HullPosition=fitted;
      }
      // Surface height under one contact: terrain, or a road deck when that is the layer nearest the hull.
      static bool Contact(WorldAdapter w,Vector3 p,float currentY,out float height)
      {
       float h,d;Vector3 n;height=0;
       if(!TerrainSurface(w,new Vector3(p.X,currentY,p.Z),out h,out n,out d))return false;
       float deck;Vector3 deckNormal;float? road=null;
       if(w.Roads.TrySurface(new Vector3(p.X,currentY,p.Z),.1f,3f,out deck,out deckNormal)&&GroundVehicleClearance.DeckAboveGroundAndWater(deck,h,d))road=deck;
       height=GroundFit.NearestLayer(currentY,h,road);return true;
      }
      private sealed class RoadCandidate
      {
       public int Index,Start,End,Steps;public float Width,Distance;public Curve Curve;
      }
      public static void RefreshRoads(WorldAdapter w){Get(w).RoadRequested=true;}
      public static bool RoadsPending(WorldAdapter w){var s=Get(w);return s.RoadRequested||s.RoadBuild!=null;}
      public static void StopRoads(WorldAdapter w){var s=Get(w);if(s.RoadBuild!=null)s.RoadBuild.Dispose();s.RoadBuild=null;s.RoadRequested=false;}
      public static long PumpRoads(WorldAdapter w,double milliseconds){
       var s=Get(w);if(s.RoadBuild==null&&s.RoadRequested){s.RoadRequested=false;s.BuildTicks=0;s.RoadBuild=BuildRoads(w);}
       long start=Stopwatch.GetTimestamp();int steps=0;
       while(s.RoadBuild!=null&&steps++<4096&&(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency<milliseconds){long before=Stopwatch.GetTimestamp();bool more;try{more=s.RoadBuild.MoveNext();}catch{StopRoads(w);throw;}long step=Stopwatch.GetTimestamp()-before;s.BuildTicks+=step;s.RoadWorstStep=Math.Max(s.RoadWorstStep,step);if(!more){s.RoadBuild.Dispose();s.RoadBuild=null;s.LastCollectionMs=s.BuildTicks*1000.0/Stopwatch.Frequency;s.PeakCollectionMs=Math.Max(s.PeakCollectionMs,s.LastCollectionMs);}}
       return Stopwatch.GetTimestamp()-start;
      }
      sealed class RoadOrder:IComparer<RoadCandidate>{public int Compare(RoadCandidate a,RoadCandidate b){int c=a.Distance.CompareTo(b.Distance);return c!=0?c:a.Index.CompareTo(b.Index);}}
      static IEnumerator<int> BuildRoads(WorldAdapter w){
       var stats=Get(w);stats.RoadsQueried=stats.RoadsEligible=stats.RoadsCollected=stats.RoadsOmitted=stats.PointSamples=0;var ready=new SortedSet<RoadCandidate>(new RoadOrder());var all=new List<RoadCandidate>();var graph=new RoadNetwork();
       // Entity query allocation is a native atomic operation; retain Persistent memory,
       // never Temp/TempJob across frames. Disposed on completion or session cancellation.
       using(var entities=w.roads.ToEntityArray(Allocator.Persistent)){
        stats.RoadsQueried=entities.Length;yield return 0;
        for(int i=0;i<entities.Length;i++){
         var e=entities[i];yield return 0;if(!w.em.Exists(e)||!w.em.HasComponent<PrefabRef>(e)||!w.em.HasComponent<Curve>(e)||!w.em.HasComponent<Edge>(e))continue;var prefab=w.em.GetComponentData<PrefabRef>(e).m_Prefab;
         if(!w.em.Exists(prefab)||!w.em.HasComponent<NetGeometryData>(prefab))continue;float width=w.em.GetComponentData<NetGeometryData>(prefab).m_DefaultWidth*.5f-.75f;if(!SpawnRoadLimits.Eligible(width))continue;
         var curve=w.em.GetComponentData<Curve>(e);var edge=w.em.GetComponentData<Edge>(e);if(!math.isfinite(curve.m_Length)||curve.m_Length<=0||curve.m_Length>4000)continue;var a=curve.m_Bezier.a;var b=curve.m_Bezier.d;var middle=new Vector3((a.x+b.x)*.5f,0,(a.z+b.z)*.5f);var city=w.CityCenter;city.Y=0;
         var road=new RoadCandidate{Index=e.Index,Start=edge.m_Start.Index,End=edge.m_End.Index,Steps=SpawnRoadLimits.Steps(curve.m_Length),Width=width,Distance=Vector3.DistanceSquared(middle,city),Curve=curve};all.Add(road);ready.Add(road);yield return 0;
        }
       }
       stats.RoadsEligible=all.Count;var adjacency=new Dictionary<int,List<RoadCandidate>>();foreach(var r in all){List<RoadCandidate> a;if(!adjacency.TryGetValue(r.Start,out a)){a=new List<RoadCandidate>();adjacency[r.Start]=a;}a.Add(r);if(!adjacency.TryGetValue(r.End,out a)){a=new List<RoadCandidate>();adjacency[r.End]=a;}a.Add(r);yield return 0;}
       var frontier=new SortedSet<RoadCandidate>(new RoadOrder());var queued=new HashSet<int>();
       // Fix44: caps sized so a whole city network (including map-edge/outside-connection roads)
       // fits RoadNetwork's node cap at 16 m spacing. A road whose samples leave the terrain or dip
       // into a tunnel keeps its usable runs instead of being dropped whole; a cut end gets a
       // private junction id so it cannot connect to anything it does not physically reach.
       int cutJunction=-1;var points=new List<Vector3>(SpawnRoadLimits.MaximumSteps+1);
       while(stats.RoadsCollected<SpawnRoadLimits.MaximumRoads&&stats.PointSamples<SpawnRoadLimits.MaximumPointSamples){
        if(frontier.Count==0){while(ready.Count>0){var r=ready.Min;ready.Remove(r);yield return 0;if(queued.Add(r.Index)){frontier.Add(r);break;}}if(frontier.Count==0)break;}
        var road=frontier.Min;frontier.Remove(road);foreach(int node in new[]{road.Start,road.End})foreach(var neighbor in adjacency[node]){if(queued.Add(neighbor.Index))frontier.Add(neighbor);yield return 0;}
        if(stats.PointSamples+road.Steps+1>SpawnRoadLimits.MaximumPointSamples||graph.Count+road.Steps+1>SpawnRoadLimits.MaximumNodes)continue;
        points.Clear();int runStart=0;bool added=false;
        for(int j=0;j<=road.Steps;j++){
         float t=(float)j/road.Steps,u=1-t;var bezier=road.Curve.m_Bezier;var p=WorldAdapter.ToN(u*u*u*bezier.a+3*u*u*t*bezier.b+3*u*t*t*bezier.c+t*t*t*bezier.d);float h,d;Vector3 n;stats.PointSamples++;bool known=TerrainSurface(w,p,out h,out n,out d);yield return 0;
         bool usable=known&&p.Y>=h-1.5f;
         if(usable){if(points.Count==0)runStart=j;p.Y=Math.Max(p.Y,h)+.08f;points.Add(p);}
         if((!usable||j==road.Steps)&&points.Count>0){
          int endIndex=usable?j:j-1;
          if(points.Count>=2){graph.AddRoad(runStart==0?road.Start:cutJunction--,endIndex==road.Steps?road.End:cutJunction--,points,road.Width);added=true;}
          points.Clear();
         }
        }
        if(added)stats.RoadsCollected++;yield return 0;
       }
       stats.RoadsOmitted=stats.RoadsEligible-stats.RoadsCollected;stats.NodeCount=graph.Count;
       bool unchanged=false;
       using(var compare=RoadNetwork.ComparePublication(w.Roads,graph,value=>unchanged=value))
        while(compare.MoveNext())yield return 0;
       if(!unchanged){w.Roads.Publish(graph);w.Invalidate();}
       yield return 0;
      }
      private static void Link(Dictionary<int,List<int>> map,int node,int road){List<int> list;if(!map.TryGetValue(node,out list)){list=new List<int>();map[node]=list;}list.Add(road);}
      public static string RoadStatus(WorldAdapter world){State s=Get(world);return "terrainTimingEnabled="+Profile+" rawTerrainCalls="+s.TerrainCalls+" rawTerrainTicks="+s.TerrainTicks+" worstTerrainTicks="+s.TerrainPeak+" worstRoadStepTicks="+s.RoadWorstStep+" samples="+s.Samples+" over25="+s.SlopeRejects+" representativeSlope="+(TraceSlope&&s.SlopeCursor>0?s.SlopeHistory[(s.SlopeCursor-1)%8]:"diagnostics disabled or none sampled")+" roads queried="+s.RoadsQueried+" eligible="+s.RoadsEligible+" collected="+s.RoadsCollected+" filtered="+(s.RoadsQueried-s.RoadsEligible)+" omittedEligible="+s.RoadsOmitted+" nodes="+s.NodeCount+" samples="+s.PointSamples+" lastMs="+s.LastCollectionMs.ToString("F2")+" peakMs="+s.PeakCollectionMs.ToString("F2");}
     }
    }
}
