using System;
using System.Runtime.CompilerServices;
using Game.Simulation;
using Host=WarSkylinesII.GroundIntegration.GroundInvasionSystem;

namespace GroundInvasion
{
 // Fix48: pure time-scaling rule (offline testable).
 public static class GroundTimeScale
 {
  // The host advances in fixed 1/60 s ticks, at most 16 per frame; never hand it more than that.
  public const float MaximumFrameSeconds=16f/60f-1e-4f,MaximumSpeed=8f;
  // Real frame seconds times the simulation's achieved speed (0 when paused, ~1/2/3 at 1x/2x/3x,
  // lower when the game itself throttles the simulation).
  public static float Apply(float realSeconds,float simulationSpeed)
  {
   if(float.IsNaN(realSeconds)||float.IsInfinity(realSeconds)||realSeconds<=0)return 0;
   if(float.IsNaN(simulationSpeed)||float.IsInfinity(simulationSpeed)||simulationSpeed<=0)return 0;
   return Math.Min(MaximumFrameSeconds,realSeconds*Math.Min(MaximumSpeed,simulationSpeed));
  }
 }
}

namespace WarSkylinesII.Navigation
{
 // Fix48: the ground host's OnUpdate read World.Time.DeltaTime (real seconds), so vehicles ignored the
 // game's 2x/3x speed and kept moving while the game was paused only by the mod's own pause flag. The
 // patcher routes that value through Scale, which applies SimulationSystem.smoothSpeed - the same
 // achieved speed the game's own simulation steps with. Main thread only.
 public static class GroundTimeDriver
 {
  sealed class Context{public SimulationSystem Simulation;}
  static readonly ConditionalWeakTable<Host,Context> Contexts=new ConditionalWeakTable<Host,Context>();
  public static float LastSpeed{get;private set;}
  public static float Scale(float realSeconds,Host self)
  {
   if(self==null)return realSeconds;
   var context=Contexts.GetOrCreateValue(self);
   if(context.Simulation==null)context.Simulation=self.World.GetExistingSystemManaged<SimulationSystem>();
   // Without a simulation system (should not happen in a loaded city) keep the original real-time behaviour.
   if(context.Simulation==null){LastSpeed=1;return GroundInvasion.GroundTimeScale.Apply(realSeconds,1);}
   LastSpeed=context.Simulation.smoothSpeed;
   return GroundInvasion.GroundTimeScale.Apply(realSeconds,LastSpeed);
  }
 }
}
