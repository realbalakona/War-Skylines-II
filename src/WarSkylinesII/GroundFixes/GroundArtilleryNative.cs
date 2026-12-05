using System;using System.Collections.Generic;using System.IO;using System.Numerics;using System.Runtime.CompilerServices;using Newtonsoft.Json.Linq;using GroundInvasion;using GroundInvasion.Unity;using Host=WarSkylinesII.GroundIntegration.GroundInvasionSystem;
using WarSkylinesII.Navigation;
using static GroundInvasion.InvasionWaveController;
using static WarSkylinesII.GroundIntegration.GroundInvasionSystem;

namespace WarSkylinesII.GroundIntegration
{
    partial class GroundInvasionSystem
    {
    internal static class GroundArtilleryNative {
     sealed class Context {public Host Owner;public string Forced;public InvasionWaveSettings Settings;public Dictionary<string,Vector3> Minimum=new Dictionary<string,Vector3>(),Maximum=new Dictionary<string,Vector3>();public GroundVehicle Create(int id,PlannedGroundUnit slot){Forced=slot.Model;try{var v=Owner.CreateVehicle(id,slot.Armor);if(slot.Role=="howitzer"){var lo=Minimum[slot.Model];var hi=Maximum[slot.Model];v.Hitboxes.Clear();v.Hitboxes.Add(new VehicleHitbox{Part=HitPart.Hull,LocalCenter=(hi+lo)*.5f,HalfExtents=(hi-lo)*.5f});}GroundArtilleryWeapons.Initialize(v,slot.Model);return v;}finally{Forced=null;}}}
     static readonly ConditionalWeakTable<Host,Context> Contexts=new ConditionalWeakTable<Host,Context>();
     public static string Model(string normal,Host host){Context c;return Contexts.TryGetValue(host,out c)&&c.Forced!=null?c.Forced:normal;}
     public static IEnumerator<int> Prepare(Host host,IncrementalNavigation nav,List<Vector3> cities,List<Vector3> protectedSites,List<Vector3> targets,ArtilleryFallbackPlan result){
      var context=new Context{Owner=host,Settings=GroundWaveDeployment.Settings(host.waves)};var radii=new Dictionary<string,float>();foreach(var name in new[]{"2S19MstaS","2S43Malva","PzH2000","M1A2Abrams","BTR82A"}){var directory=Path.Combine(host.assetRoot,name);foreach(var file in new[]{"model.json","meshes.bin","BaseColor.png","Normal.png","MaskMap.png"})if(!File.Exists(Path.Combine(directory,file))){result.Failure="Missing fallback asset: "+name+"/"+file;yield break;}JObject json;try{json=JObject.Parse(File.ReadAllText(Path.Combine(directory,"model.json")));var lo=Vector(json["boundsMin"]);var hi=Vector(json["boundsMax"]);if(hi.X<=lo.X||hi.Y<=lo.Y||hi.Z<=lo.Z)throw new InvalidDataException("invalid bounds");context.Minimum[name]=lo;context.Maximum[name]=hi;float x=Math.Max(Math.Abs(lo.X),Math.Abs(hi.X)),z=Math.Max(Math.Abs(lo.Z),Math.Abs(hi.Z));radii[name]=(float)Math.Sqrt(x*x+z*z)+.5f;}catch(Exception e){result.Failure="Invalid fallback metadata: "+name+" "+e.Message;yield break;}yield return 0;}
      var members=ArtilleryFallback.Compose(new Random(unchecked(host.waveNumber*397+Environment.TickCount)),radii);if(members.Count>GroundWaveDeployment.Settings(host.waves).MaxUnits){result.Failure="Fallback group exceeds current unit limit";yield break;}
      using(var work=ArtilleryFallback.Build(nav,cities,protectedSites,WarSkylinesII.GroundIntegration.GroundWorldAdapter.GroundRaidMapDriver.Bounds(host.environment),members,result,ArtilleryFallback.MinimumDistance,GroundArtilleryWeapons.MaximumEngagementRange,240000,ArtilleryFallback.PreferredDistance,targets,true))while(work.MoveNext())yield return 0;
      if(result.Success){Contexts.Remove(host);Contexts.Add(host,context);}
     }
     public static IEnumerator<int> ProbeCityRoute(IncrementalNavigation nav,RoadSnapshot roads,ArtilleryFallbackPlan group)
     {
      group.CityRouteResult="No validated approach from the artillery staging area";
      foreach(var member in group.Members)
      {
       if(member.Role=="howitzer")continue;
       var away=member.Position-group.Objective;away.Y=0;
       if(away.LengthSquared()<1)continue;
       away=Vector3.Normalize(away);
       var tangent=new Vector3(away.Z,0,-away.X);
       int routeAttempts=0;
       for(int i=0;i<5&&routeAttempts<2;i++)
       {
        if(nav.Revision!=group.Revision)yield break;
        var goal=group.Objective+away*(55+i/3*45)+tangent*(i==0?0:i%2==0?-32:32);
        var ground=new NavigationSample();
        using(var work=nav.Sample(goal,member.Radius,ground))while(work.MoveNext())yield return 0;
        if(!nav.Passable(ground))continue;
        goal.Y=ground.Value.Height;routeAttempts++;
        var route=new IncrementalNavigation.Result();
        using(var work=SpawnApproachPlanner.AcrossMap(nav,member.Position,goal,member.Radius,route))while(work.MoveNext())yield return 0;
        if(!route.Success)
         using(var work=IncrementalRoadRoute.Find(roads,nav,member.Position,goal,member.Radius,route,768,SpawnRoadLimits.RoadSearchRadius,true))while(work.MoveNext())yield return 0;
        if(!route.Success)
         using(var work=nav.Find(member.Position,goal,member.Radius,route,768))while(work.MoveNext())yield return 0;
        if(route.Success&&nav.Revision==group.Revision)
        {
         group.CityRouteResult=member.Model+" verified to "+goal+"; escorts remain assigned to the battery";
         // The local escort controller uses a straight terrain segment to its post.
         // Prove that shortcut independently, even when the city route takes a bend.
         Vector3? post=null;
         foreach(var point in route.Route)
         {
          double distance=IncrementalNavigation.Distance(member.Position,point);
          if(distance>115)break;
          if(distance>=30)post=point;
          yield return 0;
         }
         if(post.HasValue)
         {
          var local=new IncrementalNavigation.SegmentResult();
          using(var work=nav.Segment(member.Position,post.Value,member.Radius,local))while(work.MoveNext())yield return 0;
          if(local.Success)member.ForwardPost=post;
         }
         yield break;
        }
        group.CityRouteResult=member.Model+": "+(route.Failure??"route validation failed");
       }
      }
     }
     static GroundMovementSettings Movement(InvasionWaveSettings settings,ArtilleryMember member){
      var baseMovement=member.Armor==ArmorClass.Heavy?settings.HeavyMovement:settings.LightMovement;
      return new GroundMovementSettings{Radius=member.Radius,Speed=baseMovement.Speed,Acceleration=baseMovement.Acceleration,
       Braking=baseMovement.Braking,TurnRateDegrees=baseMovement.TurnRateDegrees};
     }
     static Vector3 Vector(JToken token){if(token==null)throw new InvalidDataException("missing vector");var p=new Vector3((float)token["x"],(float)token["y"],(float)token["z"]);if(!PhysicsNumbers.Finite(p.X)||!PhysicsNumbers.Finite(p.Y)||!PhysicsNumbers.Finite(p.Z))throw new InvalidDataException("nonfinite vector");return p;}
     public static IncrementalWavePlan Convert(Host host,ArtilleryFallbackPlan group){if(!group.Success)return null;Context context;if(!Contexts.TryGetValue(host,out context))return null;var plan=new IncrementalWavePlan{ArtilleryStaging=true,RequireRevisionMatch=true,ValidatedRevision=int.MinValue,Objective=group.Objective,Success=true,UnitFactory=context.Create};foreach(var m in group.Members){if(m.Armor==ArmorClass.Heavy)plan.RequestedHeavy++;else plan.RequestedLight++;plan.Units.Add(new PlannedGroundUnit{Armor=m.Armor,Role=m.Role,Model=m.Model,Movement=Movement(context.Settings,m),ForwardPost=m.ForwardPost,Route=new List<Vector3>{m.Position,m.Position}});}return plan;}
    }
    }
}
