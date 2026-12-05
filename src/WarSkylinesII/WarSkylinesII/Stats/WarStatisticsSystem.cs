using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Game.Simulation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.Strategic;
using WarSkylinesII.UI;

namespace WarSkylinesII.Stats
{
	[CompilerGenerated]
	public sealed class WarStatisticsSystem : SystemBase
	{
		private EntityQuery _events;

		private EntityQuery _stats;

		private EntityQuery _state;

		private CitySystem _citySystem;

		private int _lastGeopoliticsNewsWave = -1;

		private static readonly List<WarWaveHistoryRecord> WaveHistory = new List<WarWaveHistoryRecord>(16);

		private static int _historyCityIndex = int.MinValue;

		private static int _historyCityVersion = int.MinValue;

		private static int _compositionWave;

		private static int _compositionBallistic;

		private static int _compositionHypersonic;

		private static int _compositionCruise;

		private static int _compositionDrones;

		private static int _compositionAircraft;

		private static long _currentEstimatedCityDamage;

		public static int LastWaveNumber { get; private set; }

		public static int LastWaveExpected { get; private set; }

		public static int LastWaveDestroyed { get; private set; }

		public static int LastWaveEscaped { get; private set; }

		public static int LastWaveStrategicHits { get; private set; }

		public static int LastWaveDefenseRating { get; private set; } = 100;

		public static void BeginWaveComposition(int wave, int ballistic, int hypersonic, int cruise, int drones, int aircraft)
		{
			_compositionWave = wave;
			_compositionBallistic = ballistic;
			_compositionHypersonic = hypersonic;
			_compositionCruise = cruise;
			_compositionDrones = drones;
			_compositionAircraft = aircraft;
			_currentEstimatedCityDamage = 0L;
		}

		public static string GetWaveHistoryJson()
		{
			StringBuilder stringBuilder = new StringBuilder(1024);
			stringBuilder.Append('[');
			for (int num = WaveHistory.Count - 1; num >= 0; num--)
			{
				if (num != WaveHistory.Count - 1)
				{
					stringBuilder.Append(',');
				}
				WarWaveHistoryRecord warWaveHistoryRecord = WaveHistory[num];
				stringBuilder.Append('{');
				stringBuilder.Append("\"wave\":").Append(warWaveHistoryRecord.Wave).Append(',');
				stringBuilder.Append("\"ballistic\":").Append(warWaveHistoryRecord.Ballistic).Append(',');
				stringBuilder.Append("\"hypersonic\":").Append(warWaveHistoryRecord.Hypersonic).Append(',');
				stringBuilder.Append("\"cruise\":").Append(warWaveHistoryRecord.Cruise).Append(',');
				stringBuilder.Append("\"drones\":").Append(warWaveHistoryRecord.Drones).Append(',');
				stringBuilder.Append("\"aircraft\":").Append(warWaveHistoryRecord.Aircraft).Append(',');
				stringBuilder.Append("\"destroyed\":").Append(warWaveHistoryRecord.Destroyed).Append(',');
				stringBuilder.Append("\"impacts\":").Append(warWaveHistoryRecord.Impacts).Append(',');
				stringBuilder.Append("\"cityDamage\":").Append(warWaveHistoryRecord.CityDamage);
				stringBuilder.Append('}');
			}
			stringBuilder.Append(']');
			return stringBuilder.ToString();
		}

		private void EnsureHistoryCity(Entity city)
		{
			if (_historyCityIndex != city.Index || _historyCityVersion != city.Version)
			{
				_historyCityIndex = city.Index;
				_historyCityVersion = city.Version;
				WaveHistory.Clear();
				_compositionWave = 0;
				_currentEstimatedCityDamage = 0L;
				DefenseStatisticsLedger.EnsureCity(EntityManager, city);
				if (!EntityManager.HasComponent<WarWaveHistorySave>(city))
				{
					EntityManager.AddComponentData<WarWaveHistorySave>(city, default);
				}
				WarWaveHistorySave componentData = EntityManager.GetComponentData<WarWaveHistorySave>(city);
				int num = math.clamp(componentData.Count, 0, 12);
				for (int i = 0; i < num; i++)
				{
					WaveHistory.Add(componentData.Get(i));
				}
			}
		}

		private void PersistWaveHistory(Entity city)
		{
			if (!(city == Entity.Null) && EntityManager.Exists(city))
			{
				WarWaveHistorySave componentData = new WarWaveHistorySave
				{
					Count = math.min(12, WaveHistory.Count)
				};
				int num = math.max(0, WaveHistory.Count - componentData.Count);
				for (int i = 0; i < componentData.Count; i++)
				{
					componentData.Set(i, WaveHistory[num + i]);
				}
				if (EntityManager.HasComponent<WarWaveHistorySave>(city))
				{
					EntityManager.SetComponentData(city, componentData);
				}
				else
				{
					EntityManager.AddComponentData(city, componentData);
				}
			}
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_events = GetEntityQuery(ComponentType.ReadOnly<WarEvent>());
			_stats = GetEntityQuery(ComponentType.ReadWrite<WarStatistics>());
			_state = GetEntityQuery(ComponentType.ReadWrite<WarState>());
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			WarLog.Info("WAR STATISTICS READY v0.0.18: event-driven debrief awards a reduced National Defense Support Fund contribution; rating remains authoritative.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				return;
			}
			EnsureHistoryCity(entity);
			EnsureSingleton();
			if (_stats.IsEmptyIgnoreFilter || _events.IsEmptyIgnoreFilter)
			{
				return;
			}
			Entity singletonEntity = _stats.GetSingletonEntity();
			WarStatistics componentData = EntityManager.GetComponentData<WarStatistics>(singletonEntity);
			using (NativeArray<Entity> nativeArray = _events.ToEntityArray(Allocator.Temp))
			{
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity2 = nativeArray[i];
					if (EntityManager.Exists(entity2))
					{
						WarEvent componentData2 = EntityManager.GetComponentData<WarEvent>(entity2);
						if (componentData2.Type == WarEventType.WaveStarted)
						{
							componentData.CurrentWave = ((componentData2.Wave > 0) ? componentData2.Wave : componentData2.SubjectId);
							componentData.CurrentExpected = (int)math.max(0f, math.round(componentData2.Value));
							WarCampaignLedger.BeginWave(EntityManager, entity, componentData.CurrentWave, StrategicWorldSimulationSystem.CurrentMinuteKey, WarCasualtyLedger.CivilianCasualties + WarCasualtyLedger.MilitaryCasualties);
							componentData.CurrentDestroyed = 0;
							componentData.CurrentEscaped = 0;
							componentData.CurrentStrategicHits = 0;
							_currentEstimatedCityDamage = 0L;
						}
					}
				}
				for (int j = 0; j < nativeArray.Length; j++)
				{
					Entity entity3 = nativeArray[j];
					if (!EntityManager.Exists(entity3))
					{
						continue;
					}
					WarEvent componentData3 = EntityManager.GetComponentData<WarEvent>(entity3);
					if (componentData3.Type == WarEventType.ThreatDestroyed)
					{
						componentData.AllTimeDestroyed++;
						if (componentData.CurrentWave > 0 && componentData3.Wave == componentData.CurrentWave)
						{
							componentData.CurrentDestroyed++;
						}
					}
					else if (componentData3.Type == WarEventType.ThreatEscaped)
					{
						componentData.AllTimeEscaped++;
						if (componentData.CurrentWave > 0 && componentData3.Wave == componentData.CurrentWave)
						{
							componentData.CurrentEscaped++;
						}
					}
					else if (componentData3.Type == WarEventType.StrategicHit)
					{
						componentData.AllTimeStrategicHits++;
						if (componentData.CurrentWave > 0 && componentData3.Wave == componentData.CurrentWave)
						{
							componentData.CurrentStrategicHits++;
							long num = (long)math.round(math.max(0.25f, componentData3.Value) * 500000f);
							_currentEstimatedCityDamage += ((num < 125000) ? 125000 : num);
						}
					}
				}
				for (int k = 0; k < nativeArray.Length; k++)
				{
					Entity entity4 = nativeArray[k];
					if (!EntityManager.Exists(entity4))
					{
						continue;
					}
					WarEvent componentData4 = EntityManager.GetComponentData<WarEvent>(entity4);
					if (componentData4.Type != WarEventType.WaveEnded)
					{
						continue;
					}
					int num2 = ((componentData4.Wave > 0) ? componentData4.Wave : componentData4.SubjectId);
					if (num2 != componentData.CurrentWave && componentData.CurrentWave != 0)
					{
						continue;
					}
					componentData.LastWave = num2;
					componentData.LastExpected = componentData.CurrentExpected;
					componentData.LastDestroyed = componentData.CurrentDestroyed;
					componentData.LastEscaped = componentData.CurrentEscaped;
					componentData.LastStrategicHits = componentData.CurrentStrategicHits;
					componentData.LastDefenseRating = CalculateRating(componentData.CurrentExpected, componentData.CurrentDestroyed, componentData.CurrentEscaped, componentData.CurrentStrategicHits);
					LastWaveNumber = componentData.LastWave;
					LastWaveExpected = componentData.LastExpected;
					LastWaveDestroyed = componentData.LastDestroyed;
					LastWaveEscaped = componentData.LastEscaped;
					LastWaveStrategicHits = componentData.LastStrategicHits;
					LastWaveDefenseRating = componentData.LastDefenseRating;
					WaveHistory.Add(new WarWaveHistoryRecord
					{
						Wave = componentData.LastWave,
						Ballistic = ((_compositionWave == componentData.LastWave) ? _compositionBallistic : 0),
						Hypersonic = ((_compositionWave == componentData.LastWave) ? _compositionHypersonic : 0),
						Cruise = ((_compositionWave == componentData.LastWave) ? _compositionCruise : 0),
						Drones = ((_compositionWave == componentData.LastWave) ? _compositionDrones : 0),
						Aircraft = ((_compositionWave == componentData.LastWave) ? _compositionAircraft : 0),
						Destroyed = componentData.LastDestroyed,
						Impacts = componentData.LastStrategicHits,
						CityDamage = _currentEstimatedCityDamage
					});
					while (WaveHistory.Count > 12)
					{
						WaveHistory.RemoveAt(0);
					}
					PersistWaveHistory(entity);
					WarLog.Info("WAVE HISTORY COMMIT v0.1.1.37: city=" + entity.Index + ":" + entity.Version + " records=" + WaveHistory.Count + " newestWave=" + componentData.LastWave + " destroyed=" + componentData.LastDestroyed + " impacts=" + componentData.LastStrategicHits + ".");
					UiTelemetryRevision.MarkDefense();
					UiTelemetryRevision.MarkAttack();
					UiTelemetryRevision.MarkPersistence();
					WarCampaignLedger.CompleteWave(EntityManager, entity, componentData.LastWave, componentData.LastExpected, componentData.LastDestroyed, componentData.LastStrategicHits, _currentEstimatedCityDamage, StrategicWorldSimulationSystem.CurrentMinuteKey, WarCasualtyLedger.CivilianCasualties + WarCasualtyLedger.MilitaryCasualties);
					PublishGeopoliticalWaveOutcome(entity, componentData.LastWave, componentData.LastExpected, componentData.LastDestroyed, componentData.LastStrategicHits, _currentEstimatedCityDamage);
					if (!_state.IsEmptyIgnoreFilter)
					{
						Entity singletonEntity2 = _state.GetSingletonEntity();
						WarState componentData5 = EntityManager.GetComponentData<WarState>(singletonEntity2);
						componentData5.DefenseRating = componentData.LastDefenseRating;
						float num3 = 0.025f;
						if (_compositionWave == componentData.LastWave)
						{
							num3 += (float)_compositionDrones * 0.001f;
							num3 += (float)_compositionCruise * 0.0015f;
							num3 += (float)_compositionBallistic * 0.002f;
							num3 += (float)_compositionHypersonic * 0.003f;
							num3 += (float)_compositionAircraft * 0.002f;
						}
						else
						{
							num3 += (float)componentData.LastExpected * 0.0012f;
						}
						num3 += (float)componentData.LastStrategicHits * 0.004f;
						num3 = math.min(0.08f, num3);
						num3 *= WarRuntimeSettings.DifficultyEscalationMultiplier * math.clamp(WarRuntimeSettings.EscalationMultiplier, 0.5f, 2f);
						float intensity = componentData5.Intensity;
						componentData5.Intensity = math.saturate(componentData5.Intensity + num3);
						EntityManager.SetComponentData(singletonEntity2, componentData5);
						WarLog.Info("WAR ESCALATION WAVE BUMP v0.1.1.3: wave=" + componentData.LastWave + " +" + ((componentData5.Intensity - intensity) * 100f).ToString("0.0") + "% intensity=" + (componentData5.Intensity * 100f).ToString("0.0") + "% difficultyMultiplier=" + WarRuntimeSettings.DifficultyEscalationMultiplier.ToString("0.00") + " playerMultiplier=" + WarRuntimeSettings.EscalationMultiplier.ToString("0.00") + ".");
						long num4 = CalculateWaveReward(componentData.LastExpected, componentData.LastDestroyed, componentData.LastStrategicHits, componentData.LastDefenseRating);
						WarEconomyMode warEconomyMode = WarEconomyMode.Integrated;
						if (EntityManager.HasComponent<WarEconomyState>(singletonEntity2))
						{
							warEconomyMode = EntityManager.GetComponentData<WarEconomyState>(singletonEntity2).Mode;
						}
						float num5 = ((warEconomyMode == WarEconomyMode.Independent) ? 5f : 1f);
						long num6 = ((num4 > 1844674407370955161L && num5 > 1f) ? long.MaxValue : ((long)math.round((float)num4 * num5)));
						long num7 = WarEconomyService.CreditMilitaryFunds(EntityManager, num6, "national-defense-support");
						componentData5 = EntityManager.GetComponentData<WarState>(singletonEntity2);
						if (EntityManager.HasComponent<WarLogisticsState>(singletonEntity2))
						{
							WarLogisticsState componentData6 = EntityManager.GetComponentData<WarLogisticsState>(singletonEntity2);
							componentData6.LastWaveReward = num6;
							EntityManager.SetComponentData(singletonEntity2, componentData6);
						}
						if (EntityManager.HasComponent<WarEconomyState>(singletonEntity2))
						{
							WarEconomyState componentData7 = EntityManager.GetComponentData<WarEconomyState>(singletonEntity2);
							componentData7.NationalDefenseSupportLastAward = num6;
							EntityManager.SetComponentData(singletonEntity2, componentData7);
						}
						WarLog.Info("NATIONAL DEFENSE SUPPORT FUND v0.0.26.1: wave=" + componentData.LastWave + " baseAward=" + num4 + " multiplier=" + num5.ToString("0.0") + "x award=" + num6 + " militaryFundsAfter=" + num7 + ".");
					}
					WarLog.Info("WAVE DEBRIEF v0.0.18: wave=" + componentData.LastWave + " expected=" + componentData.LastExpected + " destroyed=" + componentData.LastDestroyed + " escaped=" + componentData.LastEscaped + " strategicHits=" + componentData.LastStrategicHits + " defenseRating=" + componentData.LastDefenseRating + "/100.");
					componentData.CurrentWave = 0;
					componentData.CurrentExpected = 0;
					componentData.CurrentDestroyed = 0;
					componentData.CurrentEscaped = 0;
					componentData.CurrentStrategicHits = 0;
					_currentEstimatedCityDamage = 0L;
				}
			}
			EntityManager.SetComponentData(singletonEntity, componentData);
		}

		private void EnsureSingleton()
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				return;
			}
			WarStatistics componentData = new WarStatistics
			{
				LastDefenseRating = 100
			};
			bool flag = false;
			if (!_stats.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _stats.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity2 = nativeArray[i];
					if (!(entity2 == entity))
					{
						if (!flag && EntityManager.Exists(entity2) && EntityManager.HasComponent<WarStatistics>(entity2))
						{
							componentData = EntityManager.GetComponentData<WarStatistics>(entity2);
							flag = true;
						}
						if (EntityManager.Exists(entity2))
						{
							EntityManager.DestroyEntity(entity2);
						}
					}
				}
			}
			if (!EntityManager.HasComponent<WarStatistics>(entity))
			{
				EntityManager.AddComponentData(entity, componentData);
			}
			WarStatistics componentData2 = EntityManager.GetComponentData<WarStatistics>(entity);
			LastWaveNumber = math.max(0, componentData2.LastWave);
			LastWaveExpected = math.max(0, componentData2.LastExpected);
			LastWaveDestroyed = math.max(0, componentData2.LastDestroyed);
			LastWaveEscaped = math.max(0, componentData2.LastEscaped);
			LastWaveStrategicHits = math.max(0, componentData2.LastStrategicHits);
			LastWaveDefenseRating = ((componentData2.LastDefenseRating <= 0 && componentData2.LastWave == 0) ? 100 : math.clamp(componentData2.LastDefenseRating, 0, 100));
		}

		private static long CalculateWaveReward(int expected, int destroyed, int strategicHits, int rating)
		{
			long num = 8000L;
			long num2 = (long)math.max(0, destroyed) * 1500L;
			long num3 = (long)math.max(0, rating) * 180L;
			long num4 = (long)math.max(0, strategicHits) * 3000L;
			long num5 = num + num2 + num3 - num4;
			if (num5 >= 3000)
			{
				return num5;
			}
			return 3000L;
		}

		private void PublishGeopoliticalWaveOutcome(Entity city, int wave, int expected, int destroyed, int impacts, long cityDamage)
		{
			if (wave <= 0 || wave == _lastGeopoliticsNewsWave || city == Entity.Null || !EntityManager.Exists(city) || !EntityManager.HasComponent<WarSavePreferences>(city))
			{
				return;
			}
			_lastGeopoliticsNewsWave = wave;
			WarSavePreferences p = EntityManager.GetComponentData<WarSavePreferences>(city);
			if (p.StrategicWorldEnabled == 0 || p.StrategicSetupCompleted == 0)
			{
				return;
			}
			string text = CityStateDiplomacy.Home(in p);
			string text2 = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			string text3 = DiplomacyDispatchCatalog.NationName(text);
			string text4;
			if (GeopoliticsBaseline.TryGetCountry(text2, out var data))
			{
				text4 = data.Name;
			}
			else
			{
				text4 = (string.IsNullOrEmpty(text2) ? "hostile forces" : text2);
			}
			long currentMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
			string actors = (string.IsNullOrEmpty(text2) ? text : (text2 + "|" + text));
			if (impacts > 0)
			{
				string level = ((impacts >= 3 || cityDamage >= 1000000) ? "MAJOR" : "WATCH");
				GeopoliticsNewsService.Add(EntityManager, city, currentMinuteKey, level, "strike_hit", text3 + " was hit during attack wave", text4 + "-linked wave produced " + impacts + " confirmed strategic impact" + ((impacts == 1) ? "" : "s") + " after " + destroyed + " of " + Math.Max(0, expected) + " tracked threats were destroyed. Estimated city damage: " + Math.Max(0L, cityDamage) + ".", actors);
				if (!string.IsNullOrEmpty(text2) && !string.IsNullOrEmpty(text))
				{
					GeopoliticsRelationshipService.Apply(EntityManager, city, text2, text, -3, -1, 5, -2, currentMinuteKey, markInteraction: false);
				}
			}
			else
			{
				GeopoliticsNewsService.Add(EntityManager, city, currentMinuteKey, "BRIEF", "air_intercept", text3 + " repels attack wave", "Air-defense reporting indicates the wave was contained without a confirmed strategic hit. " + destroyed + " of " + Math.Max(0, expected) + " tracked threats were destroyed.", actors);
			}
		}

		private static int CalculateRating(int expected, int destroyed, int escaped, int strategicHits)
		{
			if (expected <= 0)
			{
				if (strategicHits <= 0)
				{
					return 100;
				}
				return 0;
			}
			float num = math.saturate((float)destroyed / (float)expected);
			float num2 = (float)escaped / (float)expected * 35f;
			float num3 = (float)strategicHits / (float)expected * 60f;
			return (int)math.clamp(math.round(num * 100f - num2 - num3), 0f, 100f);
		}

		[Preserve]
		public WarStatisticsSystem()
		{
		}
	}
}
