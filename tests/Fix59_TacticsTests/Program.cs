using System.Numerics;
using GroundInvasion;
int pass=0,fail=0;
void Check(bool ok,string name){if(ok){pass++;Console.WriteLine("PASS "+name);}else{fail++;Console.WriteLine("FAIL "+name);}}
int next=1;
GroundVehicle Armed(string model,GroundTeam team,Vector3 at){var heavy=model=="T90A"||model=="M1A2Abrams";var v=new GroundVehicle(next++,new(){HullRotation=Quaternion.Identity,HullPosition=at,TurretPivotOffset=new(0,1.9f,0),GunPivotOffset=new(0,.2f,0),MuzzleOffset=new(0,0,3)},new(),heavy?ArmorClass.Heavy:ArmorClass.Light){Team=GroundTeam.Defender};
  v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=new(0,1.15f,0),HalfExtents=new(heavy?1.55f:1.35f,.8f,heavy?3.6f:3.3f)});GroundPlayerArmorCatalog.Configure(v,model);v.Team=team;GroundArmorRuntime.Register(v,model);return v;}

// Gun dispersion: from a halt a tank hits a tank-sized target at 2 km; on the move far less often.
{var still=Armed("M1A2Abrams",GroundTeam.Defender,Vector3.Zero);var moving=Armed("M1A2Abrams",GroundTeam.Defender,Vector3.Zero);moving.Mount.HullVelocity=new(0,0,10);
 int Hits(GroundVehicle v){int h=0;for(int i=0;i<400;i++){var vel=GroundTactics.DisperseVelocity(v,v.Mount.HullVelocity+Vector3.UnitZ*1650,GroundWeaponKind.TankShell,Vector3.Zero);var d=Vector3.Normalize(vel-v.Mount.HullVelocity);var at=d*(2000f/d.Z);if(Math.Abs(at.X)<1.8f&&Math.Abs(at.Y)<1.1f)h++;}return h;}
 int a=Hits(still),b=Hits(moving);Check(a>=340,"Stationary tank hits a tank at 2 km most of the time ("+a+"/400)");Check(b<a-60,"Firing on the move at 2 km misses far more ("+b+"/400)");
 Check(GroundTactics.Sigma(still,GroundWeaponKind.GuidedMissile,Vector3.Zero)==0,"Guided missiles are not given gun dispersion");}

// Smoke: blocks sight once it has built up, then clears.
{var sim=new GroundSimulation(new SimpleCollisionWorld{GroundHeight=0});var t=Armed("T90A",GroundTeam.Invader,Vector3.Zero);sim.AddVehicle(t);
 var shooter=new Vector3(0,2,800);Check(GroundTactics.PopSmoke(sim,t,shooter),"A tank fires its smoke grenades toward the threat");
 Check(!GroundTactics.Obscured(sim,shooter,new Vector3(0,2,0)),"The screen is not instant");
 sim.Advance(2f,200);Check(GroundTactics.Obscured(sim,shooter,new Vector3(0,2,0)),"After a moment the screen blocks the line of sight");
 Check(!sim.ClearLine(shooter,new Vector3(0,2,0),99,t.Id),"Targeting line checks see the smoke");
 Check(!GroundTactics.Obscured(sim,new Vector3(800,2,0),new Vector3(0,2,0)),"A shooter on the flank can still see past the screen");
 Check(GroundTactics.PopSmoke(sim,t,shooter)==false,"Smoke launchers need time to be ready again");
 for(int i=0;i<40;i++)sim.Advance(1f,200);Check(!GroundTactics.Obscured(sim,shooter,new Vector3(0,2,0)),"The screen clears after about half a minute");
 var btr=Armed("BTR82A",GroundTeam.Invader,new(50,0,0));sim.AddVehicle(btr);var tow=new GroundVehicle(next++,new(){HullRotation=Quaternion.Identity},new(),ArmorClass.Light);tow.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=Vector3.One});GroundArmorRuntime.Register(tow,"StationaryTOW");sim.AddVehicle(tow);
 Check(!GroundTactics.PopSmoke(sim,tow,shooter),"A dismounted TOW team has no smoke launchers");}

// Fix59: crews smoke only when a hit is dangerous, and one screen covers its neighbours.
{Check(GroundTactics.SmokeChance(Armed("T90A",GroundTeam.Invader,Vector3.Zero),GroundWeaponKind.MachineGun,GroundDamageOutcome.Penetrated)==0f,"Machine-gun hits never make a crew smoke");
 Check(GroundTactics.SmokeChance(Armed("T90A",GroundTeam.Invader,Vector3.Zero),GroundWeaponKind.Autocannon30,GroundDamageOutcome.Stopped)==0f,"Cannon rounds bouncing off a tank do not make it smoke");
 Check(GroundTactics.SmokeChance(Armed("T90A",GroundTeam.Invader,Vector3.Zero),GroundWeaponKind.ArtilleryShell,GroundDamageOutcome.Penetrated)==0f,"Nobody smokes against artillery");
 var probe=Armed("BMP3",GroundTeam.Invader,Vector3.Zero);
 Check(GroundTactics.SmokeChance(probe,GroundWeaponKind.TankShell,GroundDamageOutcome.Penetrated)>GroundTactics.SmokeChance(probe,GroundWeaponKind.TankShell,GroundDamageOutcome.Stopped)&&GroundTactics.SmokeChance(probe,GroundWeaponKind.TankShell,GroundDamageOutcome.Stopped)>GroundTactics.SmokeChance(probe,GroundWeaponKind.TankShell,GroundDamageOutcome.Ricochet),"Holed crews smoke more often than ones whose armour held, glancing hits least");
 int screened=0,tanks=40;
 for(int i=0;i<tanks;i++){var sim=new GroundSimulation(new SimpleCollisionWorld{GroundHeight=0});var t=Armed("T90A",GroundTeam.Invader,Vector3.Zero);sim.AddVehicle(t);
  GroundHullSystem.ShooterModel="M1A2Abrams";GroundHullSystem.ShotDistance=1500;GroundHullSystem.ShooterPosition=new(0,2,1500);
  GroundArmorRuntime.Apply(t,new HitResult{EntityId=t.Id,Part=HitPart.Hull,Face=HitFace.Front,Point=new(.5f,1.6f,3.6f),Normal=Vector3.UnitZ},1,GroundWeaponKind.TankShell,-Vector3.UnitZ*1600,1650);
  GroundHullSystem.ShooterModel=null;GroundHullSystem.ShooterPosition=Vector3.Zero;sim.Advance(2f,200);
  if(t.Health>0&&GroundTactics.Obscured(sim,new(0,2,1500),new(0,2,0)))screened++;}
 Check(screened>0&&screened<tanks*3/4,"Some tanks hit by a tank round screen themselves, most do not ("+screened+"/"+tanks+")");
 {var sim=new GroundSimulation(new SimpleCollisionWorld{GroundHeight=0});var a=Armed("T90A",GroundTeam.Invader,Vector3.Zero);var b=Armed("T90A",GroundTeam.Invader,new(40,0,0));var foe=Armed("M1A2Abrams",GroundTeam.Defender,new(80,0,0));sim.AddVehicle(a);sim.AddVehicle(b);sim.AddVehicle(foe);
  Check(GroundTactics.PopSmoke(sim,a,new(0,2,800)),"The first tank screens the group");
  Check(!GroundTactics.PopSmoke(sim,b,new(0,2,800)),"Its neighbour does not add another screen while the first hangs there");
  Check(GroundTactics.PopSmoke(sim,foe,new(0,2,-800)),"The other side still screens itself");
  for(int i=0;i<30;i++)sim.Advance(1f,200);
  Check(GroundTactics.PopSmoke(sim,b,new(0,2,800)),"Once the screen has cleared the neighbour can smoke again");}}

// Missile warning: only the T-90A's sensors see a missile coming; a BTR crew smokes only once it is hit.
{var sim=new GroundSimulation(new SimpleCollisionWorld{GroundHeight=0});var t=Armed("T90A",GroundTeam.Invader,Vector3.Zero);var b=Armed("BTR82A",GroundTeam.Invader,new(60,0,0));sim.AddVehicle(t);sim.AddVehicle(b);
 GroundTactics.Step(sim,new[]{new KeyValuePair<int,Vector3>(t.Id,new(0,2,1000)),new KeyValuePair<int,Vector3>(b.Id,new(60,2,1000))});sim.Advance(2f,200);
 Check(GroundTactics.Obscured(sim,new(0,2,1000),new(0,2,0)),"A T-90A warned of an incoming missile screens itself before it hits");
 Check(!GroundTactics.Obscured(sim,new(60,2,1000),new(60,2,0)),"A BTR-82A has no missile warning and does not smoke at the launch");}

// Stationary defending tanks turn their front toward the enemy.
{var t=Armed("T90A",GroundTeam.Defender,Vector3.Zero);t.Target=new TargetKinematics{EntityId=999,Position=new(1000,0,0)};
 for(int i=0;i<200;i++)GroundTactics.FaceDefenders(new[]{t},.05f);var f=Vector3.Transform(Vector3.UnitZ,t.Mount.HullRotation);
 Check(f.X>.95f,"A stationary tank swings its hull to face the enemy ("+f.X.ToString("0.00")+")");
 var b=Armed("BTR82A",GroundTeam.Defender,Vector3.Zero);b.Target=new TargetKinematics{EntityId=999,Position=new(1000,0,0)};GroundTactics.FaceDefenders(new[]{b},1f);
 Check(Vector3.Transform(Vector3.UnitZ,b.Mount.HullRotation).Z>.99f,"Carriers do not angle their hull (thin armor all round)");}

// Threat-based target choice.
{var me=Armed("M1A2Abrams",GroundTeam.Defender,Vector3.Zero);var tank=Armed("T90A",GroundTeam.Invader,new(0,0,1500));var carrier=Armed("BTR82A",GroundTeam.Invader,new(0,0,1500));
 tank.Mount.HullRotation=Quaternion.CreateFromAxisAngle(Vector3.UnitY,(float)Math.PI);carrier.Mount.HullRotation=tank.Mount.HullRotation;
 Check(GroundTactics.TargetWeight(me,tank)<GroundTactics.TargetWeight(me,carrier),"An Abrams engages the enemy tank before the carrier at the same range");
 var btr=Armed("BTR82A",GroundTeam.Defender,Vector3.Zero);var abrams=Armed("M1A2Abrams",GroundTeam.Invader,new(0,0,800));abrams.Mount.HullRotation=tank.Mount.HullRotation;var bmp=Armed("BMP3",GroundTeam.Invader,new(0,0,900));bmp.Mount.HullRotation=tank.Mount.HullRotation;
 Check(!GroundTactics.CanDefeat(btr,abrams)&&GroundTactics.CanDefeat(abrams,btr),"30 mm cannot defeat an Abrams from the front; the Abrams kills a BTR");
 var t90=Armed("T90A",GroundTeam.Invader,new(0,0,900));t90.Mount.HullRotation=tank.Mount.HullRotation;var defAbrams=Armed("M1A2Abrams",GroundTeam.Defender,new(0,0,0));
 Check(GroundTactics.ThreatScore(t90,defAbrams)>GroundTactics.ThreatScore(t90,btr)&&GroundTactics.ThreatScore(btr,abrams)<0,"Attackers favour targets that threaten them and avoid ones they cannot hurt");
 var side=Armed("T90A",GroundTeam.Invader,new(0,0,1500));side.Mount.HullRotation=Quaternion.CreateFromAxisAngle(Vector3.UnitY,(float)Math.PI/2);
 Check(GroundHullSystem.ArmorToward(side,Vector3.Zero,RoundClass.KineticEnergy)<GroundHullSystem.ArmorToward(tank,Vector3.Zero,RoundClass.KineticEnergy)/3,"A T-90A showing its side is far easier to kill than one facing you");}

// Flanking approach.
{var sim=new GroundSimulation(new SimpleCollisionWorld{GroundHeight=0});var target=Armed("T90A",GroundTeam.Defender,Vector3.Zero);sim.AddVehicle(target);
 var wave=new InvasionWaveController(sim,new Flat(),(id,armor)=>{var v=new GroundVehicle(id,new(){HullRotation=Quaternion.Identity},new(),armor){Team=GroundTeam.Invader};v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1,1,3)});GroundArmorRuntime.Register(v,armor==ArmorClass.Heavy?"T90A":"BMP3");return v;},new InvasionWaveSettings{HeavyCount=3,LightCount=0,WaveTimeoutSeconds=3600});
 Check(wave.TryStartWave(new(0,0,900),new(0,0,-1500)),"Flank fixture wave deployed");
 var direct=Vector3.UnitZ;int flankers=0,straight=0;foreach(var u in wave.Units){var d=GroundTactics.ApproachDirection(wave,u,target.Id,direct,0);if(Math.Abs(d.X)>.8f)flankers++;else if(d==direct)straight++;}
 Check(flankers>=1&&straight>=1,"Some attackers swing round to the target's side, the rest come straight ("+flankers+" flank, "+straight+" direct)");
 Check(GroundTactics.ApproachDirection(wave,wave.Units[0],target.Id,direct,1)==direct,"Fallback approach angles are unchanged");}

// Enemy wave in contact halts to fire and keeps carriers back.
{var view=new View();var sim=new GroundSimulation(new SimpleCollisionWorld{GroundHeight=0},presentation:view);var player=Armed("T90A",GroundTeam.Defender,Vector3.Zero);sim.AddVehicle(player);
 var wave=new InvasionWaveController(sim,new Flat(),(id,armor)=>{var heavy=armor==ArmorClass.Heavy;var v=new GroundVehicle(id,new(){HullRotation=Quaternion.Identity,TurretPivotOffset=new(0,1.9f,0),GunPivotOffset=new(0,.2f,0),MuzzleOffset=new(0,0,3)},new(),armor){Team=GroundTeam.Defender};v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=new(0,1.15f,0),HalfExtents=new(heavy?1.55f:1.35f,.8f,heavy?3.6f:3.3f)});GroundPlayerArmorCatalog.Configure(v,heavy?"T90A":"BTR82A");v.Team=GroundTeam.Invader;GroundArmorRuntime.Register(v,heavy?"T90A":"BTR82A");return v;},new InvasionWaveSettings{HeavyCount=2,LightCount=2,WaveTimeoutSeconds=3600});
 Check(wave.TryStartWave(new(0,0,800),new(0,0,-2000)),"Contact fixture wave deployed");
 var director=new AntiTankDirector();var states=new HashSet<string>();bool carrierLed=false;
 for(int i=0;i<2400;i++){director.Update(sim,new[]{player},wave.Units,.05f);
  foreach(var u in wave.Units){if(u.Outcome!=GroundUnitOutcome.Moving)continue;if(u.Vehicle.Target==null&&u.Vehicle.Health>0){u.Vehicle.Target=new TargetKinematics{EntityId=player.Id,Position=player.Mount.HullPosition+Vector3.UnitY};u.Vehicle.Trigger=true;}}
  wave.Advance(.05f);sim.Advance(.05f,8);foreach(var u in wave.Units)states.Add(u.MotionState);
  if(i%100==0&&Environment.GetEnvironmentVariable("DBG")=="1")foreach(var u in wave.Units)Console.WriteLine(i+" "+u.Vehicle.Id+" "+u.Vehicle.Armor+" d="+u.Vehicle.Mount.HullPosition.Length().ToString("0")+" tgt="+(u.Vehicle.Target?.EntityId)+" inRange="+u.Vehicle.Frame?.TargetInRange+" reload="+u.Vehicle.Frame?.ReloadRemainingSeconds+" st="+u.MotionState+" range="+GroundWeaponRuntime.CompatibleRange(u.Vehicle.Definition.Projectile,u.Vehicle));
  float tank=float.MaxValue,lead=float.MaxValue;foreach(var u in wave.Units){if(u.Outcome!=GroundUnitOutcome.Moving||u.Vehicle.Health<=0)continue;float d=u.Vehicle.Mount.HullPosition.Length();if(u.Vehicle.Armor==ArmorClass.Heavy)tank=Math.Min(tank,d);else lead=Math.Min(lead,d);}
  if(tank<700&&lead<tank-60&&!carrierLed){carrierLed=true;if(Environment.GetEnvironmentVariable("DBG2")=="1"){Console.WriteLine("LED at "+i+" tank="+tank+" lead="+lead);foreach(var u in wave.Units)Console.WriteLine(" "+u.Vehicle.Armor+" hp="+u.Vehicle.Health+" d="+u.Vehicle.Mount.HullPosition.Length().ToString("0")+" st="+u.MotionState+" out="+u.Outcome);}}}
 Check(states.Contains("Firing from a halt"),"Enemy tanks stop briefly to fire ("+string.Join(", ",states)+")");
 Check(!carrierLed,"Enemy carriers do not lead the tanks into contact");}

Console.WriteLine(pass+" passed, "+fail+" failed");
return fail==0?0:1;
class Flat:IGroundTerrain{public int Revision=>0;public bool TrySample(Vector3 p,float r,out GroundTerrainSample sample){sample=new();return true;}}
class View:IGroundPresentation{public List<GroundShotRecord> Shots=new();public void Fired(ShotEvent shot){Shots.Add(GroundWeaponRuntime.Shot(shot));}public void VehiclePose(int id,WeaponFrame frame){}public void ProjectileMoved(ProjectileSnapshot p){}public void ProjectileRemoved(int id){}public void Impacted(ImpactEvent e){}}
