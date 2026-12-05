using System;
using System.Collections.Generic;
using System.Linq;

namespace WarSkylinesII.Strategic
{
	internal static class StoryCampaignCatalog
	{
		internal const int Version = 2;

		internal static readonly DateTime StartDate = new DateTime(2026, 9, 11);

		internal static readonly DateTime EndDate = StartDate.AddHours(840.0);

		internal static readonly StoryConflict[] Conflicts = new StoryConflict[12]
		{
			C(0, "gulf", "Gulf Sealanes", "Middle East", 26f, 55f, F("gulf_east", "Eastern Gulf Command", "IRN"), F("gulf_escort", "Gulf Escort Coalition", "USA|ISR|ARE"), "Two rival commands contest an invented maritime inspection regime.", "Inspection ultimatum|Convoy incident|Air-defense corridor|Muscat pause|Inspection pact collapses|Island radar contest|Protected shipping trial|Night convoy escalation|Joint monitoring plan|Port-access standoff|Demilitarized corridor|Gulf navigation settlement", "111011011100"),
			C(1, "redsea", "Red Sea Passage", "Middle East", 15f, 43f, F("redsea_front", "Red Sea Maritime Front", "YEM|IRN", "IRN"), F("redsea_guard", "Passage Guarantee", "SAU|EGY|USA"), "The fictional Maritime Front operates through Yemeni bases with an Iranian campaign patron; it is not the Yemeni civilian government.", "Passage toll dispute|Harbor exclusion zone|Escort mandate|Port ceasefire|Front resumes inspections|Coastal battery crisis|Protected relief lane|Patron withdraws from talks|Convoy guarantee|Port-monitor dispute|Disarmament inspections|Passage accord", "111010110100"),
			C(2, "europe", "Eastern Border Compact", "Europe", 49f, 34f, F("europe_east", "Eastern Security Command", "RUS|BLR"), F("europe_west", "Border Defense Compact", "UKR|POL|GBR"), "A fictional security compact disputes long-range weapons inspection zones.", "Inspection zones contested|Rail corridor crisis|Drone exclusion belt|Winter armistice|Inspector withdrawal|Border radar confrontation|Verification window|Compact mobilization|Reconstruction talks|Corridor breach|Joint border monitors|Border settlement", "111011011100"),
			C(3, "blacksea", "Black Sea Access", "Europe", 43f, 34f, F("blacksea_east", "Eastern Access Command", "RUS"), F("blacksea_ports", "Open Ports Coalition", "ROU|TUR|UKR"), "Rival fictional port-access guarantees produce a separate maritime front.", "Port inspection challenge|Mine-clearance dispute|Air escort confrontation|Harbor monitoring|Access guarantees suspended|Rescue corridor agreement|Coastal radar clash|Black Sea patrol crisis|Port summit|Monitors return|Joint shipping service|Access treaty", "111010110000"),
			C(4, "strait", "Pacific Strait", "East Asia", 24f, 121f, F("strait_blockade", "Strait Enforcement Command", "CHN"), F("strait_escort", "Strait Escort Compact", "TWN|USA|JPN"), "An invented exclusion declaration divides rival strait-security coalitions.", "Exclusion declaration|Escort mobilization|Communications cable crisis|Verification ceasefire|Boarding dispute|Air corridor confrontation|Monitored passage|Renewed exclusion order|Maritime arbitration|Inspection walkout|Reciprocal stand-down|Strait navigation treaty", "111011011100"),
			C(5, "reefs", "Southern Reefs", "Southeast Asia", 12f, 115f, F("reefs_zone", "Reef Exclusion Command", "CHN"), F("reefs_access", "Reef Access League", "PHL|VNM|AUS|USA"), "Fictional reef supply stations become the focus of competing escort rules.", "Supply-station crisis|Joint escort operation|Navigation beacon dispute|Fisheries pause|Reef resupply blockade|Aerial warning incident|Access trial|Beacon shutdown|Regional guarantee|Boarding suspension|Supply inspections|Reef access settlement", "111011010000"),
			C(6, "korea", "Peninsula Warning Lines", "East Asia", 38f, 127f, F("korea_north", "Northern Warning Command", "PRK|RUS"), F("korea_south", "Southern Warning Compact", "KOR|USA|JPN"), "An invented warning-system dispute creates a distinct missile-defense confrontation.", "Warning-line dispute|Missile drill crisis|Radar illumination incident|Hotline ceasefire|Inspection refusal|Buffer-zone clash|Exercise freeze|Warning-network outage|Reciprocal access talks|Hotline breakdown|Verified exercise limits|Peninsula warning accord", "111011011100"),
			C(7, "indus", "Indus Water Guarantees", "South Asia", 32f, 74f, F("indus_west", "Western Water Command", "PAK"), F("indus_east", "Eastern Water Command", "IND"), "A fictional water-monitoring failure escalates into a limited regional confrontation.", "Monitoring accusation|Reservoir patrol clash|Airspace warning|Water commission truce|Gauge sabotage dispute|Irrigation guarantee|Border outpost crisis|Water-sharing trial|Inspection confrontation|Joint watershed council|Demobilization schedule|Indus monitoring settlement", "111010101000"),
			C(8, "lakes", "Great Lakes Transit", "Africa", -2f, 29f, F("lakes_compact", "Lakes Transit Compact", "COD|AGO"), F("lakes_front", "Frontier Transit Movement", "RWA|UGA", "RWA"), "The fictional Frontier Transit Movement uses patron-provided regional bases in a dispute over protected trade roads.", "Transit checkpoint crisis|Corridor escort clashes|Airport access dispute|Monitored road ceasefire|Patron reinforcement|River crossing crisis|Customs observer trial|Transit pact rupture|Lakes mediation summit|Escort withdrawal dispute|Joint road monitors|Transit reconciliation", "111011011100"),
			C(9, "sahel", "Sahel Supply Roads", "Africa", 14f, 1f, F("sahel_inland", "Inland Security League", "MLI|BFA|NER"), F("sahel_coast", "Coastal Route Compact", "NGA|CIV|SEN"), "Two invented security coalitions contest cross-border supply-route guarantees.", "Road guarantees collapse|Cross-border escort crisis|Air bridge confrontation|Humanitarian route truce|Checkpoint return|Supply convoy incident|Regional arbitration|Inland patrol expansion|Route federation talks|Inspection agreement|Demobilization monitors|Sahel route settlement", "111011010000"),
			C(10, "atlantic", "Atlantic Resource Corridor", "Americas", 7f, -58f, F("atlantic_access", "Atlantic Access League", "BRA|GUY"), F("atlantic_front", "Northern Resource Front", "VEN|CUB", "VEN"), "The fictional Northern Resource Front contests a multinational resource-corridor charter; patron nations provide its game launch sites.", "Charter dispute|Survey escort crisis|River access confrontation|Survey ceasefire|Charter vote rejected|Air patrol dispute|Observer mission|Front inspection campaign|Resource-sharing summit|Verification dispute|Mutual patrol limits|Atlantic charter settlement", "111011011100"),
			C(11, "oceanic", "Oceanic Cable Route", "Oceania", -12f, 155f, F("oceanic_guard", "Oceanic Cable Compact", "AUS|NZL|FJI"), F("oceanic_access", "Eastern Route Coalition", "CHN|PNG"), "Competing fictional cable-repair guarantees split an invented Pacific infrastructure coalition.", "Cable access ultimatum|Repair convoy dispute|Island radar crisis|Repair-access truce|Permit system collapses|Ocean escort crisis|Island mediation|Eastern inspection order|Repair guarantee summit|Patrol limitation talks|Cable verification mission|Oceanic infrastructure accord", "111011011000")
		};

		internal static readonly StoryCampaignEvent[] Events = BuildEvents();

		private static StoryFaction F(string id, string label, string nations, string patron = "")
		{
			return new StoryFaction
			{
				Id = id,
				Label = label,
				Nations = nations,
				Patron = patron
			};
		}

		private static StoryConflict C(int order, string id, string name, string region, float lat, float lon, StoryFaction a, StoryFaction b, string premise, string chapters, string war)
		{
			return new StoryConflict
			{
				Order = order,
				Id = id,
				Name = name,
				Region = region,
				Latitude = lat,
				Longitude = lon,
				SideA = a,
				SideB = b,
				Premise = premise,
				Chapters = chapters.Split('|'),
				Hostilities = war.Select((char x) => x == '1').ToArray()
			};
		}

		private static StoryCampaignEvent[] BuildEvents()
		{
			List<StoryCampaignEvent> list = new List<StoryCampaignEvent>();
			StoryConflict[] conflicts = Conflicts;
			foreach (StoryConflict storyConflict in conflicts)
			{
				for (int j = 0; j < 12; j++)
				{
					DateTime date = StartDate.AddHours(storyConflict.Order % 3 * 24 + j * 72);
					bool flag = storyConflict.Hostilities[j];
					list.Add(new StoryCampaignEvent
					{
						Chapter = j,
						Date = date,
						Conflict = storyConflict,
						AtWar = flag,
						Id = storyConflict.Id + "_" + (2026 + j),
						Title = storyConflict.Name + ": " + storyConflict.Chapters[j],
						Body = storyConflict.SideA.Label + " and " + storyConflict.SideB.Label + " are confronting a new dispute over " + StoryBranchService.Stakes[storyConflict.Order] + ". The latest development, described by regional officials as the " + storyConflict.Chapters[j].ToLowerInvariant() + ", has prompted fresh consultations among governments, transport operators and emergency services. " + (flag ? "Military restrictions remain in effect, and defense authorities have warned that further attacks are possible. Residents are being asked to follow official alerts while essential services review their contingency plans." : "A monitored pause has opened space for talks. New attacks associated with this theater are suspended, although forces already in motion may not receive stand-down instructions in time.") + "\n\nOfficials say the next stage will depend on access for observers and whether each side honors its commitments. The city can keep its involvement limited, build support for a negotiated settlement, or explicitly authorize a wider intervention; membership alone does not commit it to every conflict involving its partners."
					});
				}
			}
			StoryCampaignEvent[] array = (from x in list
				orderby x.Date, x.Conflict.Order
				select x).ToArray();
			for (int num = 0; num < array.Length; num++)
			{
				array[num].Order = num + 1;
			}
			return array;
		}

		internal static StoryCampaignEvent Current(StoryConflict conflict, DateTime date)
		{
			return Events.LastOrDefault((StoryCampaignEvent x) => x.Conflict == conflict && x.Date <= date);
		}

		internal static IEnumerable<StoryConflict> ActiveConflicts(DateTime date)
		{
			return Conflicts.Where((StoryConflict x) => Current(x, date)?.AtWar ?? false);
		}

		internal static StoryConflict Find(string id)
		{
			return Conflicts.FirstOrDefault((StoryConflict x) => x.Id == id);
		}

		internal static StoryConflict ForSide(string side)
		{
			return Conflicts.FirstOrDefault((StoryConflict x) => x.Side(side) != null);
		}

		internal static bool Opponents(StoryConflict c, string a, string b)
		{
			if (a != b)
			{
				if (!c.SideA.NationIds.Contains(a) || !c.SideB.NationIds.Contains(b))
				{
					if (c.SideB.NationIds.Contains(a))
					{
						return c.SideA.NationIds.Contains(b);
					}
					return false;
				}
				return true;
			}
			return false;
		}

		internal static bool EverOpponents(string a, string b)
		{
			return Conflicts.Any((StoryConflict x) => Opponents(x, a, b));
		}

		internal static long NextOpposingBoundary(string a, string b, long now)
		{
			if (now <= 0)
			{
				return long.MaxValue;
			}
			DateTime date = new DateTime(Math.Min(DateTime.MaxValue.Ticks / 600000000, now) * 600000000);
			if (ActiveConflicts(date).Any((StoryConflict x) => Opponents(x, a, b)))
			{
				return now;
			}
			StoryCampaignEvent storyCampaignEvent = Events.FirstOrDefault((StoryCampaignEvent x) => x.Date > date && x.AtWar && Opponents(x.Conflict, a, b));
			if (storyCampaignEvent != null)
			{
				return storyCampaignEvent.Date.Ticks / 600000000;
			}
			return long.MaxValue;
		}

		internal static StoryCampaignEvent[] Due(int after, DateTime date)
		{
			return Events.Where((StoryCampaignEvent x) => x.Order > after && x.Date <= date).ToArray();
		}

		internal static GeopoliticsStoryPhaseData[] AsPhases()
		{
			return Events.Select((StoryCampaignEvent e) => new GeopoliticsStoryPhaseData
			{
				Order = e.Order,
				StartYear = e.Date.Year,
				StartMonth = e.Date.Month,
				StartDay = e.Date.Day,
				Id = e.Id,
				Title = e.Title,
				Classification = "fictional_story",
				Summary = e.Body,
				Primary = e.Conflict.SideA.Nations,
				Secondary = e.Conflict.SideB.Nations,
				Effects = (e.AtWar ? "active_hostilities" : "theater_ceasefire")
			}).ToArray();
		}
	}
}
