using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class GeopoliticsUiProjection
	{
		internal static string Build(EntityManager em, Entity city, WarSavePreferences prefs, GeopoliticsRuntimeState runtime, bool runtimeReady, long minuteKey, int resultSequence = 0, string resultTarget = "", string resultText = "", bool resultSuccess = false)
		{
			StringBuilder stringBuilder = new StringBuilder(98304);
			string text = CityStateDiplomacy.Home(in prefs);
			string text2 = ((prefs.StrategicEnemyRevealed != 0 || prefs.StrategicEnemySelectionMode == 1) ? NationRegistry.UnpackCode(prefs.StrategicEnemyNationCode) : string.Empty);
			stringBuilder.Append('{');
			stringBuilder.Append("\"ready\":true,");
			AppendString(stringBuilder, "baselineDate", StoryCoalitionService.Date((prefs.StrategicWorldEpochMinute > 1) ? prefs.StrategicWorldEpochMinute : minuteKey).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
			stringBuilder.Append(',');
			stringBuilder.Append("\"mode\":").Append(prefs.GeopoliticsMode).Append(',');
			stringBuilder.Append("\"viewMode\":").Append(prefs.StrategicWorldViewMode).Append(',');
			AppendString(stringBuilder, "homeId", text);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "enemyId", text2);
			stringBuilder.Append(',');
			stringBuilder.Append("\"revision\":").Append(runtimeReady ? runtime.Revision : 0).Append(',');
			stringBuilder.Append("\"minuteKey\":").Append(minuteKey).Append(',');
			stringBuilder.Append("\"activeStoryOrder\":").Append(runtimeReady ? runtime.LastStoryPhaseOrder : 0).Append(',');
			stringBuilder.Append("\"interactionSequence\":").Append(resultSequence).Append(',');
			AppendString(stringBuilder, "interactionTarget", resultTarget);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "interactionResult", resultText);
			stringBuilder.Append(',');
			stringBuilder.Append("\"interactionSuccess\":").Append(resultSuccess ? "true" : "false").Append(',');
			WarStoryCoalition warStoryCoalition = StoryCoalitionService.Load(em, city);
			StoryConflict storyConflict = StoryCampaignCatalog.ForSide(warStoryCoalition.SideId.ToString());
			AppendString(stringBuilder, "coalitionSide", (storyConflict != null && warStoryCoalition.Disposition == 1) ? storyConflict.Side(warStoryCoalition.SideId.ToString()).Label : string.Empty);
			stringBuilder.Append(',');
			stringBuilder.Append("\"coalitionNeutral\":").Append(StoryCoalitionService.IsNeutral(em, city) ? "true" : "false").Append(',');
			stringBuilder.Append("\"coalitionAllies\":[").Append(string.Join(",", from code in StoryCoalitionService.AllyCodes(em, city)
				select "\"" + NationRegistry.UnpackCode(code) + "\"")).Append("],");
			stringBuilder.Append("\"coalitionEnemies\":[").Append(string.Join(",", from code in StoryCoalitionService.EnemyCodes(em, city)
				select "\"" + NationRegistry.UnpackCode(code) + "\"")).Append("],");
			AppendCountries(em, city, stringBuilder, text, text2, minuteKey);
			stringBuilder.Append(',');
			AppendConflicts(stringBuilder, em, city, text, prefs, minuteKey);
			stringBuilder.Append(',');
			WorldWarLedger.AppendJson(stringBuilder, em, city, prefs, minuteKey);
			stringBuilder.Append(',');
			AppendStory(stringBuilder, prefs);
			stringBuilder.Append(',');
			AppendNews(stringBuilder, runtimeReady ? runtime.NewsEntries.ToString() : string.Empty);
			stringBuilder.Append(',');
			NavalFleetUiProjection.AppendJson(stringBuilder, em, city, prefs, minuteKey);
			stringBuilder.Append('}');
			return stringBuilder.ToString();
		}

		private static void AppendCountries(EntityManager em, Entity city, StringBuilder sb, string home, string enemy, long minuteKey)
		{
			WarSavePreferences relationPrefs = em.GetComponentData<WarSavePreferences>(city);
			List<DiplomaticAgreement> agreements = DiplomaticAgreements.Load(in relationPrefs);
			List<WorldNewsRecord> correspondence = WorldNewsService.Load(relationPrefs);
			WarDiplomaticCampaign warDiplomaticCampaign = (em.HasComponent<WarDiplomaticCampaign>(city) ? em.GetComponentData<WarDiplomaticCampaign>(city) : default(WarDiplomaticCampaign));
			sb.Append("\"countries\":[");
			for (int i = 0; i < GeopoliticsBaseline.Countries.Length; i++)
			{
				if (i > 0)
				{
					sb.Append(',');
				}
				GeopoliticsCountryData c = GeopoliticsBaseline.Countries[i];
				GeopoliticsRelationshipService.GetMetrics(em, city, home, c.Id, out var affinity, out var cooperation, out var tension, out var trust);
				bool flag = StoryCoalitionService.IsEnemy(em, city, c.Id);
				bool flag2 = StoryCoalitionService.IsAlly(em, city, c.Id);
				string value;
				if (c.Id == home)
				{
					value = "Home";
				}
				else if ((c.Id == enemy) | flag)
				{
					value = "Hostile";
				}
				else
				{
					value = (flag2 ? "Allied" : GeopoliticsBaseline.Stance(affinity, tension));
				}
				sb.Append('{');
				AppendString(sb, "id", c.Id);
				sb.Append(',');
				StringBuilder sb2 = sb;
				string value2;
				if (warDiplomaticCampaign.Enemy != NationRegistry.PackCode(c.Id) || warDiplomaticCampaign.Goal == 0)
				{
					value2 = "";
				}
				else
				{
					value2 = ((warDiplomaticCampaign.Goal == 1) ? "Defend sovereignty" : "Contain military pressure");
				}
				AppendString(sb2, "warGoal", value2);
				sb.Append(',');
				AppendString(sb, "name", c.Name);
				sb.Append(',');
				AppendString(sb, "region", c.Region);
				sb.Append(',');
				AppendString(sb, "tier", c.Tier);
				sb.Append(',');
				sb.Append("\"affinity\":").Append(affinity).Append(',');
				sb.Append("\"cooperation\":").Append(cooperation).Append(',');
				sb.Append("\"tension\":").Append(tension).Append(',');
				sb.Append("\"trust\":").Append(trust).Append(',');
				int[] values = GeopoliticsMilitaryAssessment.Get(c);
				sb.Append("\"militaryRank\":").Append(GeopoliticsMilitaryAssessment.Rank(c)).Append(',');
				sb.Append("\"militaryScore\":").Append(((double)GeopoliticsMilitaryAssessment.Score(c) / 100.0).ToString("0.##", CultureInfo.InvariantCulture)).Append(',');
				sb.Append("\"militaryTotal\":").Append(GeopoliticsBaseline.Countries.Length).Append(',');
				sb.Append("\"militaryProfiled\":").Append(GeopoliticsMilitaryAssessment.HasProfile(c.Id) ? "true" : "false").Append(',');
				sb.Append("\"militaryDimensions\":[").Append(string.Join(",", values)).Append("],");
				sb.Append("\"storyDiplomacyLocked\":").Append("false").Append(',');
				sb.Append("\"radarAgreement\":").Append(RadarSharingService.Has(relationPrefs, home, c.Id) ? "true" : "false").Append(',');
				sb.Append("\"radarSharing\":").Append(RadarSharingService.Active(em, city, home, c.Id) ? "true" : "false").Append(',');
				sb.Append("\"interactionCooldownUntil\":").Append(GeopoliticsRelationshipService.CooldownUntil(relationPrefs.GeopoliticsRelationshipEntries.ToString(), home, c.Id)).Append(',');
				Dictionary<string, DiplomaticAssessment> dictionary = NationDiplomacyAI.Actions.ToDictionary((string action) => action, (string action) => DiplomaticAgreements.Assess(em, city, home, c.Id, action, minuteKey, agreements, relationPrefs, new int[4] { affinity, cooperation, tension, trust }));
				Dictionary<string, DiplomaticAvailability> dictionary2 = dictionary.ToDictionary((KeyValuePair<string, DiplomaticAssessment> item) => item.Key, (KeyValuePair<string, DiplomaticAssessment> item) => DiplomaticAgreements.Availability(em, city, home, c.Id, item.Key, minuteKey, acceptingOffer: false, item.Value, relationPrefs, correspondence));
				sb.Append("\"actionAvailability\":{");
				int num = 0;
				foreach (KeyValuePair<string, DiplomaticAvailability> item in dictionary2)
				{
					if (num++ > 0)
					{
						sb.Append(',');
					}
					sb.Append('"').Append(item.Key).Append("\":{\"available\":")
						.Append(item.Value.Available ? "true" : "false")
						.Append(',');
					AppendString(sb, "reason", item.Value.Reason);
					sb.Append('}');
				}
				sb.Append("},");
				sb.Append("\"proposalChances\":{");
				num = 0;
				foreach (KeyValuePair<string, DiplomaticAssessment> item2 in dictionary)
				{
					if (num++ > 0)
					{
						sb.Append(',');
					}
					sb.Append('"').Append(item2.Key).Append("\":")
						.Append(item2.Value.Score);
				}
				sb.Append("},");
				sb.Append("\"proposalWillingness\":{");
				int num2 = 0;
				foreach (KeyValuePair<string, DiplomaticAssessment> item3 in dictionary)
				{
					if (num2++ > 0)
					{
						sb.Append(',');
					}
					StringBuilder sb3 = sb;
					string key = item3.Key;
					string value3;
					if (dictionary2[item3.Key].Available)
					{
						value3 = (DiplomaticAgreements.Unilateral(item3.Key) ? "Unilateral action - no consent required" : item3.Value.Willingness);
					}
					else
					{
						value3 = "Unavailable";
					}
					AppendString(sb3, key, value3);
				}
				sb.Append("},");
				sb.Append("\"proposalReasons\":{");
				num2 = 0;
				foreach (KeyValuePair<string, DiplomaticAssessment> item4 in dictionary)
				{
					if (num2++ > 0)
					{
						sb.Append(',');
					}
					AppendString(sb, item4.Key, item4.Value.Reasons);
				}
				sb.Append("},");
				sb.Append("\"proposalWouldAccept\":{");
				num2 = 0;
				foreach (KeyValuePair<string, DiplomaticAssessment> item5 in dictionary)
				{
					if (num2++ > 0)
					{
						sb.Append(',');
					}
					AppendString(sb, item5.Key, string.IsNullOrEmpty(item5.Value.WouldAccept) ? dictionary2[item5.Key].Reason : item5.Value.WouldAccept);
				}
				sb.Append("},");
				sb.Append("\"proposalDeltas\":{");
				num2 = 0;
				foreach (KeyValuePair<string, DiplomaticAssessment> item6 in dictionary)
				{
					if (num2++ > 0)
					{
						sb.Append(',');
					}
					int[] array = NationDiplomacyAI.Delta(item6.Value.Terms);
					array[3] = Math.Min(0, array[3]);
					if (item6.Key == "end_agreements" || item6.Key == "end_radar")
					{
						array = new int[4] { -10, 0, 10, -20 };
					}
					sb.Append('"').Append(item6.Key).Append("\":[")
						.Append(string.Join(",", array))
						.Append(']');
				}
				sb.Append("},");
				sb.Append("\"proposalDetails\":{");
				num2 = 0;
				foreach (KeyValuePair<string, DiplomaticAssessment> item7 in dictionary)
				{
					if (num2++ > 0)
					{
						sb.Append(',');
					}
					sb.Append('"').Append(item7.Key).Append("\":{");
					AppendString(sb, "name", DiplomaticAgreements.Name(item7.Value.Terms));
					sb.Append(",\"alternative\":").Append((item7.Value.Terms != item7.Key) ? "true" : "false").Append(",\"rows\":")
						.Append(DiplomaticAgreements.RowsJson(item7.Value.Terms, item7.Value.Hours))
						.Append('}');
				}
				sb.Append("},");
				sb.Append("\"proposalTerms\":{");
				num2 = 0;
				foreach (KeyValuePair<string, DiplomaticAssessment> item8 in dictionary)
				{
					if (num2++ > 0)
					{
						sb.Append(',');
					}
					AppendString(sb, item8.Key, DiplomaticAgreements.Effect(item8.Value.Terms, item8.Value.Hours));
				}
				sb.Append("},");
				sb.Append("\"agreements\":[");
				int num3 = 0;
				foreach (DiplomaticAgreement item9 in agreements.Where((DiplomaticAgreement x) => x.Pair == RadarSharingService.Key(home, c.Id)))
				{
					if (num3++ > 0)
					{
						sb.Append(',');
					}
					sb.Append('{');
					AppendString(sb, "action", item9.Action);
					sb.Append(',');
					AppendString(sb, "name", DiplomaticAgreements.Name(item9.Action));
					sb.Append(',');
					StringBuilder sb4 = sb;
					string value4;
					if (item9.State == 1 && item9.Until > minuteKey)
					{
						value4 = "Active";
					}
					else if (item9.State == 2 && item9.Until > minuteKey)
					{
						value4 = "Suspended";
					}
					else
					{
						value4 = ((item9.State == 4) ? "Broken" : "Expired");
					}
					AppendString(sb4, "status", value4);
					sb.Append(",\"until\":").Append(item9.Until).Append(',');
					AppendString(sb, "effect", DiplomaticAgreements.Effect(item9.Action, (int)((item9.Until - item9.Start) / 60)));
					sb.Append(",\"rows\":").Append(DiplomaticAgreements.RowsJson(item9.Action, (int)((item9.Until - item9.Start) / 60)));
					sb.Append('}');
				}
				sb.Append("],");
				AppendString(sb, "stance", value);
				sb.Append(',');
				AppendString(sb, "memberships", c.Memberships);
				sb.Append(',');
				AppendString(sb, "conflicts", (relationPrefs.GeopoliticsMode == 0) ? string.Join("|", from x in StoryCampaignCatalog.Conflicts
					where x.SideA.NationIds.Contains(c.Id) || x.SideB.NationIds.Contains(c.Id)
					select x.Id) : c.Conflicts);
				sb.Append(',');
				sb.Append("\"isHome\":").Append((c.Id == home) ? "true" : "false").Append(',');
				sb.Append("\"isAlly\":").Append(flag2 ? "true" : "false").Append(',');
				sb.Append("\"isEnemy\":").Append((flag || (!string.IsNullOrEmpty(enemy) && c.Id == enemy)) ? "true" : "false");
				sb.Append('}');
			}
			sb.Append(']');
		}

		private static void AppendConflicts(StringBuilder sb, EntityManager em, Entity city, string home, WarSavePreferences prefs, long minuteKey)
		{
			sb.Append("\"conflicts\":[");
			if (prefs.GeopoliticsMode == 0)
			{
				DateTime date = StoryCoalitionService.StoryDate(prefs, minuteKey);
				StoryConflict[] conflicts = StoryCampaignCatalog.Conflicts;
				foreach (StoryConflict storyConflict in conflicts)
				{
					if (sb[sb.Length - 1] != '[')
					{
						sb.Append(',');
					}
					StoryCampaignEvent storyCampaignEvent = StoryCampaignCatalog.Current(storyConflict, date);
					bool flag = StoryBranchService.AtWar(em, city, storyConflict, date);
					sb.Append('{');
					AppendString(sb, "id", storyConflict.Id);
					sb.Append(',');
					AppendString(sb, "name", storyConflict.Name);
					sb.Append(',');
					AppendString(sb, "type", "Fictional Story campaign");
					sb.Append(',');
					StringBuilder sb2 = sb;
					string value;
					if (storyCampaignEvent == null)
					{
						value = "Not started";
					}
					else
					{
						value = (flag ? "Active hostilities" : "Ceasefire / settlement");
					}
					AppendString(sb2, "status", value);
					sb.Append(',');
					AppendString(sb, "trend", (storyCampaignEvent != null) ? storyCampaignEvent.Title : storyConflict.Premise);
					sb.Append(',');
					AppendString(sb, "chapter", (storyCampaignEvent != null) ? storyCampaignEvent.Title : string.Empty);
					sb.Append(',');
					sb.Append("\"activeHostilities\":").Append(flag ? "true" : "false").Append(',');
					sb.Append("\"intensity\":").Append(flag ? (60 + storyConflict.Order % 4 * 10) : 0).Append(',');
					string[] array = StoryBranchService.SideMembers(em, city, storyConflict, sideA: true);
					string[] array2 = StoryBranchService.SideMembers(em, city, storyConflict, sideA: false);
					AppendString(sb, "stateParties", string.Join("|", array.Concat(array2).Distinct()));
					sb.Append(',');
					AppendString(sb, "sideA", string.Join("|", array));
					sb.Append(',');
					AppendString(sb, "sideB", string.Join("|", array2));
					sb.Append(',');
					AppendString(sb, "tags", "fictional|story|" + (flag ? "active_hostilities" : "ceasefire"));
					sb.Append(',');
					sb.Append("\"latitude\":").Append(storyConflict.Latitude.ToString("0.####", CultureInfo.InvariantCulture)).Append(',');
					sb.Append("\"longitude\":").Append(storyConflict.Longitude.ToString("0.####", CultureInfo.InvariantCulture)).Append(',');
					AppendString(sb, "location", storyConflict.Region);
					sb.Append(',');
					sb.Append("\"homeInvolved\":").Append((StoryBranchService.IsParticipant(em, city, storyConflict) || array.Contains(home) || array2.Contains(home)) ? "true" : "false");
					sb.Append('}');
				}
				sb.Append(']');
				return;
			}
			for (int j = 0; j < GeopoliticsBaseline.Conflicts.Length; j++)
			{
				if (j > 0)
				{
					sb.Append(',');
				}
				GeopoliticsConflictData conflict = GeopoliticsBaseline.Conflicts[j];
				sb.Append('{');
				AppendString(sb, "id", conflict.Id);
				sb.Append(',');
				AppendString(sb, "name", conflict.Name);
				sb.Append(',');
				AppendString(sb, "type", conflict.Type);
				sb.Append(',');
				AppendString(sb, "status", conflict.Status);
				sb.Append(',');
				AppendString(sb, "trend", conflict.Trend);
				sb.Append(',');
				sb.Append("\"intensity\":").Append(conflict.Intensity).Append(',');
				AppendString(sb, "stateParties", conflict.StateParties);
				sb.Append(',');
				DynamicSides(conflict.Id, out var sideA, out var sideB);
				AppendString(sb, "sideA", sideA);
				sb.Append(',');
				AppendString(sb, "sideB", sideB);
				sb.Append(',');
				AppendString(sb, "tags", conflict.GameplayTags);
				sb.Append(',');
				if (GeopoliticsBaseline.TryGetConflictLocation(conflict.Id, out var latitude, out var longitude, out var label))
				{
					sb.Append("\"latitude\":").Append(latitude.ToString("0.####", CultureInfo.InvariantCulture)).Append(',');
					sb.Append("\"longitude\":").Append(longitude.ToString("0.####", CultureInfo.InvariantCulture)).Append(',');
					AppendString(sb, "location", label);
					sb.Append(',');
				}
				sb.Append("\"homeInvolved\":").Append(GeopoliticsBaseline.ConflictContains(conflict, home) ? "true" : "false");
				sb.Append('}');
			}
			sb.Append(']');
		}

		internal static void DynamicSides(string id, out string sideA, out string sideB)
		{
			string id2 = null;
			sideA = (sideB = string.Empty);
			switch (id)
			{
			case "ukraine_war":
				id2 = "europe";
				break;
			case "iran_us_israel_conflict":
				id2 = "gulf";
				break;
			case "yemen_red_sea":
				id2 = "redsea";
				break;
			case "india_pakistan":
				id2 = "indus";
				break;
			case "south_china_sea":
				id2 = "reefs";
				break;
			case "taiwan_strait":
				id2 = "strait";
				break;
			case "korean_peninsula":
				id2 = "korea";
				break;
			case "drc_m23":
				id2 = "lakes";
				break;
			case "sahel_insurgency":
				id2 = "sahel";
				break;
			case "israel_palestine":
				sideA = "ISR";
				sideB = "PSE";
				return;
			case "armenia_azerbaijan":
				sideA = "ARM";
				sideB = "AZE";
				return;
			case "afghanistan_pakistan":
				sideA = "AFG";
				sideB = "PAK";
				return;
			}
			StoryConflict storyConflict = StoryCampaignCatalog.Find(id2);
			if (storyConflict != null)
			{
				sideA = storyConflict.SideA.Nations;
				sideB = storyConflict.SideB.Nations;
			}
		}

		private static void AppendStory(StringBuilder sb, WarSavePreferences prefs)
		{
			sb.Append("\"storyPhases\":[");
			for (int i = 0; i < GeopoliticsBaseline.StoryPhases.Length; i++)
			{
				GeopoliticsStoryPhaseData geopoliticsStoryPhaseData = GeopoliticsBaseline.StoryPhases[i];
				if (geopoliticsStoryPhaseData.Order > 0)
				{
					if (sb[sb.Length - 1] != '[')
					{
						sb.Append(',');
					}
					sb.Append('{');
					sb.Append("\"order\":").Append(geopoliticsStoryPhaseData.Order).Append(',');
					DateTime dateTime = StoryCoalitionService.Date(StoryCoalitionService.EventMinute(prefs, geopoliticsStoryPhaseData.StartDate));
					sb.Append("\"startYear\":").Append(dateTime.Year).Append(',');
					sb.Append("\"startMonth\":").Append(dateTime.Month).Append(',');
					sb.Append("\"startDay\":").Append(dateTime.Day).Append(',');
					AppendString(sb, "id", geopoliticsStoryPhaseData.Id);
					sb.Append(',');
					AppendString(sb, "title", geopoliticsStoryPhaseData.Title);
					sb.Append(',');
					AppendString(sb, "classification", geopoliticsStoryPhaseData.Classification);
					sb.Append(',');
					AppendString(sb, "summary", geopoliticsStoryPhaseData.Summary);
					sb.Append(',');
					AppendString(sb, "primary", geopoliticsStoryPhaseData.Primary);
					sb.Append(',');
					AppendString(sb, "secondary", geopoliticsStoryPhaseData.Secondary);
					sb.Append(',');
					AppendString(sb, "effects", geopoliticsStoryPhaseData.Effects);
					sb.Append('}');
				}
			}
			sb.Append(']');
		}

		private static void AppendNews(StringBuilder sb, string entries)
		{
			sb.Append("\"news\":[");
			if (!string.IsNullOrEmpty(entries))
			{
				string[] array = entries.Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
				bool flag = true;
				for (int num = array.Length - 1; num >= 0; num--)
				{
					string[] array2 = array[num].Split('\t');
					if (array2.Length >= 7)
					{
						if (!flag)
						{
							sb.Append(',');
						}
						flag = false;
						int.TryParse(array2[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
						long.TryParse(array2[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2);
						sb.Append('{');
						sb.Append("\"seq\":").Append(result).Append(',');
						sb.Append("\"minuteKey\":").Append(result2).Append(',');
						string value = string.Empty;
						if (result2 > 0)
						{
							try
							{
								value = new DateTime(result2 * 600000000).ToString("dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
							}
							catch
							{
								value = string.Empty;
							}
						}
						AppendString(sb, "date", value);
						sb.Append(',');
						AppendString(sb, "level", array2[2]);
						sb.Append(',');
						AppendString(sb, "kind", array2[3]);
						sb.Append(',');
						AppendString(sb, "headline", array2[4]);
						sb.Append(',');
						AppendString(sb, "body", array2[5]);
						sb.Append(',');
						AppendString(sb, "actors", array2[6]);
						sb.Append('}');
					}
				}
			}
			sb.Append(']');
		}

		private static void AppendString(StringBuilder sb, string name, string value)
		{
			sb.Append('"').Append(name).Append("\":\"");
			Escape(sb, value ?? string.Empty);
			sb.Append('"');
		}

		private static void Escape(StringBuilder sb, string value)
		{
			foreach (char c in value)
			{
				switch (c)
				{
				case '\\':
					sb.Append("\\\\");
					continue;
				case '"':
					sb.Append("\\\"");
					continue;
				case '\n':
					sb.Append("\\n");
					continue;
				case '\r':
					sb.Append("\\r");
					continue;
				case '\t':
					sb.Append("\\t");
					continue;
				}
				if (c < ' ')
				{
					StringBuilder stringBuilder = sb.Append("\\u");
					int num = c;
					stringBuilder.Append(num.ToString("x4", CultureInfo.InvariantCulture));
				}
				else
				{
					sb.Append(c);
				}
			}
		}
	}
}
