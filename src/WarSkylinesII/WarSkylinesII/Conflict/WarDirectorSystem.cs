using System;
using System.Runtime.CompilerServices;
using Game.City;
using Game.Simulation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Strategic;
using WarSkylinesII.UI;

namespace WarSkylinesII.Conflict
{
	[CompilerGenerated]
	public sealed class WarDirectorSystem : SystemBase
	{
		private EntityQuery _stateQuery;

		private bool _announced;

		private float _nextDirectorTick;

		private DateTime _tickDate;

		private Entity _tickCity;

		private byte _lastEnabled;

		private int _lastPopulationStage = -1;

		private long _lastEscalationHourKey;

		private CitySystem _citySystem;

		private TimeSystem _timeSystem;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_stateQuery = GetEntityQuery(ComponentType.ReadWrite<WarState>(), ComponentType.ReadWrite<WarDirectorControl>());
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			_timeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (entity != Entity.Null && EntityManager.HasComponent<WarSavePreferences>(entity) && EntityManager.GetComponentData<WarSavePreferences>(entity).InitialSetupCompleted == 0)
			{
				return;
			}
			if (entity != _tickCity)
			{
				_tickCity = entity;
				_nextDirectorTick = 0f;
				_lastEscalationHourKey = 0L;
				_lastPopulationStage = -1;
			}
			if (realtimeSinceStartup < _nextDirectorTick)
			{
				return;
			}
			_nextDirectorTick = realtimeSinceStartup + 0.25f;
			using (WarPerformanceProbe.Measure("WarDirector", 3.0))
			{
				if (_stateQuery.IsEmptyIgnoreFilter)
				{
					return;
				}
				if (!_announced)
				{
					_announced = true;
					WarLog.Info("WAR DIRECTOR READY v0.0.25.2: population-gated campaign uses the vanilla in-game clock; Build Up <1000, minor incursions 1000-2499, full waves >=2500 population.");
				}
				Entity singletonEntity = _stateQuery.GetSingletonEntity();
				WarState componentData;
				WarDirectorControl componentData2;
				using (WarPerformanceProbe.Measure("WarDirector.ReadState", 3.0))
				{
					componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
					componentData2 = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
				}
				float intensity = componentData.Intensity;
				ConflictPhase phase = componentData.Phase;
				if (_lastEnabled != componentData2.Enabled)
				{
					_lastEnabled = componentData2.Enabled;
					UiTelemetryRevision.MarkAttack();
					WarLog.Info("WAR DIRECTOR AUTO: " + ((componentData2.Enabled != 0) ? "ENABLED" : "DISABLED") + " anchor=" + Format(componentData2.Anchor) + ".");
				}
				if (componentData2.Enabled == 0)
				{
					componentData2.NextAttackSeconds = 0f;
					EntityManager.SetComponentData(singletonEntity, componentData2);
					return;
				}
				using (WarPerformanceProbe.Measure("WarDirector.Clock", 3.0))
				{
					_tickDate = ((_timeSystem != null) ? _timeSystem.GetCurrentDateTime() : default(DateTime));
				}
				int population = GetPopulation();
				int num = ((population >= 1000) ? ((population < 2500) ? 1 : 2) : 0);
				long currentHourKey = GetCurrentHourKey();
				if (num != _lastPopulationStage)
				{
					_lastPopulationStage = num;
					UiTelemetryRevision.MarkAttack();
					componentData2.NextAttackHourKey = 0L;
					string text = num switch
					{
						1 => "Minor Incursions", 
						0 => "Build Up", 
						_ => "Full Conflict", 
					};
					WarLog.Info("WAR DIRECTOR POPULATION STAGE: " + text + " population=" + population + ".");
				}
				if (currentHourKey > 0)
				{
					if (_lastEscalationHourKey <= 0)
					{
						_lastEscalationHourKey = currentHourKey;
					}
					long num2 = ((currentHourKey > _lastEscalationHourKey) ? (currentHourKey - _lastEscalationHourKey) : 0);
					if (num2 > 0)
					{
						_lastEscalationHourKey = currentHourKey;
						long num3 = math.min(num2, 12L);
						float num4 = 0.00125f * WarRuntimeSettings.DifficultyEscalationMultiplier * math.clamp(WarRuntimeSettings.EscalationMultiplier, 0.5f, 2f);
						if (entity != Entity.Null && EntityManager.HasComponent<WarSavePreferences>(entity))
						{
							num4 *= DiplomaticAgreements.CampaignEscalationFactor(EntityManager.GetComponentData<WarSavePreferences>(entity), StrategicWorldSimulationSystem.CurrentMinuteKey);
						}
						componentData.Intensity = math.saturate(componentData.Intensity + (float)num3 * num4);
						if (num2 > num3)
						{
							WarLog.Info("WAR ESCALATION CLOCK CLAMP v0.0.25.7: observedJump=" + num2 + "h applied=" + num3 + "h; high-speed/clock jump cannot instantly saturate escalation.");
						}
					}
				}
				switch (num)
				{
				case 0:
					componentData.Intensity = math.min(componentData.Intensity, 0.12f);
					break;
				case 1:
					componentData.Intensity = math.min(componentData.Intensity, 0.19f);
					break;
				}
				ConflictPhase conflictPhase = ResolvePhase(componentData.Intensity);
				if (conflictPhase != componentData.Phase)
				{
					componentData.Phase = conflictPhase;
					WarLog.Info("WAR ESCALATION: phase=" + conflictPhase.ToString() + " intensity=" + componentData.Intensity.ToString("0.00") + ".");
				}
				if (num == 0 || currentHourKey <= 0)
				{
					componentData2.NextAttackHourKey = 0L;
					componentData2.NextAttackSeconds = 0f;
					componentData2.LastObservedHourKey = currentHourKey;
					if (componentData.Intensity != intensity || componentData.Phase != phase)
					{
						EntityManager.SetComponentData(singletonEntity, componentData);
					}
					EntityManager.SetComponentData(singletonEntity, componentData2);
					return;
				}
				if (componentData2.NextAttackHourKey <= 0)
				{
					componentData2.NextAttackHourKey = currentHourKey + NextCadenceHours(num, componentData.Intensity, componentData2.AutomaticWavesQueued);
				}
				long num5 = ((componentData2.NextAttackHourKey > currentHourKey) ? (componentData2.NextAttackHourKey - currentHourKey) : 0);
				componentData2.NextAttackSeconds = GetSecondsUntilHourKey(componentData2.NextAttackHourKey);
				componentData2.LastObservedHourKey = currentHourKey;
				if (componentData2.AutomaticWavesQueued == 0 && num5 <= 0 && _tickCity != Entity.Null && EntityManager.HasComponent<WarSavePreferences>(_tickCity))
				{
					StoryCampaignScheduler.RushOpening(EntityManager, _tickCity, StrategicWorldSimulationSystem.CurrentMinuteKey);
				}
				if (_tickCity != Entity.Null && EntityManager.HasComponent<WarSavePreferences>(_tickCity))
				{
					StoryCoalitionService.Tick(EntityManager, _tickCity, EntityManager.GetComponentData<WarSavePreferences>(_tickCity), StrategicWorldSimulationSystem.CurrentMinuteKey);
				}
				bool flag = _tickCity != Entity.Null && EntityManager.HasComponent<WarSavePreferences>(_tickCity) && DiplomaticAgreements.BlocksAllAttacks(EntityManager, _tickCity, EntityManager.GetComponentData<WarSavePreferences>(_tickCity), StrategicWorldSimulationSystem.CurrentMinuteKey);
				if (flag)
				{
					WarSavePreferences componentData3 = EntityManager.GetComponentData<WarSavePreferences>(_tickCity);
					bool flag2 = componentData3.GeopoliticsMode == 0 && componentData3.StrategicEnemySelectionMode == 2 && StoryCoalitionService.Load(EntityManager, _tickCity).Disposition == 0;
					componentData2.NextAttackSeconds = (flag2 ? (-2f) : (-1f));
				}
				if (componentData.ActiveAttack == 0 && num5 <= 0 && !flag)
				{
					AttackPackageProfile attackPackageProfile = ((num == 1) ? GetMinorIncursion() : SelectPackage(componentData.Phase, componentData.Intensity));
					if (attackPackageProfile != null)
					{
						float3 direction = ResolveAttackDirection(WarRuntimeSettings.AttackDirectionMask, componentData2.AutomaticWavesQueued, componentData2.Direction);
						bool flag3 = ShouldStageOnStrategicWorld();
						Entity entity2 = EntityManager.CreateEntity();
						if (flag3)
						{
							EntityManager.AddComponent<WarStrategicAttackRequest>(entity2);
							EntityManager.SetComponentData(entity2, new WarStrategicAttackRequest
							{
								PackageId = new FixedString64Bytes(attackPackageProfile.Id),
								Anchor = componentData2.Anchor,
								Direction = direction
							});
						}
						else
						{
							EntityManager.AddComponent<WarAttackPackageRequest>(entity2);
							EntityManager.SetComponentData(entity2, new WarAttackPackageRequest
							{
								PackageId = new FixedString64Bytes(attackPackageProfile.Id),
								Anchor = componentData2.Anchor,
								Direction = direction
							});
						}
						componentData2.AutomaticWavesQueued++;
						int num6 = NextCadenceHours(num, componentData.Intensity, componentData2.AutomaticWavesQueued);
						componentData2.NextAttackHourKey = currentHourKey + num6;
						componentData2.NextAttackSeconds = GetSecondsUntilHourKey(componentData2.NextAttackHourKey);
						WarLog.Info("WAR DIRECTOR ATTACK: " + (flag3 ? "strategic launch staged" : "queued local package") + " package='" + attackPackageProfile.DisplayName + "' population=" + population + " phase=" + componentData.Phase.ToString() + " intensity=" + componentData.Intensity.ToString("0.00") + " nextWindow=" + num6 + " in-game hours.");
					}
					else
					{
						componentData2.NextAttackHourKey = currentHourKey + 1;
						componentData2.NextAttackSeconds = GetSecondsUntilHourKey(componentData2.NextAttackHourKey);
						WarLog.Warn("WAR DIRECTOR ATTACK: no eligible attack package at phase=" + componentData.Phase.ToString() + " intensity=" + componentData.Intensity.ToString("0.00") + ".");
					}
				}
				if (componentData.Intensity != intensity || componentData.Phase != phase)
				{
					EntityManager.SetComponentData(singletonEntity, componentData);
				}
				EntityManager.SetComponentData(singletonEntity, componentData2);
			}
		}

		private bool ShouldStageOnStrategicWorld()
		{
			try
			{
				Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
				if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<WarSavePreferences>(entity))
				{
					return false;
				}
				WarSavePreferences componentData = EntityManager.GetComponentData<WarSavePreferences>(entity);
				return componentData.StrategicWorldEnabled != 0 && componentData.StrategicSetupCompleted != 0 && componentData.StrategicEnemyNationCode != 0;
			}
			catch
			{
				return false;
			}
		}

		private int GetPopulation()
		{
			try
			{
				Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
				if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<Population>(entity))
				{
					return 0;
				}
				return math.max(0, EntityManager.GetComponentData<Population>(entity).m_Population);
			}
			catch
			{
				return 0;
			}
		}

		private long GetCurrentHourKey()
		{
			try
			{
				if (_timeSystem == null)
				{
					return 0L;
				}
				DateTime dateTime = _tickDate;
				return dateTime.Ticks / 36000000000L;
			}
			catch
			{
				return 0L;
			}
		}

		private float GetSecondsUntilHourKey(long targetHourKey)
		{
			try
			{
				if (_timeSystem == null || targetHourKey <= 0)
				{
					return 0f;
				}
				DateTime dateTime = _tickDate;
				long num = targetHourKey * 36000000000L - dateTime.Ticks;
				if (num <= 0)
				{
					return 0f;
				}
				return (float)Math.Min((double)num / 10000000.0, 3.4028234663852886E+38);
			}
			catch
			{
				return 0f;
			}
		}

		private static AttackPackageProfile GetMinorIncursion()
		{
			if (!AttackPackageRegistry.TryGet("minor_incursion", out var profile))
			{
				return null;
			}
			return profile;
		}

		private static AttackPackageProfile SelectPackage(ConflictPhase phase, float intensity)
		{
			AttackPackageProfile attackPackageProfile = null;
			foreach (AttackPackageProfile item in AttackPackageRegistry.All)
			{
				if (item != null && !string.IsNullOrEmpty(item.Id) && !(item.Id == "minor_incursion") && (int)item.MinimumPhase <= (int)phase && !(item.MinimumIntensity > intensity + 0.0001f) && (attackPackageProfile == null || item.MinimumIntensity > attackPackageProfile.MinimumIntensity + 0.0001f || (math.abs(item.MinimumIntensity - attackPackageProfile.MinimumIntensity) < 0.0001f && (int)item.MinimumPhase > (int)attackPackageProfile.MinimumPhase) || (math.abs(item.MinimumIntensity - attackPackageProfile.MinimumIntensity) < 0.0001f && item.MinimumPhase == attackPackageProfile.MinimumPhase && string.CompareOrdinal(item.Id, attackPackageProfile.Id) < 0)))
				{
					attackPackageProfile = item;
				}
			}
			return attackPackageProfile;
		}

		private static ConflictPhase ResolvePhase(float intensity)
		{
			if (intensity >= 0.85f)
			{
				return ConflictPhase.TotalWar;
			}
			if (intensity >= 0.65f)
			{
				return ConflictPhase.MajorConflict;
			}
			if (intensity >= 0.4f)
			{
				return ConflictPhase.Escalation;
			}
			if (intensity >= 0.2f)
			{
				return ConflictPhase.LimitedConflict;
			}
			return ConflictPhase.Tension;
		}

		private static int NextCadenceHours(int populationStage, float intensity, int sequence)
		{
			int num = ((populationStage != 1) ? (9 + math.abs(sequence * 5 + 2) % 4) : (12 + math.abs(sequence * 5 + 3) % 7));
			float x = (float)num * WarRuntimeSettings.DifficultyCadenceMultiplier;
			return math.max(1, (int)math.round(x));
		}

		private static float3 ResolveAttackDirection(int mask, int sequence, float3 fallback)
		{
			mask &= 0xF;
			if (mask == 0)
			{
				return math.normalizesafe(new float3(fallback.x, 0f, fallback.z), new float3(0f, 0f, 1f));
			}
			int[] array = new int[4];
			int num = 0;
			if ((mask & 1) != 0)
			{
				array[num++] = 1;
			}
			if ((mask & 2) != 0)
			{
				array[num++] = 2;
			}
			if ((mask & 4) != 0)
			{
				array[num++] = 4;
			}
			if ((mask & 8) != 0)
			{
				array[num++] = 8;
			}
			return array[math.abs(sequence) % num] switch
			{
				1 => new float3(0f, 0f, -1f), 
				2 => new float3(1f, 0f, 0f), 
				4 => new float3(0f, 0f, 1f), 
				_ => new float3(-1f, 0f, 0f), 
			};
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + "," + value.y.ToString("0.0") + "," + value.z.ToString("0.0") + ")";
		}

		[Preserve]
		public WarDirectorSystem()
		{
		}
	}
}
