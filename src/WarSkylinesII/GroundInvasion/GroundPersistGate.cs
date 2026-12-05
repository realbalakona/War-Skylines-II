using System;
using System.Runtime.InteropServices;

namespace GroundInvasion
{
	public sealed class GroundPersistGate
	{
		private bool written;

		private ulong critical;

		private ulong timers;

		private ulong pendingCritical;

		private ulong pendingTimers;

		private double at;

		private double pendingAt;

		public long Writes { get; private set; }

		public long Skips { get; private set; }

		public bool ShouldWrite(ulong structure, ulong timerState, double now, [Optional] bool force)
		{
			if (double.IsNaN(now) || double.IsInfinity(now) || now < 0.0)
			{
				throw new ArgumentOutOfRangeException("now");
			}
			if (!force && written && structure == critical && !(now < at) && (timerState == timers || !(now - at >= 1.0)))
			{
				Skips++;
				return false;
			}
			pendingCritical = structure;
			pendingTimers = timerState;
			pendingAt = now;
			return true;
		}

		public void Commit()
		{
			written = true;
			critical = pendingCritical;
			timers = pendingTimers;
			at = pendingAt;
			Writes++;
		}
	}
}
