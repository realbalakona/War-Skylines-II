using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class AircraftCountermeasureSystem : SystemBase
	{
		private EntityQuery _aircraft;

		private EntityQuery _patriotMissiles;

		private EntityQuery _advancedMissiles;

		private EntityQuery _chaffClouds;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_aircraft = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>(), ComponentType.ReadWrite<AircraftDefensiveState>());
			_patriotMissiles = GetEntityQuery(ComponentType.ReadOnly<WarPatriotMissile>());
			_advancedMissiles = GetEntityQuery(ComponentType.ReadOnly<WarAdvancedSamMissile>());
			_chaffClouds = GetEntityQuery(ComponentType.ReadWrite<WarChaffCloud>());
			WarLog.Info("AIRCRAFT COUNTERMEASURE SYSTEM READY v0.1.1.10: seeker-aware defensive break/throttle + staged countermeasures enabled. A-10 carries 8 flare and 4 chaff salvos; chaff is reserved for radar seekers, flares for IR/unknown close threats, command-guided weapons force maneuver-only defense.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float num = World.Time.DeltaTime;
			if (num <= 0f)
			{
				return;
			}
			if (num > 0.1f)
			{
				num = 0.1f;
			}
			UpdateChaffClouds(num);
			if (_aircraft.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _aircraft.ToEntityArray(Allocator.Temp);
			using NativeArray<Entity> nativeArray2 = _patriotMissiles.ToEntityArray(Allocator.Temp);
			using NativeArray<Entity> nativeArray3 = _advancedMissiles.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
				if (componentData.Class != ThreatClass.Aircraft || componentData.State != ThreatFlightState.Ingress || EntityManager.HasComponent<A10CrashState>(entity))
				{
					continue;
				}
				AircraftDefensiveState componentData2 = EntityManager.GetComponentData<AircraftDefensiveState>(entity);
				ThreatPosition componentData3 = EntityManager.GetComponentData<ThreatPosition>(entity);
				ThreatMotion componentData4 = EntityManager.GetComponentData<ThreatMotion>(entity);
				int num2 = 0;
				int num3 = 0;
				int num4 = 0;
				int num5 = 0;
				int num6 = 0;
				float num7 = float.MaxValue;
				float num8 = float.MaxValue;
				float num9 = float.MaxValue;
				float num10 = float.MaxValue;
				float3 primaryThreatPosition = float3.zero;
				for (int j = 0; j < nativeArray2.Length; j++)
				{
					Entity entity2 = nativeArray2[j];
					if (!EntityManager.Exists(entity2))
					{
						continue;
					}
					WarPatriotMissile componentData5 = EntityManager.GetComponentData<WarPatriotMissile>(entity2);
					if (!(componentData5.Target != entity) && componentData5.GuidanceLost == 0)
					{
						num2++;
						num3++;
						float num11 = math.distance(componentData5.Position, componentData3.Value);
						num8 = math.min(num8, num11);
						if (num11 < num7)
						{
							num7 = num11;
							primaryThreatPosition = componentData5.Position;
						}
					}
				}
				for (int k = 0; k < nativeArray3.Length; k++)
				{
					Entity entity3 = nativeArray3[k];
					if (!EntityManager.Exists(entity3))
					{
						continue;
					}
					WarAdvancedSamMissile componentData6 = EntityManager.GetComponentData<WarAdvancedSamMissile>(entity3);
					if (componentData6.Target != entity || componentData6.GuidanceLost != 0)
					{
						continue;
					}
					num2++;
					float num12 = math.distance(componentData6.Position, componentData3.Value);
					if (num12 < num7)
					{
						num7 = num12;
						primaryThreatPosition = componentData6.Position;
					}
					if (WeaponRegistry.TryGet(componentData6.WeaponProfileId.ToString(), out var profile) && profile != null)
					{
						if (profile.Seeker == SeekerKind.Radar || profile.Seeker == SeekerKind.HitToKillRadar)
						{
							num3++;
							num8 = math.min(num8, num12);
						}
						else if (profile.Seeker == SeekerKind.Infrared)
						{
							num4++;
							num9 = math.min(num9, num12);
						}
						else if (profile.Seeker == SeekerKind.CommandGuided || profile.Seeker == SeekerKind.None)
						{
							num5++;
						}
						else
						{
							num6++;
							num10 = math.min(num10, num12);
						}
					}
					else
					{
						num6++;
						num10 = math.min(num10, num12);
					}
				}
				componentData2.IncomingMissileCount = (byte)math.min(255, num2);
				componentData2.NearestMissileDistance = num7;
				if (num2 > 0)
				{
					componentData2.PrimaryThreatPosition = primaryThreatPosition;
				}
				componentData2.FlareCooldownRemaining = math.max(0f, componentData2.FlareCooldownRemaining - num);
				componentData2.ChaffCooldownRemaining = math.max(0f, componentData2.ChaffCooldownRemaining - num);
				componentData2.ThreatWarningCooldown = math.max(0f, componentData2.ThreatWarningCooldown - num);
				componentData2.EvasionTimeRemaining = math.max(0f, componentData2.EvasionTimeRemaining - num);
				componentData2.EvasionClock += num;
				if (num2 > 0)
				{
					if (componentData2.EvasionSign == 0f)
					{
						componentData2.EvasionSign = (((componentData.RuntimeId & 1) == 0) ? 1f : (-1f));
					}
					float y;
					if (num7 < 1600f)
					{
						y = 7.2f;
					}
					else
					{
						y = ((num7 < 3200f) ? 5.8f : 4.4f);
					}
					componentData2.EvasionTimeRemaining = math.max(componentData2.EvasionTimeRemaining, y);
					componentData2.BreakAttackRequested = 1;
					if (componentData2.ThreatWarningCooldown <= 0f)
					{
						componentData2.ThreatWarningCooldown = 1.45f;
						WarLog.Info("AIRCRAFT MISSILE WARNING v0.1.1.10: #" + componentData.RuntimeId + " incoming=" + num2 + " radar=" + num3 + " ir=" + num4 + " command=" + num5 + " unknown=" + num6 + " nearest=" + ((num7 == float.MaxValue) ? (-1f) : num7).ToString("0") + "m. Hard break / defensive throttle active.");
					}
					bool num13 = num4 > 0 || (num6 > 0 && num10 < 1400f);
					float num14 = ((num4 > 0) ? num9 : num10);
					if (num13 && componentData2.FlareSalvosRemaining > 0 && componentData2.FlareCooldownRemaining <= 0f && num14 < 3000f)
					{
						componentData2.FlareCooldownRemaining = ((num14 < 1200f) ? 0.72f : 1.1f);
						componentData2.FlareSalvosRemaining--;
						Entity entity4 = EntityManager.CreateEntity();
						EntityManager.AddComponent<WarFlareSalvoRequest>(entity4);
						EntityManager.SetComponentData(entity4, new WarFlareSalvoRequest
						{
							OwnerRuntimeId = componentData.RuntimeId,
							Position = componentData3.Value,
							AircraftVelocity = componentData4.Velocity,
							EvasionSign = componentData2.EvasionSign,
							FlareCount = (byte)((num14 < 1200f) ? 10u : 7u)
						});
						WarLog.Info("AIRCRAFT FLARES v0.1.1.10: #" + componentData.RuntimeId + " seeker=" + ((num4 > 0) ? "IR" : "unknown-close") + " distance=" + num14.ToString("0") + "m remaining=" + componentData2.FlareSalvosRemaining + ".");
					}
					bool flag = num3 > 0 && num8 < 2400f;
					bool flag2 = num3 > 0 && num8 < 4300f && (num3 >= 2 || componentData2.ChaffSalvosRemaining > 2);
					if ((flag | flag2) && componentData2.ChaffSalvosRemaining > 0 && componentData2.ChaffCooldownRemaining <= 0f)
					{
						componentData2.ChaffCooldownRemaining = (flag ? 1.05f : 1.45f);
						componentData2.ChaffSalvosRemaining--;
						SpawnChaffCloud(entity, componentData.RuntimeId, componentData3.Value, componentData4.Velocity, componentData2.EvasionSign);
						WarLog.Info("AIRCRAFT CHAFF v0.1.1.10: #" + componentData.RuntimeId + " radarThreats=" + num3 + " nearestRadar=" + num8.ToString("0") + "m phase=" + (flag ? "terminal" : "early") + " remaining=" + componentData2.ChaffSalvosRemaining + ".");
					}
				}
				else if (componentData2.EvasionTimeRemaining <= 0f)
				{
					componentData2.BreakAttackRequested = 0;
					componentData2.EvasionSign = 0f;
				}
				EntityManager.SetComponentData(entity, componentData2);
			}
		}

		private void SpawnChaffCloud(Entity owner, int ownerRuntimeId, float3 aircraftPosition, float3 aircraftVelocity, float evasionSign)
		{
			float3 float5 = math.normalizesafe(aircraftVelocity, new float3(0f, 0f, 1f));
			float3 y = math.normalizesafe(new float3(float5.x, 0f, float5.z), new float3(0f, 0f, 1f));
			float3 float6 = math.normalizesafe(math.cross(new float3(0f, 1f, 0f), y), new float3(1f, 0f, 0f));
			float num = ((evasionSign == 0f) ? 1f : evasionSign);
			float3 position = aircraftPosition - float5 * 26f + float6 * num * 7f + new float3(0f, -2.5f, 0f);
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarChaffCloud>(entity);
			EntityManager.SetName(entity, "WSII Chaff Cloud #" + ownerRuntimeId);
			EntityManager.SetComponentData(entity, new WarChaffCloud
			{
				OwnerRuntimeId = ownerRuntimeId,
				Owner = owner,
				Position = position,
				Velocity = aircraftVelocity * 0.16f - float5 * 48f + float6 * num * 15f + new float3(0f, -5f, 0f),
				LifeRemaining = 4.6f,
				Strength = 1f,
				Radius = 285f
			});
			Entity entity2 = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarChaffSalvoRequest>(entity2);
			EntityManager.SetComponentData(entity2, new WarChaffSalvoRequest
			{
				OwnerRuntimeId = ownerRuntimeId,
				Position = position,
				AircraftVelocity = aircraftVelocity,
				EvasionSign = num,
				StrandCount = 22
			});
		}

		private void UpdateChaffClouds(float dt)
		{
			if (_chaffClouds.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _chaffClouds.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					WarChaffCloud componentData = EntityManager.GetComponentData<WarChaffCloud>(entity);
					componentData.LifeRemaining -= dt;
					if (componentData.LifeRemaining <= 0f)
					{
						EntityManager.DestroyEntity(entity);
						continue;
					}
					componentData.Velocity.y -= 6.5f * dt;
					componentData.Velocity *= math.max(0.9f, 1f - 0.19f * dt);
					componentData.Position += componentData.Velocity * dt;
					componentData.Strength = math.saturate(componentData.LifeRemaining / 4.6f);
					componentData.Radius = math.lerp(170f, 315f, 1f - componentData.Strength);
					EntityManager.SetComponentData(entity, componentData);
				}
			}
		}

		[Preserve]
		public AircraftCountermeasureSystem()
		{
		}
	}
}
