using System.Diagnostics;
namespace GroundInvasion {
 // Native host supplies render-frame identity; core-only tests have no Unity dependency.
 public static class PlanningFrameBudget {
  static bool native;static int frame;static long used;public const double Milliseconds=2;
  public static void Begin(int id){if(!native||frame!=id){native=true;frame=id;used=0;}}
  public static double Remaining{get{return native?System.Math.Max(0,Milliseconds-used*1000.0/Stopwatch.Frequency):Milliseconds;}}
  public static void Charge(long ticks){if(native)used+=ticks;}
  public static void Pump(PlanningScheduler scheduler){double left=Remaining;if(left<=0)return;long start=Stopwatch.GetTimestamp();scheduler.Pump(left,4096);Charge(Stopwatch.GetTimestamp()-start);}
 }
}
