using System;
using System.Linq;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class StoryCampaignScheduler
	{
		internal static void RushOpening(EntityManager em, Entity city, long minute)
		{
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			if (componentData.GeopoliticsMode != 0 || componentData.StrategicWorldEnabled == 0 || componentData.StrategicSetupCompleted == 0 || componentData.StrategicEnemySelectionMode != 2 || StoryCoalitionService.HasAlignment(em, city) || StoryCoalitionService.IsNeutral(em, city))
			{
				return;
			}
			CityStateDiplomacy.Theater theater = CityStateDiplomacy.Nearest(componentData.StrategicCityLatitude, componentData.StrategicCityLongitude, StoryCampaignCatalog.StartDate.AddDays(2.0), unrestricted: true);
			if (theater != null)
			{
				long num = (long)(StoryCampaignCatalog.Find(theater.Id).Order % 3) * 1440L;
				if (componentData.StrategicWorldEpochMinute <= 1)
				{
					componentData.StrategicWorldEpochMinute = minute;
				}
				if (minute - componentData.StrategicWorldEpochMinute < num)
				{
					componentData.StrategicWorldEpochMinute = minute - num;
					em.SetComponentData(city, componentData);
					Tick(em, city, minute);
					CityStateDiplomacy.Tick(em, city, em.GetComponentData<WarSavePreferences>(city), minute);
				}
			}
		}

		internal static void Tick(EntityManager em, Entity city, long minute)
		{
			WarStoryCalendarState componentData = (em.HasComponent<WarStoryCalendarState>(city) ? em.GetComponentData<WarStoryCalendarState>(city) : default(WarStoryCalendarState));
			WarSavePreferences componentData2 = em.GetComponentData<WarSavePreferences>(city);
			if (componentData2.GeopoliticsMode != 0 || componentData2.StrategicWorldEnabled == 0 || componentData2.StrategicSetupCompleted == 0)
			{
				return;
			}
			if (componentData2.StrategicWorldEpochMinute <= 1)
			{
				componentData2.StrategicWorldEpochMinute = minute;
				em.SetComponentData(city, componentData2);
			}
			if (componentData.Version == 1 && componentData.LastEventOrder > 0)
			{
				int num = Math.Min(11, (componentData.LastEventOrder - 1) / 12);
				componentData2.StrategicWorldEpochMinute = minute - (long)(48 + num * 72) * 60L;
				em.SetComponentData(city, componentData2);
				componentData.LastEventOrder = StoryCampaignCatalog.Due(0, StoryCoalitionService.StoryDate(componentData2, minute)).Last().Order;
				componentData.Version = 2;
				em.SetComponentData(city, componentData);
			}
			StoryCampaignEvent[] array = StoryCampaignCatalog.Due(componentData.LastEventOrder, StoryCoalitionService.StoryDate(componentData2, minute));
			if (array.Length != 0)
			{
				StoryCampaignEvent[] array2 = ((array.Length > 12) ? (from x in array
					group x by x.Conflict.Id into x
					select x.Last() into x
					orderby x.Order
					select x).ToArray() : array);
				CityStateDiplomacy.Theater theater = CityStateDiplomacy.Nearest(componentData2.StrategicCityLatitude, componentData2.StrategicCityLongitude, StoryCampaignCatalog.StartDate.AddDays(2.0), unrestricted: true);
				StoryConflict storyConflict = StoryCampaignCatalog.ForSide(StoryCoalitionService.Load(em, city).SideId.ToString());
				StoryCampaignEvent[] array3 = array2;
				foreach (StoryCampaignEvent storyCampaignEvent in array3)
				{
					bool flag = storyCampaignEvent.Conflict == storyConflict || (storyConflict == null && theater != null && storyCampaignEvent.Conflict.Id == theater.Id);
					bool flag2 = storyCampaignEvent.Chapter == 0 || storyCampaignEvent.Chapter == 3 || storyCampaignEvent.Chapter == 4 || storyCampaignEvent.Chapter == 11;
					GeopoliticsNewsService.Add(em, city, StoryCoalitionService.EventMinute(componentData2, storyCampaignEvent.Date), (flag & flag2) ? "MAJOR" : "BRIEF", "fictional_story", StoryBranchService.EventTitle(em, city, storyCampaignEvent), StoryBranchService.EventBody(em, city, storyCampaignEvent), storyCampaignEvent.Conflict.SideA.Nations + "|" + storyCampaignEvent.Conflict.SideB.Nations);
				}
				componentData.Version = 2;
				componentData.LastEventOrder = array[^1].Order;
				componentData.LastMinute = minute;
				if (!em.HasComponent<WarStoryCalendarState>(city))
				{
					em.AddComponent<WarStoryCalendarState>(city);
				}
				em.SetComponentData(city, componentData);
				WarSavePreferences componentData3 = em.GetComponentData<WarSavePreferences>(city);
				componentData3.GeopoliticsLastStoryPhaseOrder = componentData.LastEventOrder;
				em.SetComponentData(city, componentData3);
				UiTelemetryRevision.MarkPersistence();
			}
		}
	}
}
