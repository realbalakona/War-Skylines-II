using System.Numerics;
using GroundInvasion;
int pass=0,fail=0;
void Check(bool ok,string name){if(ok){pass++;Console.WriteLine("PASS "+name);}else{fail++;Console.WriteLine("FAIL "+name);}}
int next=1;
GroundVehicle Enemy(GroundSimulation sim,Vector3 at,Vector3 velocity){var v=new GroundVehicle(100000+next++,new(){HullRotation=Quaternion.Identity,HullPosition=at,HullVelocity=velocity},new(),ArmorClass.Heavy){Team=GroundTeam.Invader};v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1.6f,1,3.5f)});GroundArmorRuntime.Register(v,"T90A");sim.AddVehicle(v);return v;}
GroundVehicle Gun(GroundSimulation sim,string model){var v=new GroundVehicle(5000000+next++,new(){HullRotation=Quaternion.Identity,TurretPivotOffset=new(0,2.2f,-1),GunPivotOffset=new(0,.3f,.8f),MuzzleOffset=new(0,0,7)},new(),ArmorClass.Light){Team=GroundTeam.Defender};v.Hitboxes.Add(new(){Part=HitPart.Hull,LocalCenter=Vector3.UnitY,HalfExtents=new(1.7f,1.2f,4)});GroundArtilleryWeapons.Initialize(v,model);sim.AddVehicle(v);return v;}
// Mirrors GroundPlayerBatteryNative.Update for one gun (every 0.25 s): charge for the range, lay on the point, authorize once laid.
int Run(string model,Vector3 enemyAt,Vector3 enemyVelocity,float seconds,bool wall=false){
  var world=new SimpleCollisionWorld{GroundHeight=0};
  if(wall)world.Boxes.Add(new OrientedBox{Center=new(0,20,300),HalfExtents=new(400,20,5),Rotation=Quaternion.Identity});
  var sim=new GroundSimulation(world);var gun=Gun(sim,model);var foe=Enemy(sim,enemyAt,enemyVelocity);var a=GroundArtilleryWeapons.State(gun);
  var aim=new TargetKinematics();Vector3 point=Vector3.Zero;int target=0;double nextShot=0;
  for(float t=0;t<seconds;t+=.05f){
    if(((int)Math.Round(t/.05f))%5==0){
      var origin=gun.Frame!=null?gun.Frame.MuzzleWorldPosition:gun.Mount.HullPosition+Vector3.UnitY*2;
      var lead=GroundBatteryTargeting.Lead(origin,foe.Mount.HullPosition+Vector3.UnitY,foe.Mount.HullVelocity,sim.Gravity);
      if(target!=foe.Id||Vector3.DistanceSquared(lead,point)>GroundBatteryTargeting.ReaimDistance*GroundBatteryTargeting.ReaimDistance){if(!GroundArtilleryWeapons.Charge(gun.Definition,origin,lead,sim.Gravity))return -1;target=foe.Id;point=lead;a.AuthorizedUntil=0;}
      aim.EntityId=foe.Id;aim.Position=point;aim.Velocity=Vector3.Zero;gun.Target=aim;gun.Mount.HullVelocity=Vector3.Zero;
      double now=sim.SimulationTime;bool laid=gun.Frame!=null&&gun.Frame.AimAligned;
      if(laid&&now>=nextShot&&!(a.AuthorizedTarget==foe.Id&&now<a.AuthorizedUntil)){a.AuthorizedTarget=foe.Id;a.AuthorizedMuzzle=gun.Frame.MuzzleWorldPosition;a.AuthorizedPoint=point;a.AuthorizedAt=now;a.AuthorizedUntil=now+.4;nextShot=now+.5;}
      gun.Trigger=GroundArtilleryWeapons.MayFire(gun,sim);}
    foe.Mount.HullPosition+=foe.Mount.HullVelocity*.05f;
    sim.Advance(.05f);}
  Console.WriteLine("  "+model+" at "+enemyAt.Z+" m v="+enemyVelocity.Length()+": shots="+a.Shots+" solution="+gun.Frame?.HasBallisticSolution+" aligned="+gun.Frame?.AimAligned+" inRange="+gun.Frame?.TargetInRange+" target="+(gun.Target==null?"null":gun.Target==aim?"aim":"replaced"));
  return a.Shots;}
Check(Run("PzH2000",new(0,0,2030),Vector3.Zero,40)>0,"Player PzH2000 fires on a stationary enemy tank at 2 km");
Check(Run("PzH2000",new(0,0,2030),new(6,0,0),40)>0,"Player PzH2000 fires on a moving enemy tank at 2 km (leads it)");
Check(Run("PzH2000",new(0,0,1200),Vector3.Zero,40,wall:true)>0,"Indirect fire: a wall between gun and target does not stop the battery");
Check(Run("2S19MstaS",new(0,0,3400),Vector3.Zero,40)>0,"Battery reaches 3.4 km");
Console.WriteLine(pass+" passed, "+fail+" failed");return fail==0?0:1;
