using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class RadarSharingService
	{
		internal static string Key(string a, string b)
		{
			if (string.CompareOrdinal(a, b) >= 0)
			{
				return b + ":" + a;
			}
			return a + ":" + b;
		}

		internal static bool Has(WarSavePreferences p, string a, string b)
		{
			return p.RadarSharingPairs.ToString().Split('|').Contains(Key(a, b));
		}

		internal static bool Eligible(EntityManager em, Entity city, string a, string b)
		{
			GeopoliticsRelationshipService.GetMetrics(em, city, a, b, out var _, out var cooperation, out var tension, out var trust);
			em.GetComponentData<WarSavePreferences>(city);
			if (trust >= 75 && cooperation >= 65)
			{
				return tension <= 35;
			}
			return false;
		}

		internal static bool Active(EntityManager em, Entity city, string a, string b)
		{
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			if (!Has(componentData, a, b) || DiplomaticAgreements.SecurityStandDown(componentData, a, b, 0L))
			{
				return false;
			}
			if (componentData.StrategicEnemyRevealed == 0 && componentData.StrategicEnemySelectionMode != 1 && (a == NationRegistry.UnpackCode(componentData.StrategicEnemyNationCode) || b == NationRegistry.UnpackCode(componentData.StrategicEnemyNationCode)))
			{
				return false;
			}
			GeopoliticsRelationshipService.GetMetrics(em, city, a, b, out var _, out var cooperation, out var tension, out var trust);
			if (trust >= 60 && cooperation >= 50)
			{
				return tension <= 55;
			}
			return false;
		}

		internal static bool Set(EntityManager em, Entity city, string a, string b, bool enabled)
		{
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			List<string> list = (from x in componentData.RadarSharingPairs.ToString().Split('|')
				where x.Length == 7
				select x).Distinct().ToList();
			string item = Key(a, b);
			list.Remove(item);
			if (enabled)
			{
				if (list.Count >= 48)
				{
					return false;
				}
				list.Add(item);
			}
			componentData.RadarSharingPairs = new FixedString512Bytes(string.Join("|", list.OrderBy((string x) => x)));
			componentData.GeopoliticsRevision++;
			em.SetComponentData(city, componentData);
			UiTelemetryRevision.MarkPersistence();
			return true;
		}
	}
}
