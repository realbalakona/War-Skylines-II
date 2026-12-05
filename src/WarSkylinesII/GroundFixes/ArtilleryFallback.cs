using System;using System.Collections.Generic;using System.Numerics;using System.Runtime.CompilerServices;
namespace GroundInvasion {
 public sealed class ArtilleryMember {public string Model,Role;public float Radius;public ArmorClass Armor;public Vector3 Position;public Vector3? ForwardPost;}
 public sealed class ArtilleryFallbackPlan {public readonly List<ArtilleryMember> Members=new List<ArtilleryMember>();public bool Success;public int Revision,Candidates,Samples,Steps;public string Failure,CityRouteResult;public Vector3 Objective;}
 public static class GroundArtilleryStaging {
  sealed class Role {public string Name;public Vector3 Anchor;public Vector3? ForwardPost;}
  static readonly ConditionalWeakTable<GroundVehicle,Role> Roles=new ConditionalWeakTable<GroundVehicle,Role>();
  public static bool Valid(IncrementalWavePlan plan,int maxUnits){if(plan.Units.Count>maxUnits||plan.Units.Count<5||plan.Units.Count>8||plan.UnitFactory==null)return false;int howitzers=0,tanks=0,apcs=0;foreach(var u in plan.Units){if(u.Role=="howitzer"&&Array.IndexOf(ArtilleryFallback.Models,u.Model)>=0&&u.Armor==ArmorClass.Heavy)howitzers++;else if(u.Role=="tank escort"&&u.Model=="M1A2Abrams"&&u.Armor==ArmorClass.Heavy)tanks++;else if(u.Role=="APC escort"&&u.Model=="BTR82A"&&u.Armor==ArmorClass.Light)apcs++;else return false;}return howitzers>=3&&howitzers<=6&&tanks==1&&apcs==1&&plan.RequestedHeavy==howitzers+1&&plan.RequestedLight==1;}
  public static void Mark(GroundVehicle v,string role,Vector3? forwardPost=null){Roles.Remove(v);Roles.Add(v,new Role{Name=role,Anchor=v.Mount.HullPosition,ForwardPost=forwardPost});v.Target=null;v.Trigger=false;}
  public static Vector3? Center(InvasionWaveController wave)
  {
   var center=Vector3.Zero;
   int count=0;
   foreach(var unit in wave.Units)
   {
    Role role;
    if(!Roles.TryGetValue(unit.Vehicle,out role)||role.Name!="howitzer")continue;
    center+=role.Anchor;count++;
   }
   return count==0?(Vector3?)null:center/count;
  }
  public static bool CanExpire(GroundUnitMotion unit,GroundUnitOutcome outcome)
  {return outcome==GroundUnitOutcome.TimedOut&&Contains(unit.Vehicle);}
  public static Vector3? ForwardPost(GroundVehicle v){Role role;return Roles.TryGetValue(v,out role)?role.ForwardPost:null;}
  public static bool Contains(GroundVehicle v){Role role;return v!=null&&Roles.TryGetValue(v,out role);}
  public static bool Group(InvasionWaveController wave){if(wave.Units.Count==0)return false;foreach(var u in wave.Units)if(!Contains(u.Vehicle))return false;return true;}
  public static void Hold(GroundUnitMotion u){u.HoldPosition=true;u.Vehicle.Target=null;u.Vehicle.Trigger=false;u.Vehicle.Mount.HullVelocity=Vector3.Zero;u.MotionState="Staging "+GetRole(u.Vehicle);}
  public static string GetRole(GroundVehicle v){Role role;return Roles.TryGetValue(v,out role)?role.Name:"";}
 }
 public static class ArtilleryFallback {
  public static readonly string[] Models={"2S19MstaS","2S43Malva","PzH2000"};
  public static List<ArtilleryMember> Compose(Random random,IDictionary<string,float> radii){if(random==null)throw new ArgumentNullException("random");int count=random.Next(3,7);var order=new List<string>(Models);for(int i=order.Count-1;i>0;i--){int j=random.Next(i+1);var tmp=order[i];order[i]=order[j];order[j]=tmp;}var result=new List<ArtilleryMember>();for(int i=0;i<count;i++)result.Add(Member(order[i%3],"howitzer",ArmorClass.Heavy,radii));result.Add(Member("M1A2Abrams","tank escort",ArmorClass.Heavy,radii));result.Add(Member("BTR82A","APC escort",ArmorClass.Light,radii));return result;}
  static ArtilleryMember Member(string model,string role,ArmorClass armor,IDictionary<string,float> radii){float r;if(!radii.TryGetValue(model,out r)||!PhysicsNumbers.Finite(r)||r<=0||r>30)throw new ArgumentException("Missing/invalid model clearance: "+model);return new ArtilleryMember{Model=model,Role=role,Armor=armor,Radius=r};}
  static bool Inside(GroundRaidBounds b,Vector3 p,float r){return p.X-r>=b.MinX&&p.X+r<=b.MaxX&&p.Z-r>=b.MinZ&&p.Z+r<=b.MaxZ;}
  public const float PreferredDistance=2000;
  public const float MinimumDistance=600;
  public static IEnumerator<int> Build(IncrementalNavigation nav,IList<Vector3> cities,IList<Vector3> protectedSites,
      GroundRaidBounds bounds,List<ArtilleryMember> composition,ArtilleryFallbackPlan output,
      float minimumRange=800,float maximumRange=1600,int maxSteps=60000,
      float preferredRange=0,IList<Vector3> targets=null,bool collectAcrossRevisions=false)
  {
   output.Success=false;output.Failure=null;output.Members.Clear();output.Revision=nav.Revision;
   output.Candidates=output.Samples=output.Steps=0;
   if(bounds==null||!PhysicsNumbers.Finite(bounds.MinX)||!PhysicsNumbers.Finite(bounds.MaxX)||
      !PhysicsNumbers.Finite(bounds.MinZ)||!PhysicsNumbers.Finite(bounds.MaxZ)||bounds.MinX>=bounds.MaxX||bounds.MinZ>=bounds.MaxZ||
      cities==null||cities.Count==0||cities.Count>65536||protectedSites==null||protectedSites.Count>65536||
      composition==null||composition.Count<5||composition.Count>8||
      !PhysicsNumbers.Finite(minimumRange)||!PhysicsNumbers.Finite(maximumRange)||!PhysicsNumbers.Finite(preferredRange)||
      minimumRange<0||maximumRange<=minimumRange||maxSteps<1)
   {output.Failure="Invalid fallback inputs";yield break;}
   targets=targets??cities;
   if(targets.Count==0){output.Failure="No eligible artillery target; check city damage settings and placed defenses";yield break;}

   int howitzers=0,tanks=0,apcs=0;float radius=0;
   foreach(var member in composition)
   {
    if(member==null||!PhysicsNumbers.Finite(member.Radius)||member.Radius<=0||member.Radius>30)
    {output.Failure="Invalid member clearance";yield break;}
    if(member.Role=="howitzer"&&Array.IndexOf(Models,member.Model)>=0&&member.Armor==ArmorClass.Heavy)howitzers++;
    else if(member.Role=="tank escort"&&member.Model=="M1A2Abrams"&&member.Armor==ArmorClass.Heavy)tanks++;
    else if(member.Role=="APC escort"&&member.Model=="BTR82A"&&member.Armor==ArmorClass.Light)apcs++;
    else{output.Failure="Invalid fallback member";yield break;}
    radius=Math.Max(radius,member.Radius);
   }
   if(howitzers<3||howitzers>6||tanks!=1||apcs!=1){output.Failure="Incomplete fallback composition";yield break;}
   var min=new Vector3(float.MaxValue);var max=new Vector3(float.MinValue);
   foreach(var point in cities)
   {
    if(!Finite(point)){output.Failure="Invalid city snapshot";yield break;}
    min=Vector3.Min(min,point);max=Vector3.Max(max,point);
    if(++output.Steps>maxSteps){output.Failure="Fallback work limit";yield break;}
    yield return 0;
   }
   foreach(var point in protectedSites)
   {
    if(!Finite(point)){output.Failure="Invalid protected snapshot";yield break;}
    if(++output.Steps>maxSteps){output.Failure="Fallback work limit";yield break;}
    yield return 0;
   }
   float spacing=2*radius+3;
   float envelope=spacing*1.42f+radius; // One row ahead/behind and one slot across.
   var distances=preferredRange<=0?new[]{minimumRange+spacing*2.1f+radius}:
       new[]{preferredRange,preferredRange-100,preferredRange+100,preferredRange-200,preferredRange+200,
             preferredRange-300,preferredRange-400,preferredRange-500,preferredRange-600,preferredRange-700,
             preferredRange-800,preferredRange-900,preferredRange-1000,preferredRange-1100,
             preferredRange-1200,preferredRange-1300,minimumRange+envelope};
   int sides=preferredRange>0?8:4;
   for(int band=0;band<distances.Length;band++)
   {
    float distance=distances[band];
    if(distance<minimumRange||distance>maximumRange)continue;
    for(int side=0;side<sides;side++)
    for(int lane=0;lane<(side>=4?1:preferredRange>0?5:3);lane++)
    {
     if(!collectAcrossRevisions&&nav.Revision!=output.Revision){output.Failure="Fallback world changed";yield break;}
     output.Candidates++;
     float fraction=lane<3?.2f+.3f*lane:lane==3?.08f:.92f;
     Vector3 outward,center;
     if(side<4)
     {
      outward=side==0?Vector3.UnitZ:side==1?-Vector3.UnitZ:side==2?Vector3.UnitX:-Vector3.UnitX;
      center=side<2?new Vector3(min.X+(max.X-min.X)*fraction,0,side==0?max.Z+distance:min.Z-distance):
                    new Vector3(side==2?max.X+distance:min.X-distance,0,min.Z+(max.Z-min.Z)*fraction);
     }
     else
     {
      int corner=side-4;
      bool east=(corner&1)==0,north=(corner&2)==0;
      outward=Vector3.Normalize(new Vector3(east?1:-1,0,north?1:-1));
      center=new Vector3(east?max.X:min.X,0,north?max.Z:min.Z)+outward*distance;
     }
     var tangent=new Vector3(outward.Z,0,-outward.X);

     var group=new List<ArtilleryMember>(composition.Count);
     for(int i=0;i<composition.Count;i++)
     {
      var member=composition[i];
      // Guns occupy two compact rows. Escorts start outside the gun lines.
      var point=i<howitzers?center+tangent*((i%3-1)*spacing)+outward*((i/3-.5f)*spacing):
          center+tangent*((i==howitzers?-1:1)*spacing*2)+outward*(spacing*.5f);
      if(!Inside(bounds,point,member.Radius))break;
      var sample=new NavigationSample();
      output.Samples++;
      using(var work=nav.Sample(point,member.Radius,sample))
      while(work.MoveNext())
      {
       if(++output.Steps>maxSteps){output.Failure="Fallback work limit";yield break;}
       yield return 0;
      }
      if(!nav.Passable(sample))break;
      point.Y=sample.Value.Height;
      group.Add(new ArtilleryMember{Model=member.Model,Role=member.Role,Radius=member.Radius,Armor=member.Armor,Position=point});
     }
     if(group.Count!=composition.Count)continue;

     // Reject near-city and protected-site conflicts even on the side nearest the battery.
     bool safe=true;
     for(int set=0;set<2&&safe;set++)
     foreach(var point in set==0?cities:protectedSites)
     {
      if(++output.Steps>maxSteps){output.Failure="Fallback work limit";yield break;}
      if(IncrementalNavigation.Distance(center,point)<minimumRange+spacing*2.1f+radius)
       foreach(var member in group)
        if(IncrementalNavigation.Distance(member.Position,point)<minimumRange+member.Radius){safe=false;break;}
      if(!safe)break;
      yield return 0;
     }
     if(!safe)continue;

     // Choose the closest eligible target that every gun could reach.
     double nearest=double.MaxValue;
     var target=Vector3.Zero;
     foreach(var point in targets)
     {
      if(++output.Steps>maxSteps){output.Failure="Fallback work limit";yield break;}
      double separation=IncrementalNavigation.Distance(center,point);
      bool reachable=Finite(point)&&separation<nearest&&separation<=maximumRange+envelope;
      for(int i=0;reachable&&i<howitzers;i++)
      {
       var member=group[i];
       double range=IncrementalNavigation.Distance(member.Position,point);
       reachable=range+member.Radius<=maximumRange&&range>=GroundArtilleryWeapons.MinimumEngagementRange&&
          Math.Abs(point.Y-member.Position.Y)<=range*.5;
      }
      if(reachable){nearest=separation;target=point;}
      yield return 0;
     }
     if(nearest==double.MaxValue)continue;
     if(!collectAcrossRevisions&&nav.Revision!=output.Revision){output.Failure="Fallback world changed";yield break;}
     output.Members.AddRange(group);output.Objective=target;output.Success=true;
     yield break;
    }
   }
   output.Failure="No safe complete battery site with an eligible target in range";
  }

  static bool Finite(Vector3 point)
  {return PhysicsNumbers.Finite(point.X)&&PhysicsNumbers.Finite(point.Y)&&PhysicsNumbers.Finite(point.Z);}
 }
}
