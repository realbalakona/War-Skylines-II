using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Stats;
using WarSkylinesII.Targeting;
using WarSkylinesII.Threats;
using WarSkylinesII.UI;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class PatriotFireControlSystem : SystemBase
	{
		private EntityQuery _patriots;

		private EntityQuery _threats;

		private EntityQuery _missiles;

		private EntityQuery _advancedMissiles;

		private static int s_nextMissileId = 1;

		private const float FollowupReservationSeconds = 0.9f;

		private const int MaxLiveInterceptorsPerThreat = 2;

		private readonly Dictionary<int, int> _engagedPerThreat = new Dictionary<int, int>(32);

		private readonly Dictionary<int, float> _youngestEngagementAge = new Dictionary<int, float>(32);

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_patriots = GetEntityQuery(ComponentType.ReadWrite<WarPatriotInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			RequireForUpdate(_patriots);
			_threats = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>(), ComponentType.ReadOnly<RadarContact>());
			_missiles = GetEntityQuery(ComponentType.ReadOnly<WarPatriotMissile>());
			_advancedMissiles = GetEntityQuery(ComponentType.ReadOnly<WarAdvancedSamMissile>());
			WarAudioService.Initialize();
			WarLog.Info("PATRIOT FIRE CONTROL READY v0.0.26.1: shared missile reservations prevent cross-system overkill; 0.35s launcher ripple and early Detected ballistic engagement retained.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("PatriotFireControl"))
			{
				if (_patriots.IsEmptyIgnoreFilter || _threats.IsEmptyIgnoreFilter)
				{
					return;
				}
				float num = World.Time.DeltaTime;
				if (num <= 0f)
				{
					return;
				}
				if (num > 0.25f)
				{
					num = 0.25f;
				}
				_engagedPerThreat.Clear();
				_youngestEngagementAge.Clear();
				Dictionary<int, int> dictionary = _engagedPerThreat;
				Dictionary<int, float> dictionary2 = _youngestEngagementAge;
				if (!_missiles.IsEmptyIgnoreFilter)
				{
					using NativeArray<WarPatriotMissile> nativeArray = _missiles.ToComponentDataArray<WarPatriotMissile>(Allocator.Temp);
					for (int i = 0; i < nativeArray.Length; i++)
					{
						WarPatriotMissile warPatriotMissile = nativeArray[i];
						if (warPatriotMissile.GuidanceLost == 0 && warPatriotMissile.TargetRuntimeId > 0 && !(warPatriotMissile.Target == Entity.Null) && EntityManager.Exists(warPatriotMissile.Target))
						{
							dictionary.TryGetValue(warPatriotMissile.TargetRuntimeId, out var value);
							dictionary[warPatriotMissile.TargetRuntimeId] = value + 1;
							if (!dictionary2.TryGetValue(warPatriotMissile.TargetRuntimeId, out var value2) || warPatriotMissile.EngagementAge < value2)
							{
								dictionary2[warPatriotMissile.TargetRuntimeId] = math.max(0f, warPatriotMissile.EngagementAge);
							}
						}
					}
				}
				if (!_advancedMissiles.IsEmptyIgnoreFilter)
				{
					using NativeArray<WarAdvancedSamMissile> nativeArray2 = _advancedMissiles.ToComponentDataArray<WarAdvancedSamMissile>(Allocator.Temp);
					for (int j = 0; j < nativeArray2.Length; j++)
					{
						WarAdvancedSamMissile warAdvancedSamMissile = nativeArray2[j];
						if (warAdvancedSamMissile.GuidanceLost == 0 && warAdvancedSamMissile.TargetRuntimeId > 0 && !(warAdvancedSamMissile.Target == Entity.Null) && EntityManager.Exists(warAdvancedSamMissile.Target))
						{
							dictionary.TryGetValue(warAdvancedSamMissile.TargetRuntimeId, out var value3);
							dictionary[warAdvancedSamMissile.TargetRuntimeId] = value3 + 1;
							if (!dictionary2.TryGetValue(warAdvancedSamMissile.TargetRuntimeId, out var value4) || warAdvancedSamMissile.EngagementAge < value4)
							{
								dictionary2[warAdvancedSamMissile.TargetRuntimeId] = math.max(0f, warAdvancedSamMissile.EngagementAge);
							}
						}
					}
				}
				using NativeArray<Entity> nativeArray3 = _patriots.ToEntityArray(Allocator.Temp);
				using NativeArray<Entity> nativeArray4 = _threats.ToEntityArray(Allocator.Temp);
				for (int k = 0; k < nativeArray3.Length; k++)
				{
					Entity entity = nativeArray3[k];
					if (!EntityManager.Exists(entity) || !DefenseLogisticsService.IsOperational(EntityManager, entity) || !StrategicDamageService.IsCombatOperational(EntityManager, entity))
					{
						continue;
					}
					WarPatriotInstallation componentData = EntityManager.GetComponentData<WarPatriotInstallation>(entity);
					DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
					componentData.CooldownSeconds = 0.35f;
					componentData.CooldownRemaining = math.min(0.35f, math.max(0f, componentData.CooldownRemaining - num));
					if (componentData.Ammo <= 0)
					{
						componentData.Ammo = 0;
						componentData.State = PatriotState.Empty;
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						EntityManager.SetComponentData(entity, componentData);
						continue;
					}
					Entity entity2 = Entity.Null;
					WarThreat warThreat = default;
					ThreatPosition threatPosition = default;
					RadarContact radarContact = default;
					float currentDistance = 0f;
					for (int l = 0; l < 2; l++)
					{
						if (!(entity2 == Entity.Null))
						{
							break;
						}
						bool flag = l == 1;
						for (int m = 0; m < nativeArray4.Length; m++)
						{
							Entity entity3 = nativeArray4[m];
							if (!EntityManager.Exists(entity3))
							{
								continue;
							}
							WarThreat componentData3 = EntityManager.GetComponentData<WarThreat>(entity3);
							if (componentData3.State != ThreatFlightState.Ingress || !EngagementPolicy.CanEngage("patriot_sam", componentData3) || !DefenseTargetPolicy.Allows(EntityManager, entity, componentData3.Class))
							{
								continue;
							}
							RadarContact componentData4 = EntityManager.GetComponentData<RadarContact>(entity3);
							bool flag2 = componentData3.Class == ThreatClass.BallisticMissile && (int)componentData4.State >= 1 && componentData4.TrackQuality >= 0.55f;
							if ((int)componentData4.State < 2 && !flag2)
							{
								continue;
							}
							ThreatPosition componentData5 = EntityManager.GetComponentData<ThreatPosition>(entity3);
							float num2 = math.distance(componentData2.Value, componentData5.Value);
							if (num2 > componentData.EngagementRange || num2 < componentData.MinimumRange)
							{
								continue;
							}
							dictionary.TryGetValue(componentData3.RuntimeId, out var value5);
							if (!flag)
							{
								if (value5 >= 1)
								{
									continue;
								}
							}
							else if (value5 > 0)
							{
								dictionary2.TryGetValue(componentData3.RuntimeId, out var value6);
								if (value5 >= 2 || value6 < 0.9f)
								{
									continue;
								}
							}
							if (!(entity2 != Entity.Null) || EngagementPolicy.IsHigherPriority("patriot_sam", componentData3, num2, componentData4.TrackQuality, warThreat, currentDistance, radarContact.TrackQuality))
							{
								currentDistance = num2;
								entity2 = entity3;
								warThreat = componentData3;
								threatPosition = componentData5;
								EntityManager.GetComponentData<ThreatMotion>(entity3);
								radarContact = componentData4;
							}
						}
					}
					int targetRuntimeId = componentData.TargetRuntimeId;
					if (entity2 == Entity.Null)
					{
						componentData.State = PatriotState.Idle;
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						if (targetRuntimeId != 0)
						{
							WarLog.Info("PATRIOT TARGET LOST: patriot #" + componentData.RuntimeId + " previous threat #" + targetRuntimeId + ".");
						}
						EntityManager.SetComponentData(entity, componentData);
						continue;
					}
					componentData.Target = entity2;
					componentData.TargetRuntimeId = warThreat.RuntimeId;
					componentData.State = PatriotState.Tracking;
					if (targetRuntimeId != warThreat.RuntimeId)
					{
						WarLog.Info("PATRIOT TARGET ACQUIRED: patriot #" + componentData.RuntimeId + " -> threat #" + warThreat.RuntimeId + " range=" + currentDistance.ToString("0") + "m radar=" + radarContact.State.ToString() + " quality=" + (radarContact.TrackQuality * 100f).ToString("0") + "%.");
					}
					dictionary.TryGetValue(warThreat.RuntimeId, out var value7);
					if (componentData.CooldownRemaining <= 0f && value7 < 2)
					{
						float3 float5 = componentData2.Value + new float3(0f, 5.2f, 0f);
						float3 direction = SolveLaunchDirection(float5, threatPosition.Value);
						SpawnMissile(entity, componentData, entity2, warThreat, float5, direction);
						componentData.Ammo--;
						if (componentData.Ammo <= 0)
						{
							UiTelemetryRevision.MarkDefense();
						}
						componentData.MissilesFired++;
						DefenseStatisticsLedger.RecordMissileLaunch();
						DefenseCrewExperienceService.RecordMissileLaunch(EntityManager, entity);
						componentData.CooldownRemaining = componentData.CooldownSeconds;
						componentData.State = PatriotState.Firing;
						dictionary[warThreat.RuntimeId] = value7 + 1;
						dictionary2[warThreat.RuntimeId] = 0f;
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						WarAudioService.Play3D(WarAudioCue.PatriotLaunch, new Vector3(float5.x, float5.y, float5.z), 1f, 90f, 10500f);
					}
					EntityManager.SetComponentData(entity, componentData);
				}
			}
		}

		private void SpawnMissile(Entity owner, WarPatriotInstallation patriot, Entity target, WarThreat threat, float3 launch, float3 direction)
		{
			int runtimeId = s_nextMissileId++;
			float3 intendedAimPoint = launch + math.normalizesafe(direction, new float3(0f, 0f, 1f)) * 1000f;
			if (target != Entity.Null && EntityManager.Exists(target) && EntityManager.HasComponent<ThreatPosition>(target))
			{
				intendedAimPoint = EntityManager.GetComponentData<ThreatPosition>(target).Value;
			}
			float3 accuracyAimOffset = WeaponAccuracyUtility.CreateMissileAimErrorOffset(launch, intendedAimPoint, 14f, runtimeId);
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarPatriotMissile>(entity);
			EntityManager.SetName(entity, "WSII Patriot Interceptor #" + runtimeId);
			EntityManager.SetComponentData(entity, new WarPatriotMissile
			{
				RuntimeId = runtimeId,
				OwnerRuntimeId = patriot.RuntimeId,
				TargetRuntimeId = threat.RuntimeId,
				Owner = owner,
				Target = target,
				Position = launch,
				PreviousPosition = launch,
				Velocity = direction * patriot.MissileSpeed,
				Speed = patriot.MissileSpeed,
				MaxTurnRateDegrees = 150f,
				HitRadius = 14f,
				AccuracyAimOffset = accuracyAimOffset,
				LifeRemaining = 24f,
				EngagementAge = 0f,
				SmokeTimer = 0f,
				LaunchPosition = launch,
				PhaseTime = 0f,
				BoostDuration = 0.42f,
				PitchOverDuration = 0.82f,
				LoftHeight = 360f,
				FlightPhase = PatriotMissileFlightPhase.BoostClimb,
				GuidanceLost = 0,
				GuidanceLostSeconds = 0f,
				ChaffDistracted = 0,
				ChaffHoldRemaining = 0f,
				ChaffAimPoint = launch
			});
			Entity entity2 = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarSamLaunchVisualRequest>(entity2);
			EntityManager.SetComponentData(entity2, new WarSamLaunchVisualRequest
			{
				Position = launch,
				Direction = direction,
				OwnerRuntimeId = patriot.RuntimeId
			});
			WarEventBus.Publish(EntityManager, new WarEvent
			{
				Type = WarEventType.WeaponFired,
				SubjectId = patriot.RuntimeId,
				RelatedId = threat.RuntimeId,
				Position = launch,
				Value = patriot.MissileSpeed,
				Wave = threat.WaveNumber
			});
			WarLog.Info("PATRIOT LAUNCH: patriot #" + patriot.RuntimeId + " missile #" + runtimeId + " -> threat #" + threat.RuntimeId + " ammoAfter=" + (patriot.Ammo - 1) + " phase=BoostClimb loft=" + 360f.ToString("0") + "m.");
		}

		private static float3 SolveLaunchDirection(float3 shooter, float3 target)
		{
			float3 x = target - shooter;
			x.y = 0f;
			x = math.normalizesafe(x, new float3(0f, 0f, 1f));
			return math.normalizesafe(new float3(x.x * 0.16f, 1f, x.z * 0.16f), new float3(0f, 1f, 0f));
		}

		[Preserve]
		public PatriotFireControlSystem()
		{
		}
	}
}
