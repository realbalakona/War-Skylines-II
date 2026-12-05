using System;

namespace WarSkylinesII.Defense
{
	public static class GroundRadarRangePolicy
	{
		private static float Safe(float value)
		{
			if (!float.IsNaN(value) && !float.IsInfinity(value) && !(value < 0f))
			{
				return value;
			}
			return 0f;
		}

		public static GroundRadarRanges Effective(GroundRadarRanges stored, GroundRadarRanges canonical, bool hasCanonical, float damageMultiplier)
		{
			GroundRadarRanges groundRadarRanges = (hasCanonical ? canonical : stored);
			float num = Math.Min(1f, Safe(damageMultiplier));
			return new GroundRadarRanges(Safe(groundRadarRanges.Detection) * num, Safe(groundRadarRanges.Track) * num, Safe(groundRadarRanges.Classification) * num);
		}
	}
}
