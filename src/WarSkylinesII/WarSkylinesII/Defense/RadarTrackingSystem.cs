using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.Common;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Targeting;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class RadarTrackingSystem : SystemBase
	{
		private struct RadarSample
		{
			public int RuntimeId;

			public float3 Position;

			public WarRadarInstallation Radar;
		}

		internal static class GroundRadarRepair
		{
			private static DefenseProfile CanonicalProfile(EntityManager em, Entity entity, out bool owned)
			{
				owned = false;
				DefenseProfile profile;
				if (em.HasComponent<WarRadarBuildingTag>(entity))
				{
					owned = true;
					if (!DefenseRegistry.TryGet("early_warning_radar", out profile))
					{
						return null;
					}
					return profile;
				}
				if (!em.HasComponent<WarNativePlacedDefense>(entity))
				{
					return null;
				}
				NativeDefensePlacementKind kind = em.GetComponentData<WarNativePlacedDefense>(entity).Kind;
				if (kind != NativeDefensePlacementKind.Radar && kind != NativeDefensePlacementKind.Trml4d)
				{
					return null;
				}
				owned = true;
				if (!em.HasComponent<WarDefenseIdentity>(entity))
				{
					return null;
				}
				if (!DefenseRegistry.TryGet(em.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString(), out profile))
				{
					return null;
				}
				return profile;
			}

			public static void Refresh(RadarTrackingSystem self)
			{
				EntityManager entityManager = self.EntityManager;
				self._radarSamples.Clear();
				for (int i = 0; i < self._radarEntities.Count; i++)
				{
					Entity entity = self._radarEntities[i];
					if (entity == Entity.Null || !entityManager.Exists(entity) || entityManager.HasComponent<Deleted>(entity) || entityManager.HasComponent<Destroyed>(entity) || !entityManager.HasComponent<WarRadarInstallation>(entity) || !entityManager.HasComponent<DefensePosition>(entity))
					{
						continue;
					}
					WarRadarInstallation componentData = entityManager.GetComponentData<WarRadarInstallation>(entity);
					DefenseProfile defenseProfile = CanonicalProfile(entityManager, entity, out var owned);
					bool flag = defenseProfile != null;
					float damageMultiplier = StrategicDamageService.RadarRangeMultiplier(entityManager, entity);
					GroundRadarRanges groundRadarRanges = GroundRadarRangePolicy.Effective(new GroundRadarRanges(componentData.DetectionRange, componentData.TrackRange, componentData.ClassificationRange), flag ? new GroundRadarRanges(defenseProfile.RadarRange, defenseProfile.TrackRange, defenseProfile.ClassificationRange) : default(GroundRadarRanges), flag, damageMultiplier);
					WarRadarInstallation warRadarInstallation = componentData;
					warRadarInstallation.DetectionRange = groundRadarRanges.Detection;
					warRadarInstallation.TrackRange = groundRadarRanges.Track;
					warRadarInstallation.ClassificationRange = groundRadarRanges.Classification;
					bool flag2 = StrategicDamageService.IsRadarOperational(entityManager, entity);
					if (owned & flag)
					{
						warRadarInstallation.State = ((!flag2) ? ((StrategicDamageService.GetState(entityManager, entity) != StrategicDamageState.Destroyed) ? RadarState.Offline : RadarState.Destroyed) : RadarState.Online);
						if (componentData.State != warRadarInstallation.State || componentData.DetectionRange != warRadarInstallation.DetectionRange || componentData.TrackRange != warRadarInstallation.TrackRange || componentData.ClassificationRange != warRadarInstallation.ClassificationRange)
						{
							entityManager.SetComponentData(entity, warRadarInstallation);
						}
					}
					if (flag2 && warRadarInstallation.State == RadarState.Online && !(warRadarInstallation.DetectionRange <= 0f))
					{
						self._radarSamples.Add(new RadarSample
						{
							RuntimeId = warRadarInstallation.RuntimeId,
							Position = entityManager.GetComponentData<DefensePosition>(entity).Value,
							Radar = warRadarInstallation
						});
					}
				}
				if (self._radarSamples.Count == 0)
				{
					ClearContacts(self);
				}
			}

			private static void ClearContacts(RadarTrackingSystem self)
			{
				if (self._threats.IsEmptyIgnoreFilter)
				{
					return;
				}
				EntityManager entityManager = self.EntityManager;
				using NativeArray<Entity> nativeArray = self._threats.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!(entity == Entity.Null) && entityManager.Exists(entity))
					{
						RadarContact componentData = entityManager.GetComponentData<RadarContact>(entity);
						if (componentData.State != RadarContactState.Unknown || componentData.RadarRuntimeId != 0 || componentData.Distance != 0f || componentData.TrackQuality != 0f || componentData.SecondsObserved != 0f)
						{
							entityManager.SetComponentData<RadarContact>(entity, default);
						}
					}
				}
			}
		}

		private const float TrackingIntervalSeconds = 0.05f;

		private EntityQuery _radars;

		private EntityQuery _threats;

		private readonly List<Entity> _radarEntities = new List<Entity>(16);

		private readonly List<RadarSample> _radarSamples = new List<RadarSample>(16);

		private int _lastTopologyRevision = int.MinValue;

		private float _nextRadarCacheSafetyRefresh;

		private float _nextTrackingUpdate;

		private float _accumulatedSimulationDelta;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_radars = GetEntityQuery(ComponentType.ReadOnly<WarRadarInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_threats = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadWrite<RadarContact>());
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("RadarGameplayTracking"))
			{
				float deltaTime = World.Time.DeltaTime;
				if (deltaTime <= 0f)
				{
					return;
				}
				_accumulatedSimulationDelta += math.min(deltaTime, 0.25f);
				float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
				if (realtimeSinceStartup < _nextTrackingUpdate)
				{
					return;
				}
				_nextTrackingUpdate = realtimeSinceStartup + 0.05f;
				float num = math.min(_accumulatedSimulationDelta, 0.25f);
				_accumulatedSimulationDelta = 0f;
				if (num <= 0f)
				{
					return;
				}
				RefreshRadarEntityCacheIfNeeded(realtimeSinceStartup);
				RefreshRadarSamples();
				if (_radarSamples.Count == 0 || _threats.IsEmptyIgnoreFilter)
				{
					return;
				}
				using NativeArray<Entity> nativeArray = _threats.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (entity == Entity.Null || !EntityManager.Exists(entity))
					{
						continue;
					}
					WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
					ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
					RadarContact componentData3 = EntityManager.GetComponentData<RadarContact>(entity);
					RadarContact radarContact = componentData3;
					int num2 = 0;
					float num3 = float.MaxValue;
					WarRadarInstallation warRadarInstallation = default;
					for (int j = 0; j < _radarSamples.Count; j++)
					{
						RadarSample radarSample = _radarSamples[j];
						WarRadarInstallation warRadarInstallation2 = radarSample.Radar;
						warRadarInstallation2.DetectionRange *= WarRuntimeSettings.CommandSensorFactor;
						warRadarInstallation2.TrackRange *= WarRuntimeSettings.CommandSensorFactor;
						warRadarInstallation2.ClassificationRange *= WarRuntimeSettings.CommandSensorFactor;
						float num4 = math.lengthsq(componentData2.Value - radarSample.Position);
						float num5 = warRadarInstallation2.DetectionRange * math.clamp(componentData.RadarSignature, 0.25f, 1.5f);
						if (num4 <= num5 * num5 && num4 < num3)
						{
							num2 = radarSample.RuntimeId;
							num3 = num4;
							warRadarInstallation = warRadarInstallation2;
						}
					}
					if (num2 == 0)
					{
						if (componentData3.State != RadarContactState.Unknown)
						{
							WarLog.Info("RADAR CONTACT LOST: threat #" + componentData.RuntimeId + " previous=" + componentData3.State.ToString() + " radar=#" + componentData3.RadarRuntimeId + ".");
						}
						radarContact.State = RadarContactState.Unknown;
						radarContact.RadarRuntimeId = 0;
						radarContact.Distance = 0f;
						radarContact.TrackQuality = 0f;
						radarContact.SecondsObserved = 0f;
					}
					else
					{
						float num6 = math.sqrt(math.max(0f, num3));
						radarContact.RadarRuntimeId = num2;
						radarContact.Distance = num6;
						radarContact.SecondsObserved = ((componentData3.State == RadarContactState.Unknown) ? (math.max(0f, componentData3.SecondsObserved) + num) : (componentData3.SecondsObserved + num));
						float num7 = math.clamp(componentData.RadarSignature, 0.35f, 1.5f);
						float y = warRadarInstallation.DetectionRange * math.clamp(componentData.RadarSignature, 0.25f, 1.5f);
						float num8 = 1f - math.saturate(num6 / math.max(1f, y));
						radarContact.TrackQuality = math.saturate(0.25f + num8 * 0.75f);
						float num9 = warRadarInstallation.TrackRange * num7;
						float num10 = warRadarInstallation.ClassificationRange * num7;
						RadarContactState state = RadarContactState.Detected;
						if (num6 <= num9 && radarContact.SecondsObserved >= 0.65f)
						{
							state = RadarContactState.Tracked;
						}
						if (num6 <= num10 && radarContact.SecondsObserved >= 1.75f)
						{
							state = RadarContactState.Classified;
						}
						radarContact.State = state;
					}
					EntityManager.SetComponentData(entity, radarContact);
					if (radarContact.State != componentData3.State)
					{
						LogStateTransition(componentData, componentData2.Value, componentData3, radarContact);
					}
					else if (radarContact.State != RadarContactState.Unknown && radarContact.RadarRuntimeId != componentData3.RadarRuntimeId)
					{
						WarLog.Info("RADAR HANDOFF: threat #" + componentData.RuntimeId + " state=" + radarContact.State.ToString() + " radar #" + componentData3.RadarRuntimeId + " -> #" + radarContact.RadarRuntimeId + " range=" + radarContact.Distance.ToString("0") + "m quality=" + (radarContact.TrackQuality * 100f).ToString("0") + "%.");
					}
				}
			}
		}

		private void RefreshRadarSamples()
		{
			GroundRadarRepair.Refresh(this);
		}

		private void RefreshRadarEntityCacheIfNeeded(float realNow)
		{
			int revision = DefenseTopologyRevision.Revision;
			if (revision == _lastTopologyRevision && realNow < _nextRadarCacheSafetyRefresh)
			{
				return;
			}
			_lastTopologyRevision = revision;
			_nextRadarCacheSafetyRefresh = realNow + 10f;
			_radarEntities.Clear();
			if (_radars.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _radars.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				_radarEntities.Add(nativeArray[i]);
			}
		}

		private void LogStateTransition(WarThreat threat, float3 position, RadarContact oldContact, RadarContact next)
		{
			WarLog.Info("RADAR CONTACT: threat #" + threat.RuntimeId + " " + oldContact.State.ToString() + " -> " + next.State.ToString() + " radar=#" + next.RadarRuntimeId + " range=" + next.Distance.ToString("0") + "m quality=" + (next.TrackQuality * 100f).ToString("0") + "%.");
			if ((int)next.State > (int)oldContact.State)
			{
				if (next.State == RadarContactState.Detected)
				{
					WarEventBus.Publish(EntityManager, new WarEvent
					{
						Type = WarEventType.ThreatDetected,
						SubjectId = threat.RuntimeId,
						RelatedId = next.RadarRuntimeId,
						Position = position,
						Value = next.Distance,
						Wave = 0
					});
				}
				else if (next.State == RadarContactState.Tracked)
				{
					WarEventBus.Publish(EntityManager, new WarEvent
					{
						Type = WarEventType.ThreatTracked,
						SubjectId = threat.RuntimeId,
						RelatedId = next.RadarRuntimeId,
						Position = position,
						Value = next.TrackQuality,
						Wave = 0
					});
				}
				else if (next.State == RadarContactState.Classified)
				{
					WarEventBus.Publish(EntityManager, new WarEvent
					{
						Type = WarEventType.ThreatClassified,
						SubjectId = threat.RuntimeId,
						RelatedId = next.RadarRuntimeId,
						Position = position,
						Value = next.TrackQuality,
						Wave = 0
					});
				}
			}
		}

		[Preserve]
		public RadarTrackingSystem()
		{
		}
	}
}
