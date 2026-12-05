using System;
using System.Collections.Generic;

namespace GroundInvasion
{
	public static class GroundDirectHitPolicy
	{
		public const int MaximumAffectedVehicles = 12;

		public static bool Eligible(bool exists, bool vehicle, bool transform, bool removed, bool alreadyHandled, bool groundImpact, bool cityDamage)
		{
			if ((exists & vehicle & transform) && !removed && !alreadyHandled)
			{
				return !groundImpact | cityDamage;
			}
			return false;
		}

		public static bool IsDirect(bool radiusDirect, bool sameEntity)
		{
			return radiusDirect | sameEntity;
		}

		public static int RetainedSplashCount(int splashCount, bool hasDirect)
		{
			if (splashCount < 0)
			{
				throw new ArgumentOutOfRangeException("splashCount");
			}
			return Math.Min(splashCount, 12 - (hasDirect ? 1 : 0));
		}

		public static void TrimSplash<T>(List<T> hits)
		{
			int num = RetainedSplashCount(hits.Count, hasDirect: false);
			if (hits.Count > num)
			{
				hits.RemoveRange(num, hits.Count - num);
			}
		}

		public static void KeepDirectFirst<T>(List<T> hits, T direct, Predicate<T> sameIdentity)
		{
			for (int num = hits.Count - 1; num >= 0; num--)
			{
				if (sameIdentity(hits[num]))
				{
					hits.RemoveAt(num);
				}
			}
			int num2 = RetainedSplashCount(hits.Count, hasDirect: true);
			if (hits.Count > num2)
			{
				hits.RemoveRange(num2, hits.Count - num2);
			}
			hits.Insert(0, direct);
		}
	}
}
