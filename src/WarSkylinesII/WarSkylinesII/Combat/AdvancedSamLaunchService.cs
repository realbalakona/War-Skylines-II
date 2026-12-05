using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Core;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Combat
{
	public static class AdvancedSamLaunchService
	{
		private static int s_nextRuntimeId = 1;

		public static Entity Launch(EntityManager em, Entity owner, int ownerRuntimeId, AdvancedSamOwnerKind ownerKind, string weaponId, Entity target, WarThreat threat, float3 launchPosition, float3 initialDirection)
		{
			if (!WeaponRegistry.TryGet(weaponId, out var profile) || profile == null)
			{
				return Entity.Null;
			}
			int runtimeId = s_nextRuntimeId++;
			float hitRadius = ((profile.DetonationRadius > 0f) ? profile.DetonationRadius : (ownerKind switch
			{
				AdvancedSamOwnerKind.Msam => 14f, 
				AdvancedSamOwnerKind.Thaad => 18f, 
				_ => 12f, 
			}));
			float3 intendedAimPoint = launchPosition + math.normalizesafe(initialDirection, new float3(0f, 0f, 1f)) * 1000f;
			if (target != Entity.Null && em.Exists(target) && em.HasComponent<ThreatPosition>(target))
			{
				intendedAimPoint = em.GetComponentData<ThreatPosition>(target).Value;
			}
			float3 accuracyAimOffset = WeaponAccuracyUtility.CreateMissileAimErrorOffset(launchPosition, intendedAimPoint, hitRadius, runtimeId);
			bool flag = weaponId == "thaad_abm" && threat.Class == ThreatClass.Hypersonic;
			float num = profile.ProjectileSpeed * (flag ? 0.85f : 1f);
			if (flag)
			{
				accuracyAimOffset *= 1.6f;
			}
			Entity entity = em.CreateEntity();
			em.AddComponent<WarAdvancedSamMissile>(entity);
			em.SetName(entity, "WSII " + profile.DisplayName + " #" + runtimeId);
			em.SetComponentData(entity, new WarAdvancedSamMissile
			{
				RuntimeId = runtimeId,
				OwnerRuntimeId = ownerRuntimeId,
				TargetRuntimeId = threat.RuntimeId,
				OwnerKind = ownerKind,
				WeaponProfileId = new FixedString64Bytes(weaponId),
				Owner = owner,
				Target = target,
				Position = launchPosition,
				PreviousPosition = launchPosition,
				Velocity = math.normalizesafe(initialDirection, new float3(0f, 1f, 0f)) * num,
				Speed = num,
				MaxTurnRateDegrees = ((profile.TurnRateDegreesPerSecond > 0f) ? profile.TurnRateDegreesPerSecond : (ownerKind switch
				{
					AdvancedSamOwnerKind.Msam => 280f, 
					AdvancedSamOwnerKind.Thaad => 420f, 
					_ => 220f, 
				})),
				HitRadius = hitRadius,
				AccuracyAimOffset = accuracyAimOffset,
				LifeRemaining = ownerKind switch
				{
					AdvancedSamOwnerKind.Msam => 20f, 
					AdvancedSamOwnerKind.Thaad => 24f, 
					_ => 16f, 
				},
				EngagementAge = 0f,
				PhaseTime = 0f,
				BoostDuration = ownerKind switch
				{
					AdvancedSamOwnerKind.Msam => 0.27f, 
					AdvancedSamOwnerKind.Thaad => 0.1f, 
					_ => 0.2f, 
				},
				Phase = AdvancedSamFlightPhase.Boost,
				GuidanceLost = 0,
				GuidanceLostSeconds = 0f,
				ChaffDistracted = 0,
				ChaffHoldRemaining = 0f,
				ChaffAimPoint = launchPosition
			});
			Entity entity2 = em.CreateEntity();
			em.AddComponent<WarSamLaunchVisualRequest>(entity2);
			em.SetComponentData(entity2, new WarSamLaunchVisualRequest
			{
				Position = launchPosition,
				Direction = initialDirection,
				OwnerRuntimeId = ownerRuntimeId
			});
			WarEventBus.Publish(em, new WarEvent
			{
				Type = WarEventType.WeaponFired,
				SubjectId = ownerRuntimeId,
				RelatedId = threat.RuntimeId,
				Position = launchPosition,
				Value = num,
				Wave = threat.WaveNumber
			});
			return entity;
		}
	}
}
