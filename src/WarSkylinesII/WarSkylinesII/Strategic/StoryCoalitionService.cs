using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class StoryCoalitionService
	{
		internal static WarStoryCoalition Load(EntityManager em, Entity city)
		{
			if (!(city != Entity.Null) || !em.Exists(city) || !em.HasComponent<WarStoryCoalition>(city))
			{
				return default;
			}
			return em.GetComponentData<WarStoryCoalition>(city);
		}

		internal static bool HasAlignment(EntityManager em, Entity city)
		{
			return Load(em, city).Disposition == 1;
		}

		internal static bool IsNeutral(EntityManager em, Entity city)
		{
			return Load(em, city).Disposition == 2;
		}

		private static bool Enabled(EntityManager em, Entity city)
		{
			if (city == Entity.Null || !em.Exists(city) || !em.HasComponent<WarSavePreferences>(city))
			{
				return false;
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			if (componentData.GeopoliticsMode == 0 && componentData.StrategicWorldEnabled != 0)
			{
				return componentData.StrategicSetupCompleted != 0;
			}
			return false;
		}

		internal static bool IsAlly(EntityManager em, Entity city, int nation)
		{
			if (nation != 0)
			{
				return IsAlly(em, city, NationRegistry.UnpackCode(nation));
			}
			return false;
		}

		internal static bool IsAlly(EntityManager em, Entity city, string nation)
		{
			WarStoryCoalition warStoryCoalition = Load(em, city);
			if (Enabled(em, city) && warStoryCoalition.Disposition == 1)
			{
				return StoryCoalitionRules.Contains(warStoryCoalition.Allies, nation);
			}
			return false;
		}

		internal static bool IsEnemy(EntityManager em, Entity city, int nation)
		{
			if (nation != 0)
			{
				return IsEnemy(em, city, NationRegistry.UnpackCode(nation));
			}
			return false;
		}

		internal static bool IsEnemy(EntityManager em, Entity city, string nation)
		{
			WarStoryCoalition warStoryCoalition = Load(em, city);
			if (!string.IsNullOrEmpty(nation) && nation.Length == 3 && Enabled(em, city) && warStoryCoalition.Disposition == 1 && NationRegistry.PackCode(nation) != warStoryCoalition.HomeCode)
			{
				return StoryCoalitionRules.Contains(warStoryCoalition.Enemies, nation);
			}
			return false;
		}

		internal static int[] EnemyCodes(EntityManager em, Entity city)
		{
			if (!Enabled(em, city))
			{
				return new int[0];
			}
			return Codes(Load(em, city).Enemies);
		}

		internal static int[] AllyCodes(EntityManager em, Entity city)
		{
			if (!Enabled(em, city))
			{
				return new int[0];
			}
			return Codes(Load(em, city).Allies);
		}

		private static int[] Codes(FixedString512Bytes s)
		{
			return (from x in s.ToString().Split('|')
				where x.Length == 3 && x != "CST"
				select x).Select(NationRegistry.PackCode).ToArray();
		}

		internal static void Reset(EntityManager em, Entity city)
		{
			if (em.HasComponent<WarStoryCoalition>(city))
			{
				em.RemoveComponent<WarStoryCoalition>(city);
			}
			UiTelemetryRevision.MarkPersistence();
		}

		internal static bool TryAlign(EntityManager em, Entity city, string conflictId, string sideId, long minute, out string result)
		{
			result = "This fictional campaign alignment is unavailable.";
			if (!Enabled(em, city) || minute <= 0)
			{
				return false;
			}
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			StoryConflict storyConflict = StoryCampaignCatalog.Find(conflictId);
			StoryFaction storyFaction = storyConflict?.Side(sideId);
			DateTime date = StoryDate(p, minute);
			if (storyConflict == null || !StoryCampaignCatalog.ActiveConflicts(date).Contains(storyConflict))
			{
				return false;
			}
			string home = CityStateDiplomacy.Home(in p);
			StoryCoalitionRules.Selection selection = StoryBranchService.Build(em, city, storyConflict, storyFaction, home, date);
			if (selection == null)
			{
				result = "This side would place your own nation in the opposing coalition.";
				return false;
			}
			StoreSelection(em, city, storyFaction, home, selection, minute);
			result = "Aligned with " + storyFaction.Label + " in the fictional campaign. Allies: " + Names(selection.Allies) + ". Active war enemies: " + Names(selection.Enemies) + ". Political identity and airborne packages are retained.";
			return true;
		}

		private static void StoreSelection(EntityManager em, Entity city, StoryFaction side, string home, StoryCoalitionRules.Selection selected, long minute)
		{
			WarStoryCoalition state = new WarStoryCoalition
			{
				Version = 1,
				Disposition = 1,
				HomeCode = NationRegistry.PackCode(home),
				PrimaryEnemyCode = selected.PrimaryEnemyCode,
				ChosenMinute = minute,
				EvaluatedMinute = minute,
				Revision = Load(em, city).Revision + 1,
				SideId = new FixedString512Bytes(side.Id),
				Allies = new FixedString512Bytes(string.Join("|", selected.Allies)),
				Enemies = new FixedString512Bytes(string.Join("|", selected.Enemies))
			};
			Store(em, city, state);
			SetPrimary(em, city, state.PrimaryEnemyCode);
		}

		internal static bool StayNeutral(EntityManager em, Entity city, long minute, out string result)
		{
			result = "This decision is unavailable outside Story mode.";
			if (!Enabled(em, city))
			{
				return false;
			}
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			Store(em, city, new WarStoryCoalition
			{
				Version = 1,
				Disposition = 2,
				HomeCode = NationRegistry.PackCode(CityStateDiplomacy.Home(in p)),
				ChosenMinute = minute,
				EvaluatedMinute = minute,
				Revision = Load(em, city).Revision + 1
			});
			SetPrimary(em, city, 0);
			result = "The city remains neutral in the fictional coalition conflicts. No new coalition attacks are scheduled; already airborne attacks continue.";
			return true;
		}

		internal static void Tick(EntityManager em, Entity city, WarSavePreferences p, long minute)
		{
			if (!Enabled(em, city) || minute <= 0)
			{
				return;
			}
			WarStoryCoalition warStoryCoalition = Load(em, city);
			if (warStoryCoalition.Disposition == 0 && em.HasComponent<WarCityStateAlignment>(city))
			{
				WarCityStateAlignment componentData = em.GetComponentData<WarCityStateAlignment>(city);
				if (componentData.SideCode != 0 && componentData.OpponentCode != 0)
				{
					string leader = NationRegistry.UnpackCode(componentData.SideCode);
					string opponent = NationRegistry.UnpackCode(componentData.OpponentCode);
					StoryConflict storyConflict = StoryCampaignCatalog.Conflicts.FirstOrDefault((StoryConflict x) => StoryCampaignCatalog.Opponents(x, leader, opponent));
					StoryFaction side = ((storyConflict == null) ? null : new StoryFaction[2] { storyConflict.SideA, storyConflict.SideB }.FirstOrDefault((StoryFaction x) => x.NationIds.Contains(leader)));
					string home = CityStateDiplomacy.Home(in p);
					StoryCoalitionRules.Selection selection = ((storyConflict == null) ? null : StoryBranchService.Build(em, city, storyConflict, side, home, StoryDate(p, minute)));
					if (selection != null)
					{
						StoreSelection(em, city, side, home, selection, minute);
						warStoryCoalition = Load(em, city);
						p = em.GetComponentData<WarSavePreferences>(city);
					}
				}
			}
			string text = CityStateDiplomacy.Home(in p);
			if (warStoryCoalition.Disposition == 2)
			{
				if (warStoryCoalition.HomeCode != NationRegistry.PackCode(text))
				{
					Reset(em, city);
				}
				else
				{
					ReconcilePrimary(em, city, p, 0);
				}
			}
			else
			{
				if (warStoryCoalition.Disposition != 1)
				{
					return;
				}
				if (warStoryCoalition.HomeCode != NationRegistry.PackCode(text))
				{
					Reset(em, city);
					return;
				}
				if (warStoryCoalition.EvaluatedMinute == minute)
				{
					ReconcilePrimary(em, city, p, warStoryCoalition.PrimaryEnemyCode);
					return;
				}
				StoryConflict storyConflict2 = StoryCampaignCatalog.ForSide(warStoryCoalition.SideId.ToString());
				if (storyConflict2 == null)
				{
					Reset(em, city);
					return;
				}
				StoryCoalitionRules.Selection selection2 = StoryBranchService.Build(em, city, storyConflict2, storyConflict2.Side(warStoryCoalition.SideId.ToString()), text, StoryDate(p, minute));
				if (selection2 != null)
				{
					string text2 = string.Join("|", selection2.Allies);
					string text3 = string.Join("|", selection2.Enemies);
					if (warStoryCoalition.Allies.ToString() == text2 && warStoryCoalition.Enemies.ToString() == text3)
					{
						warStoryCoalition.EvaluatedMinute = minute;
						em.SetComponentData(city, warStoryCoalition);
						ReconcilePrimary(em, city, p, warStoryCoalition.PrimaryEnemyCode);
						return;
					}
					warStoryCoalition.Allies = new FixedString512Bytes(text2);
					warStoryCoalition.Enemies = new FixedString512Bytes(text3);
					warStoryCoalition.PrimaryEnemyCode = selection2.PrimaryEnemyCode;
					warStoryCoalition.EvaluatedMinute = minute;
					warStoryCoalition.Revision++;
					Store(em, city, warStoryCoalition);
					SetPrimary(em, city, warStoryCoalition.PrimaryEnemyCode);
				}
			}
		}

		private static void Store(EntityManager em, Entity city, WarStoryCoalition state)
		{
			if (!em.HasComponent<WarStoryCoalition>(city))
			{
				em.AddComponent<WarStoryCoalition>(city);
			}
			em.SetComponentData(city, state);
			UiTelemetryRevision.MarkPersistence();
		}

		private static int DeclaredPrimary(EntityManager em, Entity city, int fallback)
		{
			if (em.HasComponent<WarDiplomaticCampaign>(city))
			{
				WarDiplomaticCampaign componentData = em.GetComponentData<WarDiplomaticCampaign>(city);
				if (componentData.Goal > 0 && componentData.Enemy != 0)
				{
					return componentData.Enemy;
				}
			}
			return fallback;
		}

		private static void SetPrimary(EntityManager em, Entity city, int code)
		{
			code = DeclaredPrimary(em, city, code);
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			int strategicEnemyNationCode = componentData.StrategicEnemyNationCode;
			componentData.StrategicEnemyNationCode = code;
			componentData.StrategicEnemySelectionMode = 1;
			componentData.StrategicEnemyRevealed = 1;
			componentData.GeopoliticsRevision++;
			componentData.GeopoliticsRelationshipRevision++;
			em.SetComponentData(city, componentData);
			if (strategicEnemyNationCode != code && em.HasComponent<WarDiplomaticCampaign>(city) && em.GetComponentData<WarDiplomaticCampaign>(city).Goal == 0)
			{
				em.RemoveComponent<WarDiplomaticCampaign>(city);
			}
		}

		private static void ReconcilePrimary(EntityManager em, Entity city, WarSavePreferences p, int code)
		{
			code = DeclaredPrimary(em, city, code);
			if (p.StrategicEnemyNationCode != code || p.StrategicEnemySelectionMode != 1 || p.StrategicEnemyRevealed != 1)
			{
				SetPrimary(em, city, code);
			}
		}

		internal static DateTime StoryDate(WarSavePreferences p, long minute)
		{
			if (p.StrategicWorldEpochMinute <= 0)
			{
				return Date(minute);
			}
			return StoryCampaignCatalog.StartDate.AddMinutes(Math.Max(0L, Math.Min(5000000L, minute - p.StrategicWorldEpochMinute)));
		}

		internal static long EventMinute(WarSavePreferences p, DateTime date)
		{
			if (p.StrategicWorldEpochMinute <= 0)
			{
				return date.Ticks / 600000000;
			}
			return p.StrategicWorldEpochMinute + (long)(date - StoryCampaignCatalog.StartDate).TotalMinutes;
		}

		internal static DateTime Date(long minute)
		{
			return new DateTime(Math.Max(0L, Math.Min(DateTime.MaxValue.Ticks / 600000000, minute)) * 600000000);
		}

		private static string Names(IEnumerable<string> nations)
		{
			return string.Join(", ", nations.Select((string x) =>
			{
				string result = ((!GeopoliticsBaseline.TryGetCountry(x, out var data)) ? ((!(x == "CST")) ? x : "your independent city") : data.Name);
				return result;
			}));
		}

		internal static void AdjustMetrics(EntityManager em, Entity city, string a, string b, ref int affinity, ref int cooperation, ref int tension, ref int trust)
		{
			if (!Enabled(em, city))
			{
				return;
			}
			string text = CityStateDiplomacy.Home(em.GetComponentData<WarSavePreferences>(city));
			string text2;
			if (a == text)
			{
				text2 = b;
			}
			else
			{
				text2 = ((b == text) ? a : null);
			}
			if (text2 != null && !(a == b))
			{
				if (IsEnemy(em, city, text2))
				{
					affinity = Math.Min(affinity, -60);
					cooperation = 0;
					tension = Math.Max(tension, 90);
					trust = Math.Min(trust, 15);
				}
				else if (IsAlly(em, city, text2))
				{
					affinity = Math.Max(affinity, 70);
					cooperation = Math.Max(cooperation, 70);
					tension = Math.Min(tension, 20);
					trust = Math.Max(trust, 70);
				}
			}
		}
	}
}
