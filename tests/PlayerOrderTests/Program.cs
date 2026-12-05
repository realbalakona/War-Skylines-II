using GroundInvasion;
using System.Numerics;
using System.Text.Json;
using System.Security.Cryptography;
using System.Diagnostics;
var results=new List<object>();void Check(bool ok,string name){results.Add(new{name,passed=ok});Console.WriteLine((ok?"PASS ":"FAIL ")+name);}
using(var move=new Scene())
{
 move.Sync();move.State.Begin();move.State.Select(move.Player.Id);
 Check(move.State.Click(new Vector3(30,0,80),false,false)&&move.State.Order(move.Player.Id)?.Destination.HasValue==true,"Open terrain click records a move command");
 move.Run(35);
 Check(Vector3.Distance(move.Player.Mount.HullPosition,new(30,0,80))<.6&&move.State.Order(move.Player.Id)==null&&!move.Player.Trigger,"Move command reaches the destination and completes without firing");
}
using(var blocked=new Scene())
{
 blocked.Terrain.Water=true;blocked.Sync();blocked.State.Begin();blocked.State.Select(blocked.Player.Id);
 blocked.State.Click(new Vector3(30,0,80),false,false);blocked.Run(8);
 Check(blocked.Player.Mount.HullPosition==Vector3.Zero&&blocked.Controller.Status(blocked.Player.Id).Contains("blocked"),"Move order reports unsafe destination and does not enter water");
}
using(var battery=new Scene(kind:6))
{
 GroundArtilleryWeapons.Initialize(battery.Enemy,"2S19MstaS");
 GroundArtilleryStaging.Mark(battery.Enemy,"howitzer");
 battery.Inputs[0].Name="Artillery formation";battery.Inputs[0].MinimumRadius=260;
 using var controller=new GroundPlayerAttackController(battery.Terrain,new(),battery.Sim,null,
  (unit,origin,target,point)=>battery.Sim.ClearLine(origin,point,unit.Id,target.Id));
 battery.Order();
 for(int i=0;i<2000;i++)
 {
  PlanningFrameBudget.Begin(10000+i);battery.Sync();
  controller.Update(battery.State,battery.Players,battery.Wave.Units,i*.05,.05f);
  battery.Sim.Advance(.05f);
 }
 Check(battery.Player.Mount.HullPosition.Z>8&&battery.View.Shots.Any(x=>x!=null&&x.Kind==GroundWeaponKind.TankShell),
    "Ordered player tank advances and fires at a staged howitzer through target-aware collision");
}
using(var s=new Scene())
{
 s.Run(2);Check(s.Player.Mount.HullPosition==Vector3.Zero&&s.Controller.RouteRequests==0,"No order causes no route requests or autonomous city movement");
 s.Order();s.Run(3);Check(s.Controller.Target(s.Player.Id)==s.Enemy.Id,"Order selects a surviving enemy belonging to its formation");Check(s.Controller.RouteRequests>0,"Out-of-range enemy requests a safe firing route");
 Check(s.Terrain.Ignored.All(x=>x==s.Player.Id)&&GroundPlayerNavigationScope.IgnoredVehicle==0,"Only current friendly excluded during each navigation primitive and scope restored");
 var p=s.Player.Mount.HullPosition;s.Run(15);Check(s.Player.Mount.HullPosition.Z>p.Z+5,"Friendly armor makes measured progress along its safe route");Check(!s.Wave.Units.Any(u=>u.Vehicle==s.Player)&&s.Player.Team==GroundTeam.Defender,"Friendly movement does not join enemy wave or change team");
 Check(s.Player.Mount.HullPosition.Z<s.Enemy.Mount.HullPosition.Z-10,"Firing approach does not drive into target hull");Check(s.Controller.RoadCopies==1,"Compatible friendly approach uses one reusable road snapshot");
 int old=s.Controller.Target(s.Player.Id);s.Enemy.Mount.HullPosition+=new Vector3(0,0,-2);s.Run(.5);Check(s.Controller.Target(s.Player.Id)==old,"Small target movement retains the current target");
 s.State.Cancel();s.Run(.2);p=s.Player.Mount.HullPosition;s.Run(3);Check(s.Player.Mount.HullPosition==p&&!s.Player.Trigger&&s.Player.Target==null,"Cancelling order stops movement, targeting and pending navigation");
 Check(s.Sim.FindVehicle(s.Player.Id)==s.Player,"Cancellation never despawns a friendly vehicle");
}
using(var s=new Scene())
{
 s.Order();s.Run(.1);s.State.Exit();s.Run(12);Check(s.Player.Mount.HullPosition.Z>5,"Exiting selection retains and executes the issued order");
 var p=s.Player.Mount.HullPosition;int requests=s.Controller.RouteRequests;s.Step(true);Check(s.Player.Mount.HullPosition==p&&s.Controller.RouteRequests==requests,"Pause performs no movement or planning work");
 s.State.Begin();s.State.Select(s.Player.Id);s.State.Cancel();s.Step(true);s.Run(.2);Check(!s.Player.Trigger&&s.Player.Mount.HullVelocity==Vector3.Zero,"Order cancelled while paused is stopped before resumed combat");
}
using(var s=new Scene())
{
 s.Order();PlanningFrameBudget.Begin(999001);PlanningFrameBudget.Charge(Stopwatch.Frequency);
 s.UpdateOnly();Check(s.Controller.RouteRequests==0&&s.Terrain.Calls==0,"Exhausted shared frame budget defers friendly route primitives");
 s.Run(.5);Check(s.Controller.RouteRequests>0,"Deferred friendly planning resumes on following budgeted frames");
}
using(var s=new Scene())
{
 s.Terrain.Water=true;s.Order();s.Run(8);Check(s.Player.Mount.HullPosition==Vector3.Zero,"Water rejection cannot be bypassed by a player order");Check(s.Controller.Status(s.Player.Id).Contains("unreachable",StringComparison.OrdinalIgnoreCase)||s.Controller.Status(s.Player.Id).Contains("safe",StringComparison.OrdinalIgnoreCase),"Failed approach reports unreachable or safe-route status");
 int calls=s.Terrain.Calls;s.Run(2);Check(s.Terrain.Calls==calls,"Unreachable member uses retry backoff rather than repeating failed work each frame");
}
using(var s=new Scene())
{
 s.Terrain.Steep=true;s.Order();s.Run(5);Check(s.Player.Mount.HullPosition==Vector3.Zero,"Unsafe slope remains blocked for friendly movement");
}
using(var s=new Scene())
{
 s.Terrain.Building=true;s.Order();s.Run(5);Check(s.Player.Mount.HullPosition==Vector3.Zero,"Building footprints remain blocked for friendly movement");
}
using(var s=new Scene())
{
 s.Order();s.Run(3);s.Terrain.BlockAfter=5;s.Terrain.Version++;var p=s.Player.Mount.HullPosition;s.Run(4);Check(s.Player.Mount.HullPosition.Z<=p.Z+4.01f,"Changed world invalidates movement permits before unsafe advance");
 Check(!s.Player.Trigger,"Blocked approach cannot fire at an out-of-range target");
}
using(var s=new Scene())
{
 s.Order();s.Run(2);s.Player.RestoreCondition(100,true);var p=s.Player.Mount.HullPosition;s.Run(5);Check(s.Player.Mount.HullPosition==p&&s.Controller.Status(s.Player.Id).Contains("Immobilized"),"Mobility damage halts approach without removing the unit");
}
using(var s=new Scene(2))
{
 s.Order();s.Run(1);var first=s.Controller.Target(s.Player.Id);s.Wave.Units.First(u=>u.Vehicle.Id==first).Vehicle.RestoreCondition(0,false);s.Run(.5);Check(s.Controller.Target(s.Player.Id)!=first&&s.Controller.Target(s.Player.Id)>0,"Destroyed member retargets another surviving member in the same formation");
 var current=s.Controller.Target(s.Player.Id);s.Wave.Units.First(u=>u.Vehicle.Id==current).Vehicle.Mount.HullPosition+=new Vector3(0,0,80);s.Run(2);Check(s.Controller.Target(s.Player.Id)==current,"Moving formation updates approach without unnecessary target switching");
 foreach(var u in s.Wave.Units)u.Vehicle.RestoreCondition(0,false);s.Run(.2);Check(s.State.Order(s.Player.Id)==null&&s.Player.Mount.HullVelocity==Vector3.Zero&&!s.Player.Trigger,"Destroyed formation completes order and clears all movement/fire intent");Check(s.State.Message.Contains("complete",StringComparison.OrdinalIgnoreCase),"Formation completion is reported clearly");
}
using(var s=new Scene())
{
 s.Order();s.Run(.1);s.Player.RestoreCondition(0,false);s.Run(.1);Check(s.State.Order(s.Player.Id)==null&&s.Controller.Pending==0,"Destroyed friendly loses order and releases queued work");
}
using(var s=new Scene())
{
 s.Order();s.Run(.1);s.State.Reset();s.Run(.1);Check(s.Controller.Pending==0&&s.Player.Mount.HullVelocity==Vector3.Zero,"City/reset clears controller work and movement");
}
using(var s=new Scene())
{
 s.Order();s.Run(2);s.Controller.Dispose();Check(s.Player.Mount.HullVelocity==Vector3.Zero&&!s.Player.Trigger&&s.Player.Target==null,"Disposal stops friendly state and disposes all jobs");Check(GroundPlayerNavigationScope.IgnoredVehicle==0,"Navigation exclusion cannot leak after controller disposal");
}
using(var s=new Scene())
{
 s.Order();s.Run(2);var other=new GroundFormationInput{Token=new object(),Name="Other"};other.Members.Add(new GroundCommandUnit{Id=s.Enemy.Id,Position=s.Enemy.Mount.HullPosition,Radius=5});s.Inputs.Add(other);s.Sync();var next=s.State.Formations.Last().Id;s.State.Record(next);s.Run(.2);Check(s.State.Order(s.Player.Id)?.FormationId==next&&s.Controller.Target(s.Player.Id)==s.Enemy.Id,"Replaced order cancels old jobs and binds the new formation identity");
}
foreach(int kind in new[]{4,5,6})
using(var s=new Scene(kind:kind))
{
 GroundTactics.SmokeEnabled=false;s.Enemy.Mount.HullPosition=new(0,0,kind==5?390:150);s.Order();s.Run(15,true);GroundTactics.SmokeEnabled=true;
 var shots=s.View.Shots.Where(x=>x!=null).ToArray();Check(shots.Length>0,"Ordered configured unit actually fires in simulation #"+kind);
 Check(kind==4?shots.All(x=>x.Kind==GroundWeaponKind.Autocannon30):kind==5?shots.Any(x=>x.Kind==GroundWeaponKind.GuidedMissile)&&shots.All(x=>x.Kind==GroundWeaponKind.GuidedMissile||x.Kind==GroundWeaponKind.TankShell):shots.All(x=>x.Kind==GroundWeaponKind.TankShell),"Ordered unit retains configured ammunition types #"+kind);
 Check(s.View.Impacts.Any(x=>x.Hit.EntityId==s.Enemy.Id)&&s.Enemy.Health<100,"Ordered fire reaches intended enemy and existing armor damage path #"+kind);
 Check(s.Player.Mount.HullPosition==Vector3.Zero,"In-range ordered unit holds its firing position #"+kind);
}
using(var s=new Scene(kind:5))
{
 s.Enemy.Mount.HullPosition=new(0,0,600);s.Order();s.Run(1);int before=s.Controller.RouteRequests;var rack=GroundWeaponRuntime.State(s.Player).Rack;while(rack.TryConsume(out _)){};s.Run(1);Check(s.Controller.RouteRequests>before||s.Player.Mount.HullPosition.Z>0,"Guided ammunition depletion updates usable approach range");
}
using(var s=new Scene())
{
 s.Enemy.Team=GroundTeam.Defender;s.Order();s.Run(2);Check(s.Controller.Target(s.Player.Id)==0&&s.Player.Target==null&&!s.Player.Trigger,"Same-team member cannot be targeted through a formation ID");
}
using(var s=new Scene())
{
 s.Terrain.Throw=true;s.Order();s.Run(2);Check(s.Controller.Status(s.Player.Id).Contains("error",StringComparison.OrdinalIgnoreCase)&&GroundPlayerNavigationScope.IgnoredVehicle==0,"Sampler exception is isolated to the request and restores self-exclusion");
}
using(var s=new Scene())
{
 s.Terrain.BlockSight=true;s.Enemy.Mount.HullPosition=new(0,0,150);s.Order();s.Run(3,true);Check(!s.Player.Trigger&&s.View.Shots.Count==0,"Opaque obstacle prevents ordered fire even inside range");
}
using(var s=new Scene())
{
 s.Order();s.Run(1);var p=s.Player.Mount.HullPosition;var ally=new GroundVehicle(701,new(){HullRotation=Quaternion.Identity,HullPosition=p+new Vector3(0,0,9)},new(),ArmorClass.Light){Team=GroundTeam.Defender};ally.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1,1,3)});GroundPlayerArmorCatalog.Configure(ally,"BTR82A");s.Sim.AddVehicle(ally);s.Players.Add(new(){Vehicle=ally,Movement=new(){Radius=4.58f}});s.Run(5);Check(s.Player.Mount.HullPosition.Z<ally.Mount.HullPosition.Z-8,"Friendly hull clearance prevents driving through another placed unit");
}
using(var s=new Scene())
{
 s.Order();s.Run(2);int requests=s.Controller.RouteRequests;var p=s.Player.Mount.HullPosition;s.Terrain.Version++;s.Run(2);Check(s.Player.Mount.HullPosition.Z>p.Z&&s.Controller.RouteRequests==requests,"Harmless world revision revalidates short corridor and reuses the existing route");
}
using(var s=new Scene())
{
 s.Order();s.Run(.1);s.Sim.RemoveVehicle(s.Player.Id);s.Run(.1);Check(s.Controller.Pending==0&&!s.Player.Trigger,"Removed native vehicle cannot retain a pending command job");
}
using(var s=new Scene())
{
 s.Order();s.Run(2);s.State.Begin();s.State.Select(s.Player.Id);s.State.Record(s.State.Formations.First().Id);int requests=s.Controller.RouteRequests;s.Run(1);Check(s.Controller.RouteRequests==requests,"Repeated identical order reuses approach instead of restarting planning");
}
using(var s=new Scene())
{
 s.Terrain.Throw=true;GroundPlayerNavigationScope.IgnoredVehicle=12345;s.Order();s.Run(1);Check(GroundPlayerNavigationScope.IgnoredVehicle==12345,"Exception restores a pre-existing navigation exclusion scope");GroundPlayerNavigationScope.IgnoredVehicle=0;
}
using(var s=new Scene())
{
 var ally=new GroundVehicle(701,new(){HullRotation=Quaternion.Identity,HullPosition=new(20,0,0),TurretPivotOffset=Vector3.UnitY,GunPivotOffset=new(0,.5f,0),MuzzleOffset=new(0,0,1)},new(),ArmorClass.Light){Team=GroundTeam.Defender};ally.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1,1,3)});GroundPlayerArmorCatalog.Configure(ally,"BTR82A");s.Sim.AddVehicle(ally);s.Players.Add(new(){Vehicle=ally,Movement=new(){Radius=4.58f,Speed=12,Acceleration=5,TurnRateDegrees=90}});s.Order();s.State.Select(701);s.State.Record(s.State.Formations.First().Id);double min=double.MaxValue;for(int i=0;i<500;i++){s.Step();min=Math.Min(min,Vector3.Distance(s.Player.Mount.HullPosition,ally.Mount.HullPosition));}
 Check(s.Player.Mount.HullPosition.Z>5&&ally.Mount.HullPosition.Z>5,"Multiple ordered friendlies share planner and both make progress");Check(min>=4.58*2+.99,"Swept separation protects simultaneous friendly approaches");
}
using(var s=new Scene())
{
 s.Order();s.Run(2);s.Enemy.Mount.HullPosition=new(0,0,100);s.Run(1,true);Check(s.Player.Trigger||s.View.Shots.Count>0,"Target moving into range stops approach and enables configured combat");Check(s.Player.Mount.HullVelocity==Vector3.Zero,"Unit stops translating while engaging ordered target");
}
File.WriteAllText("player-order-results.json",JsonSerializer.Serialize(new{sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(GroundPlayerAttackController).Assembly.Location))),checks=results.Count,allPassed=results.All(x=>(bool)x.GetType().GetProperty("passed")!.GetValue(x)!),results},new JsonSerializerOptions{WriteIndented=true}));return results.All(x=>(bool)x.GetType().GetProperty("passed")!.GetValue(x)!)?0:1;

sealed class Scene:IDisposable
{
 public readonly Terrain Terrain=new();public readonly View View=new();public readonly GroundSimulation Sim;public readonly GroundVehicle Player;public readonly InvasionWaveController Wave;public readonly GroundPlayerAttackController Controller;public readonly GroundCommandState State=new();public readonly List<GroundFormationInput> Inputs=new();public readonly List<GroundPlayerAttackUnit> Players=new();public GroundVehicle Enemy=>Wave.Units[0].Vehicle;double now;static int frame;
 public Scene(int count=1,int kind=4)
 {
  Sim=new(new SimpleCollisionWorld{GroundHeight=0},View);var e=GroundPlayerArmorCatalog.Get(kind);Player=new GroundVehicle(700,new(){HullRotation=Quaternion.Identity,TurretPivotOffset=Vector3.UnitY,GunPivotOffset=new(0,.5f,0),MuzzleOffset=new(0,0,1)},new(),e.Armor){Team=GroundTeam.Defender};Player.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1,1,3)});GroundPlayerArmorCatalog.Configure(Player,e.Model);Sim.AddVehicle(Player);Players.Add(new(){Vehicle=Player,Movement=new(){Radius=e.Radius,Speed=12,TurnRateDegrees=90,Acceleration=5}});
  Wave=new(Sim,new Terrain(),(id,armor)=>{var v=new GroundVehicle(id,new(){HullRotation=Quaternion.Identity},new(),armor){Team=GroundTeam.Invader};v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1,1,3)});GroundArmorRuntime.Register(v,kind==4?"BTR82A":"M1A2Abrams");return v;},new(){HeavyCount=kind==4?0:count,LightCount=kind==4?count:0,WaveTimeoutSeconds=3600});if(!Wave.TryStartWave(new(0,0,GroundWeaponRuntime.CompatibleRange(Player.Definition.Projectile,Player)+100),new(0,0,1500)))throw new Exception("fixture failed");Inputs.Add(new(){Token=Wave.Units[0].Vehicle,Name="Enemy formation"});
  Controller=new(Terrain,new(),Sim,Copy,(v,o,t,p)=>!Terrain.BlockSight, v=>.4f);
 }
 static IEnumerator<int> Copy(object r){yield return 0;}
 public void Sync(){var g=Inputs[0];g.Members.Clear();foreach(var u in Wave.Units)if(u.Vehicle.Health>0)g.Members.Add(new(){Id=u.Vehicle.Id,Position=u.Vehicle.Mount.HullPosition,Radius=5});State.Sync(Players.Where(p=>p.Vehicle.Health>0).Select(p=>new GroundCommandUnit{Id=p.Vehicle.Id,Position=p.Vehicle.Mount.HullPosition,Name="Player",Radius=p.Movement.Radius}).ToArray(),Inputs);}
 public void Order(){Sync();State.Begin();State.Select(Player.Id);var id=State.Formations.FirstOrDefault()?.Id;if(id!=null)State.Record(id.Value);}
 public void Step(bool paused=false,bool combat=false){PlanningFrameBudget.Begin(Interlocked.Increment(ref frame));Sync();Controller.Update(State,Players,Wave.Units,now,.05f,paused);if(!paused){if(combat)Sim.Advance(.05f);now+=.05;}}
 public void UpdateOnly(){Sync();Controller.Update(State,Players,Wave.Units,now,.05f);}
 public void Run(double seconds,bool combat=false){for(int i=0;i<(int)Math.Ceiling(seconds/.05);i++)Step(combat:combat);}
 public void Dispose(){Controller.Dispose();}
}
sealed class Terrain:IGroundTerrain,IIncrementalGroundTerrain,IGroundTravelCostBounds
{
 public int Version,Calls;public bool Water,Steep,Building,BlockSight,Throw;public float BlockAfter=float.PositiveInfinity;public List<int> Ignored=new();public int Revision=>Version;public double MinimumTravelMultiplier()=>2.5;
 public bool TrySample(Vector3 p,float r,out GroundTerrainSample sample){Calls++;Ignored.Add(GroundPlayerNavigationScope.IgnoredVehicle);if(Throw)throw new Exception("sampler fixture");sample=new(){Height=0,IsWater=Water||p.Z>BlockAfter,IsBuilding=Building,SlopeDegrees=Steep?40:0};return true;}
 public IEnumerator<int> BeginSample(Vector3 p,float radius,NavigationSample result){result.Known=TrySample(p,radius,out var v);result.Value=v;yield return 0;}
}
sealed class View:IGroundPresentation
{public readonly List<GroundShotRecord> Shots=new();public readonly List<ImpactEvent> Impacts=new();public void Fired(ShotEvent s){Shots.Add(GroundWeaponRuntime.Shot(s));}public void VehiclePose(int id,WeaponFrame f){}public void ProjectileMoved(ProjectileSnapshot p){}public void ProjectileRemoved(int id){}public void Impacted(ImpactEvent e){Impacts.Add(e);}}
