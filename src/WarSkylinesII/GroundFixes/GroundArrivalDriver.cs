using System;using System.Collections.Generic;using System.Numerics;using System.Runtime.CompilerServices;
using GroundInvasion;
using static GroundInvasion.InvasionWaveController;

namespace GroundInvasion
{
    partial class InvasionWaveController
    {
    internal static class GroundArrivalDriver {
     sealed class Slot {public Vector3 Goal,BaseGoal;public bool Planned,Managed;public double NextAttempt,NextInspect;public int Failures;public PlanningScheduler.Ticket Ticket;public Vector3 LastBlocked;}
     sealed class Session {public readonly List<GroundUnitMotion> Members=new List<GroundUnitMotion>();public double NextPlan,Last;public PlanningScheduler Scheduler=new PlanningScheduler();public IncrementalNavigation Navigation;}
     static readonly ConditionalWeakTable<InvasionWaveController,Session> Sessions=new ConditionalWeakTable<InvasionWaveController,Session>();
     static readonly ConditionalWeakTable<GroundUnitMotion,Slot> Slots=new ConditionalWeakTable<GroundUnitMotion,Slot>();
     static double Distance(Vector3 a,Vector3 b){return GridRoutePlanner.HorizontalDistance(a,b);}
     public static string Status(GroundUnitMotion unit){Slot s;if(!Slots.TryGetValue(unit,out s))return "arrivalSlot=none";return "arrivalSlot="+s.Goal+" planned="+s.Planned+" failures="+s.Failures+" next="+s.NextAttempt+" pending="+(s.Ticket!=null&&!s.Ticket.Done&&!s.Ticket.Cancelled);}
     public static Vector3 Goal(Vector3 original,GroundUnitMotion unit){var raid=GroundRaidRuntime.State(unit);if(raid!=null&&raid.Session.Retreating&&raid.HasRoute)return raid.Leg;Slot slot;if(raid!=null&&!raid.Session.Retreating&&!GroundApproachRuntime.State(unit).Active&&unit.Vehicle.Target==null&&Slots.TryGetValue(unit,out slot)&&slot.Planned)return slot.Goal;return original;}
     public static Vector3 CityObjective(InvasionWaveController wave){return wave.objective;}
     // Fix46 retreat clock. GroundRaidRuntime.Enable (fed game hours every native tick) retreats when its
     // ElapsedHours reaches 2. This hook runs at every return of Enable and keeps two real clocks per
     // wave: hours since deployment and hours since the wave reached the city. It then presents
     // ElapsedHours = max(cityHours, deployHours - (Cap - 2)), so the original check fires 2 h after
     // arrival, or at the 4 h safety cap for a wave that never arrives. The original retreat transition,
     // unit resets, exit routes and cooldown are unchanged.
     public const double RetreatAfterArrivalHours=2,RetreatCapHours=4,CityReachDistance=300;
     public sealed class RaidClock{public GroundVehicle FirstVehicle;public double LastHours,DeployHours,CityHours;public bool Arrived;}
     static readonly ConditionalWeakTable<GroundRaidSession,RaidClock> Clocks=new ConditionalWeakTable<GroundRaidSession,RaidClock>();
     public static RaidClock Clock(InvasionWaveController wave){var s=wave==null?null:GroundRaidRuntime.Session(wave);RaidClock c;return s!=null&&Clocks.TryGetValue(s,out c)?c:null;}
     public static bool ReachedCity(InvasionWaveController wave)
     {
      // A staged artillery battery is already in its firing area at deployment.
      if(GroundArtilleryStaging.Group(wave))return true;
      foreach(var unit in wave.Units)
       if(unit.Outcome==GroundUnitOutcome.Moving&&unit.Vehicle.Health>0&&Distance(unit.Vehicle.Mount.HullPosition,wave.objective)<=Math.Max(CityReachDistance,wave.settings.ArrivalRadius))return true;
      return false;
     }
     public static void RaidClockAfterEnable(InvasionWaveController wave)
     {
      var s=wave==null?null:GroundRaidRuntime.Session(wave);
      if(s==null||wave.State!=InvasionWaveState.Active||wave.Units.Count==0||s.FirstVehicle==null)return;
      var c=Clocks.GetOrCreateValue(s);
      if(c.FirstVehicle!=s.FirstVehicle){c.FirstVehicle=s.FirstVehicle;c.LastHours=s.LastHours;c.DeployHours=c.CityHours=0;c.Arrived=false;GroundWaveRestore.ApplyClock(wave,s,c);} // Fix51: a wave restored from a save resumes its clocks
      double delta=s.LastHours-c.LastHours;c.LastHours=s.LastHours;
      if(double.IsNaN(delta)||double.IsInfinity(delta)||delta<0)delta=0; // pause, rewind or a changed clock: no time passes
      c.DeployHours+=delta;
      if(c.Arrived)c.CityHours+=delta;
      else if(ReachedCity(wave))c.Arrived=true;
      if(s.Retreating)return;
      s.ElapsedHours=Math.Max(c.Arrived?c.CityHours:0,c.DeployHours-(RetreatCapHours-RetreatAfterArrivalHours));
     }
     public static GridRoutePlanner Planner(InvasionWaveController wave){return wave.planner;}
     static bool Arrived(InvasionWaveController wave,GroundUnitMotion unit){Slot s;if(Slots.TryGetValue(unit,out s))return s.Planned&&Distance(unit.Vehicle.Mount.HullPosition,s.Goal)<=.35;return Distance(unit.Vehicle.Mount.HullPosition,wave.objective)<=wave.settings.ArrivalRadius;}
     static void Prepare(InvasionWaveController wave){
      if(GroundArtilleryStaging.Group(wave))return;
      if(wave.State!=InvasionWaveState.Active||GroundRaidRuntime.Retreating(wave)||wave.units.Count<2){Session old;if(Sessions.TryGetValue(wave,out old)){old.Scheduler.Invalidate();foreach(var u in old.Members){Slot ss;if(Slots.TryGetValue(u,out ss))ss.Ticket=null;}}return;}
      var state=Sessions.GetOrCreateValue(wave);double now=wave.simulation.SimulationTime;if(now<state.Last){state.NextPlan=now;foreach(var u in state.Members){Slot z;if(Slots.TryGetValue(u,out z))z.NextAttempt=now;}}state.Last=now;
      bool changed=state.Members.Count!=wave.units.Count;for(int i=0;!changed&&i<wave.units.Count;i++)changed=state.Members[i]!=wave.units[i];
      if(changed){state.Scheduler.Invalidate();foreach(var u in state.Members)Slots.Remove(u);state.Members.Clear();state.Members.AddRange(wave.units);state.NextPlan=now;
       var center=Vector3.Zero;foreach(var u in wave.units)center+=u.Vehicle.Mount.HullPosition;center/=wave.units.Count;var direction=wave.objective-center;direction.Y=0;if(direction.LengthSquared()<.01)direction=Vector3.UnitZ;direction=Vector3.Normalize(direction);
       float clearance=0;foreach(var a in wave.units)foreach(var b in wave.units)if(a!=b)clearance=Math.Max(clearance,a.Movement.Radius+b.Movement.Radius+wave.settings.SpawnSeparation);float radius=Math.Max(wave.settings.ArrivalRadius-.3f,(2*clearance+2)/(2*(float)Math.Sin(Math.PI/wave.units.Count)));double heading=Math.Atan2(direction.X,direction.Z);
       for(int i=0;i<wave.units.Count;i++){int side=(i+1)/2*(i%2==0?-1:1);double a=heading+side*Math.PI*2/wave.units.Count;var goal=wave.objective+new Vector3((float)Math.Sin(a)*radius,0,(float)Math.Cos(a)*radius);GroundTerrainSample surface;if(wave.planner.TrySamplePassable(goal,wave.units[i].Movement.Radius,out surface))goal.Y=surface.Height;Slots.Add(wave.units[i],new Slot{Goal=goal,BaseGoal=goal,NextAttempt=now});}
      }
      if(state.Navigation==null)state.Navigation=new IncrementalNavigation(wave.terrainForRoutes,wave.settings.Navigation);
      foreach(var unit in state.Members){Slot slot;if(!Slots.TryGetValue(unit,out slot))continue;
       bool inCombat=unit.Outcome!=GroundUnitOutcome.Moving||unit.Vehicle.Health<=0||unit.Vehicle.MobilityDisabled||unit.HoldPosition||unit.Vehicle.Target!=null||GroundApproachRuntime.State(unit).Active;
       if(inCombat){if(slot.Ticket!=null&&!slot.Ticket.Done)state.Scheduler.Cancel(slot.Ticket);slot.Ticket=null;slot.Managed=false;continue;}
       if(slot.Ticket!=null&&(slot.Ticket.Done||slot.Ticket.Cancelled)){if(slot.Ticket.Error!=null){slot.Planned=false;slot.Managed=true;slot.Failures++;slot.NextAttempt=now+Math.Min(30,Math.Pow(2,Math.Min(5,slot.Failures)));var raid=GroundRaidRuntime.State(unit);if(raid!=null)raid.AttackBlocked=true;}slot.Ticket=null;}
      }
      PlanningFrameBudget.Pump(state.Scheduler);
      if(now<state.NextPlan)return;
      foreach(var unit in state.Members){
       if(unit.Outcome!=GroundUnitOutcome.Moving||unit.Vehicle.Health<=0||unit.Vehicle.MobilityDisabled||unit.HoldPosition||unit.Vehicle.Target!=null||GroundApproachRuntime.State(unit).Active)continue;
       Slot slot;if(!Slots.TryGetValue(unit,out slot)||slot.Ticket!=null||(!slot.Managed&&Distance(unit.Vehicle.Mount.HullPosition,wave.objective)>Math.Max(35,wave.settings.ArrivalRadius+unit.Movement.Radius*5)))continue;
       var raid=GroundRaidRuntime.State(unit);bool blocked=raid!=null&&raid.AttackBlocked;
       if(slot.Planned&&!blocked&&now<slot.NextInspect)continue;if(!slot.Planned&&now<slot.NextAttempt)continue;
       state.NextPlan=now+.5;slot.NextInspect=now+2;slot.Ticket=state.Scheduler.Submit(PlanArrival(wave,state,unit,slot));break;
      }
     }
     public const int ReleaseAfterFailures=4;
     static bool ManagedArrival(GroundUnitMotion unit){Slot s;return Slots.TryGetValue(unit,out s)&&s.Managed&&unit.Vehicle.Target==null&&!GroundApproachRuntime.State(unit).Active;}
     static bool PendingArrival(GroundUnitMotion unit){Slot s;return Slots.TryGetValue(unit,out s)&&s.Ticket!=null&&!s.Ticket.Done&&!s.Ticket.Cancelled&&!s.Planned&&s.Managed&&!unit.HoldPosition&&unit.Vehicle.Target==null&&!GroundApproachRuntime.State(unit).Active;}
     static bool ClearOfVehicles(InvasionWaveController wave,GroundUnitMotion unit,Vector3 start,Vector3 end){var delta=end-start;delta.Y=0;foreach(var other in wave.units){if(other==unit||other.Outcome!=GroundUnitOutcome.Moving)continue;var p=other.Vehicle.Mount.HullPosition-start;p.Y=0;float t=delta.LengthSquared()<1e-6f?0:Math.Max(0,Math.Min(1,Vector3.Dot(p,delta)/delta.LengthSquared()));if(Distance(start+delta*t,other.Vehicle.Mount.HullPosition)<unit.Movement.Radius+other.Movement.Radius+wave.settings.SpawnSeparation)return false;}return true;}
     sealed class ArrivalObstacle {public Vector3 Position;public float Radius;}
     sealed class ArrivalTerrain:IGroundTerrain,IIncrementalGroundTerrain {
      readonly IGroundTerrain original;readonly List<ArrivalObstacle> obstacles=new List<ArrivalObstacle>();readonly float separation;public int Revision{get{return original.Revision;}}
      public ArrivalTerrain(InvasionWaveController wave,GroundUnitMotion unit){original=wave.terrainForRoutes;separation=wave.settings.SpawnSeparation;foreach(var other in wave.units)if(other!=unit&&other.Outcome==GroundUnitOutcome.Moving&&(other.HoldPosition||other.Vehicle.MobilityDisabled||Arrived(wave,other)))obstacles.Add(new ArrivalObstacle{Position=other.Vehicle.Mount.HullPosition,Radius=other.Movement.Radius});}
      void Occupancy(Vector3 p,float radius,NavigationSample s){foreach(var other in obstacles)if(Distance(p,other.Position)<radius+other.Radius+separation){var v=s.Value;v.IsBuilding=true;s.Value=v;break;}}
      public bool TrySample(Vector3 p,float radius,out GroundTerrainSample s){var sample=new NavigationSample();sample.Known=original.TrySample(p,radius,out sample.Value);Occupancy(p,radius,sample);s=sample.Value;return sample.Known;}
      public IEnumerator<int> BeginSample(Vector3 p,float radius,NavigationSample sample){var incremental=original as IIncrementalGroundTerrain;if(incremental!=null){using(var w=incremental.BeginSample(p,radius,sample))while(w.MoveNext())yield return 0;}else{sample.Known=original.TrySample(p,radius,out sample.Value);yield return 0;}Occupancy(p,radius,sample);yield return 0;}
     }
     static bool ParkedBlocker(InvasionWaveController wave,GroundUnitMotion unit,out Vector3 blocker){blocker=Vector3.Zero;if(unit.Route==null||unit.Route.Count<2)return false;var start=unit.Vehicle.Mount.HullPosition;var end=unit.Route[Math.Min(unit.Waypoint,unit.Route.Count-1)];var delta=end-start;delta.Y=0;foreach(var other in wave.units){if(other==unit||other.Outcome!=GroundUnitOutcome.Moving||!(other.HoldPosition||other.Vehicle.MobilityDisabled||Arrived(wave,other)))continue;var d=other.Vehicle.Mount.HullPosition-start;d.Y=0;float t=delta.LengthSquared()<1e-6f?0:Math.Max(0,Math.Min(1,Vector3.Dot(d,delta)/delta.LengthSquared()));if(Distance(start+delta*t,other.Vehicle.Mount.HullPosition)<unit.Movement.Radius+other.Movement.Radius+wave.settings.SpawnSeparation+.1){blocker=other.Vehicle.Mount.HullPosition;return true;}}return false;}
     static IEnumerator<int> PlanArrival(InvasionWaveController wave,Session state,GroundUnitMotion unit,Slot slot){
      var raid=GroundRaidRuntime.State(unit);bool blocked=raid!=null&&raid.AttackBlocked;var nav=state.Navigation;
      if(slot.Planned){var sample=new NavigationSample();using(var w=nav.Sample(slot.Goal,unit.Movement.Radius,sample))while(w.MoveNext())yield return 0;Vector3 obstacle;bool parked=ParkedBlocker(wave,unit,out obstacle);if(nav.Passable(sample)&&!blocked&&!parked)yield break;slot.LastBlocked=parked?obstacle:slot.Goal;slot.Planned=false;slot.Managed=true;if(!nav.Passable(sample))slot.Failures++;}
      nav=new IncrementalNavigation(new ArrivalTerrain(wave,unit),wave.settings.Navigation);
      var candidate=slot.BaseGoal;if(slot.Failures>0){var d=slot.BaseGoal-wave.objective;double offset=Math.Min(3,(slot.Failures+1)/2)*(slot.Failures%2==0?1:-1)*Math.PI/12;candidate=wave.objective+new Vector3((float)(d.X*Math.Cos(offset)+d.Z*Math.Sin(offset)),d.Y,(float)(-d.X*Math.Sin(offset)+d.Z*Math.Cos(offset)));}
      var ground=new NavigationSample();using(var w=nav.Sample(candidate,unit.Movement.Radius,ground))while(w.MoveNext())yield return 0;bool separated=nav.Passable(ground);candidate.Y=ground.Value.Height;
      foreach(var other in state.Members){Slot os;if(other==unit||other.Vehicle.Health<=0||!Slots.TryGetValue(other,out os))continue;if(Distance(candidate,os.Goal)<unit.Movement.Radius+other.Movement.Radius+wave.settings.SpawnSeparation+.7)separated=false;yield return 0;}
      var position=unit.Vehicle.Mount.HullPosition;var result=new IncrementalNavigation.Result();
      if(separated){using(var w=nav.Find(position,candidate,unit.Movement.Radius,result,2048))while(w.MoveNext())yield return 0;
       // A lattice may have no safe initial node beside a boundary. Check a bounded,
       // real escape connector before searching again; never teleport or bypass clearance.
       var away=position-(slot.LastBlocked==Vector3.Zero?slot.BaseGoal:slot.LastBlocked);away.Y=0;if(away.LengthSquared()<.001f)away=-Vector3.Transform(Vector3.UnitZ,unit.Vehicle.Mount.HullRotation);away=Vector3.Normalize(away);
       for(int k=0;!result.Success&&k<4;k++){double angle=(k==0?0:k==1?1:k==2?-1:4)*Math.PI/4;var d=new Vector3((float)(away.X*Math.Cos(angle)+away.Z*Math.Sin(angle)),0,(float)(-away.X*Math.Sin(angle)+away.Z*Math.Cos(angle)));var escape=position+d*Math.Max(6,unit.Movement.Radius+1);var sample=new NavigationSample();using(var w=nav.Sample(escape,unit.Movement.Radius,sample))while(w.MoveNext())yield return 0;if(!nav.Passable(sample))continue;escape.Y=sample.Value.Height;if(!ClearOfVehicles(wave,unit,position,escape))continue;var connector=new IncrementalNavigation.SegmentResult();using(var w=nav.Segment(position,escape,unit.Movement.Radius,connector))while(w.MoveNext())yield return 0;if(!connector.Success)continue;var tail=new IncrementalNavigation.Result();using(var w=nav.Find(escape,candidate,unit.Movement.Radius,tail,1024))while(w.MoveNext())yield return 0;if(tail.Success){result=tail;var path=connector.Profile;for(int j=1;j<tail.Route.Count;j++){path.Add(tail.Route[j]);yield return 0;}result.Route=path;}}
      }
      if(result.Success&&Distance(position,unit.Vehicle.Mount.HullPosition)<(slot.Managed?.05:Math.Max(.2,unit.Movement.Speed*.25))&&!GroundRaidRuntime.Retreating(wave)&&unit.Vehicle.Target==null&&!unit.HoldPosition&&!unit.Vehicle.MobilityDisabled){var reduced=new IncrementalNavigation.Result();using(var w=nav.Reduce(result.Route,unit.Movement.Radius,reduced))while(w.MoveNext())yield return 0;reduced.Route[0]=unit.Vehicle.Mount.HullPosition;unit.Route=reduced.Route;unit.Waypoint=1;unit.ShortcutWaypoint=-1;unit.StallSeconds=0;unit.Repaths=0;unit.RecoverySeconds=0;slot.Goal=candidate;slot.Planned=true;slot.Managed=true;slot.Failures=0;slot.NextInspect=wave.simulation.SimulationTime+2;if(raid!=null)raid.AttackBlocked=false;}
      else {slot.Planned=false;slot.Managed=true;slot.Failures++;slot.NextAttempt=wave.simulation.SimulationTime+Math.Min(30,Math.Pow(2,Math.Min(5,slot.Failures)));unit.MotionState="Arrival space blocked; retrying alternatives";if(raid!=null)raid.AttackBlocked=true;
          // Fix53: after repeated failures, hand the vehicle back to ordinary route following so it can drive closer
          // (around parked vehicles) instead of waiting in place forever; arrival planning takes it again near the city.
          if(slot.Failures>=ReleaseAfterFailures)slot.Managed=false;}
     }
    public static bool Advance(InvasionWaveController wave, float dt, bool paused)
    		{
    			GroundRaidSession groundRaidSession = GroundRaidRuntime.Session(wave);
    			if (groundRaidSession == null)
    			{
    				return false;
    			}
    			if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f || dt > 10f)
    			{
    				throw new ArgumentOutOfRangeException("dt");
    			}
    			wave.settings.Validate();
    			if (paused || dt == 0f)
    			{
    				return true;
    			}
    			Prepare(wave);
     double num = dt;
    			while (num > 1E-09)
    			{
    				float num2 = (float)Math.Min(1.0 / 30.0, num);
    				num -= (double)num2;
    				if (wave.State == InvasionWaveState.Cooldown)
    				{
    					wave.CooldownRemaining = Math.Max(0f, wave.CooldownRemaining - num2);
    					if (wave.CooldownRemaining <= 0f)
    					{
    						wave.State = InvasionWaveState.Ready;
    					}
    				}
    				else
    				{
    					if (wave.State != InvasionWaveState.Active)
    					{
    						continue;
    					}
    					wave.waveAge += num2;
    					GroundMotionDriver.Pump(wave);
    					foreach (GroundUnitMotion unit in wave.units)
    					{
    						if (unit.Outcome != GroundUnitOutcome.Moving)
    						{
    							continue;
    						}
    						GroundRaidUnit groundRaidUnit = GroundRaidRuntime.State(unit);
    						if (unit.Vehicle.Health <= 0f || wave.simulation.FindVehicle(unit.Vehicle.Id) == null)
    						{
    							wave.Remove(unit, GroundUnitOutcome.Destroyed);
    						}
    						else if (GroundArtilleryStaging.Contains(unit.Vehicle))
    						{
    							if(groundRaidSession.Retreating)wave.Remove(unit,GroundUnitOutcome.TimedOut);
    							else if(GroundArtilleryCombat.Enabled(wave))GroundArtilleryCombat.Step(wave,unit,num2);
    							else {GroundArtilleryStaging.Hold(unit);unit.Speed=0;}
    						}
    						else if (groundRaidUnit != null && groundRaidSession.Retreating)
    						{
    							InvasionWaveController.GroundRaidDriver.Retreat(wave, groundRaidUnit, num2);
    						}
                            else if (PendingArrival(unit)) {unit.Speed=0;unit.Vehicle.Mount.HullVelocity=Vector3.Zero;unit.StallSeconds=0;unit.MotionState="Planning arrival";}
    						else if (groundRaidUnit != null && groundRaidUnit.AttackBlocked)
    						{
    							unit.MotionState = "Approach blocked; retrying";
    							if (!GroundApproachRuntime.State(unit).Active && !ManagedArrival(unit) && wave.simulation.SimulationTime >= groundRaidUnit.NextRetry && wave.simulation.SimulationTime >= groundRaidSession.NextPlan)
    							{
    								groundRaidUnit.NextRetry = wave.simulation.SimulationTime + 10.0;
    								groundRaidSession.NextPlan = wave.simulation.SimulationTime + 0.5;
    								Vector3 goal = GroundRaidRuntime.Goal(wave.objective, unit);
    								GroundApproachState groundApproachState = GroundApproachRuntime.State(unit);
    								if (groundApproachState.Active)
    								{
    									goal = groundApproachState.Goal;
    								}
    								groundRaidSession.RouteCalls++;
    								// Fix50: queued, bounded search instead of a blocking 2048-node search inside the tick.
    								GroundRaidUnit blockedRaid = groundRaidUnit;
    								GroundMotionDriver.RequestRoute(wave, unit, unit.Vehicle.Mount.HullPosition, goal, null, applied =>
    								{
    									applied.StallSeconds = 0f;
    									applied.Repaths = 0;
    									blockedRaid.AttackBlocked = false;
    								});
    							}
    						}
    						else if (groundRaidUnit != null && !GroundApproachRuntime.State(unit).Active && unit.Vehicle.Target == null && Arrived(wave, unit))
    						{
    							unit.Speed = 0f;
    							unit.Vehicle.Mount.HullVelocity = Vector3.Zero;
    							unit.StallSeconds = 0f;
    							unit.MotionState = "Searching structures";
    						}
    						else
    						{
    							wave.Move(unit, num2);
    						}
    					}
    					GroundArtilleryCombat.StepEscorts(wave,num2);
    					if (wave.ActiveUnitCount == 0)
    					{
    						wave.Finish(cancelled: false);
    					}
    				}
    			}
    			return true;
    		}
    }
    }
}
