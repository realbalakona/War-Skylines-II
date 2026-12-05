using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;

namespace WarSkylinesII.Strategic
{
	internal static class StoryCoalitionRules
	{
		internal sealed class Selection
		{
			internal string[] Allies;

			internal string[] Enemies;

			internal int PrimaryEnemyCode;
		}

		internal static Selection Build(StoryConflict conflict, StoryFaction side, string home, DateTime date)
		{
			if (conflict == null || side == null || conflict.Side(side.Id) == null)
			{
				return null;
			}
			HashSet<string> hashSet = new HashSet<string>(side.NationIds, StringComparer.Ordinal);
			hashSet.Add(home);
			HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
			if (StoryCampaignCatalog.ActiveConflicts(date).Contains(conflict))
			{
				string[] nationIds = ((conflict.SideA == side) ? conflict.SideB : conflict.SideA).NationIds;
				foreach (string item in nationIds)
				{
					hashSet2.Add(item);
				}
			}
			if (hashSet2.Contains(home))
			{
				return null;
			}
			hashSet2.ExceptWith(hashSet);
			hashSet2.Remove("CST");
			hashSet2.Remove("");
			hashSet.Remove("");
			string[] array = hashSet.OrderBy((string x) => x, StringComparer.Ordinal).ToArray();
			string[] array2 = hashSet2.OrderBy((string x) => x, StringComparer.Ordinal).ToArray();
			if (string.Join("|", array).Length > 480 || string.Join("|", array2).Length > 480)
			{
				return null;
			}
			string text = ((conflict.SideA == side) ? conflict.SideB : conflict.SideA).NationIds.FirstOrDefault(hashSet2.Contains) ?? array2.FirstOrDefault();
			return new Selection
			{
				Allies = array,
				Enemies = array2,
				PrimaryEnemyCode = ((!string.IsNullOrEmpty(text)) ? NationRegistry.PackCode(text) : 0)
			};
		}

		internal static bool Contains(FixedString512Bytes list, string nation)
		{
			if (!string.IsNullOrEmpty(nation))
			{
				return list.ToString().Split('|').Contains(nation);
			}
			return false;
		}
	}
}
