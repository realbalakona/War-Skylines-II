using GroundInvasion;
using GroundInvasion.Unity;

namespace WarSkylinesII.GroundIntegration
{
	public static class GroundModelLoadProfiler
	{
		public static GroundVehicleVisual Done(GroundVehicleVisual visual, long started)
		{
			GroundPerformanceRuntime.Record(2, started, 0);
			return visual;
		}
	}
}
