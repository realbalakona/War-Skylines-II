using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class StoryBranchService
	{
		internal static readonly string[] NegotiationNames = new string[12]
		{
			"Muscat Navigation Protocol", "Red Sea Relief Guarantee", "Border Verification Commission", "Black Sea Open Ports Agreement", "Strait Monitored Passage Accord", "Reef Resupply Compact", "Peninsula Warning Hotline", "Indus Water Commission", "Great Lakes Transit Mission", "Sahel Relief Route Guarantee",
			"Atlantic Survey Charter", "Oceanic Cable Repair Compact"
		};

		internal static readonly string[] ExpansionNames = new string[12]
		{
			"Gulf and Red Sea Emergency", "Red Sea–Gulf Intervention", "Eastern European Mobilization", "Black Sea Regional War", "Western Pacific Coalition War", "South China Sea Intervention", "Northeast Asian Coalition War", "South Asian Regional Emergency", "Great Lakes Regional Intervention", "Sahel Regional Mobilization",
			"Atlantic Coalition Intervention", "Pacific Infrastructure War"
		};

		internal static readonly string[] Stakes = new string[12]
		{
			"shipping inspections and safe access to Gulf ports", "relief convoys and Red Sea harbor access", "weapons inspections and protected rail corridors", "mine clearance and Black Sea port access", "civilian passage and cable repair in the Taiwan Strait", "fishing access and supply deliveries to reef stations", "missile warnings and military exercises on the peninsula", "water gauges and reservoir inspections along the Indus", "customs checkpoints and protected transit roads", "humanitarian convoys and cross-border supply routes",
			"survey rights and access to the resource corridor", "repair permits and access to damaged undersea cables"
		};

		private static readonly string[] ReinforceA = new string[12]
		{
			"RUS", "RUS", "CHN", "BLR", "PRK", "PRK", "CHN", "TUR", "ZMB", "GIN",
			"NIC", "USA"
		};

		private static readonly string[] ReinforceB = new string[12]
		{
			"GBR", "FRA", "FRA", "GBR", "AUS", "JPN", "AUS", "FRA", "KEN", "GHA",
			"COL", "RUS"
		};

		internal static WarStoryBranches Load(EntityManager em, Entity city)
		{
			if (!em.HasComponent<WarStoryBranches>(city))
			{
				return default;
			}
			return em.GetComponentData<WarStoryBranches>(city);
		}

		private static void Save(EntityManager em, Entity city, WarStoryBranches s)
		{
			if (!em.HasComponent<WarStoryBranches>(city))
			{
				em.AddComponent<WarStoryBranches>(city);
			}
			em.SetComponentData(city, s);
			UiTelemetryRevision.MarkPersistence();
		}

		internal static int Progress(WarStoryBranches s, StoryConflict c)
		{
			int num = 1 << c.Order;
			return (((s.ProgressLow & num) != 0) ? 1 : 0) + (((s.ProgressHigh & num) != 0) ? 2 : 0);
		}

		internal static string Route(EntityManager em, Entity city, StoryConflict c)
		{
			if (c == null)
			{
				return "Uncommitted";
			}
			WarStoryBranches warStoryBranches = Load(em, city);
			int num = 1 << c.Order;
			if ((warStoryBranches.Negotiated & num) == 0)
			{
				if ((warStoryBranches.Expanded & num) == 0)
				{
					if ((warStoryBranches.Contained & num) == 0)
					{
						return "Crisis";
					}
					return "Limited commitment";
				}
				return "Expanded intervention";
			}
			return "Negotiated settlement";
		}

		internal static bool AtWar(EntityManager em, Entity city, StoryConflict c, DateTime date)
		{
			StoryCampaignEvent storyCampaignEvent = StoryCampaignCatalog.Current(c, date);
			if (storyCampaignEvent == null)
			{
				return false;
			}
			WarStoryBranches warStoryBranches = Load(em, city);
			int num = 1 << c.Order;
			if ((warStoryBranches.Negotiated & num) != 0)
			{
				return false;
			}
			if ((warStoryBranches.Expanded & num) == 0)
			{
				return storyCampaignEvent.AtWar;
			}
			return storyCampaignEvent.Chapter < 11;
		}

		internal static bool Related(StoryConflict a, StoryConflict b)
		{
			if (a == b)
			{
				return true;
			}
			int order = a.Order;
			int order2 = b.Order;
			if ((order > 1 || order2 > 1) && (order < 2 || order > 3 || order2 < 2 || order2 > 3))
			{
				if (order == 4 || order == 5 || order == 6 || order == 11)
				{
					if (order2 != 4 && order2 != 5 && order2 != 6)
					{
						return order2 == 11;
					}
					return true;
				}
				return false;
			}
			return true;
		}

		internal static string[] SideMembers(EntityManager em, Entity city, StoryConflict conflict, bool sideA)
		{
			string[] nationIds = (sideA ? conflict.SideA : conflict.SideB).NationIds;
			if ((Load(em, city).Expanded & (1 << conflict.Order)) == 0)
			{
				return nationIds;
			}
			return nationIds.Concat(new string[1] { sideA ? ReinforceA[conflict.Order] : ReinforceB[conflict.Order] }).Distinct().ToArray();
		}

		internal static bool IsParticipant(EntityManager em, Entity city, StoryConflict conflict)
		{
			if (em.GetComponentData<WarSavePreferences>(city).GeopoliticsMode != 0)
			{
				return false;
			}
			WarStoryCoalition warStoryCoalition = StoryCoalitionService.Load(em, city);
			if (warStoryCoalition.Disposition != 1)
			{
				return false;
			}
			StoryConflict storyConflict = StoryCampaignCatalog.ForSide(warStoryCoalition.SideId.ToString());
			if (storyConflict == null)
			{
				return false;
			}
			if (storyConflict == conflict)
			{
				return true;
			}
			if ((Load(em, city).Expanded & (1 << storyConflict.Order)) == 0 || !Related(storyConflict, conflict))
			{
				return false;
			}
			string[] array = SideMembers(em, city, storyConflict, storyConflict.Side(warStoryCoalition.SideId.ToString()) == storyConflict.SideA);
			bool flag = conflict.SideA.NationIds.Any(array.Contains);
			bool flag2 = conflict.SideB.NationIds.Any(array.Contains);
			return flag != flag2;
		}

		internal static StoryCoalitionRules.Selection Build(EntityManager em, Entity city, StoryConflict c, StoryFaction side, string home, DateTime date)
		{
			StoryCoalitionRules.Selection selection = StoryCoalitionRules.Build(c, side, home, date);
			if (selection == null)
			{
				return null;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> hashSet2 = new HashSet<string>(SideMembers(em, city, c, c.SideA == side), StringComparer.Ordinal);
			hashSet2.Add(home);
			if (AtWar(em, city, c, date))
			{
				string[] array = SideMembers(em, city, c, c.SideA != side);
				foreach (string item in array)
				{
					hashSet.Add(item);
				}
			}
			if ((Load(em, city).Expanded & (1 << c.Order)) != 0)
			{
				StoryConflict[] conflicts = StoryCampaignCatalog.Conflicts;
				foreach (StoryConflict storyConflict in conflicts)
				{
					if (storyConflict == c || !Related(c, storyConflict) || !AtWar(em, city, storyConflict, date))
					{
						continue;
					}
					bool flag = storyConflict.SideA.NationIds.Any(hashSet2.Contains);
					bool flag2 = storyConflict.SideB.NationIds.Any(hashSet2.Contains);
					if (flag != flag2)
					{
						string[] array = (flag ? storyConflict.SideB : storyConflict.SideA).NationIds;
						foreach (string item2 in array)
						{
							hashSet.Add(item2);
						}
					}
				}
			}
			hashSet.ExceptWith(hashSet2);
			hashSet.Remove(home);
			hashSet.Remove("CST");
			selection.Allies = hashSet2.OrderBy((string x) => x).ToArray();
			selection.Enemies = hashSet.OrderBy((string x) => x).ToArray();
			string text = ((c.SideA == side) ? c.SideB : c.SideA).NationIds.FirstOrDefault(hashSet.Contains) ?? selection.Enemies.FirstOrDefault();
			selection.PrimaryEnemyCode = ((text != null) ? NationRegistry.PackCode(text) : 0);
			return selection;
		}

		internal static void OnDiplomacy(EntityManager em, Entity city, string other, string action, long now)
		{
			if (em.GetComponentData<WarSavePreferences>(city).GeopoliticsMode != 0)
			{
				return;
			}
			WarStoryCoalition warStoryCoalition = StoryCoalitionService.Load(em, city);
			StoryConflict storyConflict = StoryCampaignCatalog.ForSide(warStoryCoalition.SideId.ToString());
			if (storyConflict == null)
			{
				return;
			}
			StoryFaction storyFaction = storyConflict.Side(warStoryCoalition.SideId.ToString());
			if (!((storyConflict.SideA == storyFaction) ? storyConflict.SideB : storyConflict.SideA).NationIds.Contains(other))
			{
				return;
			}
			WarStoryBranches s = Load(em, city);
			int num = 1 << storyConflict.Order;
			int num2 = Progress(s, storyConflict);
			int num3;
			switch (action)
			{
			default:
				num3 = ((action == "peace_settlement") ? 1 : 0);
				break;
			case "truce_talks":
			case "incident_hotline":
			case "humanitarian_corridor":
			case "ceasefire":
				num3 = 1;
				break;
			}
			bool flag = (byte)num3 != 0;
			bool flag2 = action == "declare_war" || action == "declare_containment" || action == "sanctions";
			if (flag || flag2)
			{
				num2 = Math.Max(0, Math.Min(3, num2 + (flag ? 1 : (-1))));
				s.ProgressLow = (s.ProgressLow & ~num) | (((num2 & 1) != 0) ? num : 0);
				s.ProgressHigh = (s.ProgressHigh & ~num) | (((num2 & 2) != 0) ? num : 0);
				if (action == "peace_settlement")
				{
					s.Negotiated |= num;
					s.Expanded &= ~num;
				}
				if (action == "declare_war" || action == "declare_containment")
				{
					s.Negotiated &= ~num;
					s.Contained |= num;
				}
				Save(em, city, s);
				Refresh(em, city, now);
			}
		}

		private static void Refresh(EntityManager em, Entity city, long now)
		{
			if (em.HasComponent<WarStoryCoalition>(city))
			{
				WarStoryCoalition componentData = em.GetComponentData<WarStoryCoalition>(city);
				componentData.EvaluatedMinute = 0L;
				em.SetComponentData(city, componentData);
			}
			StoryCoalitionService.Tick(em, city, em.GetComponentData<WarSavePreferences>(city), now);
		}

		internal static List<WorldNewsChoice> Choices(EntityManager em, Entity city, WorldNewsRecord r)
		{
			StoryConflict storyConflict = StoryCampaignCatalog.Find(r.Actors);
			if (storyConflict == null)
			{
				return new List<WorldNewsChoice>();
			}
			int num = Progress(Load(em, city), storyConflict);
			return new List<WorldNewsChoice>
			{
				new WorldNewsChoice
				{
					Id = "branch_negotiate",
					Label = "Pursue the " + NegotiationNames[storyConflict.Order],
					Disabled = (num < 2),
					Explanation = "Requires two accepted confidence-building agreements with the opposing side (" + num + "/2). Replaces later military escalations with inspections and settlement talks; ends new coalition attacks in this theater. Airborne threats continue."
				},
				new WorldNewsChoice
				{
					Id = "branch_contain",
					Label = "Keep our commitment limited to " + storyConflict.Name,
					Explanation = "Stay in this theater. Allied wars elsewhere will not become our wars. Further diplomacy can still secure a settlement."
				},
				new WorldNewsChoice
				{
					Id = "branch_expand",
					Label = "Authorize a wider coalition intervention",
					Explanation = "Authorize additional fictional intervention partners and accept active enemies in related regional theaters. Hostilities continue until this campaign's final settlement or a separately negotiated peace. This can bring additional countries into attacks on the city."
				}
			};
		}

		internal static bool Resolve(EntityManager em, Entity city, WorldNewsRecord record, string choice, long now, out string result)
		{
			result = "This theater decision is no longer available.";
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			StoryConflict storyConflict = StoryCampaignCatalog.Find(record.Actors);
			WarStoryCoalition warStoryCoalition = StoryCoalitionService.Load(em, city);
			if (componentData.GeopoliticsMode != 0 || storyConflict == null || StoryCampaignCatalog.ForSide(warStoryCoalition.SideId.ToString()) != storyConflict)
			{
				return false;
			}
			WorldNewsChoice worldNewsChoice = Choices(em, city, record).FirstOrDefault((WorldNewsChoice x) => x.Id == choice);
			if (worldNewsChoice == null || worldNewsChoice.Disabled)
			{
				return false;
			}
			WarStoryBranches s = Load(em, city);
			int num = 1 << storyConflict.Order;
			if (choice == "branch_negotiate")
			{
				s.Negotiated |= num;
				s.Expanded &= ~num;
				result = NegotiationNames[storyConflict.Order] + " adopted. Future chapters follow the verification and settlement route.";
			}
			else if (choice == "branch_expand")
			{
				s.Expanded |= num;
				s.Negotiated &= ~num;
				result = ExpansionNames[storyConflict.Order] + " authorized. Additional intervention partners and related regional fronts are now part of the commitment.";
			}
			else
			{
				s.Contained |= num;
				s.Expanded &= ~num;
				result = "The commitment remains limited to " + storyConflict.Name + ".";
			}
			Save(em, city, s);
			Refresh(em, city, now);
			EntityManager em2 = em;
			Entity city2 = city;
			long minuteKey = now;
			string headline;
			if (choice == "branch_negotiate")
			{
				headline = NegotiationNames[storyConflict.Order];
			}
			else
			{
				headline = ((choice == "branch_expand") ? ExpansionNames[storyConflict.Order] : (storyConflict.Name + ": Limited Mandate Confirmed"));
			}
			GeopoliticsNewsService.Add(em2, city2, minuteKey, "MAJOR", "story_branch_result", headline, result + " The decision changes the military mandate surrounding " + Stakes[storyConflict.Order] + ". Residents have been advised that attacks already under way cannot be recalled; emergency services will remain on alert while the new instructions reach field commanders.", storyConflict.SideA.Nations + "|" + storyConflict.SideB.Nations);
			return true;
		}

		internal static void Tick(EntityManager em, Entity city, WarSavePreferences p, long now)
		{
			if (p.GeopoliticsMode != 0)
			{
				return;
			}
			StoryConflict storyConflict = StoryCampaignCatalog.ForSide(StoryCoalitionService.Load(em, city).SideId.ToString());
			if (storyConflict == null)
			{
				return;
			}
			StoryCampaignEvent storyCampaignEvent = StoryCampaignCatalog.Current(storyConflict, StoryCoalitionService.StoryDate(p, now));
			WarStoryBranches s = Load(em, city);
			int num = 1 << storyConflict.Order;
			if (storyCampaignEvent != null && storyCampaignEvent.Chapter >= 1 && storyCampaignEvent.Chapter < 11 && (s.Offered & num) == 0)
			{
				WarNewsCadence warNewsCadence = NewsCadence.Read(em, city);
				if ((warNewsCadence.LastWorld <= 0 || now - warNewsCadence.LastWorld >= 5760) && !WorldNewsService.Load(p).Any((WorldNewsRecord x) => string.IsNullOrEmpty(x.Choice) && (x.Kind == "citystate_alignment" || x.Kind == "story_branch")))
				{
					GeopoliticsNewsService.Add(em, city, now, "WORLD", "story_branch", storyConflict.Name + ": A Choice of Commitments", "The dispute over " + Stakes[storyConflict.Order] + " has reached a turning point. Coalition leaders are asking their partners to define how far they are prepared to go. One group favors a wider military mandate; another wants local guarantees that can be checked by observers.\n\nFor residents, the distinction is practical: a broader intervention may bring attacks from additional fronts, while a negotiated route requires confidence-building with the opposing side before commanders will stand down. Authorities can also keep the present commitment confined to this theater without accepting either proposal.", storyConflict.Id);
					s.Offered |= num;
					Save(em, city, s);
				}
			}
		}

		internal static string EventTitle(EntityManager em, Entity city, StoryCampaignEvent e)
		{
			WarStoryBranches warStoryBranches = Load(em, city);
			int num = 1 << e.Conflict.Order;
			if ((warStoryBranches.Negotiated & num) != 0)
			{
				return NegotiationNames[e.Conflict.Order] + ((e.Chapter >= 10) ? ": Settlement Holds" : ": Verification Continues");
			}
			if ((warStoryBranches.Expanded & num) != 0)
			{
				return ExpansionNames[e.Conflict.Order] + ": " + e.Conflict.Chapters[e.Chapter];
			}
			return e.Title;
		}

		internal static string EventBody(EntityManager em, Entity city, StoryCampaignEvent e)
		{
			WarStoryBranches warStoryBranches = Load(em, city);
			int num = 1 << e.Conflict.Order;
			if ((warStoryBranches.Negotiated & num) != 0)
			{
				return "Representatives of " + e.Conflict.SideA.Label + " and " + e.Conflict.SideB.Label + " have returned to review guarantees concerning " + Stakes[e.Conflict.Order] + ". Local authorities say the verification process remains in force, despite disagreements over access and reporting.\n\nThe previously planned military escalation has been replaced by inspections, liaison work and a review of outstanding complaints. New coalition attacks in this theater remain suspended. Civilian services are keeping contingency plans ready while monitors establish whether the commitments are being honored.";
			}
			if ((warStoryBranches.Expanded & num) != 0)
			{
				if (e.Chapter < 11)
				{
					return "The confrontation over " + Stakes[e.Conflict.Order] + " has widened under the coalition mandate. The latest stage, " + e.Conflict.Chapters[e.Chapter].ToLowerInvariant() + ", is being handled as part of a regional military operation rather than an isolated dispute.\n\nDefense authorities warn that supporting forces and additional launch sites may enter the campaign. Scheduled local pauses no longer end this wider intervention automatically. The authorization does not commit neutral countries, and a separately negotiated settlement can still end the city's participation. Civil authorities are reviewing transport access and shelter readiness while diplomats keep channels open.";
				}
				return "The wider intervention around " + Stakes[e.Conflict.Order] + " has reached its final settlement. Coalition commanders have issued stand-down orders for the theater. Residents should continue to observe warnings concerning attacks already airborne; related fronts that remain active are reported separately.";
			}
			return e.Body;
		}
	}
}
