using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class GunProjectileSystem : SystemBase
	{
		private EntityQuery _projectiles;

		private int _expiredPackets;

		private float _nextExpiryReport;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_projectiles = GetEntityQuery(ComponentType.ReadWrite<WarGunProjectile>());
			RequireForUpdate(_projectiles);
			WarLog.Info("GUN PROJECTILE SYSTEM READY v0.1.1.40: physical packets + impact flash requests; Gepard/Pantsir/C-RAM physical gun packets support aircraft, drones and terminal missile defense.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (_expiredPackets > 0 && realtimeSinceStartup >= _nextExpiryReport)
			{
				WarLog.Info("GUN PROJECTILE SUMMARY: " + _expiredPackets + " packets expired or reached range without contact.");
				_expiredPackets = 0;
				_nextExpiryReport = realtimeSinceStartup + 10f;
			}
			if (_projectiles.IsEmptyIgnoreFilter)
			{
				return;
			}
			float num = World.Time.DeltaTime;
			if (num <= 0f)
			{
				return;
			}
			if (num > 0.1f)
			{
				num = 0.1f;
			}
			using NativeArray<Entity> nativeArray = _projectiles.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarGunProjectile componentData = EntityManager.GetComponentData<WarGunProjectile>(entity);
				float3 position = componentData.Position;
				float num2 = math.length(componentData.Velocity) * num;
				float num3 = ((componentData.MaxTravelDistance > 0f) ? math.max(0f, componentData.MaxTravelDistance - componentData.DistanceTravelled) : float.MaxValue);
				bool flag = componentData.MaxTravelDistance > 0f && num2 >= num3;
				float num4 = (flag ? num3 : num2);
				float3 float5 = math.normalizesafe(componentData.Velocity, new float3(0f, 0f, 1f));
				float3 float6 = position + float5 * num4;
				componentData.PreviousPosition = position;
				componentData.Position = float6;
				componentData.DistanceTravelled += num4;
				componentData.LifeRemaining -= num;
				bool flag2 = false;
				if (componentData.Target != Entity.Null && EntityManager.Exists(componentData.Target) && EntityManager.HasComponent<WarThreat>(componentData.Target) && EntityManager.HasComponent<ThreatPosition>(componentData.Target))
				{
					WarThreat componentData2 = EntityManager.GetComponentData<WarThreat>(componentData.Target);
					ThreatPosition componentData3 = EntityManager.GetComponentData<ThreatPosition>(componentData.Target);
					if (componentData2.State == ThreatFlightState.Ingress && DistancePointToSegment(componentData3.Value, position, float6) <= componentData.HitRadius)
					{
						flag2 = true;
						ResolveHit(entity, componentData, componentData2, componentData3.Value);
					}
				}
				if (flag2)
				{
					continue;
				}
				if (flag)
				{
					if (componentData.AirburstMode != 0)
					{
						EmitAirburst(componentData, float6, targetContact: false);
					}
					_expiredPackets++;
					EntityManager.DestroyEntity(entity);
				}
				else if (componentData.LifeRemaining <= 0f)
				{
					_expiredPackets++;
					EntityManager.DestroyEntity(entity);
				}
				else
				{
					EntityManager.SetComponentData(entity, componentData);
				}
			}
		}

		private void ResolveHit(Entity projectileEntity, WarGunProjectile projectile, WarThreat threat, float3 contactPosition)
		{
			threat.Durability -= projectile.Damage;
			EntityManager.SetComponentData(projectile.Target, threat);
			if (projectile.AirburstMode != 0)
			{
				EmitAirburst(projectile, contactPosition, targetContact: true);
			}
			else
			{
				Entity entity = EntityManager.CreateEntity();
				EntityManager.AddComponent<WarGunImpactFlashRequest>(entity);
				EntityManager.SetComponentData(entity, new WarGunImpactFlashRequest
				{
					Position = contactPosition,
					OwnerKind = projectile.OwnerKind,
					Scale = ((projectile.OwnerKind == GunOwnerKind.Cram) ? 0.72f : ((projectile.OwnerKind == GunOwnerKind.Pantsir) ? 0.86f : 1f))
				});
			}
			WarEventBus.Publish(EntityManager, new WarEvent
			{
				Type = WarEventType.InterceptContact,
				SubjectId = projectile.OwnerRuntimeId,
				RelatedId = threat.RuntimeId,
				Position = contactPosition,
				Value = projectile.Damage,
				Wave = threat.WaveNumber
			});
			WarLog.Info(OwnerLabel(projectile) + " HIT: #" + projectile.OwnerRuntimeId + " burst #" + projectile.RuntimeId + " contacted " + threat.Class.ToString() + " threat #" + threat.RuntimeId + " durability=" + math.max(0f, threat.Durability).ToString("0.00") + ".");
			if (projectile.Owner != Entity.Null && EntityManager.Exists(projectile.Owner))
			{
				if (projectile.OwnerKind == GunOwnerKind.Gepard && EntityManager.HasComponent<WarGepardInstallation>(projectile.Owner))
				{
					WarGepardInstallation componentData = EntityManager.GetComponentData<WarGepardInstallation>(projectile.Owner);
					componentData.ConfirmedHits++;
					if (threat.Durability <= 0f)
					{
						componentData.ConfirmedKills++;
					}
					EntityManager.SetComponentData(projectile.Owner, componentData);
				}
				else if (projectile.OwnerKind == GunOwnerKind.Pantsir && EntityManager.HasComponent<WarPantsirInstallation>(projectile.Owner))
				{
					WarPantsirInstallation componentData2 = EntityManager.GetComponentData<WarPantsirInstallation>(projectile.Owner);
					componentData2.ConfirmedHits++;
					if (threat.Durability <= 0f)
					{
						componentData2.ConfirmedKills++;
					}
					EntityManager.SetComponentData(projectile.Owner, componentData2);
				}
				else if (projectile.OwnerKind == GunOwnerKind.Cram && EntityManager.HasComponent<WarCramInstallation>(projectile.Owner))
				{
					WarCramInstallation componentData3 = EntityManager.GetComponentData<WarCramInstallation>(projectile.Owner);
					componentData3.ConfirmedHits++;
					if (threat.Durability <= 0f)
					{
						componentData3.ConfirmedKills++;
					}
					EntityManager.SetComponentData(projectile.Owner, componentData3);
				}
				DefenseCrewExperienceService.RecordHit(EntityManager, projectile.Owner);
				if (threat.Durability <= 0f)
				{
					DefenseCrewExperienceService.RecordKill(EntityManager, projectile.Owner, threat.Kind);
				}
			}
			if (threat.Durability <= 0f && projectile.Target != Entity.Null && EntityManager.Exists(projectile.Target))
			{
				if (threat.Kind == ThreatKind.A10 && EntityManager.HasComponent<A10Threat>(projectile.Target))
				{
					ArmA10Crash(projectile.Target, projectile.OwnerRuntimeId, threat, contactPosition, OwnerLabel(projectile));
				}
				else if (threat.Kind == ThreatKind.Shahed && EntityManager.HasComponent<ShahedThreat>(projectile.Target))
				{
					ArmShahedCrash(projectile.Target, projectile.OwnerRuntimeId, threat, contactPosition, OwnerLabel(projectile));
				}
				else if (EntityManager.HasComponent<WarMissileThreat>(projectile.Target))
				{
					MissileThreatLifecycle.ArmInterceptedDebris(EntityManager, projectile.Target, projectile.OwnerRuntimeId, contactPosition, OwnerLabel(projectile));
				}
				else
				{
					threat.State = ThreatFlightState.Destroyed;
					EntityManager.SetComponentData(projectile.Target, threat);
					WarEventBus.Publish(EntityManager, new WarEvent
					{
						Type = WarEventType.ThreatDestroyed,
						SubjectId = threat.RuntimeId,
						RelatedId = projectile.OwnerRuntimeId,
						Position = contactPosition,
						Value = projectile.Damage,
						Wave = threat.WaveNumber
					});
					WarLog.Info("GENERIC THREAT DESTROYED: #" + threat.RuntimeId + " profile=" + threat.ProfileId.ToString() + " by " + OwnerLabel(projectile) + ".");
					EntityManager.DestroyEntity(projectile.Target);
				}
			}
			else if (threat.Kind == ThreatKind.A10)
			{
				WarLog.Info("A10 DAMAGED: #" + threat.RuntimeId + " gun packet accepted; durability=" + math.max(0f, threat.Durability).ToString("0.0") + "/4.0. Aircraft remains combat-capable.");
			}
			if (EntityManager.Exists(projectileEntity))
			{
				EntityManager.DestroyEntity(projectileEntity);
			}
		}

		private void EmitAirburst(WarGunProjectile projectile, float3 position, bool targetContact)
		{
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarImpactVisualRequest>(entity);
			EntityManager.SetName(entity, "WSII AA Airburst #" + projectile.RuntimeId);
			EntityManager.SetComponentData(entity, new WarImpactVisualRequest
			{
				Position = position,
				Scale = ((projectile.AirburstMode == 2) ? 0.52f : 1f),
				Kind = WarImpactVisualKind.Airburst,
				VanillaFireRequested = 0
			});
			WarLog.Info(((projectile.AirburstMode == 2) ? "C-RAM SELF-DESTRUCT BURST" : "PROGRAMMABLE AA AIRBURST") + ": projectile #" + projectile.RuntimeId + (targetContact ? " target-contact" : " max-range") + ".");
		}

		private void ArmShahedCrash(Entity target, int killerId, WarThreat threat, float3 contactPosition, string weapon)
		{
			threat.State = ThreatFlightState.Terminal;
			EntityManager.SetComponentData(target, threat);
			ThreatMotion componentData = EntityManager.GetComponentData<ThreatMotion>(target);
			quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(componentData.Velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
			float groundHeight = contactPosition.y - 180f;
			if (EntityManager.HasComponent<ThreatGroundReference>(target))
			{
				groundHeight = EntityManager.GetComponentData<ThreatGroundReference>(target).Height;
			}
			componentData.Velocity = componentData.Velocity * 0.82f + new float3(0f, -7.5f, 0f);
			componentData.Speed = math.length(componentData.Velocity);
			EntityManager.SetComponentData(target, componentData);
			ShahedCrashState componentData2 = new ShahedCrashState
			{
				Rotation = rotation,
				AngularVelocityDegrees = new float3(95f + (float)(threat.RuntimeId % 4) * 17f, ((threat.RuntimeId & 1) == 0) ? 34f : (-34f), ((threat.RuntimeId & 2) == 0) ? 235f : (-235f)),
				GroundHeight = groundHeight,
				SecondsSinceHit = 0f,
				SecondsSinceImpact = 0f,
				KillerRuntimeId = killerId,
				Impacted = 0
			};
			if (EntityManager.HasComponent<ShahedCrashState>(target))
			{
				EntityManager.SetComponentData(target, componentData2);
			}
			else
			{
				EntityManager.AddComponentData(target, componentData2);
			}
			WarLog.Info("SHAHED SHOT DOWN: #" + threat.RuntimeId + " by " + weapon + " #" + killerId + " contact=" + Format(contactPosition) + " forwardSpeed=" + math.length(new float2(componentData.Velocity.x, componentData.Velocity.z)).ToString("0.0") + "m/s.");
		}

		private void ArmA10Crash(Entity target, int killerId, WarThreat threat, float3 contactPosition, string weapon)
		{
			threat.State = ThreatFlightState.Terminal;
			threat.Durability = 0f;
			EntityManager.SetComponentData(target, threat);
			ThreatMotion componentData = EntityManager.GetComponentData<ThreatMotion>(target);
			quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(componentData.Velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
			float groundHeight = contactPosition.y - 300f;
			if (TerrainHeightResolver.TrySample(contactPosition, out var height))
			{
				groundHeight = height;
			}
			componentData.Velocity = componentData.Velocity * 0.86f + new float3(0f, -5.5f, 0f);
			componentData.Speed = math.length(componentData.Velocity);
			EntityManager.SetComponentData(target, componentData);
			A10CrashState componentData2 = new A10CrashState
			{
				Rotation = rotation,
				AngularVelocityDegrees = new float3(28f + (float)(threat.RuntimeId % 3) * 7f, ((threat.RuntimeId & 1) == 0) ? 22f : (-22f), ((threat.RuntimeId & 2) == 0) ? 92f : (-92f)),
				GroundHeight = groundHeight,
				SecondsSinceHit = 0f,
				SecondsSinceImpact = 0f,
				KillerRuntimeId = killerId,
				Impacted = 0
			};
			if (EntityManager.HasComponent<A10CrashState>(target))
			{
				EntityManager.SetComponentData(target, componentData2);
			}
			else
			{
				EntityManager.AddComponentData(target, componentData2);
			}
			WarLog.Info("A10 SHOT DOWN: #" + threat.RuntimeId + " by " + weapon + " #" + killerId + " contact=" + Format(contactPosition) + " forwardSpeed=" + math.length(new float2(componentData.Velocity.x, componentData.Velocity.z)).ToString("0.0") + "m/s. Burning aircraft crash begins at physical contact.");
		}

		private static float DistancePointToSegment(float3 point, float3 a, float3 b)
		{
			float3 float5 = b - a;
			float num = math.lengthsq(float5);
			if (num <= 0.0001f)
			{
				return math.distance(point, a);
			}
			float num2 = math.saturate(math.dot(point - a, float5) / num);
			return math.distance(point, a + float5 * num2);
		}

		private static string OwnerLabel(WarGunProjectile projectile)
		{
			if (projectile.OwnerKind != GunOwnerKind.Pantsir)
			{
				if (projectile.OwnerKind != GunOwnerKind.Cram)
				{
					return "GEPARD";
				}
				return "C-RAM";
			}
			return "PANTSIR GUN";
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + ", " + value.y.ToString("0.0") + ", " + value.z.ToString("0.0") + ")";
		}

		[Preserve]
		public GunProjectileSystem()
		{
		}
	}
}
