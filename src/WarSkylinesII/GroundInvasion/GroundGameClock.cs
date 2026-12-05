using System;

namespace GroundInvasion
{
	public sealed class GroundGameClock
	{
		private bool set;

		private uint previous;

		public double Hours { get; private set; }

		public void Sample(uint frame, int ticksPerDay)
		{
			if (ticksPerDay <= 0)
			{
				throw new ArgumentOutOfRangeException("ticksPerDay");
			}
			if (!set)
			{
				set = true;
				previous = frame;
				return;
			}
			uint num = frame - previous;
			previous = frame;
			if (num <= (long)ticksPerDay * 30L)
			{
				Hours += (double)num * 24.0 / (double)ticksPerDay;
			}
		}
	}
}
