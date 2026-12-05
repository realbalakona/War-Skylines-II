using System.Numerics;
using GroundInvasion;
int pass=0,fail=0;
void Check(bool ok,string name){if(ok){pass++;Console.WriteLine("PASS "+name);}else{fail++;Console.WriteLine("FAIL "+name);}}
int next=1;
GroundVehicle Make(string model,ArmorClass armor){
  var mount=new MountPose{HullRotation=Quaternion.Identity,TurretPivotOffset=new Vector3(0,1.95f,.3f)};
  var v=new GroundVehicle(next++,mount,new WeaponDefinition(),armor){Team=GroundTeam.Invader};
  bool heavy=armor==ArmorClass.Heavy;float z=heavy?3.6f:3.3f;
  v.Hitboxes.Add(new VehicleHitbox{Part=HitPart.Hull,LocalCenter=new Vector3(0,1.15f,0),HalfExtents=new Vector3(heavy?1.55f:1.35f,.8f,z)});
  v.Hitboxes.Add(new VehicleHitbox{Part=HitPart.Turret,Space=HitboxSpace.Turret,LocalCenter=new Vector3(0,.3f,-.3f),HalfExtents=new Vector3(heavy?1.65f:1f,.55f,heavy?1.9f:1.2f)});
  GroundArmorRuntime.Register(v,model);return v;}
GroundArmorResult Shoot(GroundVehicle v,string shooter,float distance,GroundWeaponKind kind,HitPart part,HitFace face,Vector3 point,Vector3 normal,Vector3? dir=null,float strength=1){
  GroundHullSystem.ShooterModel=shooter;GroundHullSystem.ShotDistance=distance;
  var d=dir??-normal;var hit=new HitResult{EntityId=v.Id,Part=part,Face=face,Point=point,Normal=normal};
  try{return GroundArmorRuntime.Apply(v,hit,strength,kind,Vector3.Normalize(d)*1600,1650);}finally{GroundHullSystem.ShooterModel=null;GroundHullSystem.ShotDistance=0;}}
void Run(GroundVehicle v,float seconds){for(float t=0;t<seconds;t+=1f/60)GroundArmorRuntime.Advance(v,1f/60);}
Vector3 turretFront=new Vector3(.9f,2.25f,.3f-.3f+1.9f),mantlet=new Vector3(0,2.25f,1.9f),ufp=new Vector3(.6f,1.6f,3.6f),side=new Vector3(1.55f,1.2f,-.5f),sideFront=new Vector3(1.55f,1.2f,1.5f);

// Penetration falls with range.
Check(GroundHullSystem.Penetration(GroundWeaponKind.TankShell,"M1A2Abrams",0)>GroundHullSystem.Penetration(GroundWeaponKind.TankShell,"M1A2Abrams",3000),"Kinetic penetration falls with range");
Check(GroundHullSystem.Classify(GroundWeaponKind.GuidedMissile,"M1167TOW")==RoundClass.TopAttack&&GroundHullSystem.Classify(GroundWeaponKind.GuidedMissile,"BMP3")==RoundClass.TandemCharge,"TOW-2B launchers attack the roof; Arkan is a tandem charge");

// Abrams vs T-90A turret front at 2 km: reactive armor and the cheeks stop most rounds.
int stopped=0;for(int i=0;i<40;i++){var t=Make("T90A",ArmorClass.Heavy);var r=Shoot(t,"M1A2Abrams",2000,GroundWeaponKind.TankShell,HitPart.Turret,HitFace.Front,turretFront,Vector3.UnitZ);if(!r.Penetrated)stopped++;}
Check(stopped>=22,"T-90A turret front stops most Abrams rounds at 2 km ("+stopped+"/40)");
// ...but the side is defeated every time.
int sidePen=0;for(int i=0;i<20;i++){var t=Make("T90A",ArmorClass.Heavy);if(Shoot(t,"M1A2Abrams",1000,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Right,side,Vector3.UnitX).Penetrated)sidePen++;}
Check(sidePen==20,"Abrams round penetrates the T-90A hull side at 1 km ("+sidePen+"/20)");
// Abrams turret front shrugs off the T-90A at 1.5 km.
int abramsStopped=0;for(int i=0;i<20;i++){var a=Make("M1A2Abrams",ArmorClass.Heavy);if(!Shoot(a,"T90A",1500,GroundWeaponKind.TankShell,HitPart.Turret,HitFace.Front,turretFront,Vector3.UnitZ).Penetrated)abramsStopped++;}
Check(abramsStopped==20,"Abrams turret cheeks stop T-90A rounds at 1.5 km");
// Mantlet is the weak spot.
int mantletPen=0;for(int i=0;i<20;i++){var a=Make("M1A2Abrams",ArmorClass.Heavy);if(Shoot(a,"T90A",1500,GroundWeaponKind.TankShell,HitPart.Turret,HitFace.Front,mantlet,Vector3.UnitZ).Penetrated)mantletPen++;}
Check(mantletPen>=18,"The gun mantlet is a weak spot ("+mantletPen+"/20)");

// Reactive tiles are used up: repeated hits on one spot eventually get through.
{var t=Make("T90A",ArmorClass.Heavy);var hs=GroundHullSystem.State(t);int before=hs.EraLeft[HullZone.HullUpperFront];bool got=false;for(int i=0;i<12&&!got&&t.Health>0;i++)got=Shoot(t,"M1A2Abrams",500,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Front,ufp,Vector3.UnitZ).Penetrated;
 Check(hs.EraLeft[HullZone.HullUpperFront]<before,"Each hit uses up a reactive tile");Check(got,"Once the tiles are gone the glacis is penetrated at 500 m");}

// Grazing hit ricochets.
{int rico=0;for(int i=0;i<20;i++){var t=Make("T90A",ArmorClass.Heavy);var dir=Vector3.Normalize(new Vector3(-.12f,0,-1));if(Shoot(t,"M1A2Abrams",500,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Right,side,Vector3.UnitX,dir).Outcome==GroundDamageOutcome.Ricochet)rico++;}
 Check(rico>=10,"Rounds skimming a side plate mostly ricochet ("+rico+"/20)");}

// Light weapons: 30 mm does nothing to tank armor but rips through a BTR.
{var a=Make("M1A2Abrams",ArmorClass.Heavy);var r=Shoot(a,"BTR82A",500,GroundWeaponKind.Autocannon30,HitPart.Hull,HitFace.Front,ufp,Vector3.UnitZ);Check(!r.Penetrated&&a.Health==100,"30 mm bounces off the Abrams glacis");
 int btr=0;for(int i=0;i<10;i++){var b=Make("BTR82A",ArmorClass.Light);if(Shoot(b,"BTR82A",800,GroundWeaponKind.Autocannon30,HitPart.Hull,HitFace.Right,new Vector3(1.35f,1.2f,0),Vector3.UnitX).Penetrated)btr++;}
 Check(btr==10,"30 mm penetrates a BTR-82A side");
 int bmp=0;for(int i=0;i<10;i++){var b=Make("BMP3",ArmorClass.Light);if(!Shoot(b,"BTR82A",1200,GroundWeaponKind.Autocannon30,HitPart.Hull,HitFace.Front,new Vector3(0,1.6f,3.3f),Vector3.UnitZ).Penetrated)bmp++;}
 Check(bmp>=8,"BMP-3 front usually resists 30 mm at 1.2 km ("+bmp+"/10)");}

// TOW-2B from above kills tanks through the roof.
{int top=0;for(int i=0;i<10;i++){var t=Make("T90A",ArmorClass.Heavy);if(Shoot(t,"M1167TOW",2000,GroundWeaponKind.GuidedMissile,HitPart.Turret,HitFace.Front,turretFront,Vector3.UnitZ).Penetrated)top++;}
 Check(top>=9,"TOW-2B top attack penetrates the T-90A roof ("+top+"/10)");}

// Penetration does not mean destruction: outcomes vary with what was hit.
{int alive=0,dead=0;for(int i=0;i<60;i++){var t=Make("T90A",ArmorClass.Heavy);Shoot(t,"M1A2Abrams",1000,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Right,side,Vector3.UnitX);Run(t,15);if(t.Health>0)alive++;else dead++;}
 Check(alive>0&&dead>0,"One side penetration sometimes knocks a T-90A out and sometimes not (alive "+alive+", out "+dead+")");}

// Carousel cook-off: catastrophic after a short delay.
{int exploded=0,delayed=0;for(int i=0;i<30;i++){var t=Make("T90A",ArmorClass.Heavy);var hs=GroundHullSystem.State(t);Shoot(t,"M1A2Abrams",500,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Right,new Vector3(1.55f,.8f,.05f),Vector3.UnitX);
  if(hs.CookOff>0){delayed++;Run(t,6);if(hs.Exploded&&t.Health==0&&GroundArmorRuntime.State(t).Exploded)exploded++;}}
 Check(delayed>0&&exploded==delayed,"T-90A ammunition hit cooks off, then explodes a few seconds later ("+exploded+"/"+delayed+")");}

// Abrams bustle: blow-out panels vent the fire, the crew lives, the main gun is out of ammunition.
{int vented=0;for(int i=0;i<30;i++){var a=Make("M1A2Abrams",ArmorClass.Heavy);var hs=GroundHullSystem.State(a);
  var bustle=new Vector3(1.65f,2.25f,.3f-.3f-1.4f);Shoot(a,"T90A",800,GroundWeaponKind.TankShell,HitPart.Turret,HitFace.Right,bustle,Vector3.UnitX);Run(a,10);
  if(hs.Vented){if(!hs.Exploded&&!GroundHullSystem.CanFireMain(a)&&hs.MainAmmoLost)vented++;else vented-=100;}}
 Check(vented>0,"Abrams bustle hit vents through the blow-out panels without destroying the tank ("+vented+")");}

// Fuel fires: sometimes put out, otherwise the crew bails out.
{int putOut=0,bailed=0;for(int i=0;i<80;i++){var t=Make("BMP3",ArmorClass.Light);var hs=GroundHullSystem.State(t);
  var p=hs.Parts.Find(x=>x.Spec.Kind==HullComponentKind.Fuel);var at=GroundHullSystem.ComponentLocal(t,p.Spec);
  Shoot(t,"BMP3",600,GroundWeaponKind.GuidedMissile,HitPart.Hull,HitFace.Front,new Vector3(at.X,at.Y,3.3f),Vector3.UnitZ);Run(t,15);
  if(hs.Cause.Contains("put out"))putOut++;if(hs.Bailed)bailed++;}
 Check(putOut>0&&bailed>0,"Fuel fires are sometimes put out and otherwise force the crew out (out "+putOut+", bailed "+bailed+")");}

// Engine hit from behind: immobilized but still fighting.
{int mk=0;for(int i=0;i<30;i++){var t=Make("T90A",ArmorClass.Heavy);var hs=GroundHullSystem.State(t);Shoot(t,"BMP3",400,GroundWeaponKind.GuidedMissile,HitPart.Hull,HitFace.Rear,new Vector3(0,1.1f,-3.6f),-Vector3.UnitZ);
  if(t.MobilityDisabled&&t.Health>0&&!hs.KnockedOut)mk++;}
 Check(mk>0,"A rear hit can wreck the engine: immobilized but still fighting ("+mk+"/30)");}

// Crew: a dead gunner silences the gun until the commander moves over, and aiming is slower.
{var t=Make("T90A",ArmorClass.Heavy);var hs=GroundHullSystem.State(t);var g=hs.Parts.Find(x=>x.Spec.Kind==HullComponentKind.Gunner);g.Health=0;
 Check(!GroundHullSystem.CanFireMain(t),"Gun silent while the gunner's seat is empty");Run(t,7);
 Check(GroundHullSystem.CanFireMain(t)&&GroundHullSystem.Efficiency(t)<.7f,"Commander takes the gun after a few seconds, slower to aim ("+GroundHullSystem.Efficiency(t).ToString("0.00")+")");}
{var t=Make("T90A",ArmorClass.Heavy);var hs=GroundHullSystem.State(t);foreach(var p in hs.Parts)if(GroundHullSystem.IsCrew(p.Spec.Kind)&&p.Spec.Kind!=HullComponentKind.Driver)p.Health=0;Run(t,5);
 Check(hs.Abandoned&&t.Health==0,"A tank crew reduced to one man abandons the vehicle");}

// Tracks: broken track stops the tank, which can still shoot.
{var t=Make("T90A",ArmorClass.Heavy);GroundHullSystem.State(t);for(int i=0;i<2;i++)Shoot(t,"M1A2Abrams",1000,GroundWeaponKind.TankShell,HitPart.Track,HitFace.Right,new Vector3(1.6f,.5f,0),Vector3.UnitX);
 Check(t.MobilityDisabled&&GroundHullSystem.CanFireMain(t)||t.Health==0,"Track hits immobilize the tank");}

// Machine gun cannot hurt a tank; artillery near miss strips optics/tracks only.
{var t=Make("T90A",ArmorClass.Heavy);for(int i=0;i<50;i++)Shoot(t,"BTR82A",300,GroundWeaponKind.MachineGun,HitPart.Hull,HitFace.Front,ufp,Vector3.UnitZ);Check(t.Health==100&&!t.MobilityDisabled,"Machine-gun fire does not hurt a tank");}

// Same seed, same result.
{var a=Make("T90A",ArmorClass.Heavy);var b=Make("T90A",ArmorClass.Heavy);GroundHullSystem.State(b).Seed=GroundHullSystem.State(a).Seed;
 var ra=Shoot(a,"M1A2Abrams",1000,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Right,side,Vector3.UnitX);var rb=Shoot(b,"M1A2Abrams",1000,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Right,side,Vector3.UnitX);
 Check(ra.Outcome==rb.Outcome&&a.Health==b.Health,"Deterministic for a given vehicle seed");}

// Sloped plate: the same plate is thicker along a slanted shot line.
{var t=Make("T90A",ArmorClass.Heavy);var hit=new HitResult{EntityId=t.Id,Part=HitPart.Hull,Face=HitFace.Right,Point=side,Normal=Vector3.UnitX};
 float square=GroundArmorRuntime.EffectiveArmor(t,hit,-Vector3.UnitX),slanted=GroundArmorRuntime.EffectiveArmor(t,hit,Vector3.Normalize(new Vector3(-1,0,-1.2f)));
 Check(slanted>square*1.4f,"A slanted shot meets more armor than a square one ("+square.ToString("0")+" vs "+slanted.ToString("0")+" mm)");}

// A shaped charge does not care how fast the missile flies.
{var a=Make("T90A",ArmorClass.Heavy);var b=Make("T90A",ArmorClass.Heavy);GroundHullSystem.State(b).Seed=GroundHullSystem.State(a).Seed;
 GroundArmorResult Missile(GroundVehicle v,float speed){GroundHullSystem.ShooterModel="BMP3";GroundHullSystem.ShotDistance=1500;try{return GroundArmorRuntime.Apply(v,new HitResult{EntityId=v.Id,Part=HitPart.Hull,Face=HitFace.Right,Point=side,Normal=Vector3.UnitX},1,GroundWeaponKind.GuidedMissile,-Vector3.UnitX*speed,0);}finally{GroundHullSystem.ShooterModel=null;GroundHullSystem.ShotDistance=0;}}
 var slow=Missile(a,150);var fast=Missile(b,600);Check(slow.Penetration>0&&slow.Penetration==fast.Penetration,"Shaped-charge penetration does not depend on missile speed");}

// A round that only smashes the running gear: immobilized, nothing inside and no condition lost.
{var t=Make("T90A",ArmorClass.Heavy);var hs=GroundHullSystem.State(t);
 var r=Shoot(t,"M1A2Abrams",1000,GroundWeaponKind.TankShell,HitPart.Track,HitFace.Top,new Vector3(1.6f,.5f,0),Vector3.UnitY);
 Check(t.MobilityDisabled&&t.Health==100&&!r.Penetrated&&hs.Parts.TrueForAll(p=>p.Health==100),"A track-only hit immobilizes without touching the hull, crew or condition");}

// Ammunition struck directly: sometimes it goes up at once, more often it burns first and then explodes.
{int now=0,later=0;for(int i=0;i<80;i++){var t=Make("T90A",ArmorClass.Heavy);var hs=GroundHullSystem.State(t);var r=Shoot(t,"M1A2Abrams",500,GroundWeaponKind.TankShell,HitPart.Hull,HitFace.Right,new Vector3(1.55f,.8f,.05f),Vector3.UnitX);
  if(r.Outcome==GroundDamageOutcome.AmmunitionExplosion&&r.Exploded&&t.Health==0)now++;else if(hs.CookOff>0)later++;}
 Check(now>0&&later>now,"A carousel hit sometimes explodes at once, more often a few seconds later (at once "+now+", later "+later+")");}

Console.WriteLine(pass+" passed, "+fail+" failed");
return fail==0?0:1;
