using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
namespace GroundInvasion {
// Runtime-only progress memory, with no additions to serialized vehicle types.
public static class GroundProgressDriver {
 public struct Goal : IEquatable<Goal> {
  public int X,Y,Z;
  public bool Equals(Goal other){return X==other.X&&Y==other.Y&&Z==other.Z;}
  public override bool Equals(object other){return other is Goal&&Equals((Goal)other);}
  public override int GetHashCode(){unchecked{return (X*397^Y)*397^Z;}}
 }
 public sealed class Leg {public double Distance,Heading;}
 public sealed class State {
  public readonly Dictionary<Goal,Leg> Legs=new Dictionary<Goal,Leg>();
  public readonly Queue<Goal> Order=new Queue<Goal>();
  public Quaternion LastRotation=Quaternion.Identity;
  public double HeadingBudget=180;public bool HadRotation;
 }
 static readonly ConditionalWeakTable<GroundUnitMotion,State> States=new ConditionalWeakTable<GroundUnitMotion,State>();
 static double Distance(Vector3 a,Vector3 b){double x=a.X-b.X,z=a.Z-b.Z;return Math.Sqrt(x*x+z*z);}
 static bool Finite(Vector3 p){return !float.IsNaN(p.X)&&!float.IsNaN(p.Y)&&!float.IsNaN(p.Z)&&!float.IsInfinity(p.X)&&!float.IsInfinity(p.Y)&&!float.IsInfinity(p.Z);}
 static double Heading(Vector3 p,Quaternion q,Vector3 goal){
  Vector3 forward=Vector3.Transform(Vector3.UnitZ,q);double x=goal.X-p.X,z=goal.Z-p.Z,length=Math.Sqrt(x*x+z*z),fl=Math.Sqrt((double)forward.X*forward.X+(double)forward.Z*forward.Z);
  if(length<.001||fl<.001||double.IsNaN(fl)||double.IsInfinity(fl))return 180;
  return Math.Acos(Math.Max(-1,Math.Min(1,(x*forward.X+z*forward.Z)/(length*fl))))*180/Math.PI;
 }
 static Goal Key(Vector3 p){return new Goal{X=(int)Math.Round(p.X*10),Y=(int)Math.Round(p.Y*10),Z=(int)Math.Round(p.Z*10)};}
 public static bool HasProgress(GroundUnitMotion unit,List<Vector3> route,int waypoint,Vector3 previous,float turnRate){
  if(unit==null||unit.Vehicle==null)return false;
  if(unit.HoldPosition||unit.Vehicle.MobilityDisabled||unit.Vehicle.Health<=0){States.Remove(unit);return false;}
  if(route==null||route.Count==0)return false;
  Vector3 goal=route[Math.Max(0,Math.Min(waypoint,route.Count-1))],position=unit.Vehicle.Mount.HullPosition;
  if(!Finite(goal)||!Finite(position)||!Finite(previous))return false;
  State state=States.GetOrCreateValue(unit);Goal key=Key(goal);Leg leg;Quaternion rotation=unit.Vehicle.Mount.HullRotation;
  if(!state.Legs.TryGetValue(key,out leg)){
   // Goal changes establish a reference but never themselves earn progress.
   // Remember recent high-waters, so alternating goals cannot recycle credit.
   if(state.Order.Count>=128)state.Legs.Remove(state.Order.Dequeue());
   leg=new Leg{Distance=Distance(previous,goal),Heading=Heading(previous,state.HadRotation?state.LastRotation:rotation,goal)};
   state.Legs[key]=leg;state.Order.Enqueue(key);
  }
  double distance=Distance(position,goal),heading=Heading(position,rotation,goal);
  bool moved=leg.Distance-distance>.05;
  double improvement=leg.Heading-heading;
  double rotationImprovement=Heading(position,state.HadRotation?state.LastRotation:rotation,goal)-heading;
  bool turned=improvement>=Math.Max(.001,Math.Min(5,turnRate))&&rotationImprovement>1e-5&&state.HeadingBudget>0;
  if(moved){leg.Distance=distance;leg.Heading=heading;state.HeadingBudget=180;}
  else if(turned){leg.Heading=heading;state.HeadingBudget=Math.Max(0,state.HeadingBudget-improvement);}
  state.LastRotation=rotation;state.HadRotation=true;return moved||turned;
 }
 public static string Status(GroundUnitMotion unit){State state;if(!States.TryGetValue(unit,out state))return "progress unobserved";return "recentLegs="+state.Legs.Count+" headingCreditDegrees="+state.HeadingBudget.ToString("F1");}
}
}
