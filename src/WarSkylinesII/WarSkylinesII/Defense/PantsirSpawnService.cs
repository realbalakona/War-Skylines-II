using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public static class PantsirSpawnService
	{
		private static int s_nextRuntimeId = 1;

		public static Entity Spawn(EntityManager em, float3 position)
		{
			Entity entity = em.CreateEntity();
			int runtimeId = s_nextRuntimeId++;
			em.SetName(entity, "WSII Pantsir #" + runtimeId);
			em.AddComponent<WarPantsirInstallation>(entity);
			em.AddComponent<DefensePosition>(entity);
			em.SetComponentData(entity, new DefensePosition
			{
				Value = position
			});
			em.SetComponentData(entity, new WarPantsirInstallation
			{
				RuntimeId = runtimeId,
				State = AdvancedDefenseState.Idle,
				MissileAmmo = 12,
				MissileCapacity = 12,
				GunAmmo = 1400,
				GunCapacity = 1400,
				MissileRange = 6500f,
				GunRange = 2750f,
				MissileCooldownRemaining = 0f,
				GunCooldownRemaining = 0f,
				MissileCooldownSeconds = 1.8f,
				GunCooldownSeconds = 0.1f,
				MissilesFired = 0,
				GunBurstsFired = 0,
				ConfirmedHits = 0,
				Target = Entity.Null,
				TargetRuntimeId = 0
			});
			if (!DefenseLogisticsService.TryAttachPurchasedDefense(em, entity, "pantsir"))
			{
				em.DestroyEntity(entity);
				return Entity.Null;
			}
			WarLog.Info("PANTSIR SPAWNED v0.0.12: #" + runtimeId + " pos=" + Format(position) + " missiles=12 range=6500m guns=1400 rounds range=2750m dual-channel fire control active.");
			return entity;
		}

		private static string Format(float3 p)
		{
			return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
		}
	}
}
