using System;

namespace GroundInvasion
{
	public static class GroundSpawnMarkerTiming
	{
		public const float DurationSeconds = 15f;

		public const float BlinkIntervalSeconds = 0.25f;

		public const float FlareRiseSeconds = 1.25f;

		public static bool IsActive(float elapsedSeconds)
		{
			if (elapsedSeconds >= 0f)
			{
				return elapsedSeconds < 15f;
			}
			return false;
		}

		public static bool IsOutlineVisible(float elapsedSeconds)
		{
			if (!IsActive(elapsedSeconds))
			{
				return false;
			}
			return ((int)Math.Floor(elapsedSeconds / 0.25f) & 1) == 0;
		}

		public static float FlareRise01(float elapsedSeconds)
		{
			if (elapsedSeconds <= 0f)
			{
				return 0f;
			}
			if (elapsedSeconds >= 1.25f)
			{
				return 1f;
			}
			return elapsedSeconds / 1.25f;
		}
	}
}
