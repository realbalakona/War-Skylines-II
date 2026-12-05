using System;using System.Collections.Generic;using System.Diagnostics;using System.Numerics;using System.Runtime.CompilerServices;
using GroundInvasion;using Host=WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using WarSkylinesII.Navigation;
using static GroundInvasion.InvasionWaveController;
using static GroundInvasion.Unity.GroundVehicleVisual;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem.GroundTargetNativeDriver;
using static WarSkylinesII.GroundIntegration.GroundWorldAdapter;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
     // Embedded under native host; all enumerators, Unity/ECS and factories run on main thread.
     internal static class GroundIncrementalNative {
      sealed class Session {public GroundInvasion.InvasionWaveController Wave;public WarSkylinesII.GroundIntegration.GroundWorldAdapter World;public PlanningScheduler Scheduler=new PlanningScheduler();public PlanningScheduler.Ticket Ticket;public string Phase="Preparing",Failure="";public int CompletedApproaches,Routes,Samples;public long Began=Stopwatch.GetTimestamp(),WorkTicks,NextTrace;public long WorkSteps;public bool Committed;public IncrementalWavePlan DeploymentPlan;public long FieldTicks,FieldSampleTicks;public int FieldCells,CacheReuse;}
      sealed class Cancellation {public volatile bool Requested;}
      static readonly ConditionalWeakTable<Host,Cancellation> Cancellations=new ConditionalWeakTable<Host,Cancellation>();
      public static bool ShouldRefreshTraffic(Host host){return (host.waves!=null&&host.waves.ActiveUnitCount>0)||(host.combat!=null&&host.combat.ActiveProjectileCount>0);}
      public static void CancelRequested(Host host){Cancellations.GetOrCreateValue(host).Requested=true;}
      public static void ApplyCancellation(Host host){Cancellation c;if(Cancellations.TryGetValue(host,out c)&&c.Requested){Stop(host);c.Requested=false;}}
      static bool Cancelled(Host host){Cancellation c;return Cancellations.TryGetValue(host,out c)&&c.Requested;}
      static readonly ConditionalWeakTable<Host,Session> Sessions=new ConditionalWeakTable<Host,Session>();
      
      public static void Stop(Host host){GroundTargetNative.Stop(host);if(host.environment!=null)GroundSurfaceDriver.StopRoads(host.environment);Session s;if(!Sessions.TryGetValue(host,out s))return;s.Scheduler.Dispose();if(!s.Committed&&s.DeploymentPlan!=null)foreach(int id in s.DeploymentPlan.CreatedIds)host.RemoveVisual(id);Sessions.Remove(host);}
      public static void AutomaticChanged(Host host,bool enabled){if(!enabled)CancelRequested(host);}
      public static void Start(Host host){
       Session s;if(Sessions.TryGetValue(host,out s))return;
       if(!host.assetsReady||host.environment==null||host.environment.BuildingCount==0){host.searching=false;if(!host.assetsReady)host.automatic=false;host.retryCountdown=30;host.message=!host.assetsReady?"Ground model package is missing.":"No city buildings found to approach.";return;}
       s=new Session{Wave=host.waves,World=host.environment};Sessions.Add(host,s);s.Ticket=s.Scheduler.Submit(Search(host,s));host.message="Searching safely: preparing navigation snapshot";
      }
      public static void Pump(Host host,float dt){
       GroundTargetNative.Bind(host);
       Session s;Sessions.TryGetValue(host,out s);if(s!=null&&(host.waves!=s.Wave||host.environment!=s.World||!host.searching||host.clearRequested)){Stop(host);s=null;}
       if(host.environment==null||host.paused||dt<=0)return;PlanningFrameBudget.Begin(UnityEngine.Time.frameCount);GroundArtilleryCombat.Pump(host.waves);double remaining=PlanningFrameBudget.Remaining;
       if(remaining>0){PlanningFrameBudget.Charge(GroundSurfaceDriver.PumpRoads(host.environment,s==null?remaining:Math.Min(.5,remaining)));remaining=PlanningFrameBudget.Remaining;}
       GroundTargetRouting.Pump(host.waves);remaining=PlanningFrameBudget.Remaining;
       if(s==null)return;if(remaining>0){long start=Stopwatch.GetTimestamp();s.Scheduler.Pump(remaining,4096);PlanningFrameBudget.Charge(Stopwatch.GetTimestamp()-start);}
       host.message="Searching: "+s.Phase+"; samples="+s.Samples;
       long trace=Stopwatch.GetTimestamp();if(trace>=s.NextTrace){s.NextTrace=trace+Stopwatch.Frequency*2;WarSkylinesII.WarLog.Info("GROUND SEARCH PROGRESS: phase="+s.Phase+" approach="+s.CompletedApproaches+"/"+SpawnPlacementFilter.CandidateCount+" routes="+s.Routes+" samples="+s.Samples+" steps="+s.WorkSteps+" workMs="+(s.WorkTicks*1000.0/Stopwatch.Frequency).ToString("F1"));}
       if(!s.Ticket.Done)return;
       double modelMs=0;if(s.Ticket.Error==null&&s.DeploymentPlan!=null){s.Phase="creating models (outside geometry budget)";host.message=s.Phase;long began=Stopwatch.GetTimestamp();try{host.heavySlot=host.lightSlot=0;s.Committed=GroundWaveDeployment.Commit(host.waves,s.DeploymentPlan);if(s.Committed){host.waveNumber++;host.targetCountdown=0;}else s.Failure="Deployment validation failed: "+host.waves.LastStartFailure;}catch(Exception error){s.Failure="Model deployment failed: "+error.Message;host.automatic=false;WarSkylinesII.WarLog.Error(error.ToString());}finally{modelMs=(Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency;}}
       if(s.Ticket.Error!=null)s.Failure="Planning error: "+s.Ticket.Error.GetType().Name+": "+s.Ticket.Error.Message;bool success=s.Committed;string message=success?(s.DeploymentPlan.ArtilleryStaging?"Artillery battery deployed with local escorts; preferred staging distance 2 km.":"Wave "+host.waveNumber+" advancing: complete formation safely planned."):"No safe complete wave found. "+s.Failure;
       WarSkylinesII.WarLog.Info("GROUND INCREMENTAL: "+message+" searchMs="+((Stopwatch.GetTimestamp()-s.Began)*1000.0/Stopwatch.Frequency).ToString("F1")+" worstPrimitiveMs="+(s.Scheduler.WorstStepTicks*1000.0/Stopwatch.Frequency).ToString("F3")+" gridBuildMs="+(s.FieldSampleTicks*1000.0/Stopwatch.Frequency).ToString("F1")+" fieldSearchMs="+((s.FieldTicks-s.FieldSampleTicks)*1000.0/Stopwatch.Frequency).ToString("F1")+" samples="+s.Samples+" fieldCells="+s.FieldCells+" cachedSamplesAtStart="+s.CacheReuse+" geometryFrameBudgetMs=2 modelCommitMs="+modelMs.ToString("F3")+" freshPlacementMs="+(s.DeploymentPlan==null?0:s.DeploymentPlan.ValidationTicks*1000.0/Stopwatch.Frequency).ToString("F3")+" modelFactoryMs="+(s.DeploymentPlan==null?0:s.DeploymentPlan.FactoryTicks*1000.0/Stopwatch.Frequency).ToString("F3")+" worstModelFactoryMs="+(s.DeploymentPlan==null?0:s.DeploymentPlan.WorstFactoryTicks*1000.0/Stopwatch.Frequency).ToString("F3"));
       host.searching=false;host.startRequested=false;host.retryCountdown=success?0:30;host.message=message;Stop(host);
      }
      sealed class Sites
      {
       public readonly List<Vector3> City=new List<Vector3>(),Protected=new List<Vector3>(),Targets=new List<Vector3>();
       public readonly Dictionary<Vector3,int> TargetIds=new Dictionary<Vector3,int>();
      }

      static IEnumerator<int> CaptureSites(Host host,Sites sites,bool includeTargets)
      {
       // Capture list membership on the main thread before yielding. RefreshObjects rebuilds these lists.
       var world=host.environment;
       var city=world.CitySites.ToArray();
       var defenses=world.Defenses.ToArray();
       for(int group=0;group<2;group++)
       foreach(var site in group==0?city:defenses)
       {
        (group==0?sites.City:sites.Protected).Add(site.Position);
        if(includeTargets&&GroundArtilleryCombatNative.EligibleSite(host,site))
        {
         sites.Targets.Add(site.Position);
         sites.TargetIds[site.Position]=site.Id;
        }
        yield return 0;
       }
      }

      static IEnumerator<int> Search(Host host,Session state)
      {
       // A search owns its cursor. Revisions can invalidate proof, but cannot reset the lane loop.
       using(var work=SearchCore(host,state))
       while(!Cancelled(host)&&host.environment==state.World)
       {
        long began=Stopwatch.GetTimestamp();
        bool more;
        try{more=work.MoveNext();}
        finally{state.WorkTicks+=Stopwatch.GetTimestamp()-began;state.WorkSteps++;}
        if(!more)yield break;
        yield return 0;
       }
      }

      static IEnumerator<int> SearchCore(Host host,Session state)
      {
       var world=state.World;var settings=GroundWaveDeployment.Settings(state.Wave);
       if(world.CitySites.Count==0||world.CitySites.Count>65536||world.Defenses.Count>65536)
       {state.Failure="City snapshot unavailable or exceeds placement bound";yield break;}
       // Fix48: load (once per session) and hold the wave's vehicle models before deployment.
       if(host.animatedModels)
        foreach(var model in HeavyAndLight())
        {
         string directory=System.IO.Path.Combine(host.assetRoot,model);
         if(GroundInvasion.Unity.GroundVehicleVisual.GroundModelWarmup.IsHeld(directory))continue;
         state.Phase="preparing vehicle model "+model;yield return 0;
         GroundInvasion.Unity.GroundVehicleVisual.GroundModelWarmup.Hold(directory);yield return 0;
        }
       // Fix49: export a real-map ground snapshot when the player has requested one (REQUEST.txt).
       using(var export=WarSkylinesII.GroundIntegration.GroundWorldAdapter.GroundSnapshotExporter.RunIfRequested(world,phase=>state.Phase=phase))
        while(export.MoveNext())yield return 0;
       state.Phase="filtering twelve map-edge placement candidates";
       var sites=new Sites();
       using(var capture=CaptureSites(host,sites,false))while(capture.MoveNext())yield return 0;
       var terrain=new WarSkylinesII.GroundIntegration.GroundWorldAdapter.GroundSurfaceDriver.SpawnTerrain(world);
       var mapBounds=WarSkylinesII.GroundIntegration.GroundWorldAdapter.GroundRaidMapDriver.Bounds(world);
       // Fix47: persistent per-city field and planning cache, shared by every lane and every wave.
       var field=SpawnGroundField.For(terrain,mapBounds,Math.Max(settings.HeavyMovement.Radius,settings.LightMovement.Radius));
       int cachedBefore=field.SampleCount;
       var planner=new IncrementalNavigation(terrain,settings.Navigation,field);
       var placements=new SpawnPlacementResult();
       using(var work=SpawnPlacementFilter.Build(planner,sites.City,sites.Protected,mapBounds,
          settings,new SpawnPlacementSettings(),placements,true))
       while(work.MoveNext()){state.Samples=planner.Samples;yield return 0;}
       if(placements.Candidates.Count!=SpawnPlacementFilter.CandidateCount||!placements.Success&&placements.Failure!="No safe placement candidates")
       {state.Failure=placements.Failure;yield break;}

       int rejectedPlacements=placements.Candidates.Count-placements.Accepted.Count;
       var detail=new System.Text.StringBuilder("GROUND PLACEMENT FILTER: candidates=12 accepted="+placements.Accepted.Count+" rounds="+placements.Rounds+" footprints="+placements.FootprintChecks);
       foreach(var candidate in placements.Candidates)
        detail.Append("; id="+candidate.Id+" inset="+candidate.CheckedRound+" pos="+candidate.Position+" shape="+(candidate.Shape??"none")+" subPositions="+candidate.SubPositions+" result="+(candidate.Rejection??"accepted")+" commonRejection="+(candidate.CommonRejection??"none"));
       WarSkylinesII.WarLog.Info(detail.ToString());

       RoadSnapshot graph=null;
       var result=new SpawnFieldResult();
       if(placements.Success)
       {
        // Ranked lanes, early stop at the first approach that passes the authoritative final proof.
        using(var work=SpawnFieldPlanner.Run(planner,field,placements,sites.City,settings,host.waveNumber,result,
           plan=>VerifyPlan(host,state,terrain,settings,plan),()=>state.DeploymentPlan!=null,
           target=>{graph=(RoadSnapshot)target;return world.Roads.CopyGraph(target);}))
        while(work.MoveNext())
        {
         state.Phase=result.Phase;state.CompletedApproaches=result.LanesChecked;state.Samples=planner.Samples;
         yield return 0;
        }
       }
       state.FieldTicks=result.FieldTicks;state.FieldSampleTicks=result.FieldSampleTicks;state.FieldCells=field.CellSamples;state.CacheReuse=cachedBefore;
       var detailRoutes=new System.Text.StringBuilder("GROUND APPROACH RESULTS: field lanesChecked="+result.LanesChecked+" reached="+result.LanesReached+" accepted="+(result.AcceptedLane>=0?(result.AcceptedLane+1).ToString():"none")+
        " placementRejected="+rejectedPlacements+" floods="+result.Floods+" floodExpanded="+result.FloodExpanded+" fieldCells="+field.CellSamples+" cachedSamplesAtStart="+cachedBefore+
        " repairs="+result.CorridorRepairs+" blockedCells="+result.BlockedCells+" fellBack="+result.FellBack+" fallbackLanes="+result.FallbackLanes+" roadPoints="+(graph==null?0:graph.Points.Count)+
        " fieldResets="+field.Resets+" regionalInvalidations="+field.RegionalInvalidations);
       foreach(var reason in result.Rejections)detailRoutes.Append("; "+reason);
       WarSkylinesII.WarLog.Info(detailRoutes.ToString());
       if(state.DeploymentPlan!=null)yield break;
       if(state.Failure==null||state.Failure=="")state.Failure=result.Failure??placements.Failure;
       using(var fallback=Fallback(host,state,terrain,settings,graph))while(fallback.MoveNext())yield return 0;
      }
      static IEnumerable<string> HeavyAndLight(){foreach(var m in Host.HeavyModels)yield return m;foreach(var m in Host.LightModels)yield return m;}
      static IEnumerator<int> VerifyPlan(Host host,Session state,IGroundTerrain terrain,InvasionWaveSettings settings,IncrementalWavePlan plan)
      {
       // Actual changes can retry this proposal only. Routine refreshes do not change the collision epoch.
       for(int retry=0;retry<3;retry++)
       {
        int revision=terrain.Revision;
        var sites=new Sites();
        using(var capture=CaptureSites(host,sites,plan.ArtilleryStaging))while(capture.MoveNext())yield return 0;
        if(revision!=terrain.Revision)continue;
        int targetId=0;
        if(plan.ArtilleryStaging&&!sites.TargetIds.TryGetValue(plan.Objective,out targetId))
        {state.Failure="Artillery target disappeared before deployment";yield break;}
        var validation=new SpawnFinalValidation();
        var proof=new IncrementalNavigation(terrain,settings.Navigation);
        using(var check=validation.Check(proof,plan,settings,sites.City,sites.Protected))
         while(check.MoveNext())yield return 0;
        state.Samples+=proof.Samples;
        if(validation.Changed||revision!=terrain.Revision)continue;
        if(!validation.Valid)
        {
         state.Failure=validation.Failure;
         WarSkylinesII.WarLog.Info("GROUND FINAL VALIDATION REJECTED: "+state.Failure);
         yield break;
        }
        if(plan.ArtilleryStaging)
        {
         WarSkylinesII.GroundIntegration.GroundWorldAdapter.Site current;
         if(!state.World.TryGetSite(targetId,out current)||current.Position!=plan.Objective||
            !GroundArtilleryCombatNative.EligibleSite(host,current))
         {state.Failure="Artillery target is no longer eligible";yield break;}
        }
        if(state.World.BuildingCount==0){state.Failure="City no longer has buildings";yield break;}
        plan.ValidatedRevision=state.World.Revision;
        plan.IsCancelled=()=>Cancelled(host);
        state.DeploymentPlan=plan;
        WarSkylinesII.WarLog.Info("GROUND FINAL VALIDATION PASSED: checked="+state.CompletedApproaches+"/12 finalSamples="+proof.Samples+" artillery="+plan.ArtilleryStaging);
        yield break;
       }
       state.Failure="Geometry kept changing during the final recheck";
      }

      static IEnumerator<int> Fallback(Host host,Session state,IGroundTerrain terrain,InvasionWaveSettings settings,RoadSnapshot graph)
      {
       for(int attempt=0;attempt<3;attempt++)
       {
        state.Phase="checking stationary artillery placements near 2 km";
        if(attempt==0&&host.animatedModels)
         foreach(var model in ArtilleryFallback.Models)
         {
          string directory=System.IO.Path.Combine(host.assetRoot,model);
          if(GroundInvasion.Unity.GroundVehicleVisual.GroundModelWarmup.IsHeld(directory))continue;
          state.Phase="preparing artillery model "+model;yield return 0;
          GroundInvasion.Unity.GroundVehicleVisual.GroundModelWarmup.Hold(directory);yield return 0;
         }
        state.Phase="checking stationary artillery placements near 2 km";
        var sites=new Sites();
        using(var capture=CaptureSites(host,sites,true))while(capture.MoveNext())yield return 0;
        var nav=new IncrementalNavigation(terrain,settings.Navigation);
        var group=new ArtilleryFallbackPlan();
        using(var work=GroundArtilleryNative.Prepare(host,nav,sites.City,sites.Protected,sites.Targets,group))
         while(work.MoveNext())yield return 0;
        state.Samples+=nav.Samples;
        if(!group.Success){state.Failure="Artillery fallback: "+group.Failure;yield break;}

        state.Phase="checking artillery escort connectivity";
        if(graph==null)
        {
         graph=new RoadSnapshot();
         using(var copy=state.World.Roads.CopyGraph(graph))while(copy.MoveNext())yield return 0;
        }
        int generation=terrain.Revision,steps=0;
        const int maximumOptionalProbeSteps=120000;
        using(var probe=GroundArtilleryNative.ProbeCityRoute(nav,graph,group))
         while(generation==terrain.Revision&&steps<maximumOptionalProbeSteps&&probe.MoveNext()){steps++;yield return 0;}
        if(generation!=terrain.Revision||steps==maximumOptionalProbeSteps)
        {
         foreach(var member in group.Members)member.ForwardPost=null;
         group.CityRouteResult="Optional escort connectivity proof incomplete; verifying stationary battery separately";
        }
        WarSkylinesII.WarLog.Info("GROUND ARTILLERY APPROACH: "+group.CityRouteResult);
        var plan=GroundArtilleryNative.Convert(host,group);
        if(plan==null){state.Failure="Artillery formation could not be prepared";yield break;}
        state.Phase="rechecking artillery positions and target";
        using(var verify=VerifyPlan(host,state,terrain,settings,plan))while(verify.MoveNext())yield return 0;
        if(state.DeploymentPlan==null)continue;
        foreach(var member in group.Members)
         WarSkylinesII.WarLog.Info("GROUND ARTILLERY STAGE: model="+member.Model+" position="+member.Position+" target="+group.Objective+
           " targetDistance="+IncrementalNavigation.Distance(member.Position,group.Objective).ToString("F1")+" preferredDistance=2000");
        yield break;
       }
      }
     }
    }
}
