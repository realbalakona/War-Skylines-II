using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public static class RadarSpawnService
	{
		private static int s_nextRuntimeId = 1;

		public static Entity Spawn(EntityManager entityManager, float3 position)
		{
			if (!DefenseRegistry.TryGet("early_warning_radar", out var profile) || profile == null)
			{
				WarLog.Error("RADAR SPAWN FAILED: early_warning_radar profile is not registered.");
				return Entity.Null;
			}
			Entity entity = entityManager.CreateEntity();
			entityManager.AddComponent<WarRadarInstallation>(entity);
			entityManager.AddComponent<DefensePosition>(entity);
			int runtimeId = s_nextRuntimeId++;
			entityManager.SetName(entity, "WSII Early Warning Radar #" + runtimeId);
			entityManager.SetComponentData(entity, new WarRadarInstallation
			{
				RuntimeId = runtimeId,
				State = RadarState.Online,
				DetectionRange = profile.RadarRange,
				TrackRange = profile.TrackRange,
				ClassificationRange = profile.ClassificationRange
			});
			entityManager.SetComponentData(entity, new DefensePosition
			{
				Value = position
			});
			if (!DefenseLogisticsService.TryAttachPurchasedDefense(entityManager, entity, "early_warning_radar"))
			{
				entityManager.DestroyEntity(entity);
				return Entity.Null;
			}
			WarLog.Info("RADAR SPAWNED: #" + runtimeId + " pos=" + Format(position) + " detect=" + profile.RadarRange.ToString("0") + "m track=" + profile.TrackRange.ToString("0") + "m classify=" + profile.ClassificationRange.ToString("0") + "m.");
			return entity;
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + ", " + value.y.ToString("0.0") + ", " + value.z.ToString("0.0") + ")";
		}
	}
}
