using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class CityStateDiplomacy
	{
		internal sealed class Theater
		{
			internal int Order;

			internal float Lat;

			internal float Lon;

			internal string A;

			internal string B;

			internal string Name;

			internal string Id;
		}

		internal const string Actor = "CST";

		internal static string DisplayName = "Independent city-state";

		internal static string Home(in WarSavePreferences p)
		{
			if (p.StrategicCityState == 0)
			{
				return NationRegistry.UnpackCode(p.StrategicHomeNationCode);
			}
			return "CST";
		}

		internal static Theater Nearest(float lat, float lon, DateTime date, bool unrestricted = false)
		{
			StoryConflict storyConflict = null;
			double num = (unrestricted ? double.MaxValue : 1500.0);
			foreach (StoryConflict item in StoryCampaignCatalog.ActiveConflicts(date))
			{
				double num2 = Distance(lat, lon, item.Latitude, item.Longitude);
				if (num2 < num)
				{
					storyConflict = item;
					num = num2;
				}
			}
			if (storyConflict != null)
			{
				return View(storyConflict);
			}
			return null;
		}

		private static Theater View(StoryConflict c)
		{
			return new Theater
			{
				Order = c.Order,
				Id = c.Id,
				Lat = c.Latitude,
				Lon = c.Longitude,
				A = c.SideA.NationIds[0],
				B = c.SideB.NationIds[0],
				Name = c.Name
			};
		}

		private static double Distance(float a, float b, float c, float d)
		{
			double num = Math.PI / 180.0;
			double num2 = (double)(c - a) * num;
			double num3 = (double)(d - b) * num;
			double val = Math.Sin(num2 / 2.0) * Math.Sin(num2 / 2.0) + Math.Cos((double)a * num) * Math.Cos((double)c * num) * Math.Sin(num3 / 2.0) * Math.Sin(num3 / 2.0);
			return 12742.0 * Math.Asin(Math.Sqrt(Math.Min(1.0, val)));
		}

		internal static void Tick(EntityManager em, Entity city, WarSavePreferences p, long minute)
		{
			if (p.InitialSetupCompleted == 0 || p.StrategicSetupCompleted == 0 || p.StrategicWorldEnabled == 0 || p.GeopoliticsMode != 0 || minute <= 0)
			{
				return;
			}
			StoryCoalitionService.Tick(em, city, p, minute);
			StoryBranchService.Tick(em, city, em.GetComponentData<WarSavePreferences>(city), minute);
			if (StoryCoalitionService.HasAlignment(em, city) || StoryCoalitionService.IsNeutral(em, city) || (p.StrategicCityState == 0 && p.StrategicEnemySelectionMode != 2))
			{
				return;
			}
			WarStoryInvitation retry = (em.HasComponent<WarStoryInvitation>(city) ? em.GetComponentData<WarStoryInvitation>(city) : default(WarStoryInvitation));
			if (retry.NextMinute > minute)
			{
				return;
			}
			WorldNewsRecord worldNewsRecord = ((retry.NextMinute > 0) ? WorldNewsService.Load(p).LastOrDefault((WorldNewsRecord x) => x.Kind == "citystate_alignment" && x.Choice == "defer_alignment") : null);
			StoryConflict storyConflict = ((worldNewsRecord == null) ? null : RecordConflict(worldNewsRecord));
			Theater theater;
			if (retry.NextMinute <= 0)
			{
				theater = Nearest(p.StrategicCityLatitude, p.StrategicCityLongitude, StoryCampaignCatalog.StartDate.AddDays(2.0), p.StrategicEnemySelectionMode == 2);
			}
			else
			{
				theater = ((storyConflict != null) ? View(storyConflict) : StoryCampaignCatalog.Conflicts.Where((StoryConflict x) => x.Order == retry.TheaterOrder).Select(View).FirstOrDefault());
			}
			if (theater == null || StoryCampaignCatalog.Current(StoryCampaignCatalog.Find(theater.Id), StoryCoalitionService.StoryDate(p, minute)) == null)
			{
				return;
			}
			WarCityStateAlignment componentData = (em.HasComponent<WarCityStateAlignment>(city) ? em.GetComponentData<WarCityStateAlignment>(city) : new WarCityStateAlignment
			{
				OfferedOrder = -1
			});
			List<WorldNewsRecord> list = WorldNewsService.Load(p);
			WorldNewsRecord worldNewsRecord2 = list.FirstOrDefault((WorldNewsRecord r) => r.Kind == "citystate_alignment" && string.IsNullOrEmpty(r.Choice));
			if (worldNewsRecord2 != null)
			{
				if (worldNewsRecord2.Snoozed)
				{
					worldNewsRecord2.Snoozed = false;
					WorldNewsService.Save(em, city, list);
				}
				return;
			}
			StoryConflict storyConflict2 = StoryCampaignCatalog.Find(theater.Id);
			GeopoliticsNewsService.Add(em, city, minute, "WORLD", "citystate_alignment", "Regional crisis draws closer: " + theater.Name, "Officials are holding emergency talks as tensions between " + storyConflict2.SideA.Label + " and " + storyConflict2.SideB.Label + " threaten the region. The city must decide which coalition to support. Joining commits the city only to this theater; entering allied wars elsewhere requires a separate decision. A decision may be postponed for 24 hours.", storyConflict2.SideA.Id + "|" + storyConflict2.SideB.Id);
			WarLog.Info("STORY INVITATION: theater=" + theater.Id + " city=" + p.StrategicCityLatitude + "," + p.StrategicCityLongitude + " minute=" + minute + " issued/recovered in World News.");
			if (em.HasComponent<WarStoryInvitation>(city))
			{
				em.RemoveComponent<WarStoryInvitation>(city);
			}
			componentData.OfferedOrder = theater.Order;
			if (!em.HasComponent<WarCityStateAlignment>(city))
			{
				em.AddComponent<WarCityStateAlignment>(city);
			}
			em.SetComponentData(city, componentData);
			UiTelemetryRevision.MarkPersistence();
		}

		internal static void Defer(EntityManager em, Entity city, long now)
		{
			WarCityStateAlignment warCityStateAlignment = (em.HasComponent<WarCityStateAlignment>(city) ? em.GetComponentData<WarCityStateAlignment>(city) : new WarCityStateAlignment
			{
				OfferedOrder = 0
			});
			if (!em.HasComponent<WarStoryInvitation>(city))
			{
				em.AddComponent<WarStoryInvitation>(city);
			}
			em.SetComponentData(city, new WarStoryInvitation
			{
				NextMinute = now + 1440,
				TheaterOrder = warCityStateAlignment.OfferedOrder
			});
			UiTelemetryRevision.MarkPersistence();
		}

		private static StoryConflict RecordConflict(WorldNewsRecord record)
		{
			string[] actors = (record.Actors ?? "").Split('|');
			StoryConflict storyConflict = actors.Select(StoryCampaignCatalog.ForSide).FirstOrDefault((StoryConflict x) => x != null);
			if (storyConflict != null)
			{
				return storyConflict;
			}
			if (actors.Length != 2)
			{
				return null;
			}
			return StoryCampaignCatalog.Conflicts.FirstOrDefault((StoryConflict x) => StoryCampaignCatalog.Opponents(x, actors[0], actors[1]));
		}

		internal static List<WorldNewsChoice> AlignmentChoices(WorldNewsRecord record, string home, long now = 0L)
		{
			List<WorldNewsChoice> list = new List<WorldNewsChoice>();
			StoryConflict storyConflict = RecordConflict(record);
			if (storyConflict != null)
			{
				StoryFaction[] array = new StoryFaction[2] { storyConflict.SideA, storyConflict.SideB };
				foreach (StoryFaction storyFaction in array)
				{
					DateTime date = StoryCoalitionService.Date((now > 0) ? now : record.Minute);
					bool flag = StoryCampaignCatalog.ActiveConflicts(date).Contains(storyConflict);
					StoryCoalitionRules.Selection selection = (flag ? StoryCoalitionRules.Build(storyConflict, storyFaction, home, date) : null);
					string text = (string.IsNullOrEmpty(storyFaction.Patron) ? "" : (" Fictional faction patron: " + storyFaction.Patron + ". Listed nations supply its campaign launch sites."));
					list.Add(new WorldNewsChoice
					{
						Id = "align_" + storyFaction.Id,
						Target = storyFaction.Id,
						Label = "Join " + storyFaction.Label + ".",
						Disabled = (selection == null),
						Explanation = ((!flag) ? "This theater is under ceasefire. Remain neutral or defer the decision." : ((selection == null) ? "This side would make your own nation an enemy." : ("Allies: " + string.Join(", ", selection.Allies) + ". Active war enemies: " + string.Join(", ", selection.Enemies) + ". Attacks and relations use this coalition; political identity is retained." + text)))
					});
				}
			}
			list.Add(new WorldNewsChoice
			{
				Id = "defer_alignment",
				Label = "Decide in 24 hours.",
				Explanation = "The same invitation returns in 24 campaign hours without changing allegiance."
			});
			return list;
		}

		internal static bool Align(EntityManager em, Entity city, WorldNewsRecord record, string sideId, long now, out string result)
		{
			StoryConflict storyConflict = RecordConflict(record);
			result = "This alignment invitation is no longer available.";
			if (storyConflict == null)
			{
				return false;
			}
			StoryFaction storyFaction = storyConflict.Side(sideId) ?? new StoryFaction[2] { storyConflict.SideA, storyConflict.SideB }.FirstOrDefault((StoryFaction x) => x.NationIds.Contains(sideId));
			if (storyFaction == null || !StoryCoalitionService.TryAlign(em, city, storyConflict.Id, storyFaction.Id, now, out result))
			{
				return false;
			}
			WarCityStateAlignment componentData = (em.HasComponent<WarCityStateAlignment>(city) ? em.GetComponentData<WarCityStateAlignment>(city) : new WarCityStateAlignment
			{
				OfferedOrder = storyConflict.Order
			});
			componentData.SideCode = NationRegistry.PackCode(storyFaction.NationIds[0]);
			componentData.OpponentCode = StoryCoalitionService.Load(em, city).PrimaryEnemyCode;
			if (!em.HasComponent<WarCityStateAlignment>(city))
			{
				em.AddComponent<WarCityStateAlignment>(city);
			}
			em.SetComponentData(city, componentData);
			if (em.HasComponent<WarStoryInvitation>(city))
			{
				em.RemoveComponent<WarStoryInvitation>(city);
			}
			return true;
		}
	}
}
