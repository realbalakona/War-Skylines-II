using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Threats
{
	public static class ShahedSpawnService
	{
		public static Entity Spawn(EntityManager entityManager, float3 start, float3 destination)
		{
			return Spawn(entityManager, start, destination, ShahedVariant.Shahed136, math.min(start.y, destination.y) - 180f);
		}

		public static Entity Spawn(EntityManager entityManager, float3 start, float3 destination, ShahedVariant variant)
		{
			return Spawn(entityManager, start, destination, variant, math.min(start.y, destination.y) - 180f);
		}

		public static Entity Spawn(EntityManager entityManager, float3 start, float3 destination, ShahedVariant variant, float groundReferenceHeight)
		{
			string text = ((variant == ShahedVariant.Shahed238) ? "shahed238" : "shahed136");
			if (!ThreatRegistry.TryGet(text, out var profile) || profile == null)
			{
				WarLog.Error("SHAHED SPAWN FAILED: profile '" + text + "' is not registered.");
				return Entity.Null;
			}
			if (TerrainHeightResolver.TrySample(start, out var height))
			{
				groundReferenceHeight = height;
				start.y = math.max(start.y, height + 220f);
			}
			else
			{
				start.y = math.max(start.y, groundReferenceHeight + 220f);
			}
			float3 float5 = destination - start;
			float num = math.length(float5);
			float3 float6 = ((num > 0.01f) ? (float5 / num) : new float3(0f, 0f, 1f));
			float num2 = math.max(1f, profile.CruiseSpeed);
			Entity entity = entityManager.CreateEntity();
			entityManager.AddComponent<WarThreat>(entity);
			entityManager.AddComponent<ThreatPosition>(entity);
			entityManager.AddComponent<ThreatMotion>(entity);
			entityManager.AddComponent<ShahedThreat>(entity);
			entityManager.AddComponent<RadarContact>(entity);
			entityManager.AddComponent<ThreatGroundReference>(entity);
			entityManager.AddComponent<TerrainFlightNavigation>(entity);
			int num3 = ThreatRuntimeIdAllocator.Next();
			entityManager.SetName(entity, "WSII " + profile.DisplayName + " #" + num3);
			entityManager.SetComponentData(entity, new WarThreat
			{
				RuntimeId = num3,
				Kind = profile.Kind,
				Class = profile.Class,
				ProfileId = new FixedString64Bytes(text),
				State = ThreatFlightState.Ingress,
				RadarSignature = profile.RadarSignature,
				Durability = profile.Durability
			});
			entityManager.SetComponentData(entity, new ShahedThreat
			{
				Variant = variant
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
				MinimumAltitude = groundReferenceHeight + 60f,
				AvoidanceBias = float3.zero,
				NextSampleTime = 0f,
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
				Velocity = float6 * num2,
				Destination = destination,
				Speed = num2,
				DistanceRemaining = num
			});
			RadarUiTrackRegistry.Register(entity);
			WarEventBus.Publish(entityManager, new WarEvent
			{
				Type = WarEventType.ThreatSpawned,
				SubjectId = num3,
				RelatedId = (int)variant,
				Position = start,
				Value = num2,
				Wave = 0
			});
			WarLog.Info("SHAHED SPAWNED: #" + num3 + " variant=" + profile.DisplayName + " start=" + Format(start) + " target=" + Format(destination) + " speed=" + num2.ToString("0.0") + "m/s groundRef=" + groundReferenceHeight.ToString("0.0") + "m.");
			return entity;
		}

		public static string GetDisplayName(ShahedVariant variant)
		{
			if (variant != ShahedVariant.Shahed238)
			{
				return "Shahed-136";
			}
			return "Shahed-238";
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + ", " + value.y.ToString("0.0") + ", " + value.z.ToString("0.0") + ")";
		}
	}
}
