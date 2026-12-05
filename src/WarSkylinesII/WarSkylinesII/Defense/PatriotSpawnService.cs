using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public static class PatriotSpawnService
	{
		private static int s_nextRuntimeId = 1;

		public static Entity Spawn(EntityManager entityManager, float3 position)
		{
			Entity entity = entityManager.CreateEntity();
			int runtimeId = s_nextRuntimeId++;
			entityManager.SetName(entity, "WSII Patriot #" + runtimeId);
			entityManager.AddComponent<WarPatriotInstallation>(entity);
			entityManager.AddComponent<DefensePosition>(entity);
			entityManager.SetComponentData(entity, new DefensePosition
			{
				Value = position
			});
			entityManager.SetComponentData(entity, new WarPatriotInstallation
			{
				RuntimeId = runtimeId,
				State = PatriotState.Idle,
				Ammo = 12,
				MagazineCapacity = 12,
				EngagementRange = 12000f,
				MinimumRange = 250f,
				MissileSpeed = 900f,
				CooldownRemaining = 0f,
				CooldownSeconds = 0.35f,
				Target = Entity.Null,
				TargetRuntimeId = 0,
				MissilesFired = 0,
				ConfirmedHits = 0
			});
			if (!DefenseLogisticsService.TryAttachPurchasedDefense(entityManager, entity, "patriot"))
			{
				entityManager.DestroyEntity(entity);
				return Entity.Null;
			}
			WarLog.Info("PATRIOT SPAWNED: #" + runtimeId + " pos=" + Format(position) + " range=12000m missile=900m/s ammo=12.");
			return entity;
		}

		private static string Format(float3 p)
		{
			return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
		}
	}
}
