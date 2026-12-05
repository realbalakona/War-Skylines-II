using System.Diagnostics;

namespace GroundInvasion
{
	public sealed class GroundPerformanceSample
	{
		public long Calls;

		public long Ticks;

		public long PeakTicks;

		public long ExpandedNodes;

		public double Milliseconds => (double)Ticks * 1000.0 / (double)Stopwatch.Frequency;

		public double PeakMilliseconds => (double)PeakTicks * 1000.0 / (double)Stopwatch.Frequency;
	}
}
