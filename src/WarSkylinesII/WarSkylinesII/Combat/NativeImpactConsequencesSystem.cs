using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game;
using Game.Buildings;
using Game.Citizens;
using Game.Common;
using Game.Creatures;
using Game.Events;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using GroundInvasion;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.GroundIntegration;
using WarSkylinesII.Targeting;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class NativeImpactConsequencesSystem : SystemBase
	{
		internal struct VehicleHit
		{
			internal Entity Entity;

			internal float DistanceSq;
		}

		internal static class GroundDirectHitNativeDriver
		{
			private static bool Ground(NativeImpactKind kind)
			{
				if ((int)kind >= 11)
				{
					return (int)kind <= 16;
				}
				return false;
			}

			private static bool Valid(NativeImpactConsequencesSystem self, NativeImpactRequest request)
			{
				Entity primaryTarget = request.PrimaryTarget;
				EntityManager entityManager = self.EntityManager;
				if (!(primaryTarget != Entity.Null) || !entityManager.Exists(primaryTarget))
				{
					return false;
				}
				return GroundDirectHitPolicy.Eligible(exists: true, entityManager.HasComponent<Car>(primaryTarget) || entityManager.HasComponent<CarTrailer>(primaryTarget), entityManager.HasComponent<Game.Objects.Transform>(primaryTarget), entityManager.HasComponent<Deleted>(primaryTarget) || entityManager.HasComponent<Temp>(primaryTarget) || entityManager.HasComponent<Destroyed>(primaryTarget) || entityManager.HasComponent<Unspawned>(primaryTarget), self._vehiclesThisUpdate.Contains(primaryTarget) || entityManager.HasComponent<InvolvedInAccident>(primaryTarget) || entityManager.HasComponent<WarImpactVehicleCleanup>(primaryTarget), Ground(request.Kind), WarRuntimeSettings.CityDamageEnabled);
			}

			public static void Collect(NativeImpactConsequencesSystem self, float3 position, float radius, List<VehicleHit> result, NativeImpactRequest request)
			{
				result.Clear();
				if (radius > 0f)
				{
					self.AddAffectedVehiclesFromQuery(self._vehicleQuery, position, radius, result);
					self.AddAffectedVehiclesFromQuery(self._trailerQuery, position, radius + 12f, result);
					result.Sort((VehicleHit a, VehicleHit b) => a.DistanceSq.CompareTo(b.DistanceSq));
				}
				bool flag = Valid(self, request);
				if (flag)
				{
					float num = math.lengthsq(self.EntityManager.GetComponentData<Game.Objects.Transform>(request.PrimaryTarget).m_Position.xz - position.xz);
					if (!math.isfinite(num))
					{
						flag = false;
					}
					else
					{
						GroundDirectHitPolicy.KeepDirectFirst(result, new VehicleHit
						{
							Entity = request.PrimaryTarget,
							DistanceSq = num
						}, (VehicleHit hit) => hit.Entity == request.PrimaryTarget);
					}
				}
				if (!flag)
				{
					GroundDirectHitPolicy.TrimSplash(result);
				}
			}

			public static int Occupants(NativeImpactConsequencesSystem self, EntityCommandBuffer ecb, Entity causeEvent, Entity vehicle, NativeImpactRequest request, float distance, bool radiusDirect)
			{
				return self.QueueVehicleOccupantDeaths(ecb, causeEvent, vehicle, request, distance, GroundDirectHitPolicy.IsDirect(radiusDirect, vehicle == request.PrimaryTarget));
			}
		}

		private readonly List<NativeImpactRequest> _requests = new List<NativeImpactRequest>(16);

		private readonly List<VehicleHit> _vehicleHits = new List<VehicleHit>(8);

		private readonly HashSet<Entity> _vehiclesThisUpdate = new HashSet<Entity>();

		private readonly HashSet<Entity> _fatalitiesThisUpdate = new HashSet<Entity>();

		private EntityQuery _vehicleQuery;

		private EntityQuery _trailerQuery;

		private EntityQuery _pedestrianQuery;

		private EntityQuery _buildingQuery;

		private EntityQuery _defensePositionQuery;

		private EntityQuery _accidentPrefabQuery;

		private EntityQuery _firePrefabQuery;

		private EntityQuery _impactVehicleCleanupQuery;

		private EntityArchetype _igniteArchetype;

		private EntityArchetype _healthArchetype;

		private EndFrameBarrier _endFrameBarrier;

		private SimulationSystem _simulationSystem;

		private PrefabSystem _prefabSystem;

		private Entity _accidentPrefab;

		private EventData _accidentEventData;

		private Entity _fireEventPrefab;

		private EventData _fireEventData;

		private bool _firePrefabProbeDone;

		private bool _loggedLive;

		private float _nextImpactVehicleCleanup;

		public static long TotalNativeCasualties { get; private set; }

		public static long TotalVehicleOccupantDeaths { get; private set; }

		public static long TotalPedestrianDeaths { get; private set; }

		public static long TotalNativeVehicleAccidents { get; private set; }

		public static long TotalVehiclesAffected { get; private set; }

		public static long TotalNativeFireRequests { get; private set; }

		public static string LastConsequenceSummary { get; private set; } = "None";

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_vehicleQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<Car>(),
					ComponentType.ReadOnly<Game.Objects.Transform>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_trailerQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<CarTrailer>(),
					ComponentType.ReadOnly<Game.Objects.Transform>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_impactVehicleCleanupQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[1] { ComponentType.ReadOnly<WarImpactVehicleCleanup>() },
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_pedestrianQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<Game.Creatures.Resident>(),
					ComponentType.ReadOnly<Game.Objects.Transform>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_buildingQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<Building>(),
					ComponentType.ReadOnly<Game.Objects.Transform>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_defensePositionQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarDefenseIdentity>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_accidentPrefabQuery = GetEntityQuery(ComponentType.ReadOnly<EventData>(), ComponentType.ReadOnly<TrafficAccidentData>(), ComponentType.Exclude<Locked>());
			_firePrefabQuery = GetEntityQuery(ComponentType.ReadOnly<EventData>(), ComponentType.ReadOnly<FireData>(), ComponentType.Exclude<Locked>());
			_igniteArchetype = EntityManager.CreateArchetype(ComponentType.ReadWrite<Game.Common.Event>(), ComponentType.ReadWrite<Ignite>());
			_healthArchetype = EntityManager.CreateArchetype(ComponentType.ReadWrite<Game.Common.Event>(), ComponentType.ReadWrite<AddHealthProblem>());
			_endFrameBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
			_simulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
			_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			NativeImpactConsequenceBridge.Reset();
			WarLog.Info("NATIVE IMPACT CONSEQUENCES READY v0.1.1.38: physical debris/strikes damage city structures/defenses; blast-hit vehicles use native LoseControl; civilian blast detection now scans physical Resident sidewalk objects and maps them to Resident.m_Citizen before queuing native death events.");
		}

		[Preserve]
		protected override void OnDestroy()
		{
			NativeImpactConsequenceBridge.Reset();
			base.OnDestroy();
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("ImpactConsequences"))
			{
				ProcessStuckImpactVehicleCleanup();
				_requests.Clear();
				NativeImpactConsequenceBridge.Drain(_requests, 16);
				if (_requests.Count == 0)
				{
					return;
				}
				_vehiclesThisUpdate.Clear();
				_fatalitiesThisUpdate.Clear();
				ResolveAccidentPrefab();
				ResolveFireEventPrefab();
				EntityCommandBuffer ecb = _endFrameBarrier.CreateCommandBuffer();
				if (_pedestrianQuery.IsEmptyIgnoreFilter)
				{
					for (int i = 0; i < _requests.Count; i++)
					{
						NativeImpactRequest request = _requests[i];
						if (!(UnityEngine.Time.realtimeSinceStartup - request.QueuedAt > 5f))
						{
							QueueConsequences(ecb, request, default, default, default);
						}
					}
					return;
				}
				using NativeArray<Entity> residentEntities = _pedestrianQuery.ToEntityArray(Allocator.Temp);
				using NativeArray<Game.Creatures.Resident> residents = _pedestrianQuery.ToComponentDataArray<Game.Creatures.Resident>(Allocator.Temp);
				using NativeArray<Game.Objects.Transform> residentTransforms = _pedestrianQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
				for (int j = 0; j < _requests.Count; j++)
				{
					NativeImpactRequest request2 = _requests[j];
					if (!(UnityEngine.Time.realtimeSinceStartup - request2.QueuedAt > 5f))
					{
						QueueConsequences(ecb, request2, residentEntities, residents, residentTransforms);
					}
				}
			}
		}

		private void QueueConsequences(EntityCommandBuffer ecb, NativeImpactRequest request, NativeArray<Entity> residentEntities, NativeArray<Game.Creatures.Resident> residents, NativeArray<Game.Objects.Transform> residentTransforms)
		{
			float radius = VehicleRadius(request.Kind);
			float num = PedestrianRadius(request.Kind);
			float num2 = FireRadius(request.Kind);
			float intensity = FireIntensity(request.Kind);
			Entity entity = ResolveStrategicImpactTarget(request, num2 * 1.15f);
			if (entity != Entity.Null && EntityManager.Exists(entity))
			{
				bool flag = IsWarDefenseTarget(entity);
				bool flag2 = EntityManager.HasComponent<Building>(entity) && !flag;
				if (WarRuntimeSettings.CityDamageEnabled || !flag2)
				{
					StrategicDamageService.ApplyImpact(EntityManager, entity, request.Kind, out var transitionedToDestroyed);
					if (transitionedToDestroyed)
					{
						QueueNativeBurnedDownState(ecb, entity, request.Kind);
					}
					if (request.PrimaryTarget == Entity.Null)
					{
						WarLog.Info("IMPACT STRUCTURE CONTACT v0.1.1.11: kind=" + request.Kind.ToString() + " target=" + entity.Index + ":" + entity.Version + " defense=" + (flag ? "yes" : "no") + " proximityDamage=yes.");
					}
				}
			}
			GroundDirectHitNativeDriver.Collect(this, request.Position, radius, _vehicleHits, request);
			Entity entity2 = Entity.Null;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			int num7 = 0;
			if (_vehicleHits.Count > 0 && ResolveAccidentPrefab())
			{
				for (int i = 0; i < _vehicleHits.Count; i++)
				{
					VehicleHit vehicleHit = _vehicleHits[i];
					if (!(vehicleHit.Entity == Entity.Null) && EntityManager.Exists(vehicleHit.Entity))
					{
						Entity entity3 = ecb.CreateEntity(_accidentEventData.m_Archetype);
						ecb.SetComponent(entity3, new PrefabRef(_accidentPrefab));
						ecb.SetBuffer<TargetElement>(entity3).Add(new TargetElement(vehicleHit.Entity));
						if (entity2 == Entity.Null)
						{
							entity2 = entity3;
						}
						_vehiclesThisUpdate.Add(vehicleHit.Entity);
						num3++;
						num7++;
						WarImpactVehicleCleanup component = new WarImpactVehicleCleanup
						{
							StartedAt = UnityEngine.Time.realtimeSinceStartup
						};
						if (EntityManager.HasComponent<WarImpactVehicleCleanup>(vehicleHit.Entity))
						{
							ecb.SetComponent(vehicleHit.Entity, component);
						}
						else
						{
							ecb.AddComponent(vehicleHit.Entity, component);
						}
						QueueIgnite(ecb, entity3, vehicleHit.Entity, intensity);
						num6++;
						float num8 = math.sqrt(vehicleHit.DistanceSq);
						bool radiusDirect = num8 <= DirectVehicleFatalRadius(request.Kind);
						num4 += GroundDirectHitNativeDriver.Occupants(this, ecb, entity3, vehicleHit.Entity, request, num8, radiusDirect);
					}
				}
				TotalNativeVehicleAccidents += num7;
				TotalVehiclesAffected += num3;
			}
			Entity entity4 = ResolveFireTarget(request, num2);
			if (!WarRuntimeSettings.CityDamageEnabled && entity4 != Entity.Null && EntityManager.Exists(entity4) && EntityManager.HasComponent<Building>(entity4) && !IsWarDefenseTarget(entity4))
			{
				entity4 = Entity.Null;
			}
			if (entity4 != Entity.Null && EntityManager.Exists(entity4) && ShouldIgniteTarget(request, entity4))
			{
				if (entity2 == Entity.Null && TryCreateNativeFireEvent(ecb, entity4, out var fireEvent))
				{
					entity2 = fireEvent;
				}
				if (entity2 != Entity.Null)
				{
					bool flag3 = false;
					for (int j = 0; j < _vehicleHits.Count; j++)
					{
						if (_vehicleHits[j].Entity == entity4)
						{
							flag3 = true;
							break;
						}
					}
					if (!flag3)
					{
						QueueIgnite(ecb, entity2, entity4, intensity);
						num6++;
					}
				}
			}
			int candidates = 0;
			int num9 = (residentEntities.IsCreated ? residentEntities.Length : 0);
			if (num > 0f)
			{
				num5 = QueuePedestrianDeaths(ecb, entity2, request, num, residentEntities, residents, residentTransforms, out candidates);
			}
			int num10 = num4 + num5;
			TotalNativeFireRequests += num6;
			LastConsequenceSummary = request.Kind.ToString() + ": vehicles=" + num3 + " fires=" + num6 + " fatalityRequests=" + num10;
			WarLog.Info("NATIVE IMPACT CONSEQUENCES v0.1.1.38: kind=" + request.Kind.ToString() + " pos=(" + request.Position.x.ToString("0.0") + "," + request.Position.y.ToString("0.0") + "," + request.Position.z.ToString("0.0") + ") vehicles=" + num3 + " accidentEvents=" + num7 + " occupantFatalityRequests=" + num4 + " residentSnapshot=" + num9 + " pedestrianCandidates=" + candidates + " pedestrianFatalityRequests=" + num5 + " fireRequests=" + num6 + " causeEvent=" + ((entity2 == Entity.Null) ? "none" : "native") + ".");
			if (!_loggedLive && entity2 != Entity.Null)
			{
				_loggedLive = true;
				WarLog.Info("NATIVE CONSEQUENCE PIPELINE LIVE v0.1.1.38: CS2 InitializeSystem/ImpactSystem/IgniteSystem/AddHealthProblemSystem own accident, fire, casualty, emergency-response and cleanup lifecycle.");
			}
		}

		private void ProcessStuckImpactVehicleCleanup()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup < _nextImpactVehicleCleanup)
			{
				return;
			}
			_nextImpactVehicleCleanup = realtimeSinceStartup + 0.5f;
			if (_impactVehicleCleanupQuery.IsEmptyIgnoreFilter || _endFrameBarrier == null)
			{
				return;
			}
			EntityCommandBuffer entityCommandBuffer = _endFrameBarrier.CreateCommandBuffer();
			using NativeArray<Entity> nativeArray = _impactVehicleCleanupQuery.ToEntityArray(Allocator.Temp);
			using NativeArray<WarImpactVehicleCleanup> nativeArray2 = _impactVehicleCleanupQuery.ToComponentDataArray<WarImpactVehicleCleanup>(Allocator.Temp);
			int num = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num; i++)
			{
				Entity entity = nativeArray[i];
				if (entity == Entity.Null || !EntityManager.Exists(entity))
				{
					continue;
				}
				float num2 = realtimeSinceStartup - nativeArray2[i].StartedAt;
				bool flag = EntityManager.HasComponent<OnFire>(entity);
				bool flag2 = EntityManager.HasComponent<InvolvedInAccident>(entity);
				if (num2 >= 30f)
				{
					if (!EntityManager.HasComponent<Deleted>(entity))
					{
						entityCommandBuffer.AddComponent<Deleted>(entity);
					}
					WarLog.Info("WSII IMPACT VEHICLE CLEANUP v0.1.1.11: removed WSII-hit vehicle=" + entity.Index + ":" + entity.Version + " age=" + num2.ToString("0") + "s cleanupLimit=30s onFire=" + flag + " inAccident=" + flag2 + ".");
				}
			}
		}

		private bool IsWarDefenseTarget(Entity target)
		{
			if (target == Entity.Null || !EntityManager.Exists(target))
			{
				return false;
			}
			if (!EntityManager.HasComponent<WarDefenseIdentity>(target) && !EntityManager.HasComponent<WarRadarInstallation>(target) && !EntityManager.HasComponent<WarGepardInstallation>(target) && !EntityManager.HasComponent<WarPatriotInstallation>(target) && !EntityManager.HasComponent<WarPantsirInstallation>(target) && !EntityManager.HasComponent<WarThaadInstallation>(target) && !EntityManager.HasComponent<WarCramInstallation>(target))
			{
				return EntityManager.HasComponent<WarMsamInstallation>(target);
			}
			return true;
		}

		private void QueueNativeBurnedDownState(EntityCommandBuffer ecb, Entity target, NativeImpactKind kind)
		{
			if (!(target == Entity.Null) && EntityManager.Exists(target) && EntityManager.HasComponent<Building>(target) && !EntityManager.HasComponent<Destroyed>(target))
			{
				ecb.AddComponent<Destroyed>(target);
				if (!EntityManager.HasComponent<Updated>(target))
				{
					ecb.AddComponent<Updated>(target);
				}
				WarLog.Info("NATIVE BUILDING BURNED DOWN v0.0.24.1: target=" + target.Index + ":" + target.Version + " cause=" + kind.ToString() + " state=Game.Common.Destroyed; reconstruction required.");
			}
		}

		private void FindAffectedVehicles(float3 position, float radius, List<VehicleHit> result)
		{
			result.Clear();
			if (!(radius <= 0f))
			{
				AddAffectedVehiclesFromQuery(_vehicleQuery, position, radius, result);
				AddAffectedVehiclesFromQuery(_trailerQuery, position, radius + 12f, result);
				result.Sort((VehicleHit a, VehicleHit b) => a.DistanceSq.CompareTo(b.DistanceSq));
				if (result.Count > 12)
				{
					result.RemoveRange(12, result.Count - 12);
				}
			}
		}

		private void AddAffectedVehiclesFromQuery(EntityQuery query, float3 position, float radius, List<VehicleHit> result)
		{
			if (radius <= 0f || query.IsEmptyIgnoreFilter)
			{
				return;
			}
			float num = radius * radius;
			using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
			using NativeArray<Game.Objects.Transform> nativeArray2 = query.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
			int num2 = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num2; i++)
			{
				Entity entity = nativeArray[i];
				if (_vehiclesThisUpdate.Contains(entity) || EntityManager.HasComponent<InvolvedInAccident>(entity))
				{
					continue;
				}
				bool flag = false;
				for (int j = 0; j < result.Count; j++)
				{
					if (result[j].Entity == entity)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					float3 position2 = nativeArray2[i].m_Position;
					float num3 = position2.x - position.x;
					float num4 = position2.z - position.z;
					float num5 = num3 * num3 + num4 * num4;
					if (!(num5 > num) && !(math.abs(position2.y - position.y) > 12f))
					{
						result.Add(new VehicleHit
						{
							Entity = entity,
							DistanceSq = num5
						});
					}
				}
			}
		}

		private int QueueVehicleOccupantDeaths(EntityCommandBuffer ecb, Entity causeEvent, Entity vehicle, NativeImpactRequest request, float distance, bool direct)
		{
			if (!EntityManager.HasBuffer<Passenger>(vehicle))
			{
				return 0;
			}
			DynamicBuffer<Passenger> buffer = EntityManager.GetBuffer<Passenger>(vehicle, isReadOnly: true);
			int num = 0;
			for (int i = 0; i < buffer.Length; i++)
			{
				Entity passenger = buffer[i].m_Passenger;
				if (CanKillCitizen(passenger) && (direct || ShouldKillCitizen(passenger, request, distance, VehicleRadius(request.Kind), 0.62f)))
				{
					QueueDeath(ecb, causeEvent, passenger, Entity.Null, 0);
					num++;
				}
			}
			return num;
		}

		private int QueuePedestrianDeaths(EntityCommandBuffer ecb, Entity causeEvent, NativeImpactRequest request, float radius, NativeArray<Entity> residentEntities, NativeArray<Game.Creatures.Resident> residents, NativeArray<Game.Objects.Transform> transforms, out int candidates)
		{
			candidates = 0;
			if (!residentEntities.IsCreated || !residents.IsCreated || !transforms.IsCreated)
			{
				return 0;
			}
			int num = 0;
			float num2 = radius * radius;
			int num3 = math.min(residentEntities.Length, math.min(residents.Length, transforms.Length));
			for (int i = 0; i < num3; i++)
			{
				Entity entity = residentEntities[i];
				if (entity == Entity.Null || !EntityManager.Exists(entity))
				{
					continue;
				}
				Entity citizen = residents[i].m_Citizen;
				if (!CanKillCitizen(citizen))
				{
					continue;
				}
				float3 position = transforms[i].m_Position;
				float num4 = position.x - request.Position.x;
				float num5 = position.z - request.Position.z;
				float num6 = num4 * num4 + num5 * num5;
				if (num6 > num2 || math.abs(position.y - request.Position.y) > 48f)
				{
					continue;
				}
				candidates++;
				float distance = math.sqrt(num6);
				if (ShouldKillCitizen(citizen, request, distance, radius, PedestrianFatalityScale(request.Kind)))
				{
					QueueDeath(ecb, causeEvent, citizen, entity, 1);
					num++;
					if (num >= 64)
					{
						break;
					}
				}
			}
			return num;
		}

		private bool CanKillCitizen(Entity citizen)
		{
			if (citizen == Entity.Null || !EntityManager.Exists(citizen) || !EntityManager.HasComponent<Citizen>(citizen))
			{
				return false;
			}
			if (_fatalitiesThisUpdate.Contains(citizen))
			{
				return false;
			}
			if (EntityManager.HasComponent<PendingWsiiCasualty>(citizen))
			{
				return false;
			}
			if (EntityManager.HasComponent<HealthProblem>(citizen) && (EntityManager.GetComponentData<HealthProblem>(citizen).m_Flags & HealthProblemFlags.Dead) != 0)
			{
				return false;
			}
			return true;
		}

		private void QueueDeath(EntityCommandBuffer ecb, Entity causeEvent, Entity citizen, Entity resident, byte category)
		{
			Entity e = ecb.CreateEntity(_healthArchetype);
			ecb.SetComponent(e, new AddHealthProblem
			{
				m_Event = causeEvent,
				m_Target = citizen,
				m_Flags = (HealthProblemFlags.Dead | HealthProblemFlags.RequireTransport)
			});
			ecb.AddComponent(citizen, new PendingWsiiCasualty
			{
				Resident = resident,
				QueuedAt = UnityEngine.Time.realtimeSinceStartup,
				Category = category,
				RetryCount = 0
			});
			_fatalitiesThisUpdate.Add(citizen);
		}

		internal static void RecordCommittedCasualty(bool pedestrian)
		{
			TotalNativeCasualties++;
			if (pedestrian)
			{
				TotalPedestrianDeaths++;
			}
			else
			{
				TotalVehicleOccupantDeaths++;
			}
			WarCasualtyLedger.AddCivilian(1L);
			LastConsequenceSummary = "Civilian casualty committed; total=" + TotalNativeCasualties;
		}

		private void QueueIgnite(EntityCommandBuffer ecb, Entity causeEvent, Entity target, float intensity)
		{
			if (!(causeEvent == Entity.Null) && !(target == Entity.Null) && EntityManager.Exists(target))
			{
				Entity e = ecb.CreateEntity(_igniteArchetype);
				ecb.SetComponent(e, new Ignite
				{
					m_Event = causeEvent,
					m_Target = target,
					m_Intensity = intensity,
					m_RequestFrame = ((_simulationSystem != null) ? _simulationSystem.frameIndex : 0u)
				});
			}
		}

		private Entity ResolveStrategicImpactTarget(NativeImpactRequest request, float radius)
		{
			if (request.PrimaryTarget != Entity.Null && EntityManager.Exists(request.PrimaryTarget))
			{
				return request.PrimaryTarget;
			}
			if (radius <= 0f)
			{
				return Entity.Null;
			}
			float num = radius * radius;
			Entity entity = Entity.Null;
			if (!_defensePositionQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _defensePositionQuery.ToEntityArray(Allocator.Temp);
				using NativeArray<DefensePosition> nativeArray2 = _defensePositionQuery.ToComponentDataArray<DefensePosition>(Allocator.Temp);
				int num2 = math.min(nativeArray.Length, nativeArray2.Length);
				for (int i = 0; i < num2; i++)
				{
					float3 value = nativeArray2[i].Value;
					float num3 = value.x - request.Position.x;
					float num4 = value.z - request.Position.z;
					float num5 = num3 * num3 + num4 * num4;
					if (!(num5 > num) && !(math.abs(value.y - request.Position.y) > 36f))
					{
						num = num5;
						entity = nativeArray[i];
					}
				}
			}
			if (WarRuntimeSettings.CityDamageEnabled && !_buildingQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray3 = _buildingQuery.ToEntityArray(Allocator.Temp);
				using NativeArray<Game.Objects.Transform> nativeArray4 = _buildingQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
				int num6 = math.min(nativeArray3.Length, nativeArray4.Length);
				for (int j = 0; j < num6; j++)
				{
					Entity entity2 = nativeArray3[j];
					if (!(entity2 == entity) && !IsWarDefenseTarget(entity2))
					{
						float3 position = nativeArray4[j].m_Position;
						float num7 = position.x - request.Position.x;
						float num8 = position.z - request.Position.z;
						float num9 = num7 * num7 + num8 * num8;
						if (!(num9 > num) && !(math.abs(position.y - request.Position.y) > 42f))
						{
							num = num9;
							entity = entity2;
						}
					}
				}
			}
			return entity;
		}

		private Entity ResolveFireTarget(NativeImpactRequest request, float radius)
		{
			if (request.PrimaryTarget != Entity.Null && EntityManager.Exists(request.PrimaryTarget))
			{
				return request.PrimaryTarget;
			}
			if (_buildingQuery.IsEmptyIgnoreFilter || radius <= 0f)
			{
				return Entity.Null;
			}
			float num = radius * radius;
			Entity result = Entity.Null;
			using NativeArray<Entity> nativeArray = _buildingQuery.ToEntityArray(Allocator.Temp);
			using NativeArray<Game.Objects.Transform> nativeArray2 = _buildingQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
			int num2 = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num2; i++)
			{
				float3 position = nativeArray2[i].m_Position;
				float num3 = position.x - request.Position.x;
				float num4 = position.z - request.Position.z;
				float num5 = num3 * num3 + num4 * num4;
				if (!(num5 > num) && !(math.abs(position.y - request.Position.y) > 28f))
				{
					num = num5;
					result = nativeArray[i];
				}
			}
			return result;
		}

		private bool TryCreateNativeFireEvent(EntityCommandBuffer ecb, Entity target, out Entity fireEvent)
		{
			fireEvent = Entity.Null;
			if (!ResolveFireEventPrefab())
			{
				return false;
			}
			fireEvent = ecb.CreateEntity(_fireEventData.m_Archetype);
			ecb.SetComponent(fireEvent, new PrefabRef(_fireEventPrefab));
			if (EntityManager.HasBuffer<TargetElement>(_fireEventPrefab))
			{
				ecb.SetBuffer<TargetElement>(fireEvent).Add(new TargetElement(target));
			}
			else
			{
				ecb.AddBuffer<TargetElement>(fireEvent).Add(new TargetElement(target));
			}
			return true;
		}

		private bool ResolveAccidentPrefab()
		{
			if (_accidentPrefab != Entity.Null && EntityManager.Exists(_accidentPrefab))
			{
				return true;
			}
			if (_accidentPrefabQuery.IsEmptyIgnoreFilter)
			{
				return false;
			}
			using (NativeArray<Entity> nativeArray = _accidentPrefabQuery.ToEntityArray(Allocator.Temp))
			{
				Entity entity = Entity.Null;
				EventData accidentEventData = default;
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity2 = nativeArray[i];
					TrafficAccidentData componentData = EntityManager.GetComponentData<TrafficAccidentData>(entity2);
					if (componentData.m_RandomSiteType == EventTargetType.None)
					{
						continue;
					}
					EventData componentData2 = EntityManager.GetComponentData<EventData>(entity2);
					if (componentData2.m_Archetype.Valid)
					{
						if (entity == Entity.Null)
						{
							entity = entity2;
							accidentEventData = componentData2;
						}
						if (componentData.m_AccidentType == TrafficAccidentType.LoseControl)
						{
							_accidentPrefab = entity2;
							_accidentEventData = componentData2;
							WarLog.Info("NATIVE TRAFFIC ACCIDENT PREFAB READY v0.0.24.1: selected LoseControl event prefab entity=" + entity2.Index + ":" + entity2.Version + ".");
							return true;
						}
					}
				}
				if (entity != Entity.Null)
				{
					_accidentPrefab = entity;
					_accidentEventData = accidentEventData;
					WarLog.Info("NATIVE TRAFFIC ACCIDENT PREFAB READY v0.0.24.1: using compatible fallback event prefab entity=" + entity.Index + ":" + entity.Version + ".");
					return true;
				}
			}
			return false;
		}

		private bool ResolveFireEventPrefab()
		{
			if (_fireEventPrefab != Entity.Null && EntityManager.Exists(_fireEventPrefab))
			{
				return true;
			}
			if (_firePrefabQuery.IsEmptyIgnoreFilter)
			{
				if (!_firePrefabProbeDone)
				{
					_firePrefabProbeDone = true;
					WarLog.Warn("NATIVE FIRE EVENT PREFAB NOT FOUND v0.0.24.1: EventData+FireData query is empty; vehicle ignition through traffic accidents remains available.");
				}
				return false;
			}
			using (NativeArray<Entity> nativeArray = _firePrefabQuery.ToEntityArray(Allocator.Temp))
			{
				Entity entity = Entity.Null;
				EventData fireEventData = default;
				FireData fireData = default;
				int num = int.MinValue;
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity2 = nativeArray[i];
					if (entity2 == Entity.Null || !EntityManager.Exists(entity2) || !EntityManager.HasComponent<EventData>(entity2) || !EntityManager.HasComponent<FireData>(entity2))
					{
						continue;
					}
					EventData componentData = EntityManager.GetComponentData<EventData>(entity2);
					if (componentData.m_Archetype.Valid)
					{
						FireData componentData2 = EntityManager.GetComponentData<FireData>(entity2);
						string text = componentData2.m_RandomTargetType.ToString();
						int num2 = ((componentData2.m_RandomTargetType == EventTargetType.None) ? (-20) : 10);
						if (text.IndexOf("Building", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							num2 += 100;
						}
						if (text.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Forest", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							num2 -= 60;
						}
						num2 += (int)math.clamp(componentData2.m_StartIntensity, 0f, 20f);
						if (num2 > num)
						{
							num = num2;
							entity = entity2;
							fireEventData = componentData;
							fireData = componentData2;
						}
					}
				}
				if (entity != Entity.Null)
				{
					_fireEventPrefab = entity;
					_fireEventData = fireEventData;
					_firePrefabProbeDone = true;
					WarLog.Info("NATIVE FIRE EVENT PREFAB READY v0.0.24.1: EventData+FireData entity=" + entity.Index + ":" + entity.Version + " randomTarget=" + fireData.m_RandomTargetType.ToString() + " startIntensity=" + fireData.m_StartIntensity.ToString("0.0") + " escalation=" + fireData.m_EscalationRate.ToString("0.00") + " spread=" + fireData.m_SpreadProbability.ToString("0.00") + ".");
					return true;
				}
			}
			if (!_firePrefabProbeDone)
			{
				_firePrefabProbeDone = true;
				WarLog.Warn("NATIVE FIRE EVENT PREFAB NOT FOUND v0.0.24.1: FireData prefabs exist but none expose a valid EventData.m_Archetype.");
			}
			return false;
		}

		private bool ShouldIgniteTarget(NativeImpactRequest request, Entity target)
		{
			if (target == Entity.Null || !EntityManager.Exists(target))
			{
				return false;
			}
			if (!EntityManager.HasComponent<Building>(target) && !EntityManager.HasComponent<Car>(target))
			{
				return false;
			}
			float num = BaseBuildingFireChance(request.Kind);
			if (request.PrimaryTarget == Entity.Null || request.PrimaryTarget != target)
			{
				num *= 0.55f;
			}
			if (StrategicTargetingSystem.TryGetCachedTargetName(target, out var name))
			{
				string text = name.ToLowerInvariant();
				if (text.Contains("fuel") || text.Contains("gas") || text.Contains("diesel") || text.Contains("oil"))
				{
					num += 0.32f;
				}
				else if (text.Contains("battery") || text.Contains("transformer") || text.Contains("power") || text.Contains("generator"))
				{
					num += 0.22f;
				}
				else if (text.Contains("airport") || text.Contains("rail") || text.Contains("train") || text.Contains("harbor") || text.Contains("port"))
				{
					num += 0.08f;
				}
				else if (text.Contains("water") || text.Contains("sewage") || text.Contains("sewer"))
				{
					num -= 0.18f;
				}
			}
			num = math.clamp(num, 0.02f, 0.98f);
			float num2 = (float)(uint)(((target.Index * 73856093) ^ (request.Source.Index * 1640531513) ^ ((int)request.Kind * 19349663) ^ ((int)math.round(request.Position.x) * 83492791) ^ ((int)math.round(request.Position.z) * 297121507)) & 0xFFFFFF) / 16777215f;
			bool flag = num2 <= num;
			WarLog.Info("BUILDING FIRE ROLL v0.0.24.1: kind=" + request.Kind.ToString() + " target=" + target.Index + ":" + target.Version + " chance=" + (num * 100f).ToString("0") + "% roll=" + (num2 * 100f).ToString("0") + "% result=" + (flag ? "ignite" : "no-fire") + ".");
			return flag;
		}

		private static float BaseBuildingFireChance(NativeImpactKind kind)
		{
			switch (kind)
			{
			case NativeImpactKind.DroneDebris:
			{
				float original = 0.16f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.DroneStrike:
			{
				float original = 0.45f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.BallisticDebris:
			{
				float original = 0.22f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.HypersonicDebris:
			{
				float original = 0.28f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.BallisticStrike:
			{
				float original = 0.82f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.HypersonicStrike:
			{
				float original = 0.94f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.AircraftCrash:
			{
				float original = 0.78f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.RocketStrike:
			{
				float original = 0.34f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.InterceptorStrike:
			{
				float original = 0.1f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			case NativeImpactKind.AircraftGunStrike:
			{
				float original = 0.08f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			default:
			{
				float original = 0.2f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(5, kind, original);
			}
			}
		}

		private static bool ShouldKillCitizen(Entity citizen, NativeImpactRequest request, float distance, float radius, float scale)
		{
			if (radius <= 0.01f)
			{
				return false;
			}
			float num = math.saturate(distance / radius);
			float num2 = PedestrianGuaranteedFatalFraction(request.Kind);
			if (num2 > 0f && num <= num2)
			{
				return true;
			}
			float num3 = math.saturate((1f - num) * scale);
			if (num <= 0.22f)
			{
				num3 = math.max(num3, 0.92f);
			}
			return (float)(uint)(((citizen.Index * 73856093) ^ ((int)request.Kind * 19349663) ^ ((int)math.round(request.Position.x) * 83492791) ^ (int)math.round(request.Position.z)) & 0xFFFFFF) / 16777215f <= num3;
		}

		private static float PedestrianGuaranteedFatalFraction(NativeImpactKind kind)
		{
			return kind switch
			{
				NativeImpactKind.HypersonicStrike => 0.32f, 
				NativeImpactKind.BallisticStrike => 0.3f, 
				NativeImpactKind.AircraftCrash => 0.26f, 
				NativeImpactKind.DroneStrike => 0.24f, 
				NativeImpactKind.RocketStrike => 0.2f, 
				NativeImpactKind.AircraftGunStrike => 0.08f, 
				NativeImpactKind.HypersonicDebris => 0.1f, 
				NativeImpactKind.BallisticDebris => 0.08f, 
				NativeImpactKind.DroneDebris => 0.06f, 
				NativeImpactKind.InterceptorStrike => 0.06f, 
				_ => 0f, 
			};
		}

		private static float VehicleRadius(NativeImpactKind kind)
		{
			switch (kind)
			{
			case NativeImpactKind.DroneDebris:
			{
				float original = 8f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.DroneStrike:
			{
				float original = 18f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.BallisticDebris:
			{
				float original = 12f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.HypersonicDebris:
			{
				float original = 15f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.BallisticStrike:
			{
				float original = 34f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.HypersonicStrike:
			{
				float original = 42f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.AircraftCrash:
			{
				float original = 30f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.RocketStrike:
			{
				float original = 13f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.InterceptorStrike:
			{
				float original = 10f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			case NativeImpactKind.AircraftGunStrike:
			{
				float original = 7f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			default:
			{
				float original = 12f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(0, kind, original);
			}
			}
		}

		private static float DirectVehicleFatalRadius(NativeImpactKind kind)
		{
			float original = math.max(5f, VehicleRadius(kind) * 0.42f);
			return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(1, kind, original);
		}

		private static float PedestrianRadius(NativeImpactKind kind)
		{
			switch (kind)
			{
			case NativeImpactKind.DroneDebris:
			{
				float original = 7f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.DroneStrike:
			{
				float original = 15f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.BallisticDebris:
			{
				float original = 10f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.HypersonicDebris:
			{
				float original = 12f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.BallisticStrike:
			{
				float original = 30f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.HypersonicStrike:
			{
				float original = 38f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.AircraftCrash:
			{
				float original = 24f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.RocketStrike:
			{
				float original = 10f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.InterceptorStrike:
			{
				float original = 8f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			case NativeImpactKind.AircraftGunStrike:
			{
				float original = 5f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			default:
			{
				float original = 10f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(2, kind, original);
			}
			}
		}

		private static float PedestrianFatalityScale(NativeImpactKind kind)
		{
			return kind switch
			{
				NativeImpactKind.BallisticStrike => 0.88f, 
				NativeImpactKind.HypersonicStrike => 0.94f, 
				NativeImpactKind.AircraftCrash => 0.78f, 
				NativeImpactKind.DroneStrike => 0.7f, 
				NativeImpactKind.RocketStrike => 0.62f, 
				NativeImpactKind.AircraftGunStrike => 0.28f, 
				_ => 0.55f, 
			};
		}

		private static float FireRadius(NativeImpactKind kind)
		{
			switch (kind)
			{
			case NativeImpactKind.DroneDebris:
			{
				float original = 22f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.DroneStrike:
			{
				float original = 40f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.BallisticDebris:
			{
				float original = 30f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.HypersonicDebris:
			{
				float original = 34f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.BallisticStrike:
			{
				float original = 60f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.HypersonicStrike:
			{
				float original = 70f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.AircraftCrash:
			{
				float original = 55f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.RocketStrike:
			{
				float original = 28f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.InterceptorStrike:
			{
				float original = 22f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			case NativeImpactKind.AircraftGunStrike:
			{
				float original = 12f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			default:
			{
				float original = 28f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(3, kind, original);
			}
			}
		}

		private static float FireIntensity(NativeImpactKind kind)
		{
			switch (kind)
			{
			case NativeImpactKind.DroneDebris:
			{
				float original = 12f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.DroneStrike:
			{
				float original = 20f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.BallisticDebris:
			{
				float original = 18f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.HypersonicDebris:
			{
				float original = 22f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.BallisticStrike:
			{
				float original = 32f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.HypersonicStrike:
			{
				float original = 38f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.AircraftCrash:
			{
				float original = 28f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.RocketStrike:
			{
				float original = 14f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.InterceptorStrike:
			{
				float original = 12f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			case NativeImpactKind.AircraftGunStrike:
			{
				float original = 6f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			default:
			{
				float original = 16f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Effect(4, kind, original);
			}
			}
		}

		[Preserve]
		public NativeImpactConsequencesSystem()
		{
		}
	}
}
