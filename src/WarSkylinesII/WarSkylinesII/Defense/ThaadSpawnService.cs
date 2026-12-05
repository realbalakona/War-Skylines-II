using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public static class ThaadSpawnService
	{
		private static int s_nextRuntimeId = 1;

		public static Entity Spawn(EntityManager em, float3 position)
		{
			Entity entity = em.CreateEntity();
			int runtimeId = s_nextRuntimeId++;
			em.SetName(entity, "WSII THAAD #" + runtimeId);
			em.AddComponent<WarThaadInstallation>(entity);
			em.AddComponent<DefensePosition>(entity);
			em.SetComponentData(entity, new DefensePosition
			{
				Value = position
			});
			em.SetComponentData(entity, new WarThaadInstallation
			{
				RuntimeId = runtimeId,
				State = AdvancedDefenseState.Idle,
				MissileAmmo = 8,
				MissileCapacity = 8,
				EngagementRange = 18000f,
				CooldownRemaining = 0f,
				CooldownSeconds = 4f,
				MissilesFired = 0,
				ConfirmedHits = 0,
				Target = Entity.Null,
				TargetRuntimeId = 0
			});
			if (!DefenseLogisticsService.TryAttachPurchasedDefense(em, entity, "thaad"))
			{
				em.DestroyEntity(entity);
				return Entity.Null;
			}
			WarLog.Info("THAAD SPAWNED v0.0.12: #" + runtimeId + " pos=" + Format(position) + " missiles=8 range=18000m priority=Hypersonic>>Ballistic. Fire control active.");
			return entity;
		}

		private static string Format(float3 p)
		{
			return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
		}
	}
}
