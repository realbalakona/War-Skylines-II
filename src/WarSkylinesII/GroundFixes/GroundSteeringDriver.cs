using System.Numerics;
namespace GroundInvasion {public static class GroundSteeringDriver {
 // Vehicles behind the desired travel plane must not steer a leader off its route.
 // Original forward braking and pairwise swept-clearance checks remain active.
 public static float FilterLateral(float lateral,Vector3 delta,Vector3 desired){return Vector3.Dot(delta,desired)<=0?0:lateral;}
}}
