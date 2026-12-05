using GroundInvasion;
using System.Numerics;
using System.Text.Json;
using System.Security.Cryptography;
// Fix54 offline checks: direct driving, drawn routes, obstacle stops, battalion selection and group orders.
var results=new List<object>();void Check(bool ok,string name){results.Add(new{name,passed=ok});Console.WriteLine((ok?"PASS ":"FAIL ")+name);}

using(var s=new Scene())
{
 s.Select(s.Players[0].Vehicle.Id);s.State.Click(new(0,0,300),false,false);
 s.Step();Check(s.Players[0].Vehicle.Mount.HullPosition.Z>0,"Move order starts driving on the first frame (no route planning)");
 double t=s.RunUntil(()=>s.State.Order(s.Players[0].Vehicle.Id)==null,60);
 Check(t<30&&Vector3.Distance(s.Players[0].Vehicle.Mount.HullPosition,new(0,0,300))<2,"300 m move completes in under 30 s (took "+t.ToString("0.0")+" s)");
 Check(s.Controller.RouteRequests==0,"No route searches are made");
}
using(var s=new Scene())
{
 // A 30 m wide building straight ahead: the tank steers around it.
 s.Terrain.Buildings.Add((new(-15,60),new(15,80)));
 s.Select(s.Players[0].Vehicle.Id);s.State.Click(new(0,0,200),false,false);
 bool inside=false;double t=s.RunUntil(()=>{inside|=s.Terrain.InBuilding(s.Players[0].Vehicle.Mount.HullPosition);return s.State.Order(s.Players[0].Vehicle.Id)==null;},90);
 Check(t<90&&!inside,"Tank drives around a building in its path and arrives ("+t.ToString("0.0")+" s, "+s.Controller.Detours+" detour steps)");
}
using(var s=new Scene())
{
 // A river across the whole map: the tank stops at the bank and says why.
 s.Terrain.Water.Add((new(-5000,100),new(5000,140)));
 s.Select(s.Players[0].Vehicle.Id);s.State.Click(new(0,0,300),false,false);for(int k=0;k<40;k++){s.Run(1);if(Environment.GetEnvironmentVariable("DBG")=="1")Console.WriteLine("  t="+k+" "+s.Players[0].Vehicle.Mount.HullPosition+" "+s.Controller.Status(s.Players[0].Vehicle.Id));}
 var p=s.Players[0].Vehicle.Mount.HullPosition;
 Check(p.Z<100&&p.Z>70,"Tank drives up to the water and stops at the bank (z="+p.Z.ToString("0.0")+")");
 Check(s.Controller.Status(s.Players[0].Vehicle.Id).Contains("water"),"Blocked unit reports water: "+s.Controller.Status(s.Players[0].Vehicle.Id));
}
using(var s=new Scene())
{
 // A wall of buildings across the map with one gap: a drawn route through the gap gets the tank across.
 s.Terrain.Buildings.Add((new(-5000,100),new(-20,120)));s.Terrain.Buildings.Add((new(20,100),new(5000,120)));
 s.Select(s.Players[0].Vehicle.Id);
 s.State.Click(new(150,0,90),false,false,false,true);s.State.Click(new(0,0,90),false,false,false,true);s.State.Click(new(0,0,130),false,false,false,true);
 Check(s.State.PendingRoute.Count==3&&s.State.Order(s.Players[0].Vehicle.Id)==null,"Ctrl+click adds route points without issuing the order");
 s.State.Click(new(0,0,250),false,false);
 Check(s.State.Order(s.Players[0].Vehicle.Id)?.Waypoints?.Count==3&&s.State.PendingRoute.Count==0,"Destination click issues the order through the drawn route");
 double closest=double.MaxValue;bool inside=false;
 double t=s.RunUntil(()=>{var q=s.Players[0].Vehicle.Mount.HullPosition;closest=Math.Min(closest,Vector3.Distance(q,new(150,0,90)));inside|=s.Terrain.InBuilding(q);return s.State.Order(s.Players[0].Vehicle.Id)==null;},120);
 Check(closest<=GroundDirectDriveController.WaypointPassRadius+.5&&t<120&&!inside,"Unit follows the drawn route through the gap and arrives ("+t.ToString("0.0")+" s)");
}
using(var s=new Scene(players:5))
{
 foreach(var p in s.Players)s.Groups[p.Vehicle.Id]=1;
 s.Sync();s.State.Begin();s.State.Select(s.Players[2].Vehicle.Id);
 Check(s.State.SelectedIds.Count==5,"Clicking one vehicle selects its whole battalion");
 s.State.Click(new(0,0,250),false,false);
 var goals=s.Players.Select(p=>s.State.Order(p.Vehicle.Id)!.Destination!.Value).ToArray();double minGoal=double.MaxValue;for(int i=0;i<5;i++)for(int j=i+1;j<5;j++)minGoal=Math.Min(minGoal,Vector3.Distance(goals[i],goals[j]));
 Check(minGoal>=GroundCommandState.FormationSpacing-.01,"Group move gives each vehicle its own formation slot");
 double minGap=double.MaxValue;double t=s.RunUntil(()=>{for(int i=0;i<5;i++)for(int j=i+1;j<5;j++)minGap=Math.Min(minGap,Vector3.Distance(s.Players[i].Vehicle.Mount.HullPosition,s.Players[j].Vehicle.Mount.HullPosition));return s.Players.All(p=>s.State.Order(p.Vehicle.Id)==null);},90);
 Check(t<90,"Whole battalion completes the move ("+t.ToString("0.0")+" s)");if(t>=90)foreach(var p in s.Players)Console.WriteLine("  "+p.Vehicle.Id+" "+p.Vehicle.Mount.HullPosition+" -> "+s.State.Order(p.Vehicle.Id)?.Destination+" : "+s.Controller.Status(p.Vehicle.Id));
 Check(minGap>=4.4*2,"Battalion vehicles never overlap while driving together (closest "+minGap.ToString("0.0")+" m)");
}
using(var s=new Scene(players:4))
{
 s.Groups[s.Players[0].Vehicle.Id]=1;s.Groups[s.Players[1].Vehicle.Id]=1;s.Groups[s.Players[2].Vehicle.Id]=2;s.Groups[s.Players[3].Vehicle.Id]=2;
 s.Sync();s.State.Begin();s.State.Select(s.Players[0].Vehicle.Id);
 s.State.Click(s.Players[2].Vehicle.Mount.HullPosition,false,false,true,false);
 Check(s.State.SelectedIds.Count==4,"Shift+click adds a second battalion to the selection");
 s.State.Click(s.Players[2].Vehicle.Mount.HullPosition,false,false,true,false);
 Check(s.State.SelectedIds.Count==2&&!s.State.SelectedIds.Contains(s.Players[3].Vehicle.Id),"Shift+click on a selected battalion removes it");
 Check(s.State.SelectAll()&&s.State.SelectedIds.Count==4,"Select all selects every armored unit");
 s.State.Click(new(0,0,200),false,false);s.Run(1);Check(s.State.Cancel()&&s.Players.All(p=>s.State.Order(p.Vehicle.Id)==null),"Cancel stops the whole selection");
 var before=s.Players.Select(p=>p.Vehicle.Mount.HullPosition).ToArray();s.Run(1);Check(s.Players.Select(p=>p.Vehicle.Mount.HullPosition).SequenceEqual(before),"Cancelled vehicles stop moving");
}
using(var s=new Scene(players:2,enemyAt:600))
{
 foreach(var p in s.Players)s.Groups[p.Vehicle.Id]=1;
 s.Sync();s.State.Begin();s.State.Select(s.Players[0].Vehicle.Id);s.State.Record(s.State.Formations.First().Id);
 Check(s.Players.All(p=>s.State.Order(p.Vehicle.Id)!=null),"Attack order goes to every selected vehicle");
 s.Step(true);Check(s.Players.All(p=>p.Vehicle.Mount.HullPosition.Z>0),"Attack order starts driving at the enemy on the first frame");
 double t=s.RunUntil(()=>s.View.Shots.Count>0,90,true);
 Check(t<60,"Ordered armor reaches firing range and shoots within a minute ("+t.ToString("0.0")+" s)");
 Check(s.Players.All(p=>Vector3.Distance(p.Vehicle.Mount.HullPosition,s.Enemy.Mount.HullPosition)>15),"Attackers stop short of the enemy hull");
}
using(var s=new Scene(enemyAt:400))
{
 s.Terrain.BlockSight=true;s.Sync();s.State.Begin();s.State.Select(s.Players[0].Vehicle.Id);s.State.Record(s.State.Formations.First().Id);s.Run(60,true);
 Check(s.View.Shots.Count==0&&s.Controller.Status(s.Players[0].Vehicle.Id).Length>0,"No line of fire means no firing ("+s.Controller.Status(s.Players[0].Vehicle.Id)+")");
 Check(Vector3.Distance(s.Players[0].Vehicle.Mount.HullPosition,s.Enemy.Mount.HullPosition)>15,"Unit without a clear shot does not ram the enemy");
}
using(var s=new Scene())
{
 s.Players[0].Vehicle.RestoreCondition(100,true);s.Select(s.Players[0].Vehicle.Id);s.State.Click(new(0,0,200),false,false);s.Run(2);
 Check(s.Players[0].Vehicle.Mount.HullPosition==Vector3.Zero&&s.Controller.Status(s.Players[0].Vehicle.Id).Contains("Immobilized"),"Immobilized vehicle does not move");
}
using(var s=new Scene())
{
 s.Terrain.Edge=150;s.Select(s.Players[0].Vehicle.Id);s.State.Click(new(0,0,300),false,false);s.Run(40);
 Check(s.Players[0].Vehicle.Mount.HullPosition.Z<150&&s.Controller.Status(s.Players[0].Vehicle.Id).Contains("map edge"),"Unit stops at the map edge");
}
using(var s=new Scene(players:5))
{
 s.Sync();s.State.Begin();s.State.SelectAll();s.State.Click(new(0,0,400),false,false);
 int before=s.Terrain.Calls;s.Run(10);double perUnitFrame=(s.Terrain.Calls-before)/(5.0*200);
 Check(perUnitFrame<=6,"Terrain look-ahead costs "+perUnitFrame.ToString("0.0")+" samples per vehicle per frame (budget 6)");
}
// Fix55b: in the game every placed vehicle is also a ground "defense"; a battalion must not see itself or its mates as buildings.
using(var s=new Scene(5))
{
 for(int i=0;i<5;i++)s.Players[i].Vehicle.Mount.HullPosition=new((i%3-1)*9,0,i<3?0:-14);
 foreach(var p in s.Players)s.Terrain.Defenses.Add(p.Vehicle);
 s.Sync();s.State.Begin();foreach(var p in s.Players)s.State.Select(p.Vehicle.Id,true);s.State.Click(new(0,0,250),false,false);
 var t=s.RunUntil(()=>s.Players.All(p=>s.State.Order(p.Vehicle.Id)==null),60);
 Check(s.Players.All(p=>p.Vehicle.Mount.HullPosition.Z>200),"A packed 5-vehicle battalion drives off together; its own hulls are not buildings ("+t.ToString("0.0")+" s)");
}
using(var s=new Scene(1))
{
 var post=new GroundVehicle(990,new(){HullRotation=Quaternion.Identity,HullPosition=new(0,0,60)},new(),ArmorClass.Light){Team=GroundTeam.Defender};
 post.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(2,1.5f,4)});
 s.Terrain.Defenses.Add(post);s.Terrain.Defenses.Add(s.Players[0].Vehicle);
 s.Select(700);s.State.Click(new(0,0,150),false,false);
 bool hit=false;var t=s.RunUntil(()=>{if(Vector2.Distance(new(s.Players[0].Vehicle.Mount.HullPosition.X,s.Players[0].Vehicle.Mount.HullPosition.Z),new(0,60))<4)hit=true;return s.State.Order(700)==null;},90);
 Check(!hit&&Vector3.Distance(s.Players[0].Vehicle.Mount.HullPosition,new(0,0,150))<3,"A stationary defense in the way is still driven around ("+t.ToString("0.0")+" s)");
}
// Fix59: a battalion in contact does not sit in the straight line it arrived in: tanks form a staggered line
// 50 m apart, carriers pull back behind them, and vehicles move to an alternate spot after firing.
using(var s=new Scene(players:5,enemyAt:800))
{
 s.Enemy.Hitboxes.Clear(); // a target that cannot be hit: the fight lasts the whole test
 foreach(var p in s.Players)s.Groups[p.Vehicle.Id]=1;
 s.Sync();s.State.Begin();s.State.Select(s.Players[0].Vehicle.Id);s.State.Record(s.State.Formations.First().Id);
 var avg=new Dictionary<int,Vector3>();bool scoot=false;int shots0=s.View.Shots.Count;var seen=new HashSet<string>();
 Console.WriteLine("  ranges: "+string.Join(",",s.Players.Select(p=>GroundWeaponRuntime.CompatibleRange(p.Vehicle.Definition.Projectile,p.Vehicle).ToString("0"))));
 for(int i=0;i<150;i++){foreach(var p in s.Players){var w=GroundWeaponRuntime.State(p.Vehicle);if(w?.Rack!=null&&w.Rack.Reserve>=0&&w.Rack.Reserve<4)w.Rack.Resupply(4);} // resupplied: the carriers keep their missiles
 for(int j=0;j<60;j++){foreach(var w in s.Wave.Units)if(w.Vehicle.Health>0)w.Vehicle.RestoreCondition(100,false);s.Step(true);}foreach(var p in s.Players){var st=s.Controller.Status(p.Vehicle.Id);seen.Add(st);if(st.Contains("alternate"))scoot=true;if(i>=110)avg[p.Vehicle.Id]=avg.GetValueOrDefault(p.Vehicle.Id)+p.Vehicle.Mount.HullPosition/40f;}}
 var enemy=s.Enemy.Mount.HullPosition;var centre=s.Players.Aggregate(Vector3.Zero,(a,p)=>a+p.Vehicle.Mount.HullPosition)/s.Players.Count;
 var f=enemy-centre;f.Y=0;f=Vector3.Normalize(f);var r=new Vector3(f.Z,0,-f.X);
 // Average positions over the last 40 s (a vehicle spends part of its time on its alternate spot).
 var tanks=s.Players.Where(p=>p.Vehicle.Armor==ArmorClass.Heavy).Select(p=>avg[p.Vehicle.Id]).OrderBy(x=>Vector3.Dot(x,r)).ToList();
 var carriers=s.Players.Where(p=>p.Vehicle.Armor!=ArmorClass.Heavy).Select(p=>avg[p.Vehicle.Id]).ToList();var line=enemy-tanks.Aggregate(Vector3.Zero,(a,x)=>a+x)/tanks.Count;line.Y=0;
 float minGap=float.MaxValue,minStagger=float.MaxValue;for(int i=1;i<tanks.Count;i++){minGap=Math.Min(minGap,Vector3.Dot(tanks[i]-tanks[i-1],r));minStagger=Math.Min(minStagger,Math.Abs(Vector3.Dot(tanks[i]-tanks[i-1],f)));}
 float tankDepth=tanks.Average(x=>Vector3.Dot(x,f)),carrierDepth=carriers.Average(x=>Vector3.Dot(x,f));
 Console.WriteLine("  battle line: tank gap "+minGap.ToString("0")+" m, stagger "+minStagger.ToString("0")+" m, carriers "+(tankDepth-carrierDepth).ToString("0")+" m behind; statuses: "+string.Join(" / ",seen));
 Check(line.Length()>=300,"The line holds at a distance instead of creeping up on the enemy ("+line.Length().ToString("0")+" m)");
 Check(minGap>=30,"Tanks in contact spread out ("+minGap.ToString("0")+" m apart at the closest)");
 Check(minStagger>=8,"Tanks in contact stagger their line ("+minStagger.ToString("0")+" m front-to-back between neighbours)");
 Check(tankDepth-carrierDepth>=15,"Carriers pull back behind the tanks ("+(tankDepth-carrierDepth).ToString("0")+" m)");
 Check(scoot,"Vehicles shoot and scoot to an alternate position");
 Check(s.View.Shots.Count-shots0>=6,"The battalion keeps firing while it repositions ("+(s.View.Shots.Count-shots0)+" shots)");
}
File.WriteAllText("direct-drive-results.json",JsonSerializer.Serialize(new{sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(GroundDirectDriveController).Assembly.Location))),checks=results.Count,allPassed=results.All(x=>(bool)x.GetType().GetProperty("passed")!.GetValue(x)!),results},new JsonSerializerOptions{WriteIndented=true}));
return results.All(x=>(bool)x.GetType().GetProperty("passed")!.GetValue(x)!)?0:1;

sealed class Scene:IDisposable
{
 public readonly Terrain Terrain=new();public readonly View View=new();public readonly GroundSimulation Sim;public readonly InvasionWaveController Wave;public readonly GroundDirectDriveController Controller;public readonly GroundCommandState State=new();public readonly List<GroundFormationInput> Inputs=new();public readonly List<GroundPlayerAttackUnit> Players=new();public readonly Dictionary<int,int> Groups=new();public GroundVehicle Enemy=>Wave.Units[0].Vehicle;double now;
 public Scene(int players=1,float enemyAt=3000,int enemies=1)
 {
  Sim=new(new SimpleCollisionWorld{GroundHeight=0},View);
  for(int i=0;i<players;i++)
  {
   var e=GroundPlayerArmorCatalog.Get(i%2==0?5:9);var v=new GroundVehicle(700+i,new(){HullRotation=Quaternion.Identity,HullPosition=new((i-(players-1)/2f)*16,0,0),TurretPivotOffset=Vector3.UnitY,GunPivotOffset=new(0,.5f,0),MuzzleOffset=new(0,0,1)},new(),e.Armor){Team=GroundTeam.Defender};
   v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1.4f,1,3)});GroundPlayerArmorCatalog.Configure(v,e.Model);Sim.AddVehicle(v);
   Players.Add(new(){Vehicle=v,Movement=GroundDirectDriveController.Boost(new GroundMovementSettings{Speed=7},e.Armor==ArmorClass.Heavy,e.Radius)});
  }
  Wave=new(Sim,new Terrain(),(id,armor)=>{var v=new GroundVehicle(id,new(){HullRotation=Quaternion.Identity},new(),armor){Team=GroundTeam.Invader};v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1,1,3)});GroundArmorRuntime.Register(v,"M1A2Abrams");return v;},new(){HeavyCount=enemies,LightCount=0,WaveTimeoutSeconds=3600});
  if(!Wave.TryStartWave(new(0,0,enemyAt),new(0,0,enemyAt+1500)))throw new Exception("fixture failed");Inputs.Add(new(){Token=Wave.Units[0].Vehicle,Name="Enemy formation"});
  Controller=new(Terrain,Sim,(v,o,t,p)=>!Terrain.BlockSight,v=>1f);
 }
 public void Sync(){var g=Inputs[0];g.Members.Clear();foreach(var u in Wave.Units)if(u.Vehicle.Health>0)g.Members.Add(new(){Id=u.Vehicle.Id,Position=u.Vehicle.Mount.HullPosition,Radius=5});State.Sync(Players.Where(p=>p.Vehicle.Health>0).Select(p=>new GroundCommandUnit{Id=p.Vehicle.Id,Position=p.Vehicle.Mount.HullPosition,Name="Player",Radius=p.Movement.Radius,Group=Groups.TryGetValue(p.Vehicle.Id,out var g2)?g2:0}).ToArray(),Inputs);}
 public void Select(int id){Sync();State.Begin();State.Select(id);}
 public void Step(bool combat=false){Sync();Controller.Update(State,Players,Wave.Units,now,1/60f);if(combat)Sim.Advance(1/60f);now+=1/60.0;}
 public void Run(double seconds,bool combat=false){for(int i=0;i<(int)Math.Ceiling(seconds*60);i++)Step(combat);}
 public double RunUntil(Func<bool> done,double limit,bool combat=false){double start=now;while(now-start<limit){Step(combat);if(done())break;}return now-start;}
 public void Dispose(){Controller.Dispose();}
}
sealed class Terrain:IGroundTerrain
{
 public int Calls;public bool BlockSight;public float Edge=float.PositiveInfinity;public readonly List<(Vector2 min,Vector2 max)> Buildings=new(),Water=new();public int Revision=>0;
 static bool In(List<(Vector2 min,Vector2 max)> list,Vector3 p,float r){foreach(var b in list)if(p.X+r>=b.min.X&&p.X-r<=b.max.X&&p.Z+r>=b.min.Y&&p.Z-r<=b.max.Y)return true;return false;}
 public bool InBuilding(Vector3 p)=>In(Buildings,p,0);
 public readonly List<GroundVehicle> Defenses=new();
 // Like the game's surface sampler: every placed defense (player armor included) occupies the ground.
 public bool TrySample(Vector3 p,float r,out GroundTerrainSample sample){Calls++;bool d=false;foreach(var v in Defenses)if(GroundVehicleClearance.DefenseOccupies(p,0,r,v)){d=true;break;}sample=new(){Height=0,IsBuilding=d||In(Buildings,p,r),IsWater=In(Water,p,r)};return Math.Abs(p.Z)<Edge&&Math.Abs(p.X)<Edge;}
}
sealed class View:IGroundPresentation
{public readonly List<GroundShotRecord> Shots=new();public void Fired(ShotEvent s){Shots.Add(GroundWeaponRuntime.Shot(s));}public void VehiclePose(int id,WeaponFrame f){}public void ProjectileMoved(ProjectileSnapshot p){}public void ProjectileRemoved(int id){}public void Impacted(ImpactEvent e){}}
