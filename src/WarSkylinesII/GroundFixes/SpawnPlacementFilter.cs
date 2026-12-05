using System;
using System.Collections.Generic;
using System.Numerics;
namespace GroundInvasion
{
 public sealed class SpawnPlacementSettings
 {
  // Fix44: each lane searches sub-positions: slides along the edge (0, +-SlideStep ... +-SlideSteps*SlideStep)
  // and inland insets from EdgeInset to MaximumInset in InsetStep steps. The adjustment-round fields
  // are retained for compatibility; every lane now searches independently.
  public float MinimumDistance=180,EdgeInset=64,InsetStep=96,MaximumInset=900,SlideStep=120;
  public int SlideSteps=3;
  public int DesiredSurvivors=4,AdjustmentTrigger=2,MaximumAdjustmentRounds=2;
  public void Validate(){if(!Finite(MinimumDistance)||!Finite(EdgeInset)||!Finite(InsetStep)||!Finite(MaximumInset)||!Finite(SlideStep)||MinimumDistance<0||EdgeInset<=0||InsetStep<=0||MaximumInset<EdgeInset||MaximumInset>5000||SlideStep<=0||SlideSteps<0||SlideSteps>8||DesiredSurvivors<1||DesiredSurvivors>12||AdjustmentTrigger<1||AdjustmentTrigger>DesiredSurvivors||MaximumAdjustmentRounds<0||MaximumAdjustmentRounds>2)throw new ArgumentException("Invalid placement settings");}
  public int InsetLevels{get{return (int)Math.Floor((MaximumInset-EdgeInset)/InsetStep+1e-4)+1;}}
  static bool Finite(float x){return !float.IsNaN(x)&&!float.IsInfinity(x);}
 }
 public sealed class SpawnPlacementCandidate
 {
  public int Id,Side,Lane;public Vector3 Position,Anchor;public readonly List<Vector3> Positions=new List<Vector3>();public string Rejection;public int CheckedRound;
  // Fix44 diagnostics and approach anchors (nearest city sites, closest first, at most three).
  public readonly List<Vector3> Anchors=new List<Vector3>();
  public readonly Dictionary<string,int> RejectionCounts=new Dictionary<string,int>();
  public string Shape;public float Slide,Inset;public int SubPositions;
  public string CommonRejection{get{string best=null;int count=0;foreach(var pair in RejectionCounts)if(pair.Value>count||pair.Value==count&&best!=null&&string.CompareOrdinal(pair.Key,best)<0){best=pair.Key;count=pair.Value;}return best;}}
  internal void Reject(string reason){int n;RejectionCounts.TryGetValue(reason,out n);RejectionCounts[reason]=n+1;}
 }
 public sealed class SpawnPlacementResult
 {
  public readonly List<SpawnPlacementCandidate> Candidates=new List<SpawnPlacementCandidate>();
  public readonly List<SpawnPlacementCandidate> Accepted=new List<SpawnPlacementCandidate>();
  public int Rounds,FootprintChecks,Revision,SubPositions,DistanceScans;public bool Success;public string Failure;
 }
 public static class SpawnPlacementFilter
 {
  public const int CandidateCount=12;
  public const int Shapes=3,SiteBatch=256;
  // Fix44: 1 cm beyond the exact clearance. At map coordinates of several km, float rounding left
  // neighbours ~0.0002 m short of 2r+separation, which the strict approach/final separation checks reject.
  public const float SpacingMargin=.01f;
  public static readonly string[] ShapeNames={"line","column","block"};
  static bool Finite(Vector3 p){return PhysicsNumbers.Finite(p.X)&&PhysicsNumbers.Finite(p.Y)&&PhysicsNumbers.Finite(p.Z);}
  static Vector3 Outward(int side){return side==0?Vector3.UnitZ:side==1?-Vector3.UnitZ:side==2?Vector3.UnitX:-Vector3.UnitX;}
  static bool Inside(GroundRaidBounds b,Vector3 p,float r){return p.X-r>=b.MinX&&p.X+r<=b.MaxX&&p.Z-r>=b.MinZ&&p.Z+r<=b.MaxZ;}

  // Formation offsets relative to the centre unit. Line: parallel to the edge. Column:
  // perpendicular, pointing inland. Block: staggered rows (ceil(n/2) front, floor(n/2) behind,
  // one spacing inland). Every unit pair keeps at least one spacing (2r + separation).
  public static void Formation(int shape,int count,float spacing,Vector3 centre,Vector3 tangent,Vector3 inland,List<Vector3> output)
  {
   output.Clear();
   if(shape==1){for(int i=0;i<count;i++)output.Add(centre+inland*((i-(count-1)*.5f)*spacing));return;}
   if(shape==2&&count>1)
   {
    int front=count-count/2,back=count/2;
    for(int j=0;j<front;j++)output.Add(centre+tangent*((j-(front-1)*.5f)*spacing));
    for(int j=0;j<back;j++)output.Add(centre+tangent*((j-(back-1)*.5f)*spacing)+inland*spacing);
    return;
   }
   for(int i=0;i<count;i++)output.Add(centre+tangent*((i-(count-1)*.5f)*spacing));
  }

  public static IEnumerator<int> Build(IncrementalNavigation nav,IList<Vector3> city,IList<Vector3> protectedSites,GroundRaidBounds bounds,InvasionWaveSettings wave,SpawnPlacementSettings settings,SpawnPlacementResult result,bool collectAcrossRevisions=false)
  {
   settings.Validate();wave.Validate();result.Candidates.Clear();result.Accepted.Clear();result.Success=false;result.Failure=null;result.FootprintChecks=0;result.Rounds=0;result.SubPositions=0;result.DistanceScans=0;result.Revision=nav.Revision;
   if(bounds==null||!PhysicsNumbers.Finite(bounds.MinX)||!PhysicsNumbers.Finite(bounds.MaxX)||!PhysicsNumbers.Finite(bounds.MinZ)||!PhysicsNumbers.Finite(bounds.MaxZ)||bounds.MinX>=bounds.MaxX||bounds.MinZ>=bounds.MaxZ){result.Failure="Map bounds unavailable";yield break;}
   if(city==null||city.Count==0||protectedSites==null||city.Count>65536||protectedSites.Count>65536){result.Failure="City snapshot unavailable or exceeds bound";yield break;}
   for(int i=0;i<city.Count;i++){if(!Finite(city[i])){result.Failure="Invalid city position";yield break;}if(i%SiteBatch==SiteBatch-1)yield return 0;}
   for(int i=0;i<protectedSites.Count;i++){if(!Finite(protectedSites[i])){result.Failure="Invalid protected position";yield break;}if(i%SiteBatch==SiteBatch-1)yield return 0;}
   yield return 0;
   int count=wave.HeavyCount+wave.LightCount;float radius=Math.Max(wave.HeavyMovement.Radius,wave.LightMovement.Radius),spacing=2*radius+wave.SpawnSeparation+SpacingMargin;
   // Half-length of the line formation plus footprint; bounds every shape (column equal, block smaller).
   float extent=(count-1)*spacing*.5f+radius;
   if(bounds.MaxX-bounds.MinX<2*extent||bounds.MaxZ-bounds.MinZ<2*extent){result.Failure="Map too small for full formation";yield break;}
   for(int side=0;side<4;side++)for(int lane=0;lane<3;lane++)result.Candidates.Add(new SpawnPlacementCandidate{Id=side*3+lane,Side=side,Lane=lane});
   int levels=settings.InsetLevels,deepest=0;var formation=new List<Vector3>(count);var sample=new NavigationSample();
   int shapes=count>1?Shapes:1;
   foreach(var c in result.Candidates)
   {
    c.Positions.Clear();c.Anchors.Clear();c.RejectionCounts.Clear();c.Rejection=null;c.Shape=null;c.SubPositions=0;c.CheckedRound=0;
    var normal=Outward(c.Side);var tangent=new Vector3(normal.Z,0,-normal.X);var inland=-normal;
    float lo=c.Side<2?bounds.MinX+extent:bounds.MinZ+extent,hi=c.Side<2?bounds.MaxX-extent:bounds.MaxZ-extent;
    float baseline=lo+(hi-lo)*(.2f+c.Lane*.3f);
    // Exact nearest-asset distance at one reference point; the triangle inequality gives a
    // lower bound elsewhere, so a full scan only happens when the bound is inconclusive.
    bool haveReference=false;Vector3 reference=Vector3.Zero;double referenceNearest=0;
    bool done=false;
    for(int level=0;level<levels&&!done;level++)
    {
     float inset=radius+settings.EdgeInset+level*settings.InsetStep;
     for(int s=0;s<=2*settings.SlideSteps&&!done;s++)
     {
      float offset=s==0?0:((s+1)/2)*settings.SlideStep*(s%2==1?1:-1);
      float along=baseline+offset;
      if(along<lo-.01f||along>hi+.01f)continue; // clamped duplicates are skipped, not re-tested
      along=Math.Max(lo,Math.Min(hi,along));
      var centre=c.Side<2
       ?new Vector3(along,0,c.Side==0?bounds.MaxZ-inset:bounds.MinZ+inset)
       :new Vector3(c.Side==2?bounds.MaxX-inset:bounds.MinX+inset,0,along);
      c.SubPositions++;result.SubPositions++;c.CheckedRound=level;deepest=Math.Max(deepest,level);
      yield return 0;
      if(!Inside(bounds,centre,radius)){c.Reject("Outside map footprint");continue;}
      bool duplicate=false;foreach(var other in result.Accepted)if(IncrementalNavigation.Distance(other.Position,centre)<2*extent+1){duplicate=true;break;}
      if(duplicate){c.Reject("Duplicate/overlapping candidate");continue;}
      double bound=haveReference?referenceNearest-IncrementalNavigation.Distance(centre,reference):double.NegativeInfinity;
      if(bound-extent<settings.MinimumDistance)
      {
       // One nearest distance per sub-position, batched every 256 sites.
       double nearest=double.MaxValue;int scanned=0;result.DistanceScans++;
       for(int group=0;group<2;group++)
       {
        var list=group==0?city:protectedSites;
        for(int i=0;i<list.Count;i++){double d=IncrementalNavigation.Distance(centre,list[i]);if(d<nearest)nearest=d;if(++scanned%SiteBatch==0)yield return 0;}
       }
       haveReference=true;reference=centre;referenceNearest=nearest;bound=nearest;
      }
      if(bound-extent<settings.MinimumDistance){c.Reject("Too close to player asset");continue;}
      for(int shape=0;shape<shapes&&!done;shape++)
      {
       Formation(shape,count,spacing,centre,tangent,inland,formation);
       string rejection=null;
       for(int i=0;i<count;i++)
       {
        var p=formation[i];
        if(!Inside(bounds,p,radius)){rejection="Outside map footprint";break;}
        result.FootprintChecks++;sample.Known=false;sample.OnRoad=false;sample.Value=default(GroundTerrainSample);
        using(var work=nav.Sample(p,radius,sample))while(work.MoveNext())yield return 0;
        if(!nav.Passable(sample)){rejection=!sample.Known?"Unknown terrain":sample.Value.IsWater?"Water":sample.Value.IsBuilding?"Occupied footprint":"Unsafe slope";break;}
        p.Y=sample.Value.Height;formation[i]=p;
       }
       if(rejection!=null){c.Reject(rejection);continue;}
       c.Positions.AddRange(formation);c.Position=c.Positions[count/2];c.Shape=ShapeNames[shape];c.Slide=offset;c.Inset=inset;done=true;
      }
     }
    }
    if(!done){c.Rejection=c.CommonRejection??"No sub-position inside map";continue;}
    // Three nearest city sites for the approach endpoint search, batched.
    var anchorDistances=new List<double>(4);
    for(int i=0;i<city.Count;i++)
    {
     double d=IncrementalNavigation.Distance(c.Position,city[i]);int at=0;
     while(at<anchorDistances.Count&&anchorDistances[at]<=d)at++;
     if(at<3){anchorDistances.Insert(at,d);c.Anchors.Insert(at,city[i]);if(c.Anchors.Count>3){c.Anchors.RemoveAt(3);anchorDistances.RemoveAt(3);}}
     if(i%SiteBatch==SiteBatch-1)yield return 0;
    }
    c.Anchor=c.Anchors[0];
    result.Accepted.Add(c);
   }
   result.Rounds=deepest+1;
   if(!collectAcrossRevisions&&nav.Revision!=result.Revision){result.Accepted.Clear();result.Failure="World changed during placement filtering";yield break;}
   result.Success=result.Accepted.Count>0;if(!result.Success)result.Failure="No safe placement candidates";
  }
 }
}
