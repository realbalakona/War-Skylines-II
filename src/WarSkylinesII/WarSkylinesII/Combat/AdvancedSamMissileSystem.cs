using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Threats;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class AdvancedSamMissileSystem : SystemBase
	{
		private EntityQuery _missiles;

		private EntityQuery _chaffClouds;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_missiles = GetEntityQuery(ComponentType.ReadWrite<WarAdvancedSamMissile>());
			RequireForUpdate(_missiles);
			_chaffClouds = GetEntityQuery(ComponentType.ReadOnly<WarChaffCloud>());
			WarAudioService.Initialize();
			WarLog.Info("ADVANCED SAM MISSILE SYSTEM READY v0.0.26.1: Pantsir/M-SAM/THAAD physical interceptors use fast target-facing guidance; THAAD shallow-launch path optimized for low hypersonic interception.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_missiles.IsEmptyIgnoreFilter)
			{
				return;
			}
			float num = World.Time.DeltaTime;
			if (num <= 0f)
			{
				return;
			}
			if (num > 0.07f)
			{
				num = 0.07f;
			}
			using NativeArray<Entity> nativeArray = _missiles.ToEntityArray(Allocator.Temp);
			using NativeArray<Entity> chaffClouds = _chaffClouds.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarAdvancedSamMissile missile = EntityManager.GetComponentData<WarAdvancedSamMissile>(entity);
				missile.LifeRemaining -= num;
				missile.EngagementAge += num;
				missile.PhaseTime += num;
				missile.ChaffHoldRemaining = math.max(0f, missile.ChaffHoldRemaining - num);
				if (missile.GuidanceLost != 0)
				{
					if (!UpdateUnguidedCoast(entity, ref missile, num))
					{
						EntityManager.SetComponentData(entity, missile);
					}
					continue;
				}
				if (missile.Owner == Entity.Null || !EntityManager.Exists(missile.Owner))
				{
					BeginGuidanceLost(ref missile, "owner unavailable");
					if (!UpdateUnguidedCoast(entity, ref missile, num))
					{
						EntityManager.SetComponentData(entity, missile);
					}
					continue;
				}
				if (missile.Target == Entity.Null || !EntityManager.Exists(missile.Target) || !EntityManager.HasComponent<WarThreat>(missile.Target) || !EntityManager.HasComponent<ThreatPosition>(missile.Target) || !EntityManager.HasComponent<ThreatMotion>(missile.Target))
				{
					BeginGuidanceLost(ref missile, "target unavailable");
					if (!UpdateUnguidedCoast(entity, ref missile, num))
					{
						EntityManager.SetComponentData(entity, missile);
					}
					continue;
				}
				WarThreat componentData = EntityManager.GetComponentData<WarThreat>(missile.Target);
				if (componentData.State != ThreatFlightState.Ingress)
				{
					BeginGuidanceLost(ref missile, "target no longer ingress");
					if (!UpdateUnguidedCoast(entity, ref missile, num))
					{
						EntityManager.SetComponentData(entity, missile);
					}
					continue;
				}
				ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(missile.Target);
				ThreatMotion componentData3 = EntityManager.GetComponentData<ThreatMotion>(missile.Target);
				float3 position = missile.Position;
				float3 float5 = math.normalizesafe(missile.Velocity, new float3(0f, 1f, 0f));
				float3 float6 = float5;
				if (missile.Phase == AdvancedSamFlightPhase.Boost)
				{
					float num2 = math.clamp(math.distance(position, componentData2.Value) / math.max(1f, missile.Speed), 0f, 1.5f);
					float3 float7 = componentData2.Value + componentData3.Velocity * num2;
					float3 float8 = math.normalizesafe(float7 - position, float5);
					if (missile.OwnerKind == AdvancedSamOwnerKind.Thaad)
					{
						float6 = math.normalizesafe(float8 + new float3(0f, 0.12f, 0f), float8);
						float5 = RotateToward(float5, float6, math.radians(360f) * num);
					}
					else
					{
						float3 x = float7 - position;
						x.y = 0f;
						x = math.normalizesafe(x, new float3(0f, 0f, 1f));
						float y = ((missile.OwnerKind == AdvancedSamOwnerKind.Msam) ? 0.82f : 0.55f);
						float num3 = ((missile.OwnerKind == AdvancedSamOwnerKind.Msam) ? 0.58f : 1f);
						float6 = math.normalizesafe(new float3(x.x * num3, y, x.z * num3), float8);
						float5 = RotateToward(float5, float6, math.radians((missile.OwnerKind == AdvancedSamOwnerKind.Msam) ? 235f : 140f) * num);
					}
					if (missile.PhaseTime >= missile.BoostDuration)
					{
						missile.Phase = AdvancedSamFlightPhase.Guidance;
						missile.PhaseTime = 0f;
					}
				}
				else
				{
					float num4 = math.clamp(math.distance(position, componentData2.Value) / math.max(1f, missile.Speed), 0f, 2.5f);
					float3 finalAimPoint = componentData2.Value + componentData3.Velocity * num4;
					ApplySeekerCountermeasures(ref missile, chaffClouds, position, componentData2.Value, finalAimPoint, out finalAimPoint);
					finalAimPoint += missile.AccuracyAimOffset;
					float6 = math.normalizesafe(finalAimPoint - position, float5);
					float5 = RotateToward(float5, float6, math.radians(missile.MaxTurnRateDegrees) * num);
				}
				missile.Velocity = float5 * missile.Speed;
				float3 float9 = position + missile.Velocity * num;
				missile.PreviousPosition = position;
				missile.Position = float9;
				if ((missile.Phase != AdvancedSamFlightPhase.Boost || missile.PhaseTime > 0.1f) && DistancePointToSegment(componentData2.Value, position, float9) <= missile.HitRadius)
				{
					ResolveContact(entity, missile, componentData, componentData2.Value);
					continue;
				}
				string weaponLabel = missile.WeaponProfileId.ToString();
				if (InterceptorGroundImpactUtility.TryExplodeOnTerrain(EntityManager, ref missile.Position, position, missile.RuntimeId, missile.OwnerRuntimeId, weaponLabel, (missile.OwnerKind == AdvancedSamOwnerKind.Thaad) ? 1.15f : 0.9f))
				{
					if (EntityManager.Exists(entity))
					{
						EntityManager.DestroyEntity(entity);
					}
				}
				else if (missile.LifeRemaining <= 0f)
				{
					Expire(entity, missile, "lifetime expired in air");
				}
				else
				{
					EntityManager.SetComponentData(entity, missile);
				}
			}
		}

		private void ApplySeekerCountermeasures(ref WarAdvancedSamMissile missile, NativeArray<Entity> chaffClouds, float3 missilePosition, float3 targetPosition, float3 normalAimPoint, out float3 finalAimPoint)
		{
			finalAimPoint = normalAimPoint;
			if (!WeaponRegistry.TryGet(missile.WeaponProfileId.ToString(), out var profile) || profile == null || (profile.Seeker != SeekerKind.Radar && profile.Seeker != SeekerKind.HitToKillRadar) || missile.Target == Entity.Null)
			{
				return;
			}
			if (SeekerCountermeasureUtility.TryGetRadarChaffAimPoint(EntityManager, chaffClouds, missile.Target, missilePosition, targetPosition, out var aimPoint, out var cloudOwnerRuntimeId))
			{
				missile.ChaffAimPoint = aimPoint;
				missile.ChaffHoldRemaining = 0.62f;
				finalAimPoint = math.lerp(normalAimPoint, aimPoint, 0.86f);
				if (missile.ChaffDistracted == 0)
				{
					missile.ChaffDistracted = 1;
					WarLog.Info("ADVANCED SAM CHAFF DECOY: missile #" + missile.RuntimeId + " weapon=" + missile.WeaponProfileId.ToString() + " seeker=" + profile.Seeker.ToString() + " biased toward chaff from aircraft #" + cloudOwnerRuntimeId + ".");
				}
			}
			else if (missile.ChaffHoldRemaining > 0f)
			{
				finalAimPoint = missile.ChaffAimPoint;
			}
			else if (missile.ChaffDistracted != 0)
			{
				missile.ChaffDistracted = 0;
				WarLog.Info("ADVANCED SAM SEEKER REACQUIRED: missile #" + missile.RuntimeId + " weapon=" + missile.WeaponProfileId.ToString() + ".");
			}
		}

		private void BeginGuidanceLost(ref WarAdvancedSamMissile missile, string reason)
		{
			if (missile.GuidanceLost == 0)
			{
				missile.GuidanceLost = 1;
				missile.GuidanceLostSeconds = 0f;
				missile.Target = Entity.Null;
				missile.ChaffDistracted = 0;
				missile.ChaffHoldRemaining = 0f;
				WarLog.Info("ADVANCED SAM GUIDANCE LOST: missile #" + missile.RuntimeId + " owner #" + missile.OwnerRuntimeId + " weapon=" + missile.WeaponProfileId.ToString() + " former threat #" + missile.TargetRuntimeId + " reason=" + reason + ". Interceptor continues as physical unguided body.");
			}
		}

		private bool UpdateUnguidedCoast(Entity entity, ref WarAdvancedSamMissile missile, float dt)
		{
			missile.GuidanceLostSeconds += dt;
			float3 position = missile.Position;
			missile.Velocity.y -= ((missile.OwnerKind == AdvancedSamOwnerKind.Thaad) ? 30f : 27f) * dt;
			missile.Velocity.x *= math.max(0.985f, 1f - 0.022f * dt);
			missile.Velocity.z *= math.max(0.985f, 1f - 0.022f * dt);
			missile.Speed = math.length(missile.Velocity);
			missile.PreviousPosition = position;
			missile.Position = position + missile.Velocity * dt;
			string weaponLabel = missile.WeaponProfileId.ToString();
			if (InterceptorGroundImpactUtility.TryExplodeOnTerrain(EntityManager, ref missile.Position, position, missile.RuntimeId, missile.OwnerRuntimeId, weaponLabel, (missile.OwnerKind == AdvancedSamOwnerKind.Thaad) ? 1.15f : 0.9f))
			{
				if (EntityManager.Exists(entity))
				{
					EntityManager.DestroyEntity(entity);
				}
				return true;
			}
			if (missile.LifeRemaining <= 0f || missile.GuidanceLostSeconds >= ((missile.OwnerKind == AdvancedSamOwnerKind.Thaad) ? 10f : 7f))
			{
				Expire(entity, missile, (missile.LifeRemaining <= 0f) ? "unguided lifetime expired in air" : "unguided coast timeout");
				return true;
			}
			return false;
		}

		private void ResolveContact(Entity missileEntity, WarAdvancedSamMissile missile, WarThreat threat, float3 contact)
		{
			string text = missile.WeaponProfileId.ToString();
			string text2;
			if (missile.OwnerKind == AdvancedSamOwnerKind.Thaad)
			{
				text2 = "THAAD";
			}
			else
			{
				text2 = ((missile.OwnerKind == AdvancedSamOwnerKind.Msam) ? "M-SAM" : "Pantsir");
			}
			if (EntityManager.HasComponent<WarMissileThreat>(missile.Target))
			{
				MissileThreatLifecycle.ArmInterceptedDebris(EntityManager, missile.Target, missile.OwnerRuntimeId, contact, text2);
				threat = EntityManager.GetComponentData<WarThreat>(missile.Target);
			}
			else
			{
				threat.Durability = 0f;
				threat.State = ThreatFlightState.Terminal;
				EntityManager.SetComponentData(missile.Target, threat);
				if (threat.Kind == ThreatKind.Shahed && EntityManager.HasComponent<ThreatMotion>(missile.Target))
				{
					ArmShahed(missile, threat, contact);
				}
				else if (threat.Kind == ThreatKind.A10 && EntityManager.HasComponent<ThreatMotion>(missile.Target))
				{
					ArmA10(missile, threat, contact, text2);
				}
				else
				{
					threat.State = ThreatFlightState.Destroyed;
					EntityManager.SetComponentData(missile.Target, threat);
					WarEventBus.Publish(EntityManager, new WarEvent
					{
						Type = WarEventType.ThreatDestroyed,
						SubjectId = threat.RuntimeId,
						RelatedId = missile.OwnerRuntimeId,
						Position = contact,
						Value = 1f,
						Wave = threat.WaveNumber
					});
					EntityManager.DestroyEntity(missile.Target);
				}
			}
			if (missile.Owner != Entity.Null && EntityManager.Exists(missile.Owner))
			{
				if (missile.OwnerKind == AdvancedSamOwnerKind.Pantsir && EntityManager.HasComponent<WarPantsirInstallation>(missile.Owner))
				{
					WarPantsirInstallation componentData = EntityManager.GetComponentData<WarPantsirInstallation>(missile.Owner);
					componentData.ConfirmedHits++;
					componentData.ConfirmedKills++;
					EntityManager.SetComponentData(missile.Owner, componentData);
				}
				else if (missile.OwnerKind == AdvancedSamOwnerKind.Thaad && EntityManager.HasComponent<WarThaadInstallation>(missile.Owner))
				{
					WarThaadInstallation componentData2 = EntityManager.GetComponentData<WarThaadInstallation>(missile.Owner);
					componentData2.ConfirmedHits++;
					componentData2.ConfirmedKills++;
					EntityManager.SetComponentData(missile.Owner, componentData2);
				}
				else if (missile.OwnerKind == AdvancedSamOwnerKind.Msam && EntityManager.HasComponent<WarMsamInstallation>(missile.Owner))
				{
					WarMsamInstallation componentData3 = EntityManager.GetComponentData<WarMsamInstallation>(missile.Owner);
					componentData3.ConfirmedHits++;
					componentData3.ConfirmedKills++;
					EntityManager.SetComponentData(missile.Owner, componentData3);
				}
				DefenseCrewExperienceService.RecordHit(EntityManager, missile.Owner);
				DefenseCrewExperienceService.RecordKill(EntityManager, missile.Owner, threat.Kind);
			}
			WarEventBus.Publish(EntityManager, new WarEvent
			{
				Type = WarEventType.InterceptContact,
				SubjectId = missile.OwnerRuntimeId,
				RelatedId = threat.RuntimeId,
				Position = contact,
				Value = 1f,
				Wave = threat.WaveNumber
			});
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarAirInterceptionVisualRequest>(entity);
			EntityManager.SetComponentData(entity, new WarAirInterceptionVisualRequest
			{
				Position = contact,
				Scale = ((missile.OwnerKind == AdvancedSamOwnerKind.Thaad) ? 1.5f : 1f),
				MissileRuntimeId = missile.RuntimeId,
				ThreatRuntimeId = threat.RuntimeId
			});
			WarAudioService.Play3D(WarAudioCue.AirInterception, new Vector3(contact.x, contact.y, contact.z), 1f, 90f, 14000f);
			WarLog.Info(text2.ToUpper() + " INTERCEPT CONTACT: weapon=" + text + " launcher #" + missile.OwnerRuntimeId + " missile #" + missile.RuntimeId + " -> " + threat.Class.ToString() + " threat #" + threat.RuntimeId + " physical contact.");
			if (EntityManager.Exists(missileEntity))
			{
				EntityManager.DestroyEntity(missileEntity);
			}
		}

		private void ArmShahed(WarAdvancedSamMissile missile, WarThreat threat, float3 contact)
		{
			ThreatMotion componentData = EntityManager.GetComponentData<ThreatMotion>(missile.Target);
			quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(componentData.Velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
			float groundHeight = contact.y - 180f;
			if (TerrainHeightResolver.TrySample(contact, out var height))
			{
				groundHeight = height;
			}
			componentData.Velocity = componentData.Velocity * 0.76f + new float3(0f, -12f, 0f);
			componentData.Speed = math.length(componentData.Velocity);
			EntityManager.SetComponentData(missile.Target, componentData);
			ShahedCrashState componentData2 = new ShahedCrashState
			{
				Rotation = rotation,
				AngularVelocityDegrees = new float3(150f, 70f, 300f),
				GroundHeight = groundHeight,
				SecondsSinceHit = 0f,
				SecondsSinceImpact = 0f,
				KillerRuntimeId = missile.OwnerRuntimeId,
				Impacted = 0
			};
			if (EntityManager.HasComponent<ShahedCrashState>(missile.Target))
			{
				EntityManager.SetComponentData(missile.Target, componentData2);
			}
			else
			{
				EntityManager.AddComponentData(missile.Target, componentData2);
			}
		}

		private void ArmA10(WarAdvancedSamMissile missile, WarThreat threat, float3 contact, string ownerName)
		{
			ThreatMotion componentData = EntityManager.GetComponentData<ThreatMotion>(missile.Target);
			quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(componentData.Velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
			float groundHeight = contact.y - 300f;
			if (TerrainHeightResolver.TrySample(contact, out var height))
			{
				groundHeight = height;
			}
			componentData.Velocity = componentData.Velocity * 0.88f + new float3(0f, -5f, 0f);
			componentData.Speed = math.length(componentData.Velocity);
			EntityManager.SetComponentData(missile.Target, componentData);
			A10CrashState componentData2 = new A10CrashState
			{
				Rotation = rotation,
				AngularVelocityDegrees = new float3(28f, 20f, 92f),
				GroundHeight = groundHeight,
				SecondsSinceHit = 0f,
				SecondsSinceImpact = 0f,
				KillerRuntimeId = missile.OwnerRuntimeId,
				Impacted = 0
			};
			if (EntityManager.HasComponent<A10CrashState>(missile.Target))
			{
				EntityManager.SetComponentData(missile.Target, componentData2);
			}
			else
			{
				EntityManager.AddComponentData(missile.Target, componentData2);
			}
			WarLog.Info("A10 SHOT DOWN: #" + threat.RuntimeId + " by " + ownerName + " #" + missile.OwnerRuntimeId + " physical SAM contact.");
		}

		private void Expire(Entity e, WarAdvancedSamMissile m, string reason)
		{
			WarLog.Info("ADVANCED SAM EXPIRED: #" + m.RuntimeId + " owner #" + m.OwnerRuntimeId + " threat #" + m.TargetRuntimeId + " reason=" + reason + ".");
			if (EntityManager.Exists(e))
			{
				EntityManager.DestroyEntity(e);
			}
		}

		private static float3 RotateToward(float3 from, float3 to, float maxRadians)
		{
			float num = math.acos(math.clamp(math.dot(from, to), -1f, 1f));
			if (num <= 0.0001f || num <= maxRadians)
			{
				return to;
			}
			return math.normalizesafe(math.lerp(from, to, math.saturate(maxRadians / num)), to);
		}

		private static float DistancePointToSegment(float3 p, float3 a, float3 b)
		{
			float3 float5 = b - a;
			float num = math.lengthsq(float5);
			if (num <= 0.0001f)
			{
				return math.distance(p, a);
			}
			float num2 = math.saturate(math.dot(p - a, float5) / num);
			return math.distance(p, a + float5 * num2);
		}

		[Preserve]
		public AdvancedSamMissileSystem()
		{
		}
	}
}
