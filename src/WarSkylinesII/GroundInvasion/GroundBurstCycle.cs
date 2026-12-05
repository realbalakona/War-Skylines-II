using System;

namespace GroundInvasion
{
	public sealed class GroundBurstCycle
	{
		private readonly int count;

		private readonly float pause;

		private int fired;

		private float remaining;

		public bool Ready => remaining <= 0f;

		public GroundBurstCycle(int rounds, float pauseSeconds)
		{
			count = Math.Max(1, rounds);
			pause = Math.Max(0f, pauseSeconds);
		}

		public void Advance(float dt)
		{
			remaining = Math.Max(0f, remaining - dt);
		}

		public void CommittedShot()
		{
			if (++fired >= count)
			{
				fired = 0;
				remaining = pause;
			}
		}
	}
}
