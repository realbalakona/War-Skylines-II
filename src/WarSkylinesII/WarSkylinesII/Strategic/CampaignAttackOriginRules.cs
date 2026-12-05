using System;
using System.Collections.Generic;

namespace WarSkylinesII.Strategic
{
	internal static class CampaignAttackOriginRules
	{
		internal static int Select(int primary, int home, int[] enemies, bool aligned, bool neutral, int attackId, Func<int, bool> blocked)
		{
			if (neutral)
			{
				return 0;
			}
			SortedSet<int> sortedSet = new SortedSet<int>();
			if (enemies != null)
			{
				foreach (int num in enemies)
				{
					if (num != 0 && num != home && (blocked == null || !blocked(num)))
					{
						sortedSet.Add(num);
					}
				}
			}
			if (!aligned && primary != 0 && primary != home && (blocked == null || !blocked(primary)))
			{
				sortedSet.Add(primary);
			}
			if (sortedSet.Count == 0)
			{
				return 0;
			}
			int num2 = (int)((uint)Math.Max(0, attackId - 1) % (uint)sortedSet.Count);
			int num3 = 0;
			foreach (int item in sortedSet)
			{
				if (num3++ == num2)
				{
					return item;
				}
			}
			return 0;
		}
	}
}
