using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class GeopoliticsRelationshipService
	{
		private const int MaxChars = 3800;

		internal const long PlayerInteractionCooldownMinutes = 360L;

		internal static void Ensure(EntityManager em, Entity city)
		{
			GeopoliticsPersistence.MigrateLegacy(em, city);
		}

		internal static void GetMetrics(EntityManager em, Entity city, string a, string b, out int affinity, out int cooperation, out int tension, out int trust)
		{
			GeopoliticsBaseline.GetFourMetrics(a, b, out affinity, out cooperation, out tension, out trust);
			if (!(city == Entity.Null) && em.Exists(city) && em.HasComponent<WarSavePreferences>(city))
			{
				GeopoliticsPersistence.MigrateLegacy(em, city);
				StoryCoalitionService.AdjustMetrics(em, city, a, b, ref affinity, ref cooperation, ref tension, ref trust);
				if (TryGetDelta(em.GetComponentData<WarSavePreferences>(city).GeopoliticsRelationshipEntries.ToString(), a, b, out var delta))
				{
					affinity = math.clamp(affinity + delta.Affinity, -100, 100);
					cooperation = math.clamp(cooperation + delta.Cooperation, 0, 100);
					tension = math.clamp(tension + delta.Tension, 0, 100);
					trust = math.clamp(trust + delta.Trust, 0, 100);
				}
			}
		}

		internal static long CooldownUntil(string entries, string home, string target)
		{
			if (!TryGetDelta(entries, home, target, out var delta) || delta.LastInteractionMinute <= 0)
			{
				return 0L;
			}
			return delta.LastInteractionMinute + 360;
		}

		internal static bool Apply(EntityManager em, Entity city, string a, string b, int affinity, int cooperation, int tension, int trust, long minuteKey, bool markInteraction)
		{
			a = NormalizeActor(a);
			b = NormalizeActor(b);
			if (city == Entity.Null || !em.Exists(city) || string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b)
			{
				return false;
			}
			Ensure(em, city);
			if (!em.HasComponent<WarSavePreferences>(city))
			{
				return false;
			}
			Dictionary<string, GeopoliticsRelationshipDelta> dictionary = Parse(em.GetComponentData<WarSavePreferences>(city).GeopoliticsRelationshipEntries.ToString());
			string key = PairKey(a, b);
			dictionary.TryGetValue(key, out var value);
			GeopoliticsBaseline.GetFourMetrics(a, b, out var affinity2, out var cooperation2, out var tension2, out var trust2);
			StoryCoalitionService.AdjustMetrics(em, city, a, b, ref affinity2, ref cooperation2, ref tension2, ref trust2);
			value.Affinity = math.clamp(math.clamp(affinity2 + value.Affinity, -100, 100) + affinity, -100, 100) - affinity2;
			value.Cooperation = math.clamp(math.clamp(cooperation2 + value.Cooperation, 0, 100) + cooperation, 0, 100) - cooperation2;
			value.Tension = math.clamp(math.clamp(tension2 + value.Tension, 0, 100) + tension, 0, 100) - tension2;
			value.Trust = math.clamp(math.clamp(trust2 + value.Trust, 0, 100) + trust, 0, 100) - trust2;
			if (markInteraction)
			{
				value.LastInteractionMinute = Math.Max(value.LastInteractionMinute, minuteKey);
			}
			dictionary[key] = value;
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			string text = Serialize(dictionary);
			if (text == null)
			{
				return false;
			}
			componentData.GeopoliticsRelationshipEntries = new FixedString4096Bytes(text);
			componentData.GeopoliticsRelationshipRevision++;
			componentData.GeopoliticsRevision++;
			em.SetComponentData(city, componentData);
			UiTelemetryRevision.MarkPersistence();
			return true;
		}

		internal static bool TryPlayerInteraction(EntityManager em, Entity city, long minuteKey, string home, string target, string action, out string result)
		{
			return NationDiplomacyAI.Propose(em, city, minuteKey, NormalizeActor(home), NormalizeActor(target), (action ?? string.Empty).Trim().ToLowerInvariant(), out result);
		}

		private static bool ShareConflict(GeopoliticsCountryData a, GeopoliticsCountryData b)
		{
			if (string.IsNullOrEmpty(a.Conflicts) || string.IsNullOrEmpty(b.Conflicts))
			{
				return false;
			}
			string[] array = a.Conflicts.Split('|');
			string[] array2 = b.Conflicts.Split('|');
			for (int i = 0; i < array.Length; i++)
			{
				for (int j = 0; j < array2.Length; j++)
				{
					if (!string.IsNullOrEmpty(array[i]) && string.Equals(array[i], array2[j], StringComparison.OrdinalIgnoreCase))
					{
						return true;
					}
				}
			}
			return false;
		}

		private static Dictionary<string, GeopoliticsRelationshipDelta> Parse(string text)
		{
			Dictionary<string, GeopoliticsRelationshipDelta> dictionary = new Dictionary<string, GeopoliticsRelationshipDelta>(StringComparer.OrdinalIgnoreCase);
			if (string.IsNullOrEmpty(text))
			{
				return dictionary;
			}
			string[] array = text.Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split('\t');
				if (array2.Length >= 6 && int.TryParse(array2[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && int.TryParse(array2[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) && int.TryParse(array2[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) && int.TryParse(array2[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result4) && long.TryParse(array2[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result5))
				{
					dictionary[array2[0]] = new GeopoliticsRelationshipDelta
					{
						Affinity = result,
						Cooperation = result2,
						Tension = result3,
						Trust = result4,
						LastInteractionMinute = result5
					};
				}
			}
			return dictionary;
		}

		internal static bool TryGetDelta(string text, string a, string b, out GeopoliticsRelationshipDelta delta)
		{
			return Parse(text).TryGetValue(PairKey(NormalizeActor(a), NormalizeActor(b)), out delta);
		}

		private static string Serialize(Dictionary<string, GeopoliticsRelationshipDelta> map)
		{
			List<string> list = new List<string>(map.Keys);
			list.Sort(StringComparer.OrdinalIgnoreCase);
			StringBuilder stringBuilder = new StringBuilder(3800);
			for (int i = 0; i < list.Count; i++)
			{
				GeopoliticsRelationshipDelta geopoliticsRelationshipDelta = map[list[i]];
				string text = list[i] + "\t" + geopoliticsRelationshipDelta.Affinity.ToString(CultureInfo.InvariantCulture) + "\t" + geopoliticsRelationshipDelta.Cooperation.ToString(CultureInfo.InvariantCulture) + "\t" + geopoliticsRelationshipDelta.Tension.ToString(CultureInfo.InvariantCulture) + "\t" + geopoliticsRelationshipDelta.Trust.ToString(CultureInfo.InvariantCulture) + "\t" + geopoliticsRelationshipDelta.LastInteractionMinute.ToString(CultureInfo.InvariantCulture);
				if (stringBuilder.Length + text.Length + 1 > 3800)
				{
					return null;
				}
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append('\n');
				}
				stringBuilder.Append(text);
			}
			return stringBuilder.ToString();
		}

		private static string PairKey(string a, string b)
		{
			if (string.Compare(a, b, StringComparison.OrdinalIgnoreCase) > 0)
			{
				return b + "/" + a;
			}
			return a + "/" + b;
		}

		private static string NormalizeActor(string id)
		{
			return (id ?? string.Empty).Trim().ToUpperInvariant();
		}
	}
}
