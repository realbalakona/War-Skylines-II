using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Threats
{
	public static class MissileThreatSpawnService
	{
		public static Entity SpawnGlideBomb(EntityManager em, float3 start, float3 target, float accuracyHitRadius = 22f)
		{
			return Spawn(em, "glide_bomb", MissileThreatVariant.GlideBomb, start, target, accuracyHitRadius);
		}

		public static Entity SpawnCruise(EntityManager em, float3 start, float3 target, float accuracyHitRadius = 18f)
		{
			return Spawn(em, "cruise_missile", MissileThreatVariant.Cruise, start, target, accuracyHitRadius);
		}

		public static Entity SpawnBallistic(EntityManager entityManager, float3 start, float3 impactPoint, float accuracyHitRadius = 80f)
		{
			return Spawn(entityManager, "ballistic_missile", MissileThreatVariant.Ballistic, start, impactPoint, accuracyHitRadius);
		}

		public static Entity SpawnHypersonic(EntityManager entityManager, float3 start, float3 impactPoint, float accuracyHitRadius = 80f)
		{
			return Spawn(entityManager, "hypersonic_missile", MissileThreatVariant.Hypersonic, start, impactPoint, accuracyHitRadius);
		}

		public static bool Retarget(EntityManager entityManager, Entity entity, float3 impactPoint, float accuracyHitRadius = 80f)
		{
			if (entity == Entity.Null || !entityManager.Exists(entity) || !entityManager.HasComponent<WarMissileThreat>(entity) || !entityManager.HasComponent<WarThreat>(entity) || !entityManager.HasComponent<ThreatMotion>(entity))
			{
				return false;
			}
			WarMissileThreat missile = entityManager.GetComponentData<WarMissileThreat>(entity);
			WarThreat componentData = entityManager.GetComponentData<WarThreat>(entity);
			ThreatMotion componentData2 = entityManager.GetComponentData<ThreatMotion>(entity);
			ThreatPosition componentData3 = (entityManager.HasComponent<ThreatPosition>(entity) ? entityManager.GetComponentData<ThreatPosition>(entity) : new ThreatPosition
			{
				Value = missile.Start
			});
			if (!ThreatRegistry.TryGet(componentData.ProfileId.ToString(), out var profile) || profile == null)
			{
				return false;
			}
			ConfigureMissile(ref missile, missile.Variant, profile.CruiseSpeed, componentData3.Value, impactPoint, componentData.RuntimeId, accuracyHitRadius);
			float3 float5 = InitialVelocity(missile);
			componentData2.Destination = missile.ImpactPoint;
			componentData2.Velocity = float5;
			componentData2.Speed = math.length(float5);
			componentData2.DistanceRemaining = missile.ApproximatePathLength;
			entityManager.SetComponentData(entity, missile);
			entityManager.SetComponentData(entity, componentData2);
			if (entityManager.HasComponent<ThreatPosition>(entity))
			{
				entityManager.SetComponentData(entity, componentData3);
			}
			WarLog.Info(((missile.Variant == MissileThreatVariant.Hypersonic) ? "HYPERSONIC" : ((missile.Variant == MissileThreatVariant.Cruise) ? "CRUISE" : ((missile.Variant == MissileThreatVariant.GlideBomb) ? "GLIDE BOMB" : "BALLISTIC"))) + " MISSILE RETARGETED v0.0.20.0: #" + componentData.RuntimeId + " impact=" + Format(missile.ImpactPoint) + ".");
			return true;
		}

		private static Entity Spawn(EntityManager entityManager, string profileId, MissileThreatVariant variant, float3 start, float3 impactPoint, float accuracyHitRadius)
		{
			if (!ThreatRegistry.TryGet(profileId, out var profile) || profile == null)
			{
				WarLog.Error("MISSILE THREAT SPAWN FAILED: profile '" + profileId + "' is not registered.");
				return Entity.Null;
			}
			float num = variant switch
			{
				MissileThreatVariant.Hypersonic => 900f, 
				MissileThreatVariant.GlideBomb => 1800f, 
				_ => 850f, 
			};
			float height;
			if (variant == MissileThreatVariant.Cruise)
			{
				if (VisibleSurfaceResolver.TrySample(start, out height, out var _))
				{
					start.y = height + 50f;
				}
			}
			else if (TerrainHeightResolver.TrySample(start, out height))
			{
				start.y = math.max(start.y, height + num);
			}
			int num2 = ThreatRuntimeIdAllocator.Next();
			WarMissileThreat missile = new WarMissileThreat
			{
				Variant = variant,
				Start = start,
				Progress = 0f
			};
			ConfigureMissile(ref missile, variant, profile.CruiseSpeed, start, impactPoint, num2, accuracyHitRadius);
			float3 float5 = InitialVelocity(missile);
			Entity entity = entityManager.CreateEntity();
			entityManager.AddComponent<WarThreat>(entity);
			entityManager.AddComponent<ThreatPosition>(entity);
			entityManager.AddComponent<ThreatMotion>(entity);
			entityManager.AddComponent<WarMissileThreat>(entity);
			entityManager.AddComponent<RadarContact>(entity);
			entityManager.SetName(entity, "WSII " + profile.DisplayName + " #" + num2);
			entityManager.SetComponentData(entity, new WarThreat
			{
				RuntimeId = num2,
				Kind = profile.Kind,
				Class = profile.Class,
				ProfileId = new FixedString64Bytes(profileId),
				State = ThreatFlightState.Ingress,
				RadarSignature = profile.RadarSignature,
				Durability = profile.Durability
			});
			entityManager.SetComponentData(entity, new ThreatPosition
			{
				Value = start
			});
			entityManager.SetComponentData(entity, new ThreatMotion
			{
				Velocity = float5,
				Destination = missile.ImpactPoint,
				Speed = math.length(float5),
				DistanceRemaining = missile.ApproximatePathLength
			});
			entityManager.SetComponentData(entity, missile);
			entityManager.SetComponentData(entity, new RadarContact
			{
				State = RadarContactState.Unknown,
				RadarRuntimeId = 0,
				Distance = 0f,
				TrackQuality = 0f,
				SecondsObserved = 0f
			});
			RadarUiTrackRegistry.Register(entity);
			WarEventBus.Publish(entityManager, new WarEvent
			{
				Type = WarEventType.ThreatSpawned,
				SubjectId = num2,
				RelatedId = (int)profile.Kind,
				Position = start,
				Value = profile.CruiseSpeed,
				Wave = 0
			});
			WarLog.Info(((variant == MissileThreatVariant.Hypersonic) ? "HYPERSONIC" : ((missile.Variant == MissileThreatVariant.Cruise) ? "CRUISE" : ((missile.Variant == MissileThreatVariant.GlideBomb) ? "GLIDE BOMB" : "BALLISTIC"))) + " MISSILE SPAWNED v0.0.12: #" + num2 + " start=" + Format(start) + " impact=" + Format(missile.ImpactPoint) + " speedProfile=" + profile.CruiseSpeed.ToString("0") + "m/s duration=" + missile.Duration.ToString("0.0") + "s class=" + profile.Class.ToString() + ".");
			return entity;
		}

		private static void ConfigureMissile(ref WarMissileThreat missile, MissileThreatVariant variant, float cruiseSpeed, float3 start, float3 impactPoint, int runtimeId, float accuracyHitRadius)
		{
			impactPoint = WeaponAccuracyUtility.ApplyGroundImpactTrajectoryError(impactPoint, variant switch
			{
				MissileThreatVariant.GlideBomb => math.min(22f, accuracyHitRadius), 
				MissileThreatVariant.Cruise => math.min(18f, accuracyHitRadius), 
				_ => accuracyHitRadius, 
			}, runtimeId);
			float height;
			if (variant == MissileThreatVariant.Cruise || variant == MissileThreatVariant.GlideBomb)
			{
				if (VisibleSurfaceResolver.TrySample(impactPoint, out height, out var _))
				{
					impactPoint.y = height + 0.35f;
				}
				float num = math.distance(start, impactPoint);
				missile.Start = start;
				missile.Control = (start + impactPoint) * 0.5f;
				missile.ImpactPoint = impactPoint;
				missile.Progress = 0f;
				missile.CruiseSpeed = math.max(1f, cruiseSpeed);
				missile.Duration = num / missile.CruiseSpeed;
				missile.ApproximatePathLength = num;
				missile.DistanceTravelled = 0f;
				missile.TerminalApproach = 0;
				return;
			}
			if (TerrainHeightResolver.TrySample(impactPoint, out height))
			{
				impactPoint.y = height + 0.35f;
			}
			float3 float5;
			if (variant == MissileThreatVariant.Ballistic)
			{
				float5 = (start + impactPoint) * 0.5f;
				float5.y = math.max(start.y, impactPoint.y) + 1550f;
			}
			else
			{
				float5 = math.lerp(start, impactPoint, 0.58f);
				float5.y = math.max(impactPoint.y + 520f, start.y - 180f);
			}
			float num2 = ApproximateQuadraticLength(start, float5, impactPoint);
			missile.Start = start;
			missile.Control = float5;
			missile.ImpactPoint = impactPoint;
			missile.Progress = 0f;
			missile.Duration = math.max(1.2f, num2 / math.max(1f, cruiseSpeed));
			missile.ApproximatePathLength = num2;
		}

		private static float3 InitialVelocity(WarMissileThreat missile)
		{
			if (missile.Variant == MissileThreatVariant.GlideBomb)
			{
				return math.normalizesafe(missile.ImpactPoint - missile.Start, new float3(0f, -1f, 0f)) * missile.CruiseSpeed;
			}
			if (missile.Variant != MissileThreatVariant.Cruise)
			{
				return QuadraticDerivative(missile.Start, missile.Control, missile.ImpactPoint, 0f) / math.max(0.05f, missile.Duration);
			}
			float3 x = missile.ImpactPoint - missile.Start;
			x.y = 0f;
			return math.normalizesafe(x, new float3(0f, 0f, 1f)) * missile.CruiseSpeed;
		}

		internal static float3 Quadratic(float3 a, float3 b, float3 c, float t)
		{
			float num = 1f - t;
			return num * num * a + 2f * num * t * b + t * t * c;
		}

		internal static float3 QuadraticDerivative(float3 a, float3 b, float3 c, float t)
		{
			return 2f * (1f - t) * (b - a) + 2f * t * (c - b);
		}

		private static float ApproximateQuadraticLength(float3 a, float3 b, float3 c)
		{
			float num = 0f;
			float3 x = a;
			for (int i = 1; i <= 24; i++)
			{
				float t = (float)i / 24f;
				float3 float5 = Quadratic(a, b, c, t);
				num += math.distance(x, float5);
				x = float5;
			}
			return num;
		}

		private static string Format(float3 p)
		{
			return "(" + p.x.ToString("0.0") + "," + p.y.ToString("0.0") + "," + p.z.ToString("0.0") + ")";
		}
	}
}
