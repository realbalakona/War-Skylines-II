using System;
using System.Runtime.CompilerServices;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Targeting;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class RadarBuildingIntegrationSystem : SystemBase
	{
		private const string RadarPrefabName = "AN/FPS-132 Radar";

		private EntityQuery _objects;

		private EntityQuery _knownRadars;

		private PrefabSystem _prefabSystem;

		private Entity _radarPrefab;

		private bool _loggedPrefab;

		private int _lastActiveCount = -1;

		private int _lastKnownCount = -1;

		private bool _discoveryPending = true;

		private float _discoveryDue;

		private int _lastTopologyRevision = int.MinValue;

		private float _nextPrefabResolve;

		private float _prefabResolveStopAt;

		private bool _prefabResolveStopped;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_objects = GetEntityQuery(ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<Game.Objects.Transform>(), ComponentType.ReadOnly<PrefabRef>(), ComponentType.Exclude<Deleted>());
			_knownRadars = GetEntityQuery(ComponentType.ReadOnly<WarRadarBuildingTag>(), ComponentType.ReadOnly<Building>(), ComponentType.ReadOnly<Game.Objects.Transform>(), ComponentType.ReadOnly<PrefabRef>(), ComponentType.Exclude<Deleted>());
			_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			WarLog.Info("AN/FPS-132 RADAR INTEGRATION READY v0.0.27.1: event/debounce discovery replaces the old recurring full-building scan for 'AN/FPS-132 Radar'.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (_radarPrefab == Entity.Null || !EntityManager.Exists(_radarPrefab))
			{
				if (_prefabResolveStopped || realtimeSinceStartup < _nextPrefabResolve)
				{
					return;
				}
				if (_prefabResolveStopAt <= 0f)
				{
					_prefabResolveStopAt = realtimeSinceStartup + 6f;
				}
				_nextPrefabResolve = realtimeSinceStartup + 2f;
				if (_prefabSystem == null)
				{
					_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
				}
				_radarPrefab = ExternalStaticPrefabUtility.FindPrefabEntity(_prefabSystem, EntityManager, "AN/FPS-132 Radar");
				if (_radarPrefab != Entity.Null && EntityManager.Exists(_radarPrefab) && !_loggedPrefab)
				{
					_loggedPrefab = true;
					_discoveryPending = true;
					_discoveryDue = realtimeSinceStartup + 0.75f;
					WarLog.Info("AN/FPS-132 RADAR ASSET READY v0.0.27.1: prefab entity=" + Label(_radarPrefab) + ". Existing Workplace/ResourceConsumption remain vanilla-owned.");
				}
				else if (realtimeSinceStartup >= _prefabResolveStopAt)
				{
					_prefabResolveStopped = true;
					WarLog.Info("AN/FPS-132 RADAR ASSET SEARCH STOPPED v0.0.27.2: optional prefab was not found during the bounded load-recovery window; no background reflection search remains.");
				}
			}
			if (!(_radarPrefab == Entity.Null) && EntityManager.Exists(_radarPrefab) && DefenseRegistry.TryGet("early_warning_radar", out var profile) && profile != null)
			{
				int revision = DefenseTopologyRevision.Revision;
				if (_discoveryPending && realtimeSinceStartup >= _discoveryDue)
				{
					DiscoverRadarBuildings();
					_discoveryPending = false;
					UpdateKnownRadars(profile);
					_lastTopologyRevision = DefenseTopologyRevision.Revision;
				}
				else if (revision != _lastTopologyRevision)
				{
					_lastTopologyRevision = revision;
					UpdateKnownRadars(profile);
				}
			}
		}

		private void DiscoverRadarBuildings()
		{
			using (WarPerformanceProbe.Measure("RadarBuildingDiscovery"))
			{
				if (_objects.IsEmptyIgnoreFilter)
				{
					return;
				}
				bool flag = false;
				using (NativeArray<Entity> nativeArray = _objects.ToEntityArray(Allocator.Temp))
				{
					using NativeArray<PrefabRef> nativeArray2 = _objects.ToComponentDataArray<PrefabRef>(Allocator.Temp);
					int num = Math.Min(nativeArray.Length, nativeArray2.Length);
					for (int i = 0; i < num; i++)
					{
						Entity entity = nativeArray[i];
						if (!(entity == Entity.Null) && EntityManager.Exists(entity) && !(nativeArray2[i].m_Prefab != _radarPrefab))
						{
							if (!EntityManager.HasComponent<WarRadarBuildingTag>(entity))
							{
								EntityManager.AddComponent<WarRadarBuildingTag>(entity);
								flag = true;
							}
							if (!EntityManager.HasComponent<WarRadarInstallation>(entity))
							{
								EntityManager.AddComponent<WarRadarInstallation>(entity);
								flag = true;
							}
							if (!EntityManager.HasComponent<DefensePosition>(entity))
							{
								EntityManager.AddComponent<DefensePosition>(entity);
								flag = true;
							}
						}
					}
				}
				if (flag)
				{
					DefenseTopologyRevision.MarkChanged();
				}
			}
		}

		private void UpdateKnownRadars(DefenseProfile profile)
		{
			int num = _knownRadars.CalculateEntityCount();
			bool flag = num != _lastKnownCount;
			_lastKnownCount = num;
			int num2 = 0;
			if (!_knownRadars.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _knownRadars.ToEntityArray(Allocator.Temp);
				using NativeArray<Game.Objects.Transform> nativeArray2 = _knownRadars.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
				int num3 = Math.Min(nativeArray.Length, nativeArray2.Length);
				for (int i = 0; i < num3; i++)
				{
					Entity entity = nativeArray[i];
					if (entity == Entity.Null || !EntityManager.Exists(entity))
					{
						continue;
					}
					StrategicDamageState state = StrategicDamageService.GetState(EntityManager, entity);
					float num4 = StrategicDamageService.RadarRangeMultiplier(EntityManager, entity);
					RadarState radarState = state switch
					{
						StrategicDamageState.Critical => RadarState.Offline, 
						StrategicDamageState.Destroyed => RadarState.Destroyed, 
						_ => RadarState.Online, 
					};
					if (!EntityManager.HasComponent<WarRadarInstallation>(entity))
					{
						EntityManager.AddComponent<WarRadarInstallation>(entity);
						flag = true;
					}
					if (!EntityManager.HasComponent<DefensePosition>(entity))
					{
						EntityManager.AddComponent<DefensePosition>(entity);
						flag = true;
					}
					WarRadarInstallation componentData = new WarRadarInstallation
					{
						RuntimeId = 1000000 + Math.Abs(entity.Index % 900000),
						State = radarState,
						DetectionRange = profile.RadarRange * num4,
						TrackRange = profile.TrackRange * num4,
						ClassificationRange = profile.ClassificationRange * num4
					};
					if (EntityManager.HasComponent<WarRadarInstallation>(entity))
					{
						WarRadarInstallation componentData2 = EntityManager.GetComponentData<WarRadarInstallation>(entity);
						if (componentData2.State != componentData.State || math.abs(componentData2.DetectionRange - componentData.DetectionRange) > 0.5f || math.abs(componentData2.TrackRange - componentData.TrackRange) > 0.5f || math.abs(componentData2.ClassificationRange - componentData.ClassificationRange) > 0.5f)
						{
							flag = true;
						}
					}
					EntityManager.SetComponentData(entity, componentData);
					EntityManager.SetComponentData(entity, new DefensePosition
					{
						Value = nativeArray2[i].m_Position
					});
					if (radarState == RadarState.Online)
					{
						num2++;
					}
				}
			}
			if (flag)
			{
				DefenseTopologyRevision.MarkChanged();
			}
			if (_lastActiveCount != num2)
			{
				_lastActiveCount = num2;
				WarLog.Info("AN/FPS-132 RADAR NETWORK v0.0.27.1: placedOperationalBuildings=" + num2 + " detect=" + profile.RadarRange.ToString("0") + "m track=" + profile.TrackRange.ToString("0") + "m classify=" + profile.ClassificationRange.ToString("0") + "m.");
			}
		}

		private static string Label(Entity e)
		{
			if (!(e == Entity.Null))
			{
				return e.Index + ":" + e.Version;
			}
			return "null";
		}

		[Preserve]
		public RadarBuildingIntegrationSystem()
		{
		}
	}
}
