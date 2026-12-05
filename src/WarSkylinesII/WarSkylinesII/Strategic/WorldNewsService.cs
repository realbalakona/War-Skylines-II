using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class WorldNewsService
	{
		internal const int MaxReports = 32;

		internal static string Clean(string value, int max)
		{
			string text = (value ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')
				.Trim();
			if (text.Length <= max)
			{
				return text;
			}
			int num = text.LastIndexOf(' ', max - 1);
			return text.Substring(0, (num > max / 2) ? num : (max - 1)).TrimEnd() + "â€¦";
		}

		internal static string Classify(string level, string kind)
		{
			if (!(level == "WORLD"))
			{
				switch (kind)
				{
				case "civilian_casualties":
					if (level == "MAJOR")
					{
						break;
					}
					goto default;
				case "world_crisis":
				case "major_war":
				case "ceasefire":
				case "strategic_breakthrough":
				case "strike_arrival":
					break;
				default:
					if (!(level == "MAJOR") && !(level == "WATCH"))
					{
						return "MINOR";
					}
					return "MAJOR";
				}
			}
			return "WORLD";
		}

		internal static List<WorldNewsRecord> Load(WarSavePreferences prefs)
		{
			if (!prefs.HasWorldNewsArchive)
			{
				return Legacy(prefs);
			}
			try
			{
				using MemoryStream stream = new MemoryStream(Convert.FromBase64String(prefs.WorldNewsArchive.ToString()));
				using DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress);
				using MemoryStream memoryStream = new MemoryStream();
				byte[] array = new byte[2048];
				int num;
				while ((num = deflateStream.Read(array, 0, array.Length)) > 0)
				{
					if (memoryStream.Length + num > 65536)
					{
						throw new InvalidDataException();
					}
					memoryStream.Write(array, 0, num);
				}
				return Parse(Encoding.UTF8.GetString(memoryStream.ToArray()));
			}
			catch
			{
				return Legacy(prefs);
			}
		}

		private static List<WorldNewsRecord> Legacy(WarSavePreferences p)
		{
			List<WorldNewsRecord> list = new List<WorldNewsRecord>();
			string[] array = p.GeopoliticsNewsEntries.ToString().Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split('\t');
				if (array2.Length >= 7 && int.TryParse(array2[0], out var result) && long.TryParse(array2[1], out var result2))
				{
					list.Add(new WorldNewsRecord
					{
						Id = result,
						Minute = result2,
						Tier = Classify(array2[2], array2[3]),
						Kind = array2[3],
						Title = array2[4],
						Fact = array2[5],
						Actors = array2[6],
						Choice = "historical"
					});
				}
			}
			return list;
		}

		internal static List<WorldNewsRecord> Parse(string text)
		{
			List<WorldNewsRecord> list = new List<WorldNewsRecord>();
			HashSet<int> hashSet = new HashSet<int>();
			string[] array = text.Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split('\t');
				if (array2.Length == 9 && int.TryParse(array2[0], out var result) && result > 0 && long.TryParse(array2[1], out var result2) && hashSet.Add(result) && (!(array2[2] != "MINOR") || !(array2[2] != "MAJOR") || !(array2[2] != "WORLD")))
				{
					list.Add(new WorldNewsRecord
					{
						Id = result,
						Minute = result2,
						Tier = array2[2],
						Kind = array2[3],
						Actors = array2[4],
						Title = array2[5],
						Fact = array2[6].Replace('\u001e', '\n'),
						Choice = array2[7],
						Snoozed = (array2[8] == "1")
					});
				}
			}
			return list.OrderBy((WorldNewsRecord r) => r.Id).Take(32).ToList();
		}

		private static string Pack(List<WorldNewsRecord> list)
		{
			string s = string.Join("\n", list.Select((WorldNewsRecord r) => r.Id + "\t" + r.Minute + "\t" + r.Tier + "\t" + Clean(r.Kind, 32) + "\t" + Clean(r.Actors, 64) + "\t" + Clean(r.Title, 160) + "\t" + Clean(r.Fact.Replace('\n', '\u001e'), 1600) + "\t" + Clean(r.Choice, 32) + "\t" + (r.Snoozed ? "1" : "0")));
			using MemoryStream memoryStream = new MemoryStream();
			using (DeflateStream deflateStream = new DeflateStream(memoryStream, CompressionLevel.Optimal, leaveOpen: true))
			{
				byte[] bytes = Encoding.UTF8.GetBytes(s);
				deflateStream.Write(bytes, 0, bytes.Length);
			}
			return Convert.ToBase64String(memoryStream.ToArray());
		}

		internal static void Save(EntityManager em, Entity city, List<WorldNewsRecord> records)
		{
			List<WorldNewsRecord> list = records.OrderBy((WorldNewsRecord r) => r.Id).ToList();
			string text = Pack(list);
			int num = 0;
			while (list.Count > 32 || text.Length > 3800)
			{
				int num2 = list.FindIndex((WorldNewsRecord r) => r.Tier != "WORLD" || !string.IsNullOrEmpty(r.Choice));
				if (num2 < 0)
				{
					num2 = list.FindIndex((WorldNewsRecord r) => r.Kind != "citystate_alignment" && r.Kind != "story_branch" && !r.Kind.StartsWith("offer_") && !r.Kind.StartsWith("counter_"));
					if (num2 < 0)
					{
						num2 = 0;
					}
					num++;
				}
				list.RemoveAt(num2);
				text = Pack(list);
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			componentData.WorldNewsArchive = new FixedString4096Bytes(text);
			componentData.WorldNewsRevision++;
			componentData.WorldNewsExpiredPending += num;
			em.SetComponentData(city, componentData);
			UiTelemetryRevision.MarkPersistence();
		}

		internal static void Record(EntityManager em, Entity city, int id, long minute, string level, string kind, string title, string fact, string actors)
		{
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			List<WorldNewsRecord> list = Load(p);
			list.RemoveAll((WorldNewsRecord r) => r.Id == id);
			string hidden = ((p.StrategicEnemyRevealed == 0 && p.StrategicEnemySelectionMode != 1) ? NationRegistry.UnpackCode(p.StrategicEnemyNationCode) : "");
			if (!string.IsNullOrEmpty(hidden) && (kind == "attack_wave" || kind == "strike_arrival") && (actors ?? "").Split('|').Contains(CityStateDiplomacy.Home(in p)))
			{
				if (GeopoliticsBaseline.TryGetCountry(hidden, out var data))
				{
					title = (title ?? "").Replace(data.Name, "an unidentified actor");
					fact = (fact ?? "").Replace(data.Name, "an unidentified actor");
				}
				actors = string.Join("|", from a in (actors ?? "").Split('|')
					where a != hidden
					select a);
			}
			string text = Classify((level ?? "").ToUpperInvariant(), kind);
			if (kind == "attack_wave" || kind == "strike_arrival")
			{
				text = ((p.WorldNewsThreatSeen != 0 || list.Any((WorldNewsRecord r) => r.Kind == "attack_wave" || r.Kind == "strike_arrival")) ? "MAJOR" : "WORLD");
				WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
				componentData.WorldNewsThreatSeen = 1;
				em.SetComponentData(city, componentData);
			}
			bool flag = kind == "citystate_alignment" || kind == "story_branch" || kind.StartsWith("offer_") || kind.StartsWith("counter_") || kind == "diplomacy_rejected";
			if (text == "WORLD")
			{
				WarNewsCadence state = NewsCadence.Read(em, city);
				if (!flag && state.LastWorld > 0 && minute - state.LastWorld < 5760)
				{
					text = "MAJOR";
				}
				else
				{
					state.LastWorld = minute;
					NewsCadence.Store(em, city, state);
				}
			}
			list.Add(new WorldNewsRecord
			{
				Id = id,
				Minute = minute,
				Tier = text,
				Kind = Clean(kind, 32),
				Title = Clean(title, 160),
				Fact = Clean((fact ?? "").Replace('\n', '\u001e'), 1600).Replace('\u001e', '\n'),
				Actors = Clean(actors, 64)
			});
			Save(em, city, list);
		}

		internal static string ActorNames(WorldNewsRecord r)
		{
			List<string> list = new List<string>();
			string[] array = (r.Actors ?? "").Split('|');
			for (int i = 0; i < array.Length; i++)
			{
				if (GeopoliticsBaseline.TryGetCountry(array[i], out var data))
				{
					list.Add(data.Name);
				}
			}
			if (list.Count <= 0)
			{
				return "the affected region";
			}
			return string.Join(", ", list.Take(3));
		}

		internal static uint Seed(WorldNewsRecord r)
		{
			uint num = 2166136261u;
			string text = r.Kind + ":" + r.Id + ":" + r.Minute;
			foreach (char c in text)
			{
				num = (num ^ c) * 16777619;
			}
			return num;
		}

		internal static string Pick(string[] values, uint seed, int salt = 0)
		{
			return values[(int)((uint)((int)seed + salt) % values.Length)];
		}

		internal static string Topic(WorldNewsRecord r)
		{
			string text = r.Kind ?? "";
			string text2;
			if (text.StartsWith("offer_"))
			{
				text2 = text.Substring(6);
			}
			else if (text.StartsWith("counter_"))
			{
				text2 = text.Substring(8);
			}
			else if (text.StartsWith("ai_"))
			{
				text2 = text.Substring(3);
			}
			else
			{
				text2 = (text.StartsWith("signed_") ? text.Substring(7) : text);
			}
			switch (text2)
			{
			case "sanctions":
			case "lift_sanctions":
				return "crisis";
			case "share_radar":
			case "end_radar":
				return "radar_sharing";
			case "joint_exercise":
			case "humanitarian_corridor":
			case "incident_hotline":
				return text2;
			default:
				if (text.Contains("humanitarian") || text.Contains("casualt"))
				{
					return "humanitarian";
				}
				if (text.Contains("truce") || text == "ceasefire")
				{
					return "diplomacy";
				}
				if (text.Contains("trade") || text == "logistics_brief")
				{
					return "logistics";
				}
				if (!text.Contains("radar") && !text.Contains("intelligence"))
				{
					switch (text)
					{
					case "situation_update":
					case "dynamic_conflict":
						break;
					case "fictional_story":
					case "world_crisis":
					case "major_war":
						return "crisis";
					default:
						if (text.Contains("exercise") || text.Contains("attack") || text.Contains("strike") || text.Contains("intercept"))
						{
							return "defense";
						}
						if (!(text == "civil_defense_brief"))
						{
							return "diplomacy";
						}
						return "civil";
					}
				}
				return "intelligence";
			}
		}

		private static string ArchivedAction(WorldNewsRecord r)
		{
			if (r.Kind.StartsWith("signed_"))
			{
				return r.Kind.Substring(7);
			}
			if (r.Kind != "agreement_signed")
			{
				return null;
			}
			return NationDiplomacyAI.Actions.FirstOrDefault((string a) => (r.Title ?? "").IndexOf(DiplomaticAgreements.Name(a), StringComparison.OrdinalIgnoreCase) >= 0);
		}

		private static string CountryName(string id)
		{
			return DiplomacyDispatchCatalog.NationName(id);
		}

		internal static string Headline(WorldNewsRecord r)
		{
			string text = ArchivedAction(r);
			string[] array = (r.Actors ?? "").Split('|');
			if (text != null && array.Length >= 2)
			{
				return DiplomacyDispatchCatalog.PublicHeadline(text, CountryName(array[0]), CountryName(array[1]), r.Minute);
			}
			if (r.Kind == "offer_sanctions" || r.Kind == "counter_sanctions")
			{
				return "Sanctions decision awaiting authorisation";
			}
			if (!string.IsNullOrEmpty(r.Title))
			{
				return char.ToUpperInvariant(r.Title[0]) + r.Title.Substring(1);
			}
			return "News update";
		}

		internal static bool IsPrivate(WorldNewsRecord r)
		{
			if (!r.Kind.StartsWith("offer_") && !r.Kind.StartsWith("counter_"))
			{
				return r.Kind == "diplomacy_rejected";
			}
			return true;
		}

		internal static string Summary(WorldNewsRecord r)
		{
			if (r.Kind == "offer_sanctions" || r.Kind == "counter_sanctions")
			{
				return "Economic restrictions are awaiting a decision by the issuing government. Sanctions are unilateral; the targeted government is not being asked to agree.";
			}
			string text = ArchivedAction(r);
			string[] array = (r.Actors ?? "").Split('|');
			if (text != null && array.Length >= 2)
			{
				return DiplomacyDispatchCatalog.Announcement(text, CountryName(array[0]), CountryName(array[1]), 2);
			}
			if (IsPrivate(r))
			{
				return "CONFIDENTIAL DIPLOMATIC CORRESPONDENCE\n\n" + r.Fact;
			}
			return r.Fact;
		}

		internal static List<WorldNewsChoice> Choices(WorldNewsRecord r, string home, long now = 0L, long storyMinute = 0L)
		{
			List<WorldNewsChoice> list = new List<WorldNewsChoice>();
			if (r.Kind == "offer_improve_relations" || r.Kind == "counter_improve_relations")
			{
				return new List<WorldNewsChoice>
				{
					new WorldNewsChoice
					{
						Id = "acknowledge",
						Label = "File the correspondence.",
						Explanation = "This old outreach notice does not require a treaty. No additional effects are applied; diplomatic outreach can be sent from the nation panel."
					}
				};
			}
			if (r.Kind == "citystate_alignment")
			{
				return CityStateDiplomacy.AlignmentChoices(r, home, (storyMinute > 0) ? storyMinute : now);
			}
			if (r.Kind.StartsWith("offer_") || r.Kind.StartsWith("counter_"))
			{
				bool flag = r.Kind.StartsWith("counter_");
				string text = r.Kind.Substring(flag ? 8 : 6);
				string target = (r.Actors ?? "").Split('|').FirstOrDefault((string x) => x != home);
				int hours = DiplomaticAgreements.OfferHours(text, flag);
				int[] array = NationDiplomacyAI.Delta(text);
				return new List<WorldNewsChoice>
				{
					new WorldNewsChoice
					{
						Id = "accept",
						Label = ((text == "sanctions") ? "Impose the sanctions." : (flag ? "Ratify the limited agreement." : "Ratify the agreement.")),
						Explanation = DiplomaticAgreements.Effect(text, hours) + " Terms expire 24 hours after receipt. Trust is earned by honouring the term, not by signing.",
						Target = target,
						Affinity = array[0],
						Cooperation = array[1],
						Tension = array[2],
						Trust = Math.Min(0, array[3])
					},
					new WorldNewsChoice
					{
						Id = "decline",
						Label = "Decline these terms.",
						Explanation = "Close negotiations without changing the relationship."
					}
				};
			}
			list.Add(new WorldNewsChoice
			{
				Id = "acknowledge",
				Label = Pick(WorldNewsLexicon.Acknowledgements, Seed(r)),
				Explanation = "Acknowledge and file this report. No gameplay effect."
			});
			if (r.Tier != "WORLD" || r.Kind == "diplomacy_rejected" || r.Kind.StartsWith("ai_"))
			{
				return list;
			}
			string text2 = (r.Actors ?? "").Split('|').FirstOrDefault((string id) => id != home && GeopoliticsBaseline.TryGetIndex(id, out var _));
			if (string.IsNullOrEmpty(home) || string.IsNullOrEmpty(text2))
			{
				return list;
			}
			if (Topic(r) == "humanitarian")
			{
				list.Add(new WorldNewsChoice
				{
					Id = "solidarity",
					Label = "Offer diplomatic solidarity.",
					Target = text2,
					Affinity = 3,
					Trust = 3,
					Explanation = "A diplomatic gesture, not a transfer of funds or supplies."
				});
			}
			else
			{
				list.Add(new WorldNewsChoice
				{
					Id = "liaison",
					Label = "Strengthen the liaison channel.",
					Target = text2,
					Cooperation = 4,
					Trust = 2,
					Explanation = "Expand bilateral coordination. No troops or bases are deployed."
				});
				list.Add(new WorldNewsChoice
				{
					Id = "appeal",
					Label = "Call for restraint.",
					Target = text2,
					Affinity = 2,
					Tension = -5,
					Explanation = "Reduce bilateral tension. Existing attacks and campaign hostilities continue."
				});
			}
			return list;
		}

		internal static bool Resolve(EntityManager em, Entity city, int id, string choiceId, out string result, long now = 0L)
		{
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			WorldNewsRecord worldNewsRecord = Load(p).FirstOrDefault((WorldNewsRecord r) => r.Id == id);
			if (worldNewsRecord == null || worldNewsRecord.Tier != "WORLD" || !string.IsNullOrEmpty(worldNewsRecord.Choice))
			{
				result = "This event has already been resolved or has left the archive.";
				return false;
			}
			if (now <= 0)
			{
				now = worldNewsRecord.Minute;
			}
			if (worldNewsRecord.Kind == "citystate_alignment" && p.GeopoliticsMode != 0)
			{
				result = "This fictional coalition invitation is available only in Story mode.";
				return false;
			}
			string text = CityStateDiplomacy.Home(in p);
			WorldNewsChoice worldNewsChoice = ((worldNewsRecord.Kind == "story_branch") ? StoryBranchService.Choices(em, city, worldNewsRecord) : Choices(worldNewsRecord, text, now, StoryCoalitionService.StoryDate(p, now).Ticks / 600000000)).FirstOrDefault((WorldNewsChoice c) => c.Id == choiceId);
			if (worldNewsChoice == null || worldNewsChoice.Disabled)
			{
				result = "This response is not available for the event.";
				return false;
			}
			if (worldNewsRecord.Kind == "citystate_alignment")
			{
				if (worldNewsChoice.Id == "defer_alignment")
				{
					CityStateDiplomacy.Defer(em, city, now);
					result = "Decision deferred for 24 campaign hours.";
				}
				else if (worldNewsChoice.Id == "neutral_alignment")
				{
					if (!StoryCoalitionService.StayNeutral(em, city, now, out result))
					{
						return false;
					}
				}
				else if (!CityStateDiplomacy.Align(em, city, worldNewsRecord, worldNewsChoice.Target, now, out result))
				{
					return false;
				}
				MarkResolved(em, city, worldNewsRecord.Id, worldNewsChoice.Id);
				return true;
			}
			if (worldNewsRecord.Kind == "story_branch")
			{
				if (!StoryBranchService.Resolve(em, city, worldNewsRecord, worldNewsChoice.Id, now, out result))
				{
					return false;
				}
				List<WorldNewsRecord> list = Load(em.GetComponentData<WarSavePreferences>(city));
				WorldNewsRecord worldNewsRecord2 = list.FirstOrDefault((WorldNewsRecord x) => x.Id == id);
				if (worldNewsRecord2 != null)
				{
					worldNewsRecord2.Choice = worldNewsChoice.Id;
					worldNewsRecord2.Snoozed = false;
				}
				Save(em, city, list);
				return true;
			}
			bool flag = worldNewsRecord.Kind.StartsWith("offer_") || worldNewsRecord.Kind.StartsWith("counter_");
			if ((worldNewsChoice.Id == "accept") & flag)
			{
				if (now - worldNewsRecord.Minute >= 1440)
				{
					result = "This offer has expired. Decline it and reopen negotiations.";
					return false;
				}
				bool flag2 = worldNewsRecord.Kind.StartsWith("counter_");
				string text2 = worldNewsRecord.Kind.Substring(flag2 ? 8 : 6);
				int num = DiplomaticAgreements.OfferHours(text2, flag2);
				DiplomaticAvailability diplomaticAvailability = DiplomaticAgreements.Availability(em, city, text, worldNewsChoice.Target, text2, now, acceptingOffer: true);
				if (!diplomaticAvailability.Available)
				{
					result = diplomaticAvailability.Reason;
					return false;
				}
				DiplomaticAssessment assessment = diplomaticAvailability.Assessment;
				if (assessment.Verdict == 0 || assessment.Terms != text2 || assessment.Hours < num)
				{
					result = "Conditions have changed; the proposed terms are no longer available. Decline or reopen talks.";
					return false;
				}
				if (!GeopoliticsRelationshipService.Apply(em, city, text, worldNewsChoice.Target, 0, 0, 0, 0, now, markInteraction: false))
				{
					result = "Diplomatic relationship ledger is full.";
					return false;
				}
				if (!DiplomaticAgreements.Sign(em, city, text, worldNewsChoice.Target, text2, num, now, out result))
				{
					return false;
				}
			}
			if (!string.IsNullOrEmpty(worldNewsChoice.Target) && !GeopoliticsRelationshipService.Apply(em, city, text, worldNewsChoice.Target, worldNewsChoice.Affinity, worldNewsChoice.Cooperation, worldNewsChoice.Tension, worldNewsChoice.Trust, now, markInteraction: false))
			{
				result = "The diplomatic ledger is full. No choice was applied.";
				return false;
			}
			MarkResolved(em, city, worldNewsRecord.Id, worldNewsChoice.Id);
			if ((worldNewsChoice.Id == "accept") & flag)
			{
				string text3 = worldNewsRecord.Kind.Substring(worldNewsRecord.Kind.StartsWith("counter_") ? 8 : 6);
				string home = CountryName(text);
				string nation = CountryName(worldNewsChoice.Target);
				GeopoliticsNewsService.Add(em, city, now, "MAJOR", "signed_" + text3, DiplomacyDispatchCatalog.PublicHeadline(text3, home, nation, now), DiplomacyDispatchCatalog.Announcement(text3, home, nation, 2), worldNewsRecord.Actors);
			}
			result = worldNewsChoice.Label;
			return true;
		}

		private static void MarkResolved(EntityManager em, Entity city, int id, string choice)
		{
			List<WorldNewsRecord> list = Load(em.GetComponentData<WarSavePreferences>(city));
			WorldNewsRecord worldNewsRecord = list.FirstOrDefault((WorldNewsRecord x) => x.Id == id);
			if (worldNewsRecord != null)
			{
				worldNewsRecord.Choice = choice;
				worldNewsRecord.Snoozed = false;
				Save(em, city, list);
			}
		}

		internal static string ReportText(string text, string home)
		{
			string newValue = CountryName(home);
			return (text ?? "").Replace("the player country", newValue).Replace("Player country", newValue).Replace("player country", newValue)
				.Replace("the player city", CityStateDiplomacy.DisplayName)
				.Replace("Independent city-state", CityStateDiplomacy.DisplayName);
		}

		internal static void Defer(EntityManager em, Entity city, int id)
		{
			List<WorldNewsRecord> list = Load(em.GetComponentData<WarSavePreferences>(city));
			WorldNewsRecord worldNewsRecord = list.FirstOrDefault((WorldNewsRecord n) => n.Id == id);
			if (worldNewsRecord != null)
			{
				worldNewsRecord.Snoozed = true;
				Save(em, city, list);
			}
		}

		internal static void SupersedeAlignmentRequests(EntityManager em, Entity city)
		{
			List<WorldNewsRecord> list = Load(em.GetComponentData<WarSavePreferences>(city));
			bool flag = false;
			foreach (WorldNewsRecord item in list)
			{
				if ((item.Kind == "citystate_alignment" || item.Kind == "story_branch") && string.IsNullOrEmpty(item.Choice))
				{
					item.Choice = "superseded";
					item.Snoozed = false;
					flag = true;
				}
			}
			if (flag)
			{
				Save(em, city, list);
			}
		}

		internal static string Json(EntityManager em, Entity city, WarSavePreferences prefs, int requestedId, string error, bool pausedByNews, long now = 0L)
		{
			List<WorldNewsRecord> source = Load(prefs);
			WorldNewsRecord worldNewsRecord = source.FirstOrDefault((WorldNewsRecord r) => r.Id == requestedId);
			if (worldNewsRecord == null && prefs.WorldNewsPopups != 0)
			{
				worldNewsRecord = (from r in source
					where r.Tier == "WORLD" && string.IsNullOrEmpty(r.Choice) && !r.Snoozed
					orderby r.Kind == "citystate_alignment" descending
					select r).FirstOrDefault();
			}
			if (prefs.StrategicWorldEnabled == 0 || prefs.StrategicSetupCompleted == 0)
			{
				worldNewsRecord = null;
			}
			StringBuilder stringBuilder = new StringBuilder();
			string text = CityStateDiplomacy.Home(in prefs);
			stringBuilder.Append("{\"ready\":true,\"revision\":").Append(prefs.WorldNewsRevision).Append(",\"autoPause\":")
				.Append((prefs.WorldNewsAutoPause != 0) ? "true" : "false")
				.Append(",\"popups\":")
				.Append((prefs.WorldNewsPopups != 0) ? "true" : "false")
				.Append(",\"majorAlerts\":")
				.Append((prefs.WorldNewsMajorAlerts != 0) ? "true" : "false")
				.Append(",\"majorSeen\":")
				.Append(prefs.WorldNewsMajorSeen)
				.Append(",\"popupId\":")
				.Append(worldNewsRecord?.Id ?? 0)
				.Append(",\"pausedByNews\":")
				.Append(pausedByNews ? "true" : "false")
				.Append(",\"expiredPending\":")
				.Append(prefs.WorldNewsExpiredPending)
				.Append(',');
			J(stringBuilder, "error", error);
			stringBuilder.Append(",\"reports\":[");
			foreach (WorldNewsRecord item in source.OrderByDescending((WorldNewsRecord r) => r.Id))
			{
				if (stringBuilder[stringBuilder.Length - 1] != '[')
				{
					stringBuilder.Append(',');
				}
				stringBuilder.Append("{\"id\":").Append(item.Id).Append(",\"minute\":")
					.Append(item.Minute)
					.Append(',');
				J(stringBuilder, "tier", item.Tier);
				stringBuilder.Append(',');
				J(stringBuilder, "kind", item.Kind);
				stringBuilder.Append(',');
				J(stringBuilder, "topic", Topic(item));
				stringBuilder.Append(',');
				J(stringBuilder, "title", ReportText(Headline(item), text));
				stringBuilder.Append(',');
				J(stringBuilder, "body", ReportText(Summary(item), text));
				stringBuilder.Append(",\"private\":").Append(IsPrivate(item) ? "true" : "false").Append(',');
				J(stringBuilder, "actors", item.Actors);
				stringBuilder.Append(',');
				J(stringBuilder, "edition", IsPrivate(item) ? "DIPLOMATIC CORRESPONDENCE" : Pick(WorldNewsLexicon.Editions, Seed(item), 2));
				stringBuilder.Append(',');
				J(stringBuilder, "choice", item.Choice);
				stringBuilder.Append(",\"snoozed\":").Append(item.Snoozed ? "true" : "false").Append(",\"choices\":[");
				foreach (WorldNewsChoice item2 in (item.Kind == "story_branch") ? StoryBranchService.Choices(em, city, item) : Choices(item, text, now, StoryCoalitionService.StoryDate(prefs, now).Ticks / 600000000))
				{
					if (item.Kind == "citystate_alignment" && prefs.GeopoliticsMode != 0)
					{
						item2.Disabled = true;
						item2.Explanation = "This fictional coalition invitation is available only in Story mode.";
					}
					if (item2.Id == "accept" && (item.Kind.StartsWith("offer_") || item.Kind.StartsWith("counter_")))
					{
						string text2 = item.Kind.Substring(item.Kind.StartsWith("counter_") ? 8 : 6);
						long num = ((now > 0) ? now : item.Minute);
						DiplomaticAvailability diplomaticAvailability = DiplomaticAgreements.Availability(em, city, text, item2.Target, text2, num, acceptingOffer: true);
						bool limited = item.Kind.StartsWith("counter_");
						int num2 = DiplomaticAgreements.OfferHours(text2, limited);
						if (num - item.Minute >= 1440)
						{
							item2.Disabled = true;
							item2.Explanation = "This offer has expired. Decline it and reopen negotiations.";
						}
						else if (!diplomaticAvailability.Available)
						{
							item2.Disabled = true;
							item2.Explanation = diplomaticAvailability.Reason;
						}
						else if (diplomaticAvailability.Assessment.Verdict == 0 || diplomaticAvailability.Assessment.Terms != text2 || diplomaticAvailability.Assessment.Hours < num2)
						{
							item2.Disabled = true;
							item2.Explanation = "Conditions have changed; these terms are no longer available. Decline or reopen talks.";
						}
					}
					if (stringBuilder[stringBuilder.Length - 1] != '[')
					{
						stringBuilder.Append(',');
					}
					stringBuilder.Append('{');
					J(stringBuilder, "id", item2.Id);
					stringBuilder.Append(",\"disabled\":").Append(item2.Disabled ? "true" : "false");
					stringBuilder.Append(',');
					J(stringBuilder, "label", item2.Label);
					stringBuilder.Append(',');
					J(stringBuilder, "explanation", item2.Explanation);
					stringBuilder.Append(',');
					J(stringBuilder, "target", item2.Target);
					if (item2.Id == "accept" && (item.Kind.StartsWith("offer_") || item.Kind.StartsWith("counter_")))
					{
						bool flag = item.Kind.StartsWith("counter_");
						string action = item.Kind.Substring(flag ? 8 : 6);
						int hours = DiplomaticAgreements.OfferHours(action, flag);
						stringBuilder.Append(",\"terms\":").Append(DiplomaticAgreements.RowsJson(action, hours));
					}
					stringBuilder.Append(",\"effects\":[");
					if (item.Kind != "citystate_alignment" && item.Kind != "story_branch" && !string.IsNullOrEmpty(item2.Target))
					{
						GeopoliticsRelationshipService.GetMetrics(em, city, text, item2.Target, out var affinity, out var cooperation, out var tension, out var trust);
						int[] array = new int[4] { affinity, cooperation, tension, trust };
						int[] array2 = new int[4] { item2.Affinity, item2.Cooperation, item2.Tension, item2.Trust };
						string[] array3 = new string[4] { "Affinity", "Cooperation", "Tension", "Trust" };
						for (int num3 = 0; num3 < 4; num3++)
						{
							if (num3 > 0)
							{
								stringBuilder.Append(',');
							}
							stringBuilder.Append('{');
							J(stringBuilder, "label", array3[num3]);
							stringBuilder.Append(",\"before\":").Append(array[num3]).Append(",\"after\":")
								.Append(Math.Max((num3 == 0) ? (-100) : 0, Math.Min(100, array[num3] + array2[num3])))
								.Append('}');
						}
					}
					stringBuilder.Append("]}");
				}
				stringBuilder.Append("]}");
			}
			return stringBuilder.Append("]}").ToString();
		}

		private static void J(StringBuilder sb, string key, string value)
		{
			sb.Append('"').Append(key).Append("\":\"");
			string text = value ?? "";
			foreach (char c in text)
			{
				if (c == '"')
				{
					sb.Append("\\\"");
				}
				else if (c == '\\')
				{
					sb.Append("\\\\");
				}
				else if (c == '\n')
				{
					sb.Append("\\n");
				}
				else if (c != '\r')
				{
					if (c < ' ')
					{
						sb.Append(' ');
					}
					else
					{
						sb.Append(c);
					}
				}
			}
			sb.Append('"');
		}
	}
}
