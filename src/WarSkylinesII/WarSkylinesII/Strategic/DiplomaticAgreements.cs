using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class DiplomaticAgreements
	{
		internal static bool IsSettlement(string action)
		{
			return CampaignNegotiation.Settlement(action);
		}

		internal static bool IsPeace(string action)
		{
			return CampaignNegotiation.Peace(action);
		}

		internal static int OfferHours(string action, bool limited)
		{
			return CampaignNegotiation.Hours(action, limited);
		}

		internal static bool SecurityStandDown(WarSavePreferences p, string a, string b, long now, IEnumerable<DiplomaticAgreement> ledger = null)
		{
			string home = CityStateDiplomacy.Home(in p);
			if (a == home || b == home)
			{
				return (ledger ?? Load(in p)).Any((DiplomaticAgreement x) => x.Action == "peace_security" && x.State == 1 && x.Until > now && x.Pair.Split(':').Contains(home));
			}
			return false;
		}

		internal static bool PeaceOnRecord(WarSavePreferences p, string a, string b, long now)
		{
			string key = RadarSharingService.Key(a, b);
			return Load(in p).Any((DiplomaticAgreement x) => x.Pair == key && IsPeace(x.Action) && x.State <= 2 && x.Until > now);
		}

		internal static bool AnyPeace(in WarSavePreferences p, string a, string b, long now)
		{
			string key = RadarSharingService.Key(a, b);
			return Load(in p).Any((DiplomaticAgreement x) => x.Pair == key && IsPeace(x.Action) && x.State == 1 && x.Until > now);
		}

		internal static long NextAvailabilityChange(WarSavePreferences p, long now)
		{
			long num = long.MaxValue;
			string home = CityStateDiplomacy.Home(in p);
			GeopoliticsCountryData[] countries = GeopoliticsBaseline.Countries;
			for (int i = 0; i < countries.Length; i++)
			{
				GeopoliticsCountryData geopoliticsCountryData = countries[i];
				long num2 = GeopoliticsRelationshipService.CooldownUntil(p.GeopoliticsRelationshipEntries.ToString(), home, geopoliticsCountryData.Id);
				if (num2 > now && num2 < num)
				{
					num = num2;
				}
			}
			foreach (WorldNewsRecord item in from x in WorldNewsService.Load(p)
				where string.IsNullOrEmpty(x.Choice) && (x.Kind.StartsWith("offer_") || x.Kind.StartsWith("counter_"))
				select x)
			{
				long num3 = item.Minute + 1440;
				if (num3 > now && num3 < num)
				{
					num = num3;
				}
			}
			foreach (DiplomaticAgreement item2 in from x in Load(in p)
				where x.State <= 2 && x.Until > now
				select x)
			{
				if (item2.Until < num)
				{
					num = item2.Until;
				}
			}
			return num;
		}

		internal static DiplomaticAvailability Availability(EntityManager em, Entity city, string home, string target, string action, long now, bool acceptingOffer = false, DiplomaticAssessment assessment = null, WarSavePreferences? snapshot = null, List<WorldNewsRecord> correspondence = null)
		{
			WarSavePreferences p = snapshot ?? em.GetComponentData<WarSavePreferences>(city);
			DiplomaticAvailability diplomaticAvailability = new DiplomaticAvailability
			{
				Assessment = assessment
			};
			string text = null;
			if (!NationDiplomacyAI.Actions.Contains(action) || !GeopoliticsBaseline.TryGetCountry(home, out var _) || !GeopoliticsBaseline.TryGetCountry(target, out var _))
			{
				text = "No diplomatic file is available for this request.";
			}
			else if (home == target)
			{
				text = "This is your home nation. Choose another government.";
			}
			else if (p.StrategicSetupCompleted == 0 || p.StrategicWorldEnabled == 0)
			{
				text = "Complete and enable Strategic World setup before using diplomacy.";
			}
			else if (home == CityStateDiplomacy.Home(in p) && p.StrategicEnemySelectionMode == 2 && p.StrategicEnemyRevealed == 0 && target == NationRegistry.UnpackCode(p.StrategicEnemyNationCode))
			{
				text = "This nation is not identified in your intelligence.";
			}
			if (text == null && !acceptingOffer)
			{
				bool num = action == "end_agreements" || action == "end_radar" || action == "lift_sanctions";
				long num2 = GeopoliticsRelationshipService.CooldownUntil(p.GeopoliticsRelationshipEntries.ToString(), home, target);
				if (!num && num2 > now)
				{
					long num3 = num2 - now;
					text = "Channel reopens in " + num3 / 60 + "h " + num3 % 60 + "m of game time.";
				}
				else if (!Unilateral(action) && (correspondence ?? WorldNewsService.Load(p)).Any((WorldNewsRecord x) => string.IsNullOrEmpty(x.Choice) && (x.Kind.StartsWith("offer_") || x.Kind.StartsWith("counter_")) && now - x.Minute < 1440 && (x.Actors ?? "").Split('|').Contains(home) && (x.Actors ?? "").Split('|').Contains(target)))
				{
					text = "A reply from this nation awaits your decision in the dispatch.";
				}
			}
			if (text == null)
			{
				diplomaticAvailability.Assessment = assessment ?? Assess(em, city, home, target, action, now, null, p);
				if (diplomaticAvailability.Assessment.Verdict == 0)
				{
					text = (string.IsNullOrEmpty(diplomaticAvailability.Assessment.Reasons) ? "This government is unwilling to agree under the current conditions." : diplomaticAvailability.Assessment.Reasons);
				}
			}
			diplomaticAvailability.Available = text == null;
			diplomaticAvailability.Reason = text ?? string.Empty;
			return diplomaticAvailability;
		}

		private static string Decode(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return "";
			}
			try
			{
				using MemoryStream stream = new MemoryStream(Convert.FromBase64String(text));
				using DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress);
				byte[] array = new byte[4097];
				int i;
				int num;
				for (i = 0; i < array.Length; i += num)
				{
					if ((num = deflateStream.Read(array, i, array.Length - i)) <= 0)
					{
						break;
					}
				}
				return (i > 4096) ? "" : Encoding.UTF8.GetString(array, 0, i);
			}
			catch
			{
				return "";
			}
		}

		private static string Encode(string text)
		{
			using MemoryStream memoryStream = new MemoryStream();
			using (DeflateStream deflateStream = new DeflateStream(memoryStream, CompressionLevel.Optimal, leaveOpen: true))
			{
				byte[] bytes = Encoding.UTF8.GetBytes(text);
				deflateStream.Write(bytes, 0, bytes.Length);
			}
			return Convert.ToBase64String(memoryStream.ToArray());
		}

		internal static List<DiplomaticAgreement> Load(in WarSavePreferences p)
		{
			List<DiplomaticAgreement> list = new List<DiplomaticAgreement>();
			string[] array = Decode(p.DiplomaticAgreements.ToString()).Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(',');
				if (array2.Length == 6 && array2[0].Length == 7 && NationDiplomacyAI.Actions.Contains(array2[1]) && long.TryParse(array2[2], out var result) && long.TryParse(array2[3], out var result2) && int.TryParse(array2[4], out var result3) && result3 >= 1 && result3 <= 4 && result2 >= result)
				{
					list.Add(new DiplomaticAgreement
					{
						Pair = array2[0],
						Action = array2[1],
						Start = result,
						Until = result2,
						State = result3
					});
				}
			}
			return list;
		}

		internal static bool Store(EntityManager em, Entity city, List<DiplomaticAgreement> items, int capacity = 480)
		{
			string text = string.Join("\n", items.Select((DiplomaticAgreement x) => x.Pair + "," + x.Action + "," + x.Start + "," + x.Until + "," + x.State + ",1"));
			if (text.Length > 3800)
			{
				return false;
			}
			text = Encode(text);
			if (text.Length > capacity)
			{
				return false;
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			componentData.DiplomaticAgreements = new FixedString512Bytes(text);
			componentData.GeopoliticsRevision++;
			em.SetComponentData(city, componentData);
			UiTelemetryRevision.MarkPersistence();
			return true;
		}

		internal static bool Has(WarSavePreferences p, string a, string b, string action, long now)
		{
			return Load(in p).Any((DiplomaticAgreement x) => x.Pair == RadarSharingService.Key(a, b) && x.Action == action && x.State == 1 && x.Until > now);
		}

		internal static bool Exists(WarSavePreferences p, string a, string b, string action, long now)
		{
			return Load(in p).Any((DiplomaticAgreement x) => x.Pair == RadarSharingService.Key(a, b) && x.Action == action && (x.State == 1 || x.State == 2) && x.Until > now);
		}

		internal static string Name(string a)
		{
			switch (a)
			{
			case "declare_war":
				return "War - defend sovereignty";
			case "declare_containment":
				return "War - contain military pressure";
			case "peace_settlement":
				return "Peace settlement";
			case "peace_normalization":
				return "Peace with sanctions relief";
			case "peace_security":
				return "Peace with security stand-down";
			case "defensive_pact":
				return "Defensive pact";
			case "join_war":
				return "Campaign war support";
			case "supply_assistance":
				return "Military supply assistance";
			case "ceasefire":
				return "Temporary ceasefire";
			case "truce_talks":
				return "Preliminary peace talks";
			case "trade_deal":
				return "Trade accord";
			case "base_access":
				return "Logistics access";
			case "share_radar":
				return "Reciprocal radar sharing";
			case "improve_relations":
				return "Diplomatic mission";
			case "humanitarian_corridor":
				return "Humanitarian liaison";
			default:
			{
				string text = a.Replace('_', ' ');
				if (!string.IsNullOrEmpty(text))
				{
					return char.ToUpperInvariant(text[0]) + text.Substring(1);
				}
				return text;
			}
			}
		}

		internal static bool Unilateral(string action)
		{
			if (!CampaignDiplomacy.Declaration(action))
			{
				switch (action)
				{
				default:
					return action == "lift_sanctions";
				case "improve_relations":
				case "sanctions":
				case "end_radar":
				case "end_agreements":
					break;
				}
			}
			return true;
		}

		internal static int EscalationPercent(string action)
		{
			if (action != null)
			{
				int length = action.Length;
				if (length <= 14)
				{
					if (length != 9)
					{
						if (length != 11)
						{
							if (length == 14 && action == "peace_security")
							{
								goto IL_00ec;
							}
						}
						else if (action == "truce_talks")
						{
							return -20;
						}
					}
					else
					{
						char c = action[0];
						if (c != 'c')
						{
							if (c == 's' && action == "sanctions")
							{
								return 25;
							}
						}
						else if (action == "ceasefire")
						{
							goto IL_00ec;
						}
					}
				}
				else if (length != 16)
				{
					if (length != 19)
					{
						if (length == 21 && action == "humanitarian_corridor")
						{
							return -5;
						}
					}
					else if (action == "peace_normalization")
					{
						goto IL_00ec;
					}
				}
				else
				{
					char c = action[0];
					if (c != 'i')
					{
						if (c == 'p' && action == "peace_settlement")
						{
							goto IL_00ec;
						}
					}
					else if (action == "incident_hotline")
					{
						return -10;
					}
				}
			}
			return 0;
			IL_00ec:
			return -75;
		}

		internal static float CampaignEscalationFactor(WarSavePreferences p, long now)
		{
			string text = CityStateDiplomacy.Home(in p);
			string text2 = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2))
			{
				return 1f;
			}
			string pair = RadarSharingService.Key(text, text2);
			int num = (from x in Load(in p)
				where x.Pair == pair && x.State == 1 && x.Until > now
				select x).Sum((DiplomaticAgreement x) => EscalationPercent(x.Action));
			return Math.Max(0.25f, Math.Min(1.5f, 1f + (float)num / 100f));
		}

		internal static string Effect(string a, int hours)
		{
			string text = "Duration: " + hours + " game hours. ";
			switch (a)
			{
			case "declare_war":
			case "declare_containment":
				return "Declare war with this goal. The target becomes your adversary. Affinity -35, cooperation -20, tension +40, trust -30. Existing attacks continue.";
			case "peace_settlement":
				return text + "Stops new automatic attacks for the agreed term. Completing your war objective permits a settlement without extra concessions; otherwise offer sanctions relief or a security stand-down. Airborne attacks continue. Requires preliminary talks.";
			case "peace_normalization":
				return text + "Stops new automatic attacks and withdraws bilateral sanctions as a negotiated concession (+8 willingness). Other agreements remain subject to their own conditions. Airborne attacks continue.";
			case "peace_security":
				return text + "Stops new automatic attacks. Your government suspends radar sharing, intelligence sharing, military cooperation and joint exercises with all partners until the settlement expires (+12 willingness). New security agreements are also blocked during that term. Trade and civilian liaison remain available. Airborne attacks continue.";
			case "improve_relations":
				return "Send a diplomatic outreach message immediately. Affinity +8, cooperation +2, tension -5. This opens no treaty and needs no ratification; trust must still be earned by honouring commitments.";
			case "defensive_pact":
				return text + "Partner interception support against incoming campaigns, except wars initiated by your government.";
			case "join_war":
				return text + "Partner joins this campaign with strategic interception support. No offensive player missions are created.";
			case "supply_assistance":
				return text + "Military resupply costs -15%. One supply-assistance bonus maximum.";
			case "end_agreements":
			case "end_radar":
				return "Immediate unilateral withdrawal. Affinity -10, trust -20, tension +10. Breach history affects negotiations for 30 days.";
			case "lift_sanctions":
				return "Withdraw sanctions immediately. Commercial benefits resume if other conditions permit. Lost trust is not restored.";
			case "ceasefire":
				return text + "Pauses new automatic attacks between the signatories. Already airborne attacks continue; defenses remain active. Existing sanctions are withdrawn as a condition. Breaking it costs 20 trust and 10 affinity.";
			case "truce_talks":
				return text + "Opens formal negotiations, making a separate ceasefire proposal possible. No attack suspension.";
			case "trade_deal":
				return text + "Resupply costs -5% while active. Does not stack with other trade accords.";
			case "base_access":
				return text + "Resupply costs -3% through logistics access. No new bases or units; one access bonus maximum.";
			case "military_cooperation":
				return text + "Defense resupply speed +5%. One partnership bonus maximum.";
			case "joint_exercise":
				return text + "Defense resupply speed +3%. One exercise bonus maximum.";
			case "intelligence_sharing":
				return text + "Detection and tracking range +10%. Does not expose concealed national identities; one bonus maximum.";
			case "share_radar":
				return text + "Reciprocal world-map radar readings. Suspends below trust 60/cooperation 50 or above tension 55.";
			case "incident_hotline":
				return text + "Adds 15 willingness toward peace talks and ceasefire negotiations. Does not suspend attacks.";
			case "humanitarian_corridor":
				return text + "Adds 10 willingness toward peace negotiations through civilian liaison. No route or delivery is claimed.";
			case "sanctions":
				return text + "Suspends commercial cooperation and adds pressure toward negotiations. Removing sanctions restores eligibility, not lost trust.";
			default:
				return text + "Maintains diplomatic contact. Trust +3 only after this commitment is honoured to expiry; signing does not grant trust.";
			}
		}

		internal static string RowsJson(string action, int hours)
		{
			List<string[]> rows = new List<string[]>();
			Action<string, string, string, string> action2 = (string label, string value, string delta, string tone) =>
			{
				rows.Add(new string[4] { label, value, delta, tone });
			};
			bool flag = action == "end_agreements" || action == "end_radar" || action == "lift_sanctions";
			action2("Term", (flag || action == "improve_relations") ? "Immediate" : (hours + "h"), "", "0");
			switch (action)
			{
			case "declare_war":
			case "declare_containment":
				action2("War goal", (action == "declare_war") ? "Defend sovereignty" : "Contain military pressure", "", "0");
				action2("Campaign adversary", "Selected nation", "", "0");
				action2("Tension", "Increased", "+40", "-1");
				break;
			case "peace_settlement":
				action2("New attacks", "Stopped for the agreed term", "", "1");
				action2("Condition", "Preliminary talks; any declared war objective achieved", "", "0");
				break;
			case "peace_normalization":
				action2("New attacks", "Stopped for the agreed term", "", "1");
				action2("Concession", "Withdraw bilateral sanctions", "", "0");
				action2("Negotiating willingness", "Improved", "+8", "1");
				break;
			case "peace_security":
				action2("New attacks", "Stopped for the agreed term", "", "1");
				action2("Concession", "Suspend radar / security cooperation with all partners", "", "-1");
				action2("Negotiating willingness", "Improved", "+12", "1");
				action2("Restriction", "No new radar or security agreements during the term", "", "0");
				break;
			case "improve_relations":
				action2("Diplomatic outreach", "Sent immediately; no treaty", "", "0");
				action2("Affinity", "Improved", "+8", "1");
				action2("Cooperation", "Improved", "+2", "1");
				action2("Tension", "Reduced", "-5", "1");
				break;
			case "defensive_pact":
				action2("Assistance", "Strategic interception support", "", "1");
				action2("Exclusion", "Wars initiated by your government", "", "0");
				break;
			case "join_war":
				action2("Assistance", "Partner interception support in this campaign", "", "1");
				break;
			case "supply_assistance":
				action2("Resupply cost", "Reduced", "-15%", "1");
				break;
			case "ceasefire":
				action2("New automatic attacks", "Paused", "", "0");
				action2("Already airborne attacks", "Continue", "", "0");
				action2("Defensive fire", "Remains active", "", "0");
				action2("Condition", "Withdraw existing sanctions", "", "0");
				break;
			case "truce_talks":
				action2("Negotiations", "Ceasefire proposals unlocked", "", "0");
				action2("Attacks", "Continue until a ceasefire is ratified", "", "0");
				break;
			case "trade_deal":
				action2("Resupply cost", "Reduced", "-5%", "1");
				action2("Stacking", "One trade bonus maximum", "", "0");
				break;
			case "base_access":
				action2("Resupply cost", "Reduced", "-3%", "1");
				action2("Deployment", "No new bases or units", "", "0");
				action2("Stacking", "One access bonus maximum", "", "0");
				break;
			case "military_cooperation":
				action2("Defense resupply speed", "Increased", "+5%", "1");
				action2("Stacking", "One partnership bonus maximum", "", "0");
				break;
			case "joint_exercise":
				action2("Defense resupply speed", "Increased", "+3%", "1");
				action2("Stacking", "One exercise bonus maximum", "", "0");
				break;
			case "intelligence_sharing":
				action2("Detection / tracking range", "Increased", "+10%", "1");
				action2("Concealed identities", "Remain protected", "", "0");
				action2("Stacking", "One intelligence bonus maximum", "", "0");
				break;
			case "share_radar":
				action2("Radar readings", "Reciprocal sharing", "", "0");
				action2("Suspends below", "Trust 60 / cooperation 50", "", "0");
				action2("Suspends above", "Tension 55", "", "0");
				break;
			case "incident_hotline":
				action2("Peace negotiation willingness", "Increased", "+15", "1");
				action2("Attacks", "Continue", "", "0");
				break;
			case "humanitarian_corridor":
				action2("Peace negotiation willingness", "Increased", "+10", "1");
				action2("Relief access", "Liaison only; no route or delivery", "", "0");
				break;
			case "sanctions":
				action2("Peace negotiation pressure", "Increased", "+10", "1");
				action2("Commercial / security benefits", "Suspended", "", "0");
				break;
			case "lift_sanctions":
				action2("Sanctions", "Withdrawn", "", "0");
				action2("Commercial benefits", "Resume if eligible", "", "0");
				action2("Lost trust", "Not restored", "", "0");
				break;
			case "end_agreements":
			case "end_radar":
				action2("Commitments", (action == "end_radar") ? "Radar link withdrawn" : "Bilateral agreements cancelled", "", "0");
				break;
			default:
				action2("Diplomatic contact", "Maintained throughout the term", "", "0");
				break;
			}
			int num = EscalationPercent(action);
			if (num != 0)
			{
				action2("Campaign escalation growth", "Against campaign adversary only", ((num > 0) ? "+" : "") + num + "%", (num < 0) ? "1" : "-1");
			}
			if (!Unilateral(action))
			{
				action2("Honoured to expiry", "Trust", "+3", "1");
			}
			if (IsPeace(action) || action == "end_agreements" || action == "end_radar")
			{
				action2(flag ? "Withdrawal penalty" : "Early withdrawal", "Trust", "-20", "-1");
				action2("", "Affinity", "-10", "-1");
				action2("", "Tension", "+10", "-1");
			}
			return "[" + string.Join(",", rows.Select((string[] r) => "{\"label\":\"" + UiJsonText.Escape(r[0]) + "\",\"value\":\"" + UiJsonText.Escape(r[1]) + "\",\"delta\":\"" + UiJsonText.Escape(r[2]) + "\",\"tone\":" + r[3] + "}")) + "]";
		}

		internal static long StoryLimit(in WarSavePreferences p, string a, string b, long now)
		{
			if (p.GeopoliticsMode != 0 || a == CityStateDiplomacy.Home(in p) || b == CityStateDiplomacy.Home(in p))
			{
				return long.MaxValue;
			}
			long num = StoryCampaignCatalog.NextOpposingBoundary(a, b, StoryCoalitionService.StoryDate(p, now).Ticks / 600000000);
			if (num != long.MaxValue)
			{
				return StoryCoalitionService.EventMinute(p, StoryCoalitionService.Date(num));
			}
			return long.MaxValue;
		}

		internal static long StoryLimit(EntityManager em, Entity city, in WarSavePreferences p, string a, string b, long now)
		{
			string text = CityStateDiplomacy.Home(in p);
			if (a == text || b == text)
			{
				return long.MaxValue;
			}
			return StoryLimit(in p, a, b, now);
		}

		internal static DiplomaticAssessment Assess(EntityManager em, Entity city, string home, string target, string action, long now, List<DiplomaticAgreement> ledger = null, WarSavePreferences? snapshot = null, int[] metrics = null)
		{
			WarSavePreferences p = snapshot ?? em.GetComponentData<WarSavePreferences>(city);
			int affinity;
			int cooperation;
			int tension;
			int trust;
			if (metrics == null)
			{
				GeopoliticsRelationshipService.GetMetrics(em, city, home, target, out affinity, out cooperation, out tension, out trust);
			}
			else
			{
				affinity = metrics[0];
				cooperation = metrics[1];
				tension = metrics[2];
				trust = metrics[3];
			}
			ledger = ledger ?? Load(in p);
			string key = RadarSharingService.Key(home, target);
			Func<string, bool> func = (string id) => ledger.Any((DiplomaticAgreement x) => x.Pair == key && x.Action == id && x.State == 1 && x.Until > now);
			Func<string, bool> func2 = (string id) => ledger.Any((DiplomaticAgreement x) => x.Pair == key && x.Action == id && x.State <= 2 && x.Until > now);
			bool flag = ((home == CityStateDiplomacy.Home(in p)) ? NationDiplomacyAI.AtWar(in p, home, target, affinity, tension) : NationDiplomacyAI.ForeignAtWar(em, city, in p, home, target, now));
			DiplomaticAssessment diplomaticAssessment = new DiplomaticAssessment
			{
				Terms = action,
				Hours = OfferHours(action, limited: false)
			};
			List<string> list = new List<string>();
			string text = CommandResearchCatalog.RequiredResearch(action, p.CommandResearchMask);
			if (home == CityStateDiplomacy.Home(in p) && text != null)
			{
				diplomaticAssessment.Reasons = "Research required: " + text + ".";
				return diplomaticAssessment;
			}
			DiplomaticAssessment diplomaticAssessment2 = CampaignDiplomacy.Assess(em, city, p, home, target, action, now, affinity, cooperation, tension, trust);
			if (diplomaticAssessment2 != null)
			{
				if (!CampaignDiplomacy.Declaration(action) && func2(action))
				{
					diplomaticAssessment2.Score = 0;
					diplomaticAssessment2.Reasons = "An agreement already exists.";
				}
				if (diplomaticAssessment2.Score >= 35 && diplomaticAssessment2.Score < 60)
				{
					diplomaticAssessment2.Hours = 72;
				}
				return diplomaticAssessment2;
			}
			if (action == "end_agreements" || action == "end_radar" || action == "lift_sanctions")
			{
				bool flag2 = ((action == "end_radar") ? RadarSharingService.Has(p, home, target) : ledger.Any((DiplomaticAgreement x) => x.Pair == key && (x.State == 1 || x.State == 2) && x.Until > now && (action != "lift_sanctions" || x.Action == "sanctions")));
				diplomaticAssessment.Score = (flag2 ? 100 : 0);
				diplomaticAssessment.Reasons = (flag2 ? "A unilateral withdrawal. Early cancellation reduces trust by 20 and affinity by 10; lifting sanctions alone has no extra breach penalty." : "No applicable agreement exists.");
				return diplomaticAssessment;
			}
			if (action == "sanctions" && func("peace_normalization"))
			{
				diplomaticAssessment.Reasons = "Sanctions relief is a condition of the active peace settlement. Reimposing sanctions requires ending that settlement first.";
				diplomaticAssessment.WouldAccept = "Honour the settlement until expiry, or withdraw and accept the breach penalty and renewed risk of attacks.";
				return diplomaticAssessment;
			}
			if (action == "improve_relations")
			{
				diplomaticAssessment.Score = 100;
				diplomaticAssessment.Hours = 0;
				diplomaticAssessment.Reasons = "Unilateral diplomatic outreach. Your government can seek better relations without asking the other side to ratify an agreement. Affinity and cooperation improve slightly; no treaty or trust guarantee is created.";
				diplomaticAssessment.WouldAccept = "No consent required. The normal bilateral dispatch cooldown still applies.";
				return diplomaticAssessment;
			}
			if (IsPeace(action) && ledger.Any((DiplomaticAgreement x) => x.Pair == key && IsPeace(x.Action) && x.State <= 2 && x.Until > now))
			{
				diplomaticAssessment.Reasons = "A ceasefire or settlement already covers this pair. Honour or end that agreement before replacing it.";
				return diplomaticAssessment;
			}
			if ((action == "share_radar" || action == "intelligence_sharing" || action == "military_cooperation" || action == "joint_exercise") && SecurityStandDown(p, home, target, now, ledger))
			{
				diplomaticAssessment.Reasons = "Your military-restraint settlement temporarily suspends new radar, intelligence and military-cooperation agreements with all partners.";
				diplomaticAssessment.WouldAccept = "Wait until the restraint term expires, or end that settlement and accept its breach penalty.";
				return diplomaticAssessment;
			}
			if (action == "peace_normalization" && !func("sanctions"))
			{
				diplomaticAssessment.Reasons = "There are no bilateral sanctions to withdraw. Choose a standard settlement or military-restraint terms instead.";
				diplomaticAssessment.WouldAccept = "Offer a concession that changes an existing commitment; sanctions relief has no value when no sanctions exist.";
				return diplomaticAssessment;
			}
			if (func2(action) || (action == "share_radar" && RadarSharingService.Has(p, home, target)))
			{
				diplomaticAssessment.Reasons = "An agreement already exists. Honour its terms or cancel it before renegotiating.";
				return diplomaticAssessment;
			}
			if (IsSettlement(action) && target != NationRegistry.UnpackCode(p.StrategicEnemyNationCode) && !StoryCoalitionService.IsEnemy(em, city, target))
			{
				diplomaticAssessment.Reasons = "A campaign peace settlement must be negotiated with a current adversary.";
				return diplomaticAssessment;
			}
			bool flag3 = action == "truce_talks" || IsPeace(action);
			if (IsPeace(action) && !func("truce_talks"))
			{
				diplomaticAssessment.Reasons = "Open preliminary peace talks before proposing a ceasefire or peace settlement.";
				diplomaticAssessment.WouldAccept = "First secure preliminary peace talks. A hotline or humanitarian liaison can improve willingness.";
				return diplomaticAssessment;
			}
			diplomaticAssessment.Score = NationDiplomacyAI.Chance(IsPeace(action) ? "truce_talks" : action, affinity, cooperation, tension, trust, flag);
			list.Add(flag ? "Active adversary: continuing hostilities weigh against concessions." : "No active campaign hostility with this nation.");
			list.Add("Trust " + trust + ", cooperation " + cooperation + ", tension " + tension + ". Trust reflects commitments; affinity reflects political alignment.");
			if (diplomaticAssessment.Score == 0)
			{
				diplomaticAssessment.Reasons = string.Join("\n", list) + "\n" + NationDiplomacyAI.Reason(IsPeace(action) ? "truce_talks" : action, affinity, cooperation, tension, trust, flag);
				return diplomaticAssessment;
			}
			if (GeopoliticsBaseline.TryGetCountry(home, out var data) && GeopoliticsBaseline.TryGetCountry(target, out var tc))
			{
				if (flag3)
				{
					int num = Math.Max(-15, Math.Min(15, (GeopoliticsMilitaryAssessment.Score(data) - GeopoliticsMilitaryAssessment.Score(tc)) / 200));
					diplomaticAssessment.Score += num;
					list.Add("Strategic military balance: " + ((num >= 0) ? "supports" : "weakens") + " the case for concessions (an intelligence estimate, not a live army census).");
				}
				if (data.Region == tc.Region && (flag3 || action == "humanitarian_corridor" || action == "incident_hotline"))
				{
					diplomaticAssessment.Score += 5;
					list.Add("Shared regional exposure creates an interest in limiting escalation.");
				}
				string adversary = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
				if (target != adversary && ledger.Any((DiplomaticAgreement x) => x.State == 1 && x.Until > now && x.Pair == RadarSharingService.Key(target, adversary) && x.Action != "sanctions"))
				{
					diplomaticAssessment.Score -= 10;
					list.Add("An existing agreement with the campaign adversary creates competing commitments.");
				}
				if ((data.Memberships ?? "").Split('|').Any((string x) => x.Length > 0 && (tc.Memberships ?? "").Split('|').Contains(x)))
				{
					diplomaticAssessment.Score += 5;
					list.Add("Shared international memberships support dialogue; they are not a guarantee of alliance.");
				}
			}
			if (flag3)
			{
				if (func("incident_hotline"))
				{
					diplomaticAssessment.Score += 15;
					list.Add("An active hotline provides a trusted negotiating channel.");
				}
				if (func("humanitarian_corridor"))
				{
					diplomaticAssessment.Score += 10;
					list.Add("Civilian liaison supports a limited settlement.");
				}
				if (func("sanctions"))
				{
					diplomaticAssessment.Score += 10;
					list.Add("Sanctions add pressure. A ceasefire requires their withdrawal.");
				}
				if (home == CityStateDiplomacy.Home(in p))
				{
					WarCampaignPressure warCampaignPressure = WarCampaignLedger.Pressure(em, city, target, now);
					diplomaticAssessment.Score += warCampaignPressure.PressureScore;
					list.Add("Campaign record: " + warCampaignPressure.Waves + " completed waves; " + warCampaignPressure.Intercepted + " of " + warCampaignPressure.Strikes + " threats intercepted; " + warCampaignPressure.Hits + " successful strikes. Sustained pressure " + ((warCampaignPressure.PressureScore >= 0) ? "+" : "") + warCampaignPressure.PressureScore + " willingness. Fewer than three waves grant no battlefield bargaining bonus.");
					list.Add("Recorded local exhaustion " + warCampaignPressure.PlayerExhaustion + "; opposing attack exhaustion " + warCampaignPressure.OpponentExhaustion + ". These are campaign estimates, not nationwide casualty claims.");
					if (em.HasComponent<WarDiplomaticCampaign>(city))
					{
						WarDiplomaticCampaign componentData = em.GetComponentData<WarDiplomaticCampaign>(city);
						if (componentData.Enemy == NationRegistry.PackCode(target) && componentData.Goal > 0)
						{
							bool flag4 = CampaignNegotiation.GoalMet(componentData.Goal, warCampaignPressure.Waves, warCampaignPressure.Intercepted, warCampaignPressure.Strikes, warCampaignPressure.Hits, Math.Min(warCampaignPressure.DurationHours, Math.Max(0.0, (double)(now - componentData.DeclaredMinute) / 60.0)));
							list.Add(CampaignNegotiation.Objective(componentData.Goal) + (flag4 ? " Objective met (+10 willingness)." : " Objective not yet met."));
							if (flag4)
							{
								diplomaticAssessment.Score += 10;
							}
							else if (action == "peace_settlement")
							{
								diplomaticAssessment.Score = 0;
								diplomaticAssessment.Reasons = string.Join("\n", list);
								diplomaticAssessment.WouldAccept = "Continue toward the stated war objective, or offer peace with sanctions relief or a military-restraint pledge.";
								return diplomaticAssessment;
							}
						}
					}
				}
				if (home != CityStateDiplomacy.Home(in p))
				{
					int num2 = NationDiplomacyAI.ForeignPeacePressure(em, city, p, home, target, now);
					diplomaticAssessment.Score += num2;
					list.Add("Theater exhaustion and relative negotiating pressure " + ((num2 >= 0) ? "+" : "") + num2 + " willingness. A government whose opponent is bearing heavier costs has less reason to concede.");
				}
				int num3 = CampaignNegotiation.Concession(action);
				if (num3 != 0)
				{
					diplomaticAssessment.Score += num3;
					list.Add((action == "peace_security") ? "Military restraint (+12 willingness): your radar and security cooperation with all partners pause for the settlement term." : "Sanctions relief (+8 willingness): both parties withdraw their bilateral sanctions on acceptance.");
				}
				diplomaticAssessment.Hours = OfferHours(action, limited: false);
			}
			if (ledger.Any((DiplomaticAgreement x) => x.Pair == key && x.State == 4 && now - x.Until < 43200))
			{
				diplomaticAssessment.Score -= 25;
				list.Add("A broken commitment in the past 30 days undermines credibility.");
			}
			diplomaticAssessment.Score = Math.Max(0, Math.Min(100, diplomaticAssessment.Score));
			if (diplomaticAssessment.Score >= 35 && diplomaticAssessment.Score < 60)
			{
				diplomaticAssessment.Hours = OfferHours(action, limited: true);
				list.Add("Only a shorter, limited-duration arrangement is acceptable.");
			}
			if (IsPeace(action) && StoryLimit(em, city, in p, home, target, now) < now + (long)diplomaticAssessment.Hours * 60L)
			{
				diplomaticAssessment.Terms = (func2("incident_hotline") ? "humanitarian_corridor" : "incident_hotline");
				diplomaticAssessment.Hours = 72;
				DiplomaticAssessment diplomaticAssessment3 = Assess(em, city, home, target, diplomaticAssessment.Terms, now, ledger, p, metrics);
				diplomaticAssessment.Score = Math.Min(59, Math.Min(diplomaticAssessment.Score, diplomaticAssessment3.Score));
				list.Add("A scheduled regional escalation conflicts with the proposed term. The alternative is " + Name(diplomaticAssessment.Terms) + "; attacks continue. Player-negotiated settlements are considered separately from background diplomacy.");
			}
			if (action == "sanctions")
			{
				diplomaticAssessment.Score = 100;
			}
			diplomaticAssessment.Reasons = string.Join("\n", list);
			ref string wouldAccept = ref diplomaticAssessment.WouldAccept;
			string text2;
			if (diplomaticAssessment.Score >= 60)
			{
				text2 = "These terms are acceptable under the current conditions.";
			}
			else if (diplomaticAssessment.Score >= 35)
			{
				text2 = "Only the shorter term shown above is acceptable; improve the decisive relationship or campaign factors to request the full term.";
			}
			else
			{
				text2 = (flag3 ? "Build a hotline or civilian liaison, honour commitments, or establish sustained battlefield pressure. Peace variants offer explicit concessions instead of a free settlement." : "Improve the relationship requirements listed above and resolve any conflicting sanctions or security commitments.");
			}
			wouldAccept = text2;
			return diplomaticAssessment;
		}

		internal static bool Sign(EntityManager em, Entity city, string home, string target, string action, int hours, long now, out string result)
		{
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			List<DiplomaticAgreement> list = Load(in p);
			string key = RadarSharingService.Key(home, target);
			result = "";
			if (CampaignDiplomacy.Support(action) || IsPeace(action))
			{
				DiplomaticAvailability diplomaticAvailability = Availability(em, city, home, target, action, now, acceptingOffer: true);
				if (!diplomaticAvailability.Available)
				{
					result = diplomaticAvailability.Reason;
					return false;
				}
				if (diplomaticAvailability.Assessment.Terms != action || hours <= 0 || diplomaticAvailability.Assessment.Hours < hours)
				{
					result = "The proposed terms are no longer available. Reopen negotiations.";
					return false;
				}
			}
			if (IsSettlement(action) && target != NationRegistry.UnpackCode(p.StrategicEnemyNationCode) && !StoryCoalitionService.IsEnemy(em, city, target))
			{
				result = "The campaign adversary has changed; these peace terms no longer apply.";
				return false;
			}
			if (Exists(p, home, target, action, now))
			{
				result = "This agreement is already on record.";
				return false;
			}
			if (IsPeace(action) && StoryLimit(em, city, in p, home, target, now) < now + (long)hours * 60L)
			{
				result = "Story commitments no longer permit these ceasefire terms.";
				return false;
			}
			if (action == "join_war" && em.HasComponent<WarDiplomaticCampaign>(city) && em.GetComponentData<WarDiplomaticCampaign>(city).SupportEnemy != p.StrategicEnemyNationCode)
			{
				foreach (DiplomaticAgreement item in list.Where((DiplomaticAgreement x) => x.Action == "join_war" && x.State <= 2))
				{
					item.State = 3;
					item.Until = now;
				}
			}
			if (action == "ceasefire" || action == "peace_normalization")
			{
				foreach (DiplomaticAgreement item2 in list.Where((DiplomaticAgreement x) => x.Pair == key && x.Action == "sanctions" && x.State <= 2))
				{
					item2.State = 3;
					item2.Until = now;
				}
			}
			list.RemoveAll((DiplomaticAgreement x) => x.Pair == key && x.Action == action);
			list.RemoveAll((DiplomaticAgreement x) => x.State >= 3 && now - x.Until > 43200);
			list.Add(new DiplomaticAgreement
			{
				Pair = key,
				Action = action,
				Start = now,
				Until = now + (long)hours * 60L,
				State = 1
			});
			while (!Store(em, city, list, 400))
			{
				DiplomaticAgreement diplomaticAgreement = (from x in list
					where x.State == 3
					orderby x.Until
					select x).FirstOrDefault();
				if (diplomaticAgreement == null)
				{
					result = "Agreement ledger is full; no agreement was applied.";
					return false;
				}
				list.Remove(diplomaticAgreement);
			}
			if (action == "share_radar" && !RadarSharingService.Set(em, city, home, target, enabled: true))
			{
				WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
				componentData.DiplomaticAgreements = p.DiplomaticAgreements;
				em.SetComponentData(city, componentData);
				result = "Radar ledger is full.";
				return false;
			}
			if (action == "join_war")
			{
				if (!em.HasComponent<WarDiplomaticCampaign>(city))
				{
					em.AddComponent<WarDiplomaticCampaign>(city);
				}
				WarDiplomaticCampaign componentData2 = em.GetComponentData<WarDiplomaticCampaign>(city);
				componentData2.SupportEnemy = p.StrategicEnemyNationCode;
				em.SetComponentData(city, componentData2);
			}
			if (IsSettlement(action) && target == NationRegistry.UnpackCode(p.StrategicEnemyNationCode) && em.HasComponent<WarDiplomaticCampaign>(city))
			{
				em.SetComponentData<WarDiplomaticCampaign>(city, default);
			}
			if (home == CityStateDiplomacy.Home(in p) || target == CityStateDiplomacy.Home(in p))
			{
				StoryBranchService.OnDiplomacy(em, city, (home == CityStateDiplomacy.Home(in p)) ? target : home, IsSettlement(action) ? "peace_settlement" : action, now);
			}
			Tick(em, city, now);
			result = Name(action) + " agreed for " + hours + "h.";
			return true;
		}

		internal static bool Cancel(EntityManager em, Entity city, string home, string target, string action, long now, out string result, bool publish = true)
		{
			List<DiplomaticAgreement> list = Load(em.GetComponentData<WarSavePreferences>(city));
			string key = RadarSharingService.Key(home, target);
			DiplomaticAgreement[] array = list.Where((DiplomaticAgreement x) => x.Pair == key && x.State <= 2 && x.Until > now && (action == "end_agreements" || (action == "end_radar" && x.Action == "share_radar") || (action == "lift_sanctions" && x.Action == "sanctions"))).ToArray();
			bool flag = action != "lift_sanctions" && RadarSharingService.Has(em.GetComponentData<WarSavePreferences>(city), home, target);
			if (array.Length == 0 && !flag)
			{
				result = "No agreement to cancel.";
				return false;
			}
			DiplomaticAgreement[] array2 = array;
			foreach (DiplomaticAgreement obj in array2)
			{
				obj.State = ((action == "lift_sanctions") ? 3 : 4);
				obj.Until = now;
			}
			if (action != "lift_sanctions")
			{
				list.RemoveAll((DiplomaticAgreement x) => x.Pair == key && x.Action == "end_agreements");
				list.Add(new DiplomaticAgreement
				{
					Pair = key,
					Action = "end_agreements",
					Start = now,
					Until = now,
					State = 4
				});
			}
			if (!Store(em, city, list))
			{
				result = "Agreement ledger is full; cancellation was not applied.";
				return false;
			}
			if (flag && (action == "end_agreements" || action == "end_radar"))
			{
				RadarSharingService.Set(em, city, home, target, enabled: false);
			}
			if (action != "lift_sanctions")
			{
				GeopoliticsRelationshipService.Apply(em, city, home, target, -10, 0, 10, -20, now, markInteraction: false);
			}
			Tick(em, city, now);
			if (publish)
			{
				GeopoliticsNewsService.Add(em, city, now, "MAJOR", action, DiplomacyDispatchCatalog.PublicHeadline(action, DiplomacyDispatchCatalog.NationName(home), DiplomacyDispatchCatalog.NationName(target), now), DiplomacyDispatchCatalog.Announcement(action, DiplomacyDispatchCatalog.NationName(home), DiplomacyDispatchCatalog.NationName(target), 2), home + "|" + target);
			}
			result = ((action == "lift_sanctions") ? "Sanctions withdrawn." : "Agreements cancelled. Trust decreased by 20; affinity decreased by 10.");
			return true;
		}

		internal static void Tick(EntityManager em, Entity city, long now)
		{
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			List<DiplomaticAgreement> list = Load(in p);
			bool flag = false;
			List<Action> list2 = new List<Action>();
			foreach (DiplomaticAgreement x in list.Where((DiplomaticAgreement diplomaticAgreement) => diplomaticAgreement.State <= 2))
			{
				string[] pair = x.Pair.Split(':');
				if (x.Action == "join_war" && pair.Contains(CityStateDiplomacy.Home(in p)) && (!em.HasComponent<WarDiplomaticCampaign>(city) || em.GetComponentData<WarDiplomaticCampaign>(city).SupportEnemy != p.StrategicEnemyNationCode || BlocksAllAttacks(em, city, in p, now)))
				{
					x.State = 3;
					x.Until = now;
					flag = true;
					list2.Add(() =>
					{
						GeopoliticsNewsService.Add(em, city, now, "BRIEF", "campaign_support_ended", "Campaign support ends", "The campaign covered by this pledge has ended or its adversary has changed. A new campaign requires a new request.", string.Join("|", pair));
					});
					continue;
				}
				if (now >= x.Until)
				{
					int state = x.State;
					x.State = 3;
					flag = true;
					if (state == 1 && x.Action != "sanctions")
					{
						list2.Add(() =>
						{
							GeopoliticsRelationshipService.Apply(em, city, pair[0], pair[1], 0, 0, 0, 3, now, markInteraction: false);
						});
					}
					list2.Add(() =>
					{
						GeopoliticsNewsService.Add(em, city, now, "BRIEF", "agreement_expired", Name(x.Action) + " expires", DiplomacyDispatchCatalog.NationName(pair[0]) + " and " + DiplomacyDispatchCatalog.NationName(pair[1]) + " have reached the end of their " + Name(x.Action).ToLowerInvariant() + ". Its temporary provisions are no longer in force. Officials say any continuation will require a fresh agreement; the expiry itself does not signal a declaration of war. Military and civilian agencies are reviewing the practical consequences, while existing arrangements with other governments remain subject to their own terms.", string.Join("|", pair));
					});
					if (x.Action == "share_radar")
					{
						list2.Add(() =>
						{
							RadarSharingService.Set(em, city, pair[0], pair[1], enabled: false);
						});
					}
					continue;
				}
				GeopoliticsRelationshipService.GetMetrics(em, city, pair[0], pair[1], out var affinity, out var cooperation, out var tension, out var trust);
				bool suspended;
				if (x.Action == "share_radar")
				{
					suspended = trust < 60 || cooperation < 50 || tension > 55;
				}
				else
				{
					suspended = (IsPeace(x.Action) ? (StoryLimit(em, city, in p, pair[0], pair[1], now) <= now) : ((x.Action == "trade_deal" || x.Action == "base_access" || x.Action == "military_cooperation" || x.Action == "intelligence_sharing" || x.Action == "joint_exercise" || CampaignDiplomacy.Support(x.Action)) && (trust < 30 || tension > 70 || list.Any((DiplomaticAgreement y) => y.Pair == x.Pair && y.Action == "sanctions" && y.State == 1 && y.Until > now))));
				}
				if (CampaignDiplomacy.Support(x.Action) && pair.Contains(CityStateDiplomacy.Home(in p)))
				{
					string text = pair.First((string id) => id != CityStateDiplomacy.Home(in p));
					suspended |= text == NationRegistry.UnpackCode(p.StrategicEnemyNationCode) || StoryCoalitionService.IsEnemy(em, city, text) || NationDiplomacyAI.AtWar(in p, CityStateDiplomacy.Home(in p), text, affinity, tension);
				}
				if (x.Action == "share_radar" || x.Action == "military_cooperation" || x.Action == "intelligence_sharing" || x.Action == "joint_exercise")
				{
					suspended |= pair.Contains(CityStateDiplomacy.Home(in p)) && list.Any((DiplomaticAgreement y) => y.Pair.Split(':').Contains(CityStateDiplomacy.Home(in p)) && y.Action == "peace_security" && y.State == 1 && y.Until > now);
				}
				int num = ((!suspended) ? 1 : 2);
				if (num != x.State)
				{
					x.State = num;
					flag = true;
					list2.Add(() =>
					{
						GeopoliticsNewsService.Add(em, city, now, "MAJOR", "agreement_status", Name(x.Action) + (suspended ? " suspended" : " resumes"), "The agreement between " + DiplomacyDispatchCatalog.NationName(pair[0]) + " and " + DiplomacyDispatchCatalog.NationName(pair[1]) + (suspended ? " no longer meets its conditions. Its benefits are suspended. A security-restraint pledge or changed relations can suspend cooperation without cancelling its original term." : " meets its conditions again. Its provisions are back in force until the original expiry. Officials describe the decision as a resumption of the existing arrangement, not a new treaty; the original limits and obligations still apply."), string.Join("|", pair));
					});
				}
			}
			if (flag)
			{
				if (!Store(em, city, list))
				{
					return;
				}
				foreach (Action item in list2)
				{
					item();
				}
			}
			RefreshBenefits(em, city, now);
		}

		internal static bool BlocksAttacksFrom(in WarSavePreferences p, int originCode, long now)
		{
			string a = CityStateDiplomacy.Home(in p);
			string text = NationRegistry.UnpackCode(originCode);
			if (p.StrategicSetupCompleted != 0 && !string.IsNullOrEmpty(text) && AnyPeace(in p, a, text, now))
			{
				return StoryLimit(in p, a, text, now) > now;
			}
			return false;
		}

		internal static bool BlocksAttacksFrom(EntityManager em, Entity city, in WarSavePreferences p, int originCode, long now)
		{
			return BlocksAttacksFrom(in p, originCode, now);
		}

		internal static bool BlocksAllAttacks(EntityManager em, Entity city, in WarSavePreferences p, long now)
		{
			if (p.StrategicWorldEnabled == 0 || p.StrategicSetupCompleted == 0)
			{
				return false;
			}
			WarStoryCoalition warStoryCoalition = StoryCoalitionService.Load(em, city);
			if (p.GeopoliticsMode == 0 && p.StrategicSetupCompleted != 0 && p.StrategicEnemySelectionMode == 2 && warStoryCoalition.Disposition == 0 && CityStateDiplomacy.Nearest(p.StrategicCityLatitude, p.StrategicCityLongitude, StoryCoalitionService.StoryDate(p, now), unrestricted: true) != null)
			{
				return true;
			}
			if ((!em.HasComponent<WarDiplomaticCampaign>(city) || em.GetComponentData<WarDiplomaticCampaign>(city).Goal <= 0) && p.GeopoliticsMode == 0 && (warStoryCoalition.Disposition == 2 || (warStoryCoalition.Disposition == 1 && StoryCoalitionService.EnemyCodes(em, city).Length == 0)))
			{
				return true;
			}
			int[] array = (from code in StoryCoalitionService.EnemyCodes(em, city).Concat(new int[1] { p.StrategicEnemyNationCode })
				where code != 0
				select code).Distinct().ToArray();
			if (array.Length == 0)
			{
				return false;
			}
			int[] array2 = array;
			foreach (int originCode in array2)
			{
				if (!BlocksAttacksFrom(in p, originCode, now))
				{
					return false;
				}
			}
			return true;
		}

		internal static bool BlocksAttacks(in WarSavePreferences p, long now)
		{
			string a = CityStateDiplomacy.Home(in p);
			string b = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			if (p.StrategicSetupCompleted != 0 && AnyPeace(in p, a, b, now))
			{
				return StoryLimit(in p, a, b, now) > now;
			}
			return false;
		}

		internal static void RefreshBenefits(EntityManager em, Entity city, long now)
		{
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			string home = CityStateDiplomacy.Home(in p);
			string[] source = (from x in Load(in p)
				where x.State == 1 && x.Until > now && x.Pair.Split(':').Contains(home)
				select x.Action).ToArray();
			WarRuntimeSettings.DiplomaticResupplyFactor = (source.Contains("trade_deal") ? 0.95f : 1f) * (source.Contains("base_access") ? 0.97f : 1f) * (source.Contains("supply_assistance") ? 0.85f : 1f);
			WarRuntimeSettings.DiplomaticReloadRate = 1f + (source.Contains("military_cooperation") ? 0.05f : 0f) + (source.Contains("joint_exercise") ? 0.03f : 0f);
			WarRuntimeSettings.DiplomaticSensorFactor = (source.Contains("intelligence_sharing") ? 1.1f : 1f);
		}
	}
}
