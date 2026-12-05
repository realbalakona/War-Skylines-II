using System.Numerics;
using GroundInvasion;
int pass=0,fail=0;
void Check(bool ok,string name){if(ok){pass++;Console.WriteLine("PASS "+name);}else{fail++;Console.WriteLine("FAIL "+name);}}
Vector3 F(Vector3 v){v.Y=0;return v;}
// A battalion placed in a straight line, enemy straight ahead (+Z).
var line=new List<GroundBattlePositions.Member>();
for(int i=0;i<3;i++)line.Add(new(){Id=i+1,Position=new(i*20-20,0,0),Tank=true});
for(int i=0;i<2;i++)line.Add(new(){Id=i+4,Position=new(i*20+40,0,0),Tank=false});
var plan=GroundBattlePositions.Plan(line,new(0,0,1500));
Check(plan.Count==5,"Every vehicle gets a battle position");
var tanks=plan.Where(s=>s.Id<=3).OrderBy(s=>s.Primary.X).ToList();var carriers=plan.Where(s=>s.Id>3).ToList();
float minGap=float.MaxValue;for(int i=0;i<plan.Count;i++)for(int j=i+1;j<plan.Count;j++)minGap=Math.Min(minGap,Vector3.Distance(F(plan[i].Primary),F(plan[j].Primary)));
Check(minGap>=40f,"Vehicles end up at least 40 m apart ("+minGap.ToString("0")+" m), not bunched in a line");
Check(Math.Abs(tanks[0].Primary.Z-tanks[1].Primary.Z)>=15f,"The tank line is staggered front and back");
float tankZ=tanks.Average(s=>s.Primary.Z);
Check(carriers.All(c=>c.Primary.Z<tankZ-40f),"Carriers sit well behind the tanks");
Check(plan.All(s=>Vector3.Distance(F(s.Primary),F(line.First(m=>m.Id==s.Id).Position))<=GroundBattlePositions.MaximumShift+.01f),"Nobody is sent further than "+GroundBattlePositions.MaximumShift+" m");
Check(tanks[0].Id==1&&tanks[2].Id==3,"Tanks keep their left-to-right order (no crossing)");
Check(plan.All(s=>Vector3.Distance(s.Primary,s.Alternate)>15f&&Vector3.Distance(s.Primary,s.Alternate)<30f),"Each vehicle has an alternate firing position 15-30 m away");
Check(plan.All(s=>s.Alternate.Z<s.Primary.Z),"Alternate positions are set back from the primary ones");
// Threat from the side: the line turns to face it.
var side=GroundBattlePositions.Plan(line,new(2000,0,0));var st=side.Where(s=>s.Id<=3).ToList();
float spreadZ=st.Max(s=>s.Primary.Z)-st.Min(s=>s.Primary.Z);Check(spreadZ>=80f,"Facing a threat on the flank the tanks spread across it ("+spreadZ.ToString("0")+" m)");
// Already deployed: nobody moves.
var deployed=plan.Select(s=>new GroundBattlePositions.Member{Id=s.Id,Position=s.Primary,Tank=s.Id<=3}).ToList();
var again=GroundBattlePositions.Plan(deployed,new(0,0,1500));
Check(again.All(s=>Vector3.Distance(s.Primary,deployed.First(m=>m.Id==s.Id).Position)<1f),"A battalion already in its positions stays put");
// No tanks: the carriers hold a staggered line themselves.
var onlyCarriers=GroundBattlePositions.Plan(line.Where(m=>!m.Tank).ToList(),new(0,0,1500));
Check(onlyCarriers.All(s=>Math.Abs(s.Primary.Z)<=GroundBattlePositions.Stagger+.01f),"Without tanks the carriers form the line");
// Reach: game-scale weapons (tank guns ~470 m usable, carrier missiles ~425 m), battalion arriving 495 m out.
var near=new List<GroundBattlePositions.Member>();
for(int i=0;i<3;i++)near.Add(new(){Id=i+1,Position=new(i*18-18,0,0),Tank=true,Reach=467});
for(int i=0;i<2;i++)near.Add(new(){Id=i+4,Position=new(i*18-9,0,-10),Tank=false,Reach=425});
var enemy=new Vector3(0,0,495);var rp=GroundBattlePositions.Plan(near,enemy);
float D(GroundBattlePositions.Slot s)=>Vector3.Distance(F(s.Primary),F(enemy));
var rt=rp.Where(s=>s.Id<=3).ToList();var rc=rp.Where(s=>s.Id>3).ToList();
Console.WriteLine("  reach plan: tanks "+string.Join(",",rt.Select(s=>D(s).ToString("0")))+" m, carriers "+string.Join(",",rc.Select(s=>D(s).ToString("0")))+" m from the enemy");
Check(rt.All(s=>D(s)<=467.5f),"Every tank position is within its gun's reach");
Check(rc.All(s=>D(s)<=425.5f),"Every carrier position is within its missiles' reach");
Check(rc.Min(s=>-s.Primary.Z)>=-rt.Max(s=>s.Primary.Z)-1&&rc.Max(s=>s.Primary.Z)<=rt.Min(s=>s.Primary.Z)-(GroundBattlePositions.MinimumSetback-GroundBattlePositions.Stagger)+1,"Carriers still stand behind the whole (staggered) tank line");
Check(rt.All(s=>s.Primary.Z<=GroundBattlePositions.MaximumAdvance+GroundBattlePositions.Stagger+1),"The line moves up no more than "+GroundBattlePositions.MaximumAdvance+" m to make room");
// Shoot and scoot.
var scoot=new GroundBattlePositions.Scoot();bool moved=false;int shots=0;
float[] reload={0,0,6,5,4,3,2,1,0,6,5,4};foreach(var r in reload){if(GroundBattlePositions.Fired(scoot,r)){moved=true;break;}if(r==6)shots++;}
Check(moved&&shots==1&&scoot.OnAlternate,"After two shots the vehicle moves to its alternate position");
Check(GroundBattlePositions.Current(plan[0],scoot)==plan[0].Alternate,"It then fights from the alternate position");
Console.WriteLine(pass+" passed, "+fail+" failed");return fail==0?0:1;
