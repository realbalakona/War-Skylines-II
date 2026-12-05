using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Core;

namespace WarSkylinesII.Threats
{
	public static class MissileThreatLifecycle
	{
		public static void ArmInterceptedDebris(EntityManager entityManager, Entity target, int killerRuntimeId, float3 contact, string weaponName)
		{
			if (target == Entity.Null || !entityManager.Exists(target) || !entityManager.HasComponent<WarThreat>(target) || !entityManager.HasComponent<ThreatMotion>(target) || !entityManager.HasComponent<WarMissileThreat>(target))
			{
				return;
			}
			WarThreat componentData = entityManager.GetComponentData<WarThreat>(target);
			if (componentData.State == ThreatFlightState.Ingress)
			{
				ThreatMotion componentData2 = entityManager.GetComponentData<ThreatMotion>(target);
				quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(componentData2.Velocity, new float3(0f, -1f, 0f)), new float3(0f, 1f, 0f));
				componentData.State = ThreatFlightState.Terminal;
				componentData.Durability = 0f;
				componentData2.Velocity = componentData2.Velocity * 0.46f + new float3(0f, -38f, 0f);
				componentData2.Speed = math.length(componentData2.Velocity);
				entityManager.SetComponentData(target, componentData);
				entityManager.SetComponentData(target, componentData2);
				MissileDebrisState componentData3 = new MissileDebrisState
				{
					Rotation = rotation,
					AngularVelocityDegrees = new float3(105f + (float)(componentData.RuntimeId % 4) * 19f, ((componentData.RuntimeId & 1) == 0) ? 88f : (-88f), ((componentData.RuntimeId & 2) == 0) ? 240f : (-240f)),
					SecondsSinceHit = 0f,
					SecondsSinceImpact = 0f,
					KillerRuntimeId = killerRuntimeId,
					Impacted = 0
				};
				if (entityManager.HasComponent<MissileDebrisState>(target))
				{
					entityManager.SetComponentData(target, componentData3);
				}
				else
				{
					entityManager.AddComponentData(target, componentData3);
				}
				WarEventBus.Publish(entityManager, new WarEvent
				{
					Type = WarEventType.ThreatDestroyed,
					SubjectId = componentData.RuntimeId,
					RelatedId = killerRuntimeId,
					Position = contact,
					Value = 1f,
					Wave = componentData.WaveNumber
				});
				WarLog.Info("MISSILE THREAT INTERCEPTED: " + componentData.Class.ToString() + " #" + componentData.RuntimeId + " by " + weaponName + " #" + killerRuntimeId + " contact=(" + contact.x.ToString("0.0") + "," + contact.y.ToString("0.0") + "," + contact.z.ToString("0.0") + "). Physical debris fall begins.");
			}
		}
	}
}
