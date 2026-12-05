using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class NationDiplomacyAI
	{
		internal static readonly string[] Actions = new string[23]
		{
			"declare_war", "declare_containment", "defensive_pact", "join_war", "supply_assistance", "peace_settlement", "peace_normalization", "peace_security", "improve_relations", "trade_deal",
			"truce_talks", "military_cooperation", "intelligence_sharing", "base_access", "share_radar", "end_radar", "joint_exercise", "humanitarian_corridor", "incident_hotline", "sanctions",
			"ceasefire", "end_agreements", "lift_sanctions"
		};

		internal const long TurnMinutes = 720L;

		internal const long ProposalMinutes = 5760L;

		internal static int[] Delta(string action)
		{
			switch (action)
			{
			case "declare_war":
			case "declare_containment":
				return new int[4] { -35, -20, 40, -30 };
			case "improve_relations":
				return new int[4] { 8, 2, -5, 0 };
			case "trade_deal":
				return new int[4] { 4, 8, -2, 2 };
			case "truce_talks":
				return new int[4] { 2, 2, -4, 0 };
			case "military_cooperation":
				return new int[4] { 3, 7, -1, 4 };
			case "intelligence_sharing":
				return new int[4] { 2, 5, -1, 6 };
			case "base_access":
				return new int[4] { 3, 9, -2, 5 };
			case "share_radar":
				return new int[4] { 4, 12, -3, 10 };
			case "end_radar":
				return new int[4] { -2, -6, 2, -8 };
			case "joint_exercise":
				return new int[4] { 2, 7, 1, 4 };
			case "humanitarian_corridor":
				return new int[4] { 5, 3, -4, 5 };
			case "incident_hotline":
				return new int[4] { 2, 3, -7, 4 };
			case "sanctions":
				return new int[4] { -12, -10, 15, -9 };
			default:
				return new int[4];
			}
		}

		internal static bool StoryProtected(string a, string b)
		{
			return StoryCampaignCatalog.EverOpponents(a, b);
		}

		internal static bool AtWar(in WarSavePreferences p, string home, string target, int affinity, int tension)
		{
			string text = CityStateDiplomacy.Home(in p);
			string text2 = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			if ((!(home == text) || !(target == text2)) && (!(target == text) || !(home == text2)))
			{
				if (tension >= 75)
				{
					return affinity < -20;
				}
				return false;
			}
			return true;
		}

		internal static int Chance(string action, int affinity, int cooperation, int tension, int trust, bool war)
		{
			int num;
			switch (action)
			{
			case "sanctions":
			case "end_radar":
			case "improve_relations":
				return 100;
			case "share_radar":
				if (trust < 75 || cooperation < 65 || tension > 35 || (war && affinity < 20))
				{
					return 0;
				}
				return 85;
			case "truce_talks":
				return CampaignNegotiation.TalkWillingness(affinity, cooperation, tension, trust, war);
			default:
				num = ((action == "joint_exercise") ? 1 : 0);
				break;
			case "base_access":
			case "military_cooperation":
			case "intelligence_sharing":
				num = 1;
				break;
			}
			bool flag = (byte)num != 0;
			if (flag && (trust < 55 || cooperation < 40 || affinity < 0 || tension > 55))
			{
				return 0;
			}
			if (action == "trade_deal" && (trust < 25 || affinity < -30 || tension > 70))
			{
				return 0;
			}
			int num2 = 20 + (affinity + 100) / 5 + trust / 3 + cooperation / 4 - tension / 2;
			if (war)
			{
				num2 -= (flag ? 45 : ((action == "trade_deal") ? 35 : 15));
			}
			if (action == "humanitarian_corridor" || action == "incident_hotline")
			{
				num2 += 15;
			}
			if (action == "base_access")
			{
				num2 -= 20;
			}
			return Math.Max(0, Math.Min((flag & war) ? 20 : 90, num2));
		}

		internal static string Reason(string action, int affinity, int cooperation, int tension, int trust, bool war)
		{
			switch (action)
			{
			case "sanctions":
			case "end_radar":
			case "improve_relations":
				return "A unilateral decision; the other government does not need to consent.";
			case "truce_talks":
				return "Talks are relevant during hostilities or a tense dispute. Trust, cooperation, reliable channels and sustained campaign pressure improve willingness; successful attacks and broken promises reduce it. Talks alone do not suspend attacks.";
			case "share_radar":
				return "Sensitive sensor access requires trust 75, cooperation 65 and tension at most 35. An adversary also requires positive affinity of at least 20.";
			case "base_access":
			case "military_cooperation":
			case "intelligence_sharing":
			case "joint_exercise":
				return "Security cooperation requires trust 55, cooperation 40, non-negative affinity and tension at most 55. Active adversaries remain reluctant even after these conditions are met.";
			case "trade_deal":
				return "Trade talks require trust 25, affinity at least -30 and tension at most 70. Hostilities weaken confidence in implementation.";
			default:
				if (!war)
				{
					return "Existing trust and cooperation support agreement; tension and poor relations reduce willingness.";
				}
				return "Active hostilities and mistrust weigh against agreement. Limited humanitarian or incident-prevention contacts remain more plausible than a strategic partnership.";
			}
		}

		internal static int Evaluate(string action, int affinity, int cooperation, int tension, int trust)
		{
			int num = Chance(action, affinity, cooperation, tension, trust, tension >= 75 && affinity < -20);
			if (num < 60)
			{
				return (num >= 20) ? 1 : 0;
			}
			return 2;
		}

		internal static bool Propose(EntityManager em, Entity city, long minute, string home, string target, string action, out string result)
		{
			result = "";
			if (home == target || !Actions.Contains(action) || !GeopoliticsBaseline.TryGetCountry(home, out var _) || !GeopoliticsBaseline.TryGetCountry(target, out var _))
			{
				result = "Invalid diplomatic request.";
				return false;
			}
			em.GetComponentData<WarSavePreferences>(city);
			DiplomaticAvailability diplomaticAvailability = DiplomaticAgreements.Availability(em, city, home, target, action, minute);
			if (!diplomaticAvailability.Available)
			{
				result = diplomaticAvailability.Reason;
				return false;
			}
			if (CampaignDiplomacy.Declaration(action))
			{
				DiplomaticAssessment diplomaticAssessment = DiplomaticAgreements.Assess(em, city, home, target, action, minute);
				if (diplomaticAssessment.Verdict == 0)
				{
					result = diplomaticAssessment.Reasons;
					return false;
				}
				return CampaignDiplomacy.Declare(em, city, home, target, action, minute, out result);
			}
			DiplomaticAssessment assessment = diplomaticAvailability.Assessment;
			int verdict = assessment.Verdict;
			switch (action)
			{
			case "end_agreements":
			case "end_radar":
			case "lift_sanctions":
				return DiplomaticAgreements.Cancel(em, city, home, target, action, minute, out result);
			case "improve_relations":
			{
				int[] array2 = Delta(action);
				if (!GeopoliticsRelationshipService.Apply(em, city, home, target, array2[0], array2[1], array2[2], array2[3], minute, markInteraction: true))
				{
					result = "The diplomatic ledger is full.";
					return false;
				}
				StoryBranchService.OnDiplomacy(em, city, target, action, minute);
				GeopoliticsNewsService.Add(em, city, minute, "BRIEF", action, DiplomacyDispatchCatalog.PublicHeadline(action, DiplomacyDispatchCatalog.NationName(home), DiplomacyDispatchCatalog.NationName(target), minute), "Officials have sent a message to " + DiplomacyDispatchCatalog.NationName(target) + " seeking steadier relations and practical contact on matters of shared concern. The outreach is a unilateral gesture: no treaty has been signed, no ratification is required, and existing commitments remain unchanged. Officials caution that lasting confidence depends on what both sides do next, not on a single statement.", home + "|" + target);
				result = "Diplomatic outreach sent. Affinity +8, cooperation +2, tension -5; no treaty or ratification required.";
				return true;
			}
			default:
			{
				if (!GeopoliticsRelationshipService.Apply(em, city, home, target, 0, 0, 0, 0, minute, markInteraction: true))
				{
					result = "The diplomatic ledger is full.";
					return false;
				}
				if (action == "sanctions")
				{
					if (verdict == 0)
					{
						result = assessment.Reasons;
						return false;
					}
					if (!DiplomaticAgreements.Sign(em, city, home, target, action, assessment.Hours, minute, out result))
					{
						return false;
					}
					int[] array = Delta(action);
					GeopoliticsRelationshipService.Apply(em, city, home, target, array[0], array[1], array[2], array[3], minute, markInteraction: false);
					GeopoliticsNewsService.Add(em, city, minute, "MAJOR", "sanctions", DiplomacyDispatchCatalog.PublicHeadline(action, DiplomacyDispatchCatalog.NationName(home), DiplomacyDispatchCatalog.NationName(target), minute), DiplomacyDispatchCatalog.Announcement(action, DiplomacyDispatchCatalog.NationName(home), DiplomacyDispatchCatalog.NationName(target), 2), home + "|" + target);
					result = "Sanctions imposed on " + DiplomacyDispatchCatalog.NationName(target) + ". No agreement or consent was requested.";
					return true;
				}
				string terms = assessment.Terms;
				string kind = verdict switch
				{
					1 => "counter_" + terms, 
					2 => "offer_" + terms, 
					_ => "diplomacy_rejected", 
				};
				string body = DiplomacyDispatchCatalog.Body(terms, DiplomacyDispatchCatalog.NationName(home), DiplomacyDispatchCatalog.NationName(target), verdict, minute) + ((verdict > 0) ? (" Proposed duration: " + assessment.Hours + " hours. A reply is required within 24 hours.") : "");
				GeopoliticsNewsService.Add(em, city, minute, "WORLD", kind, DiplomacyDispatchCatalog.Headline(terms, DiplomacyDispatchCatalog.NationName(target), verdict, minute), body, home + "|" + target);
				result = ((verdict == 0) ? ("Position unchanged: " + assessment.Reasons) : ("Reply received from " + DiplomacyDispatchCatalog.NationName(target) + ". Review the terms in the dispatch."));
				return true;
			}
			}
		}

		internal static bool Opposed(WorldWarDefinition w, string a, string b)
		{
			if (!w.A.Contains(a) || !w.B.Contains(b))
			{
				if (w.B.Contains(a))
				{
					return w.A.Contains(b);
				}
				return false;
			}
			return true;
		}

		internal static bool SharedSide(WorldWarDefinition w, string a, string b)
		{
			if (!w.A.Contains(a) || !w.A.Contains(b))
			{
				if (w.B.Contains(a))
				{
					return w.B.Contains(b);
				}
				return false;
			}
			return true;
		}

		internal static bool ForeignAtWar(EntityManager em, Entity city, in WarSavePreferences p, string a, string b, long now)
		{
			if (WorldWarLedger.Definitions(em, city, in p, now).Any((WorldWarDefinition w) => Opposed(w, a, b)))
			{
				return !DiplomaticAgreements.AnyPeace(in p, a, b, now);
			}
			return false;
		}

		internal static int ForeignPeacePressure(EntityManager em, Entity city, WarSavePreferences p, string a, string b, long now)
		{
			WorldWarDefinition[] wars = (from w in WorldWarLedger.Definitions(em, city, in p, now)
				where Opposed(w, a, b) && now - w.Start >= 4320
				select w).ToArray();
			if (wars.Length == 0)
			{
				return 0;
			}
			List<WorldNationWarRecord> source = WorldWarLedger.Load(em, city);
			int num = (from r in source
				where r.Code == a && wars.Any((WorldWarDefinition w) => w.Id == r.War)
				select WorldWarLedger.Exhaustion(r, now)).DefaultIfEmpty(0).Max();
			int num2 = (from r in source
				where r.Code == b && wars.Any((WorldWarDefinition w) => w.Id == r.War)
				select WorldWarLedger.Exhaustion(r, now)).DefaultIfEmpty(0).Max();
			return Math.Max(-15, Math.Min(25, (num2 - num) / 3 + Math.Min(12, (num + num2) / 10)));
		}

		private static double Distance(string a, string b)
		{
			if (!StrategicNationLaunchRegistry.TryGet(NationRegistry.PackCode(a), out var points) || !StrategicNationLaunchRegistry.TryGet(NationRegistry.PackCode(b), out var points2))
			{
				return 20000.0;
			}
			return StrategicNationLaunchRegistry.DistanceKm(points.AirBase.Latitude, points.AirBase.Longitude, points2.AirBase.Latitude, points2.AirBase.Longitude);
		}

		private static double CityDistance(WarSavePreferences p, string code)
		{
			if (!StrategicNationLaunchRegistry.TryGet(NationRegistry.PackCode(code), out var points))
			{
				return 20000.0;
			}
			return StrategicNationLaunchRegistry.DistanceKm(p.StrategicCityLatitude, p.StrategicCityLongitude, points.AirBase.Latitude, points.AirBase.Longitude);
		}

		internal static NationDecisionContext Context(EntityManager em, Entity city, WarSavePreferences p, string a, string b, long now, List<WorldWarDefinition> wars, List<WorldNationWarRecord> records, bool incoming)
		{
			GeopoliticsRelationshipService.GetMetrics(em, city, a, b, out var affinity, out var cooperation, out var tension, out var trust);
			GeopoliticsBaseline.TryGetCountry(a, out var data);
			GeopoliticsBaseline.TryGetCountry(b, out var bc);
			WorldWarDefinition[] relevant = wars.Where((WorldWarDefinition w) => w.A.Contains(a) || w.B.Contains(a) || w.A.Contains(b) || w.B.Contains(b)).ToArray();
			WorldWarDefinition worldWarDefinition = relevant.FirstOrDefault((WorldWarDefinition w) => Opposed(w, a, b));
			int num = (from r in records
				where r.Code == a && relevant.Any((WorldWarDefinition w) => w.Id == r.War)
				select WorldWarLedger.Exhaustion(r, now)).DefaultIfEmpty(0).Max();
			int num2 = (from r in records
				where r.Code == b && relevant.Any((WorldWarDefinition w) => w.Id == r.War)
				select WorldWarLedger.Exhaustion(r, now)).DefaultIfEmpty(0).Max();
			CityStateDiplomacy.Home(in p);
			string enemy = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			bool flag = CampaignDiplomacy.HasActiveCampaign(em, city, in p, now);
			bool flag2 = relevant.Any((WorldWarDefinition w) => SharedSide(w, a, b));
			if ((incoming & flag) && b != enemy)
			{
				GeopoliticsRelationshipService.GetMetrics(em, city, b, enemy, out var affinity2, out var _, out var tension2, out var _);
				flag2 |= wars.Any((WorldWarDefinition w) => Opposed(w, b, enemy)) || (affinity2 <= -30 && tension2 >= 50);
			}
			bool flag3 = (worldWarDefinition != null || ((incoming & flag) && b == enemy)) && !DiplomaticAgreements.AnyPeace(in p, a, b, now);
			if (incoming & flag3)
			{
				WarCampaignPressure warCampaignPressure = WarCampaignLedger.Pressure(em, city, b, now);
				num = Math.Max(num, warCampaignPressure.PlayerExhaustion);
				num2 = Math.Max(num2, warCampaignPressure.OpponentExhaustion);
			}
			return new NationDecisionContext
			{
				Affinity = affinity,
				Cooperation = cooperation,
				Tension = tension,
				Trust = trust,
				Exhaustion = num,
				OtherExhaustion = num2,
				War = flag3,
				SharedEnemy = flag2,
				SharedInstitution = (data.Memberships ?? "").Split('|').Any((string x) => new string[5] { "NATO", "GCC", "CSTO", "EU", "ASEAN" }.Contains(x) && (bc.Memberships ?? "").Split('|').Contains(x)),
				RegionalWar = (relevant.Length != 0),
				SameRegion = (!string.IsNullOrEmpty(data.Region) && data.Region == bc.Region),
				StoryProtected = (p.GeopoliticsMode == 0 && (StoryProtected(a, b) || wars.Any((WorldWarDefinition w) => w.Id.StartsWith("story_") && Opposed(w, a, b))) && !incoming),
				PlayerCampaign = flag,
				Incoming = incoming,
				DistanceKm = (incoming ? CityDistance(p, b) : Distance(a, b)),
				Theater = (worldWarDefinition?.Name ?? relevant.FirstOrDefault((WorldWarDefinition w) => SharedSide(w, a, b))?.Name ?? relevant.FirstOrDefault()?.Name ?? data.Region ?? "the region")
			};
		}

		internal static void Tick(EntityManager em, Entity city, long minute)
		{
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			if (p.StrategicWorldEnabled == 0 || p.StrategicSetupCompleted == 0)
			{
				return;
			}
			if (p.DiplomacyAILastMinute == 0L)
			{
				p.DiplomacyAILastMinute = minute;
				em.SetComponentData(city, p);
			}
			else
			{
				if (minute - p.DiplomacyAILastMinute < 720)
				{
					return;
				}
				p.DiplomacyAILastMinute = minute;
				em.SetComponentData(city, p);
				UiTelemetryRevision.MarkPersistence();
				string home = CityStateDiplomacy.Home(in p);
				List<WorldWarDefinition> wars = WorldWarLedger.Definitions(em, city, in p, minute);
				List<WorldNationWarRecord> records = WorldWarLedger.Load(em, city);
				GeopoliticsCountryData[] source = GeopoliticsBaseline.Countries.Where((GeopoliticsCountryData x) => x.Id != home && NationRegistry.IsStrategicActor(x.Id)).ToArray();
				GeopoliticsBaseline.TryGetCountry((p.StrategicCityState != 0) ? NationRegistry.UnpackCode(p.StrategicGeographicNationCode) : home, out var homeData);
				WorldWarDefinition[] source2 = wars.Where((WorldWarDefinition w) => w.PlayerInvolved || w.A.Concat(w.B).Any((string c) => CityDistance(p, c) < 2500.0)).ToArray();
				HashSet<string> interested = new HashSet<string>(source2.SelectMany((WorldWarDefinition w) => w.A.Concat(w.B)));
				GeopoliticsCountryData[] array = (from x in source
					where CityDistance(p, x.Id) < 3000.0 || (!string.IsNullOrEmpty(homeData.Region) && x.Region == homeData.Region) || interested.Contains(x.Id)
					orderby interested.Contains(x.Id) descending, CityDistance(p, x.Id)
					select x).Take(12).ToArray();
				if (array.Length < 2)
				{
					array = source.OrderBy((GeopoliticsCountryData x) => CityDistance(p, x.Id)).Take(12).ToArray();
				}
				Incoming(em, city, minute, home, array, wars, records);
				long num = minute / 720;
				bool flag = num % 16 == 0;
				GeopoliticsCountryData[] array2 = array;
				if (flag)
				{
					GeopoliticsCountryData[] array3 = source.Where((GeopoliticsCountryData x) => CityDistance(p, x.Id) > 4500.0).ToArray();
					if (array3.Length != 0)
					{
						GeopoliticsCountryData anchor = array3[(int)(num / 16 % array3.Length)];
						array2 = (from x in array3
							where x.Region == anchor.Region
							orderby Distance(anchor.Id, x.Id)
							select x).Take(12).ToArray();
					}
				}
				List<NationDecision> list = new List<NationDecision>();
				List<WorldNewsRecord> source3 = WorldNewsService.Load(p);
				List<DiplomaticAgreement> source4 = DiplomaticAgreements.Load(in p);
				for (int num2 = 0; num2 < Math.Min(6, array2.Length); num2++)
				{
					GeopoliticsCountryData left = array2[(int)((num + num2) % array2.Length)];
					foreach (GeopoliticsCountryData item in (from x in array2
						where x.Id != left.Id
						orderby wars.Any((WorldWarDefinition w) => Opposed(w, left.Id, x.Id) || SharedSide(w, left.Id, x.Id)) descending, Distance(left.Id, x.Id)
						select x).Take(4))
					{
						string key = RadarSharingService.Key(left.Id, item.Id);
						if (source3.Any((WorldNewsRecord x) => x.Kind.StartsWith("ai_") && minute - x.Minute < 2880 && RadarSharingService.Key((x.Actors ?? "").Split('|').FirstOrDefault() ?? "", (x.Actors ?? "").Split('|').Skip(1).FirstOrDefault() ?? "") == key))
						{
							continue;
						}
						NationDecisionContext nationDecisionContext = Context(em, city, p, left.Id, item.Id, minute, wars, records, incoming: false);
						List<NationDecision> list2 = NationDecisionRules.Recommend(nationDecisionContext);
						if (nationDecisionContext.Tension < 40 && nationDecisionContext.Affinity >= -10 && source4.Any((DiplomaticAgreement x) => x.Pair == key && x.Action == "sanctions" && x.State == 1 && x.Until > minute))
						{
							list2.Add(new NationDecision
							{
								Action = "lift_sanctions",
								Priority = 85,
								Reason = "Reduced tension and improving relations have weakened the case for keeping commercial restrictions in place.",
								Place = nationDecisionContext.Theater
							});
						}
						foreach (NationDecision plan in list2)
						{
							if (!(plan.Action == "ceasefire") || source4.Any((DiplomaticAgreement x) => x.Pair == key && x.Action == "truce_talks" && x.State == 1 && x.Until > minute))
							{
								int num3 = Chance((plan.Action == "ceasefire") ? "truce_talks" : plan.Action, nationDecisionContext.Affinity, nationDecisionContext.Cooperation, nationDecisionContext.Tension, nationDecisionContext.Trust, nationDecisionContext.War);
								if ((DiplomaticAgreements.Unilateral(plan.Action) || num3 >= 20) && !source4.Any((DiplomaticAgreement x) => x.Pair == key && x.Action == plan.Action && x.State <= 2 && x.Until > minute))
								{
									plan.Priority += ((num3 >= 60) ? 10 : (-15));
									plan.Actor = left.Id;
									plan.Target = item.Id;
									list.Add(plan);
								}
							}
						}
					}
				}
				foreach (NationDecision item2 in (from x in list
					orderby x.Priority descending, x.Actor
					group x by RadarSharingService.Key(x.Actor, x.Target) + ":" + x.Action into x
					select x.First()).Take(6))
				{
					DiplomaticAvailability diplomaticAvailability = DiplomaticAgreements.Availability(em, city, item2.Actor, item2.Target, item2.Action, minute);
					if (!diplomaticAvailability.Available || diplomaticAvailability.Assessment.Verdict != 2)
					{
						continue;
					}
					string result;
					if (item2.Action == "lift_sanctions")
					{
						if (!DiplomaticAgreements.Cancel(em, city, item2.Actor, item2.Target, item2.Action, minute, out result, publish: false))
						{
							continue;
						}
					}
					else if (!DiplomaticAgreements.Sign(em, city, item2.Actor, item2.Target, item2.Action, diplomaticAvailability.Assessment.Hours, minute, out result))
					{
						continue;
					}
					int[] array4 = Delta(item2.Action);
					GeopoliticsRelationshipService.Apply(em, city, item2.Actor, item2.Target, array4[0], array4[1], array4[2], Math.Min(0, array4[3]), minute, markInteraction: true);
					string text = DiplomacyDispatchCatalog.NationName(item2.Actor);
					string text2 = DiplomacyDispatchCatalog.NationName(item2.Target);
					string level;
					if (item2.Action == "ceasefire")
					{
						level = "MAJOR";
					}
					else
					{
						level = ((flag && item2.Action == "sanctions") ? "MAJOR" : "BRIEF");
					}
					string body = NationDecisionRules.Dispatch(item2, text, text2);
					GeopoliticsNewsService.Add(em, city, minute, level, "ai_" + item2.Action, DiplomacyDispatchCatalog.PublicHeadline(item2.Action, text, text2, minute), body, item2.Actor + "|" + item2.Target);
					break;
				}
			}
		}

		internal static void Incoming(EntityManager em, Entity city, long minute, string home, GeopoliticsCountryData[] regional, List<WorldWarDefinition> wars = null, List<WorldNationWarRecord> records = null)
		{
			WarNewsCadence state = NewsCadence.Read(em, city);
			if (state.LastProposal == 0L)
			{
				state.LastProposal = minute;
				NewsCadence.Store(em, city, state);
			}
			else
			{
				if (minute - state.LastProposal < 5760)
				{
					return;
				}
				WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
				List<WorldNewsRecord> source = WorldNewsService.Load(p);
				if (source.Any((WorldNewsRecord x) => string.IsNullOrEmpty(x.Choice) && (x.Kind == "citystate_alignment" || (WorldNewsService.IsPrivate(x) && minute - x.Minute < 1440))) || (state.LastWorld > 0 && minute - state.LastWorld < 5760))
				{
					return;
				}
				state.LastProposal = minute;
				NewsCadence.Store(em, city, state);
				wars = wars ?? WorldWarLedger.Definitions(em, city, in p, minute);
				records = records ?? WorldWarLedger.Load(em, city);
				List<NationDecision> list = new List<NationDecision>();
				List<DiplomaticAgreement> source2 = DiplomaticAgreements.Load(in p);
				foreach (GeopoliticsCountryData sender in regional.Skip((int)(minute / 5760 % Math.Max(1, regional.Length))).Concat(regional).Take(Math.Min(8, regional.Length)))
				{
					foreach (NationDecision plan in NationDecisionRules.Recommend(Context(em, city, p, home, sender.Id, minute, wars, records, incoming: true)))
					{
						if (!DiplomaticAgreements.Unilateral(plan.Action) && !source2.Any((DiplomaticAgreement x) => x.Pair == RadarSharingService.Key(home, sender.Id) && x.Action == plan.Action && x.State <= 2 && x.Until > minute))
						{
							plan.Priority -= Enumerable.Count(source, (WorldNewsRecord x) => WorldNewsService.IsPrivate(x) && minute - x.Minute < 20160 && (x.Actors ?? "").Split('|').Contains(sender.Id)) * 8;
							plan.Actor = sender.Id;
							plan.Target = home;
							list.Add(plan);
						}
					}
				}
				foreach (NationDecision item in (from x in list
					orderby x.Priority descending, x.Actor
					select x).Take(6))
				{
					DiplomaticAvailability diplomaticAvailability = DiplomaticAgreements.Availability(em, city, home, item.Actor, item.Action, minute);
					if (diplomaticAvailability.Available && diplomaticAvailability.Assessment.Verdict != 0)
					{
						string text = DiplomacyDispatchCatalog.NationName(item.Actor);
						string text2 = DiplomacyDispatchCatalog.NationName(home);
						GeopoliticsNewsService.Add(em, city, minute, "WORLD", ((diplomaticAvailability.Assessment.Verdict == 1) ? "counter_" : "offer_") + item.Action, text + " proposes " + DiplomaticAgreements.Name(item.Action).ToLowerInvariant(), "Representatives of " + text + " have sent " + text2 + " a proposal for " + DiplomaticAgreements.Name(item.Action).ToLowerInvariant() + " following developments around " + item.Place + ". " + item.Reason + "\n\nThe proposed arrangement would last " + diplomaticAvailability.Assessment.Hours + " campaign hours. Officials stressed that cooperation would remain confined to the stated terms, rather than amounting to an open-ended commitment. A response is requested within 24 hours. Nothing takes effect unless the proposal is accepted, and existing commitments must still permit the agreement at that time.", home + "|" + item.Actor);
						break;
					}
				}
			}
		}
	}
}
