using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.Simulation;
using Unity.Entities;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	[CompilerGenerated]
	public sealed class GeopoliticsSimulationSystem : SystemBase
	{
		private CitySystem _citySystem;

		private bool _announced;

		private long _lastObservedMinute = long.MinValue;

		private Entity _lastObservedCity = Entity.Null;

		private int _lastGate = -1;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (!_announced)
			{
				_announced = true;
				WarLog.Info("GEOPOLITICS READY: fictional campaign baseline, independent regional calendars and saved coalition allegiance enabled.");
			}
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<WarSavePreferences>(entity))
			{
				return;
			}
			if (entity != _lastObservedCity)
			{
				_lastObservedCity = entity;
				_lastObservedMinute = long.MinValue;
				_lastGate = -1;
			}
			GeopoliticsPersistence.MigrateLegacy(EntityManager, entity);
			WarSavePreferences componentData = EntityManager.GetComponentData<WarSavePreferences>(entity);
			int num = componentData.InitialSetupCompleted | (componentData.StrategicWorldEnabled << 1) | (componentData.StrategicSetupCompleted << 2) | (componentData.GeopoliticsMode << 3);
			if (num != _lastGate)
			{
				_lastGate = num;
				WarLog.Info("NEWS SCHEDULER: setup=" + componentData.InitialSetupCompleted + " world=" + componentData.StrategicWorldEnabled + " location=" + componentData.StrategicSetupCompleted + " mode=" + componentData.GeopoliticsMode + " date=" + StoryCoalitionService.Date(StrategicWorldSimulationSystem.CurrentMinuteKey).ToString("yyyy-MM-dd HH:mm"));
			}
			if (componentData.InitialSetupCompleted == 0 || componentData.StrategicWorldEnabled == 0 || componentData.StrategicSetupCompleted == 0)
			{
				return;
			}
			long currentMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
			if (currentMinuteKey <= 0 || currentMinuteKey == _lastObservedMinute)
			{
				return;
			}
			_lastObservedMinute = currentMinuteKey;
			DiplomaticAgreements.Tick(EntityManager, entity, currentMinuteKey);
			WorldWarLedger.Tick(EntityManager, entity, currentMinuteKey);
			WarCampaignLedger.SyncCasualties(EntityManager, entity, currentMinuteKey, WarCasualtyLedger.CivilianCasualties + WarCasualtyLedger.MilitaryCasualties);
			long worldNewsLastBriefMinute = componentData.WorldNewsLastBriefMinute;
			if (worldNewsLastBriefMinute <= 0 || currentMinuteKey - worldNewsLastBriefMinute >= 720)
			{
				WarSavePreferences componentData2 = EntityManager.GetComponentData<WarSavePreferences>(entity);
				componentData2.WorldNewsLastBriefMinute = currentMinuteKey;
				EntityManager.SetComponentData(entity, componentData2);
				if (worldNewsLastBriefMinute > 0)
				{
					int num2 = (int)(currentMinuteKey / 720 % WorldNewsLexicon.BriefKinds.Length);
					GeopoliticsNewsService.Add(EntityManager, entity, currentMinuteKey, "BRIEF", WorldNewsLexicon.BriefKinds[num2], WorldNewsLexicon.BriefTitles[num2], WorldNewsLexicon.BriefBodies[num2], NationRegistry.UnpackCode(componentData.StrategicHomeNationCode));
				}
			}
			componentData = EntityManager.GetComponentData<WarSavePreferences>(entity);
			GeopoliticsRuntimeState state = GeopoliticsPersistence.LoadRuntime(componentData);
			if (state.Initialized == 0)
			{
				state.Initialized = 1;
				state.LastDynamicNewsMinute = currentMinuteKey;
				state.LastCivilianCasualties = WarCasualtyLedger.CivilianCasualties;
				state.PendingCivilianCasualties = 0L;
				GeopoliticsPersistence.StoreRuntime(EntityManager, entity, state);
				GeopoliticsNewsService.Add(EntityManager, entity, currentMinuteKey, "BRIEF", "baseline", "Fictional campaign: Fractured Deterrence", "This campaign uses fictional conflicts and coalitions. Its timeline begins near city setup and advances with campaign time. It is a game scenario, not a record or forecast of real-world history.", "");
				state = GeopoliticsPersistence.LoadRuntime(EntityManager, entity);
			}
			CityStateDiplomacy.Tick(EntityManager, entity, componentData, currentMinuteKey);
			state = GeopoliticsPersistence.LoadRuntime(EntityManager, entity);
			ProcessCivilianCasualties(entity, currentMinuteKey, componentData, ref state);
			if (componentData.GeopoliticsMode != 0)
			{
				ProcessBaselineConflictEvents(entity, currentMinuteKey, componentData, ref state);
			}
			NationDiplomacyAI.Tick(EntityManager, entity, currentMinuteKey);
			state = GeopoliticsPersistence.LoadRuntime(EntityManager, entity);
			if (componentData.GeopoliticsMode == 0)
			{
				ProcessStoryMode(entity, currentMinuteKey, ref state);
			}
			else
			{
				ProcessDynamicMode(entity, currentMinuteKey, componentData, ref state);
			}
			GeopoliticsPersistence.StoreRuntime(EntityManager, entity, state);
		}

		private void ProcessCivilianCasualties(Entity city, long minuteKey, WarSavePreferences prefs, ref GeopoliticsRuntimeState state)
		{
			long civilianCasualties = WarCasualtyLedger.CivilianCasualties;
			if (civilianCasualties < state.LastCivilianCasualties)
			{
				state.LastCivilianCasualties = civilianCasualties;
				state.PendingCivilianCasualties = 0L;
				return;
			}
			long num = civilianCasualties - state.LastCivilianCasualties;
			state.LastCivilianCasualties = civilianCasualties;
			if (num > 0)
			{
				state.PendingCivilianCasualties = SafeAdd(state.PendingCivilianCasualties, num);
			}
			if (state.PendingCivilianCasualties >= 5)
			{
				string text = CityStateDiplomacy.Home(in prefs);
				string text2 = DiplomacyDispatchCatalog.NationName(text);
				long pendingCivilianCasualties = state.PendingCivilianCasualties;
				state.PendingCivilianCasualties = 0L;
				GeopoliticsPersistence.StoreRuntime(EntityManager, city, state);
				GeopoliticsNewsService.Add(EntityManager, city, minuteKey, (pendingCivilianCasualties >= 25) ? "MAJOR" : "LOCAL", "civilian_casualties", "Civilian casualties reported in " + text2, pendingCivilianCasualties + " confirmed civilian deaths have been attributed to recent combat effects. The incident is entering the strategic news cycle.", text);
				state = GeopoliticsPersistence.LoadRuntime(EntityManager, city);
			}
		}

		private void ProcessBaselineConflictEvents(Entity city, long minuteKey, WarSavePreferences prefs, ref GeopoliticsRuntimeState state)
		{
			WarSavePreferences componentData = EntityManager.GetComponentData<WarSavePreferences>(city);
			if (componentData.GeopoliticsLastBaselineEventMinute <= 0)
			{
				componentData.GeopoliticsLastBaselineEventMinute = minuteKey - 360;
				EntityManager.SetComponentData(city, componentData);
			}
			if (minuteKey - componentData.GeopoliticsLastBaselineEventMinute < 360)
			{
				return;
			}
			componentData = EntityManager.GetComponentData<WarSavePreferences>(city);
			componentData.GeopoliticsLastBaselineEventMinute = minuteKey;
			EntityManager.SetComponentData(city, componentData);
			int num = GeopoliticsBaseline.Conflicts.Length;
			if (num <= 0)
			{
				return;
			}
			int strategicHomeNationCode = componentData.StrategicHomeNationCode;
			long num2 = minuteKey / 360;
			int num3 = (int)((num2 * 13 + (long)city.Index * 19L + strategicHomeNationCode) % num);
			if (num3 < 0)
			{
				num3 += num;
			}
			GeopoliticsConflictData geopoliticsConflictData = GeopoliticsBaseline.Conflicts[num3];
			string[] array = SplitActors(geopoliticsConflictData.StateParties);
			if (array.Length != 0)
			{
				int num4 = (int)((array.Length > 1) ? ((num2 + num3) % array.Length) : 0);
				string text = array[num4];
				string text2 = ((array.Length > 1) ? array[(num4 + 1) % array.Length] : array[0]);
				string text3 = (GeopoliticsBaseline.TryGetCountry(text, out var data) ? data.Name : text);
				string text4 = (GeopoliticsBaseline.TryGetCountry(text2, out var data2) ? data2.Name : text2);
				int num5 = (int)((num2 + geopoliticsConflictData.Intensity + (long)num3 * 3L) % 6);
				string level = ((geopoliticsConflictData.Intensity >= 80) ? "WATCH" : "BRIEF");
				int num6 = 0;
				int num7 = 0;
				int num8 = 0;
				int num9 = 0;
				string kind;
				string headline;
				string body;
				switch (num5)
				{
				case 0:
					kind = "attack_wave";
					headline = "Attack wave reported in " + geopoliticsConflictData.Name;
					body = text3 + "-linked launch activity is moving toward " + text4 + " positions. Regional air-defense networks are tracking the package.";
					num6 = -2;
					num8 = 4;
					num9 = -2;
					break;
				case 1:
					kind = "strike_hit";
					headline = text4 + " was hit amid " + geopoliticsConflictData.Name;
					body = "Strategic reporting indicates a successful strike inside the active conflict theater. Damage assessment remains incomplete.";
					num6 = -2;
					num8 = 3;
					num9 = -1;
					break;
				case 2:
					kind = "air_intercept";
					headline = "Interceptors engage threats over " + geopoliticsConflictData.Name;
					body = text4 + "-aligned air defenses report an interception attempt against incoming aircraft, drones or missiles.";
					num7 = 1;
					num8 = 1;
					break;
				case 3:
					kind = "truce_talks";
					headline = "Truce talks discussed around " + geopoliticsConflictData.Name;
					body = "Diplomatic channels are probing a limited de-escalation. A ceasefire is not guaranteed and the underlying dispute remains active.";
					num6 = 2;
					num7 = 1;
					num8 = -5;
					num9 = 2;
					level = "DIPLO";
					break;
				case 4:
					kind = "high_casualty";
					headline = "High casualties reported in " + geopoliticsConflictData.Name;
					body = "Field reporting describes a high-casualty episode in the conflict theater, increasing political pressure on the involved parties.";
					num6 = -1;
					num8 = 3;
					num9 = -1;
					level = ((geopoliticsConflictData.Intensity >= 75) ? "MAJOR" : "WATCH");
					break;
				default:
					kind = "situation_update";
					headline = geopoliticsConflictData.Name + " remains active";
					body = "Situation update: " + geopoliticsConflictData.Status + ". Trend: " + geopoliticsConflictData.Trend + ".";
					break;
				}
				if (!string.Equals(text, text2, StringComparison.OrdinalIgnoreCase) && (num6 != 0 || num7 != 0 || num8 != 0 || num9 != 0))
				{
					GeopoliticsRelationshipService.Apply(EntityManager, city, text, text2, num6, num7, num8, num9, minuteKey, markInteraction: false);
				}
				GeopoliticsNewsService.Add(EntityManager, city, minuteKey, level, kind, headline, body, geopoliticsConflictData.StateParties);
				state = GeopoliticsPersistence.LoadRuntime(EntityManager, city);
			}
		}

		private void ProcessStoryMode(Entity city, long minuteKey, ref GeopoliticsRuntimeState state)
		{
			StoryCampaignScheduler.Tick(EntityManager, city, minuteKey);
			StoryCoalitionService.Tick(EntityManager, city, EntityManager.GetComponentData<WarSavePreferences>(city), minuteKey);
			state = GeopoliticsPersistence.LoadRuntime(EntityManager, city);
		}

		private void ProcessDynamicMode(Entity city, long minuteKey, WarSavePreferences prefs, ref GeopoliticsRuntimeState state)
		{
			if (state.LastDynamicNewsMinute <= 0)
			{
				state.LastDynamicNewsMinute = minuteKey;
				return;
			}
			DateTime dateTime = new DateTime(minuteKey * 600000000);
			if (!CampaignCalendar.MonthlyEventDue(state.LastDynamicNewsMinute, minuteKey))
			{
				return;
			}
			state.LastDynamicNewsMinute = minuteKey;
			int num = GeopoliticsBaseline.Conflicts.Length;
			if (num > 0)
			{
				int strategicHomeNationCode = prefs.StrategicHomeNationCode;
				int num2 = (int)(((long)dateTime.Year * 12L + dateTime.Month + (long)city.Index * 31L + strategicHomeNationCode) % num);
				if (num2 < 0)
				{
					num2 += num;
				}
				GeopoliticsConflictData geopoliticsConflictData = GeopoliticsBaseline.Conflicts[num2];
				GeopoliticsPersistence.StoreRuntime(EntityManager, city, state);
				GeopoliticsNewsService.Add(EntityManager, city, minuteKey, (geopoliticsConflictData.Intensity >= 70) ? "MAJOR" : "BRIEF", "dynamic_conflict", geopoliticsConflictData.Name, "Regional update: " + geopoliticsConflictData.Status + ". Trend: " + geopoliticsConflictData.Trend + ".", geopoliticsConflictData.StateParties);
				state = GeopoliticsPersistence.LoadRuntime(EntityManager, city);
			}
		}

		private static string[] SplitActors(string actors)
		{
			if (string.IsNullOrWhiteSpace(actors))
			{
				return new string[0];
			}
			string[] array = actors.Split('|');
			List<string> list = new List<string>();
			for (int i = 0; i < array.Length; i++)
			{
				string text = (array[i] ?? string.Empty).Trim().ToUpperInvariant();
				if (!string.IsNullOrEmpty(text) && !list.Contains(text))
				{
					list.Add(text);
				}
			}
			return list.ToArray();
		}

		private static string JoinActors(string a, string b)
		{
			if (string.IsNullOrEmpty(a))
			{
				return b ?? string.Empty;
			}
			if (string.IsNullOrEmpty(b))
			{
				return a;
			}
			return a + "|" + b;
		}

		private static long SafeAdd(long a, long b)
		{
			if (b > 0 && a > long.MaxValue - b)
			{
				return long.MaxValue;
			}
			return a + b;
		}

		[Preserve]
		public GeopoliticsSimulationSystem()
		{
		}
	}
}
