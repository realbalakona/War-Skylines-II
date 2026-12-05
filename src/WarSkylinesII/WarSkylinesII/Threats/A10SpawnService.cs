using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Threats
{
	public static class A10SpawnService
	{
		public static Entity Spawn(EntityManager entityManager, float3 start, float3 destination, float groundReferenceHeight)
		{
			float3 groundTarget = (start + destination) * 0.5f;
			groundTarget.y = groundReferenceHeight;
			return Spawn(entityManager, start, groundTarget, destination, groundReferenceHeight);
		}

		public static Entity Spawn(EntityManager entityManager, float3 start, float3 groundTarget, float3 destination, float groundReferenceHeight)
		{
			if (!ThreatRegistry.TryGet("a10", out var profile) || profile == null)
			{
				WarLog.Error("A10 SPAWN FAILED: profile 'a10' is not registered.");
				return Entity.Null;
			}
			if (TerrainHeightResolver.TrySample(start, out var height))
			{
				groundReferenceHeight = height;
				start.y = math.max(start.y, height + 360f);
			}
			else
			{
				start.y = math.max(start.y, groundReferenceHeight + 360f);
			}
			if (TerrainHeightResolver.TrySample(destination, out var height2))
			{
				destination.y = math.max(destination.y, height2 + 360f);
			}
			else
			{
				destination.y = math.max(destination.y, groundReferenceHeight + 360f);
			}
			if (TerrainHeightResolver.TrySample(groundTarget, out var height3))
			{
				groundTarget.y = height3 + 0.35f;
			}
			else
			{
				groundTarget.y = groundReferenceHeight + 0.35f;
			}
			float3 float5 = new float3(groundTarget.x, groundTarget.y + 205f, groundTarget.z);
			float3 float6 = float5 - start;
			float num = math.length(float6);
			float3 float7 = ((num > 0.01f) ? (float6 / num) : new float3(0f, 0f, 1f));
			float num2 = math.max(1f, profile.CruiseSpeed);
			int num3 = ThreatRuntimeIdAllocator.Next();
			Entity entity = entityManager.CreateEntity();
			entityManager.AddComponent<WarThreat>(entity);
			entityManager.AddComponent<ThreatPosition>(entity);
			entityManager.AddComponent<ThreatMotion>(entity);
			entityManager.AddComponent<A10Threat>(entity);
			entityManager.AddComponent<AircraftDefensiveState>(entity);
			entityManager.AddComponent<RadarContact>(entity);
			entityManager.AddComponent<ThreatGroundReference>(entity);
			entityManager.AddComponent<TerrainFlightNavigation>(entity);
			entityManager.SetName(entity, "WSII A-10 #" + num3);
			entityManager.SetComponentData(entity, new WarThreat
			{
				RuntimeId = num3,
				Kind = profile.Kind,
				Class = profile.Class,
				ProfileId = new FixedString64Bytes("a10"),
				State = ThreatFlightState.Ingress,
				RadarSignature = profile.RadarSignature,
				Durability = profile.Durability
			});
			entityManager.SetComponentData(entity, new A10Threat
			{
				BankDegrees = 0f,
				VerticalResponse = 1f,
				Phase = A10FlightPhase.Ingress,
				AttackPoint = float5,
				GroundTarget = groundTarget,
				EgressPoint = destination,
				DefensiveBreakPoint = float3.zero,
				RepositionPoint = float3.zero,
				PhaseClock = 0f,
				GunBurstsFired = 0,
				RocketsFired = 0,
				ReattackAttempts = 0,
				MaxReattackAttempts = (byte)((profile.MaxReattackPasses > 0) ? profile.MaxReattackPasses : 2),
				AttackPassesCompleted = 0,
				TargetsDestroyed = 0
			});
			entityManager.SetComponentData(entity, new AircraftDefensiveState
			{
				EvasionTimeRemaining = 0f,
				EvasionClock = 0f,
				FlareCooldownRemaining = 0f,
				ChaffCooldownRemaining = 0f,
				ThreatWarningCooldown = 0f,
				EvasionSign = 0f,
				PrimaryThreatPosition = float3.zero,
				NearestMissileDistance = float.MaxValue,
				FlareSalvosRemaining = (byte)((profile.FlareSalvos > 0) ? profile.FlareSalvos : 8),
				ChaffSalvosRemaining = (byte)((profile.ChaffSalvos > 0) ? profile.ChaffSalvos : 4),
				IncomingMissileCount = 0,
				BreakAttackRequested = 0
			});
			entityManager.SetComponentData(entity, new ThreatPosition
			{
				Value = start
			});
			entityManager.SetComponentData(entity, new ThreatGroundReference
			{
				Height = groundReferenceHeight
			});
			entityManager.SetComponentData(entity, new TerrainFlightNavigation
			{
				DesiredAltitude = start.y,
				MinimumAltitude = groundReferenceHeight + 100f,
				AvoidanceBias = float3.zero,
				NextSampleTime = Time.realtimeSinceStartup + (float)(num3 % 7) * 0.04f,
				Valid = 0
			});
			entityManager.SetComponentData(entity, new RadarContact
			{
				State = RadarContactState.Unknown,
				RadarRuntimeId = 0,
				Distance = 0f,
				TrackQuality = 0f,
				SecondsObserved = 0f
			});
			entityManager.SetComponentData(entity, new ThreatMotion
			{
				Velocity = float7 * num2,
				Destination = float5,
				Speed = num2,
				DistanceRemaining = num
			});
			RadarUiTrackRegistry.Register(entity);
			WarEventBus.Publish(entityManager, new WarEvent
			{
				Type = WarEventType.ThreatSpawned,
				SubjectId = num3,
				RelatedId = 2,
				Position = start,
				Value = num2,
				Wave = 0
			});
			WarLog.Info("A10 SPAWNED v0.0.15: #" + num3 + " start=" + Format(start) + " attackGround=" + Format(groundTarget) + " attackPoint=" + Format(float5) + " egress=" + Format(destination) + " speed=" + num2.ToString("0.0") + "m/s terrainMode=" + TerrainHeightResolver.Mode + ".");
			return entity;
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + ", " + value.y.ToString("0.0") + ", " + value.z.ToString("0.0") + ")";
		}
	}
}
