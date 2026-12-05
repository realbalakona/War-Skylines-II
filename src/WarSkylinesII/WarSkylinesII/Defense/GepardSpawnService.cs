using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Combat;

namespace WarSkylinesII.Defense
{
	public static class GepardSpawnService
	{
		private static int s_nextRuntimeId = 1;

		public static Entity Spawn(EntityManager entityManager, float3 position)
		{
			if (!DefenseRegistry.TryGet("gepard", out var profile) || profile == null)
			{
				WarLog.Error("GEPARD SPAWN FAILED: defense profile 'gepard' is not registered.");
				return Entity.Null;
			}
			if (!WeaponRegistry.TryGet("gepard_35mm", out var profile2) || profile2 == null)
			{
				WarLog.Error("GEPARD SPAWN FAILED: weapon profile 'gepard_35mm' is not registered.");
				return Entity.Null;
			}
			Entity entity = entityManager.CreateEntity();
			entityManager.AddComponent<WarGepardInstallation>(entity);
			entityManager.AddComponent<DefensePosition>(entity);
			int runtimeId = s_nextRuntimeId++;
			entityManager.SetName(entity, "WSII Gepard #" + runtimeId);
			entityManager.SetComponentData(entity, new DefensePosition
			{
				Value = position
			});
			entityManager.SetComponentData(entity, new WarGepardInstallation
			{
				RuntimeId = runtimeId,
				State = DefenseCombatState.Idle,
				Ammo = profile2.Magazine,
				MagazineCapacity = profile2.Magazine,
				EngagementRange = profile2.Range,
				ProjectileSpeed = profile2.ProjectileSpeed,
				BurstCooldown = 0.18f,
				CooldownRemaining = 0f,
				Target = Entity.Null,
				TargetRuntimeId = 0,
				BurstsFired = 0,
				ConfirmedHits = 0
			});
			if (!DefenseLogisticsService.TryAttachPurchasedDefense(entityManager, entity, "gepard"))
			{
				entityManager.DestroyEntity(entity);
				return Entity.Null;
			}
			WarLog.Info("GEPARD SPAWNED: #" + runtimeId + " pos=" + Format(position) + " range=" + profile2.Range.ToString("0") + "m projectile=" + profile2.ProjectileSpeed.ToString("0") + "m/s ammo=" + profile2.Magazine + ".");
			return entity;
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + ", " + value.y.ToString("0.0") + ", " + value.z.ToString("0.0") + ")";
		}
	}
}
