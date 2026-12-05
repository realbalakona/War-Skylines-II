using System;
using System.Collections.Generic;
using System.Numerics;
namespace GroundInvasion
{
 public sealed class SpawnApproachResult
 {
  public readonly List<IncrementalWavePlan> Plans=new List<IncrementalWavePlan>();
  public readonly List<int> CandidateIds=new List<int>();public readonly List<double> Lengths=new List<double>();public readonly List<string> Rejections=new List<string>();
  public IncrementalWavePlan Selected;public int CompletedCandidates,RouteRequests,Expanded;public string Phase="Preparing",Failure;
  // Fix44 diagnostics: which stage produced each corridor and the raster search cost.
  public int DirectRoutes,RoadRoutes,RasterRoutes,RasterSamples,RasterMoveSamples,RasterRepairs,RoadExpanded,RasterExpanded;
 }
 public static class SpawnApproachPlanner
 {
  public static int MedianIndex(int count,int waveNumber){if(count<=0)return -1;return count%2==1?count/2:count/2-1+(waveNumber&1);}
  public static double Length(IList<Vector3> route){double n=0;for(int i=1;i<route.Count;i++)n+=IncrementalNavigation.Distance(route[i-1],route[i]);return n;}
  // Fix44: per-lane raster A* budget (SpawnRasterRoute). The road search has its own budget
  // (SpawnRoadLimits.RoadExpansionsPerApproach) and no longer shares this allowance.
  public const int ExpansionsPerApproach=SpawnRasterRoute.DefaultExpansions;
  // City endpoint probes. The final proof requires the objective within 220 m of a city site,
  // so probes farther than EndpointReach from their anchor are not generated.
  public const float EndpointReach=215f;
  static readonly float[] EndpointLanes={0,24,-24,48,-48,72,-72};
  public static IEnumerator<int> Build(IncrementalNavigation nav,RoadSnapshot roads,SpawnPlacementResult placements,InvasionWaveSettings settings,int expandedPerCandidate,int waveNumber,SpawnApproachResult output,bool collectAcrossRevisions=false)
  {
   if(expandedPerCandidate<1)throw new ArgumentOutOfRangeException(nameof(expandedPerCandidate));
   settings.Validate();output.Plans.Clear();output.CandidateIds.Clear();output.Lengths.Clear();output.Rejections.Clear();
   output.Selected=null;output.Failure=null;output.Expanded=output.RouteRequests=output.CompletedCandidates=0;output.Phase="Preparing";
   if(placements==null||!placements.Success||!collectAcrossRevisions&&placements.Revision!=nav.Revision||placements.Accepted.Count>SpawnPlacementFilter.CandidateCount)
   {
    output.Failure="Placement snapshot changed or invalid";yield break;
   }
   int count=settings.HeavyCount+settings.LightCount;
   float radius=Math.Max(settings.HeavyMovement.Radius,settings.LightMovement.Radius);
   foreach(var candidate in placements.Accepted)
   {
    if(!collectAcrossRevisions&&nav.Revision!=placements.Revision)break;
    using(var work=TryCandidate(nav,roads,candidate,settings,expandedPerCandidate,output,count,radius,collectAcrossRevisions))
     while(work.MoveNext())yield return 0;
    if(!collectAcrossRevisions&&nav.Revision!=placements.Revision)break;
    output.CompletedCandidates++;
    yield return 0;
   }
   if(!collectAcrossRevisions&&nav.Revision!=placements.Revision)
   {
    output.Plans.Clear();output.CandidateIds.Clear();output.Lengths.Clear();
    output.Failure="World changed during approach validation; retry safely";
    yield break;
   }
   int median=MedianIndex(output.Plans.Count,waveNumber);
   if(median>=0)
   {
    if(collectAcrossRevisions)output.Phase="Formation proposals ready for final verification";
    else{output.Selected=output.Plans[median];output.Phase="Complete safe formation selected";}
   }
   else output.Failure="No verified complete approach";
  }
  static bool ClearOfSeeds(SpawnPlacementCandidate c,int own,Vector3 a,Vector3 b,float radius,float separation){var d=b-a;d.Y=0;for(int i=0;i<c.Positions.Count;i++){if(i==own)continue;var v=c.Positions[i]-a;v.Y=0;float t=d.LengthSquared()<1e-6f?0:Math.Max(0,Math.Min(1,Vector3.Dot(v,d)/d.LengthSquared()));if(IncrementalNavigation.Distance(a+d*t,c.Positions[i])<radius*2+separation-.001f)return false;}return true;}
  static IEnumerator<int> TryCandidate(IncrementalNavigation nav,RoadSnapshot roads,
      SpawnPlacementCandidate candidate,InvasionWaveSettings settings,int allowance,
      SpawnApproachResult output,int count,float radius,bool collectAcrossRevisions)
  {
    int revision=nav.Revision;
    if(candidate.Positions.Count!=count){output.Rejections.Add(candidate.Id+": incomplete placement group");yield break;}
    var start=candidate.Position;
    Vector3 goal=Vector3.Zero;bool found=false;output.Phase="Checking city approach endpoint";
    // Fix44: up to three nearest city sites, seven lanes and distances 40..200 m each.
    var anchors=candidate.Anchors.Count>0?(IList<Vector3>)candidate.Anchors:new[]{candidate.Anchor};
    int probes=0;
    for(int a=0;a<anchors.Count&&a<3&&!found;a++)
    {
     var anchor=anchors[a];var outward=start-anchor;outward.Y=0;if(outward.LengthSquared()<.001f)outward=Vector3.UnitZ;outward=Vector3.Normalize(outward);var tangent=new Vector3(outward.Z,0,-outward.X);
     for(float reach=40;reach<=400&&!found;reach+=40)
     for(int lane=0;lane<EndpointLanes.Length&&!found;lane++)
     {
      float sideways=EndpointLanes[lane];
      if(Math.Sqrt(reach*reach+sideways*sideways)>EndpointReach)continue;
      var p=anchor+outward*reach+tangent*sideways;probes++;
      var sample=new NavigationSample();using(var work=nav.Sample(p,radius,sample))while(work.MoveNext())yield return 0;
      if(nav.Passable(sample)){p.Y=sample.Value.Height;goal=p;found=true;}
     }
    }
    if(!found){output.Rejections.Add(candidate.Id+": no safe city endpoint ("+probes+" probes around "+Math.Min(3,anchors.Count)+" city sites)");yield break;}
    output.Phase="Finding one safe corridor";output.RouteRequests++;
    var route=new IncrementalNavigation.Result();
    var direct=new IncrementalNavigation.Result();
    using(var work=AcrossMap(nav,start,goal,radius,direct))while(work.MoveNext())yield return 0;
    string roadFailure=null;
    if(direct.Success){route.Success=true;route.Route=direct.Route;output.DirectRoutes++;}
    else
    {
     if(roads!=null&&roads.Points.Count>0)
     {
      output.Phase="Searching road corridor";
      var road=new IncrementalNavigation.Result();
      using(var work=IncrementalRoadRoute.Find(roads,nav,start,goal,radius,road,SpawnRoadLimits.RoadExpansionsPerApproach,SpawnRoadLimits.RoadSearchRadius,true))while(work.MoveNext())yield return 0;
      output.RoadExpanded+=road.Expanded;output.Expanded+=road.Expanded;
      if(road.Success){route=road;output.RoadRoutes++;}else roadFailure=string.IsNullOrEmpty(road.Failure)?"NoRoadConnector":road.Failure;
     }
     if(!route.Success)
     {
      // Replaces the restarting nav.Find stages with one lazily sampled raster search.
      output.Phase="Searching terrain raster corridor";
      var raster=new IncrementalNavigation.Result();var diagnostics=new SpawnRasterRoute[1];
      using(var work=SpawnRasterRoute.Find(nav,settings.Navigation,start,goal,radius,raster,allowance,diagnostics))while(work.MoveNext())yield return 0;
      output.RasterExpanded+=raster.Expanded;output.Expanded+=raster.Expanded;
      if(diagnostics[0]!=null){output.RasterSamples+=diagnostics[0].CellSamples;output.RasterMoveSamples+=diagnostics[0].MoveSamples;output.RasterRepairs+=diagnostics[0].Repairs;}
      if(raster.Success){route=raster;output.RasterRoutes++;}
      else route.Failure=(roadFailure==null?"":"road: "+roadFailure+"; ")+"raster: "+raster.Failure;
     }
    }
    if(!route.Success){output.Rejections.Add(candidate.Id+": "+route.Failure+" (bounded search, not proof of disconnection)");yield break;}
    var corridor=route.Route;
    if(!direct.Success)
    {
     var reduced=new IncrementalNavigation.Result();bool previous=nav.TravelWeighted;nav.TravelWeighted=false;
     try{using(var work=nav.Reduce(route.Route,radius,reduced))while(work.MoveNext())yield return 0;}finally{nav.TravelWeighted=previous;}
     corridor=reduced.Route;
    }
    var formation=new FormationResult();
    using(var work=Formation(nav,candidate,settings,goal,corridor,output,formation))while(work.MoveNext())yield return 0;
    var plan=formation.Plan;bool complete=plan!=null;string why=formation.Why;
    if(!complete||!collectAcrossRevisions&&nav.Revision!=revision){output.Rejections.Add(candidate.Id+": incomplete connectors or changed world ("+(why??"world changed")+")");yield break;}
    plan.Success=true;plan.ValidatedRevision=collectAcrossRevisions?int.MinValue:revision;double length=Length(corridor);int at=0;while(at<output.Lengths.Count&&(output.Lengths[at]<length||output.Lengths[at]==length&&output.CandidateIds[at]<candidate.Id))at++;
    output.Plans.Insert(at,plan);output.Lengths.Insert(at,length);output.CandidateIds.Insert(at,candidate.Id);yield return 0;
  }

  // Fix47: the per-vehicle egress/connector stage, shared by the per-lane search and the field planner.
  public sealed class FormationResult{public IncrementalWavePlan Plan;public string Why;}
  public static IEnumerator<int> Formation(IncrementalNavigation nav,SpawnPlacementCandidate candidate,InvasionWaveSettings settings,Vector3 goal,List<Vector3> corridor,SpawnApproachResult output,FormationResult result)
  {
    int count=settings.HeavyCount+settings.LightCount;float radius=Math.Max(settings.HeavyMovement.Radius,settings.LightMovement.Radius);var start=candidate.Position;
    result.Plan=null;result.Why=null;
    if(candidate.Positions.Count!=count||corridor==null||corridor.Count<2){result.Why="incomplete placement group or corridor";yield break;}
    string why=null;var plan=new IncrementalWavePlan{RequireRevisionMatch=true,RequestedHeavy=settings.HeavyCount,RequestedLight=settings.LightCount,Objective=goal};bool complete=true;
    output.Phase="Validating separate formation connectors";
    for(int i=0;i<count;i++)
    {
     var seed=candidate.Positions[i];var movement=i<settings.HeavyCount?settings.HeavyMovement:settings.LightMovement;var sample=new NavigationSample();using(var work=nav.Sample(seed,movement.Radius,sample))while(work.MoveNext())yield return 0;
     if(!nav.Passable(sample)||Math.Abs(sample.Value.Height-seed.Y)>.1){complete=false;why="unit "+i+" spawn footprint";break;}
     foreach(var prior in plan.Units){if(IncrementalNavigation.Distance(seed,prior.Route[0])<movement.Radius+prior.Movement.Radius+settings.SpawnSeparation){complete=false;why="unit "+i+" separation";break;}yield return 0;}if(!complete)break;
     var forward=corridor[Math.Min(1,corridor.Count-1)]-corridor[0];forward.Y=0;if(forward.LengthSquared()<.001f){complete=false;why="degenerate corridor";break;}forward=Vector3.Normalize(forward);
     var side=new Vector3(forward.Z,0,-forward.X);
     // Fix45: straight out of the formation (perpendicular to its seed line, on the route side). A line
     // formation whose corridor leaves at an angle would otherwise egress across its neighbour's seed.
     var across=candidate.Positions[candidate.Positions.Count-1]-candidate.Positions[0];across.Y=0;
     Vector3 square=Vector3.Zero;
     if(across.LengthSquared()>.01f){across=Vector3.Normalize(across);square=new Vector3(across.Z,0,-across.X);if(Vector3.Dot(square,forward)<0)square=-square;}
     List<Vector3> joined=null;
     // Straight separated egress first (unchanged for the line formation). Fix44: column and block
     // formations put vehicles behind each other, so a sideways egress (alternating per vehicle)
     // is tried next, and connectors may merge further along the corridor.
     int merges=Math.Min(candidate.Shape==null||candidate.Shape=="line"?4:6,corridor.Count);
     for(int direction=0;direction<4&&joined==null;direction++)
     {
      if(direction==1&&square==Vector3.Zero)continue;
      Vector3 heading=direction==0?forward:direction==1?square:(direction==2)==(i%2==0)?side:-side;
      float egressLength=direction<=1?Math.Min(20,(float)IncrementalNavigation.Distance(start,goal)*.25f):Math.Max(20,2*radius+settings.SpawnSeparation+2);
      var egress=seed+heading*egressLength;var eg=new NavigationSample();using(var work=nav.Sample(egress,movement.Radius,eg))while(work.MoveNext())yield return 0;if(!nav.Passable(eg))continue;egress.Y=eg.Value.Height;
      if(!ClearOfSeeds(candidate,i,seed,egress,radius,settings.SpawnSeparation))continue;
      var firstLeg=new IncrementalNavigation.SegmentResult();using(var work=nav.Segment(seed,egress,movement.Radius,firstLeg))while(work.MoveNext())yield return 0;if(!firstLeg.Success)continue;
      // Keep a straight separated egress before merging toward the shared corridor.
      for(int attempt=0;attempt<merges;attempt++)
      {
       int k=(attempt+1)%merges;
       if(!ClearOfSeeds(candidate,i,egress,corridor[k],radius,settings.SpawnSeparation))continue;
       var connector=new IncrementalNavigation.SegmentResult();using(var work=nav.Segment(egress,corridor[k],movement.Radius,connector))while(work.MoveNext())yield return 0;
       if(!connector.Success)continue;
       var compact=new IncrementalNavigation.Result();bool wasWeighted=nav.TravelWeighted;nav.TravelWeighted=false;
       try{using(var work=nav.Reduce(connector.Profile,movement.Radius,compact))while(work.MoveNext())yield return 0;}finally{nav.TravelWeighted=wasWeighted;}
       joined=new List<Vector3>{seed,egress};
       for(int n=1;n<compact.Route.Count;n++){joined.Add(compact.Route[n]);yield return 0;}
       for(int n=k+1;n<corridor.Count;n++){joined.Add(corridor[n]);yield return 0;}
       break;
      }
     }
     if(joined==null||joined.Count<2){complete=false;why="unit "+i+" egress/connector";break;}
     plan.Units.Add(new PlannedGroundUnit{Armor=i<settings.HeavyCount?ArmorClass.Heavy:ArmorClass.Light,Movement=movement,Route=joined});
    }
    result.Why=why;if(complete)result.Plan=plan;
  }
  // Split a long direct approach into driveable legs. Each leg checks the
  // full footprint with the original slope, water and layer rules.
  public static IEnumerator<int> AcrossMap(IncrementalNavigation nav,Vector3 start,Vector3 goal,float radius,
      IncrementalNavigation.Result result)
  {
   var points=new List<Vector3>{start};
   var previous=start;
   double distance=IncrementalNavigation.Distance(start,goal);
   // Put an early merge point near the formation for inexpensive connectors.
   int legs=Math.Max(1,(int)Math.Ceiling(Math.Max(0,distance-36)/160)+1);
   for(int i=1;i<=legs;i++)
   {
    float along=(float)Math.Min(1,(36+160.0*(i-1))/Math.Max(.001,distance));
    var next=i==legs?goal:Vector3.Lerp(start,goal,along);
    if(i<legs)
    {
     next.Y=previous.Y;
     var sample=new NavigationSample();
     using(var work=nav.Sample(next,radius,sample))while(work.MoveNext())yield return 0;
     if(!nav.Passable(sample))yield break;
     next.Y=sample.Value.Height;
    }
    var segment=new IncrementalNavigation.SegmentResult();
    using(var work=nav.Segment(previous,next,radius,segment))while(work.MoveNext())yield return 0;
    if(!segment.Success)yield break;
    var profile=segment.Profile;
    // Keep terrain changes, but use a single waypoint for a level planar leg.
    bool planar=true;
    for(int j=1;j<profile.Count-1;j++)
    {
     if(Math.Abs(profile[j].Y-Vector3.Lerp(previous,next,(float)j/(profile.Count-1)).Y)>.05f)planar=false;
     yield return 0;
    }
    if(planar)points.Add(next);
    else for(int j=1;j<profile.Count;j++){points.Add(profile[j]);yield return 0;}
    previous=next;
   }
   result.Route=points;
   result.Success=true;
  }
 }
}
