using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Stats;
using WarSkylinesII.Targeting;
using WarSkylinesII.Threats;
using WarSkylinesII.UI;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class GepardFireControlSystem : SystemBase
	{
		private EntityQuery _gepards;

		private EntityQuery _threats;

		private static int s_nextProjectileId = 1;

		private readonly Dictionary<int, float3> _aimDirections = new Dictionary<int, float3>();

		private const float FireAlignmentToleranceDegrees = 1.25f;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_gepards = GetEntityQuery(ComponentType.ReadWrite<WarGepardInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			RequireForUpdate(_gepards);
			_threats = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>(), ComponentType.ReadOnly<RadarContact>());
			WarLog.Info("GEPARD FIRE CONTROL READY v0.1.1.3: 90deg/s traverse + 5.5mrad physical burst dispersion; target envelopes reduced to real-scale drone/aircraft geometry so gunfire no longer behaves like a 10m proximity fuse.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("GepardFireControl"))
			{
				if (_gepards.IsEmptyIgnoreFilter || _threats.IsEmptyIgnoreFilter)
				{
					return;
				}
				float num = World.Time.DeltaTime;
				if (num <= 0f)
				{
					return;
				}
				if (num > 0.25f)
				{
					num = 0.25f;
				}
				using NativeArray<Entity> nativeArray = _gepards.ToEntityArray(Allocator.Temp);
				using NativeArray<Entity> nativeArray2 = _threats.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity) || !DefenseLogisticsService.IsOperational(EntityManager, entity) || !StrategicDamageService.IsCombatOperational(EntityManager, entity))
					{
						continue;
					}
					WarGepardInstallation componentData = EntityManager.GetComponentData<WarGepardInstallation>(entity);
					DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
					string id = "gepard";
					if (EntityManager.HasComponent<WarDefenseIdentity>(entity))
					{
						string text = EntityManager.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString();
						if (!string.IsNullOrEmpty(text))
						{
							id = text;
						}
					}
					string text2 = "gepard_35mm";
					if (DefenseRegistry.TryGet(id, out var profile) && profile != null && profile.WeaponIds != null && profile.WeaponIds.Length != 0)
					{
						text2 = profile.WeaponIds[0];
					}
					if (!WeaponRegistry.TryGet(text2, out var profile2) || profile2 == null)
					{
						continue;
					}
					string text3 = ((profile != null && !string.IsNullOrEmpty(profile.DisplayName)) ? profile.DisplayName : "Gepard");
					int requested = ((profile2.RoundsPerPacket > 0) ? profile2.RoundsPerPacket : 10);
					float degreesPerSecond = ((profile2.TraverseSpeedDegreesPerSecond > 0f) ? profile2.TraverseSpeedDegreesPerSecond : 90f);
					float spreadMrad = ((profile2.DispersionMrad > 0f) ? profile2.DispersionMrad : 5.5f);
					float num2 = ((profile != null && profile.TrackRange > 0f) ? profile.TrackRange : componentData.EngagementRange);
					componentData.BurstCooldown = DefenseRuntimeRules.GunInterval(profile2);
					componentData.CooldownRemaining = math.max(0f, componentData.CooldownRemaining - num);
					if (componentData.Ammo <= 0)
					{
						componentData.Ammo = 0;
						componentData.State = DefenseCombatState.OutOfAmmo;
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						EntityManager.SetComponentData(entity, componentData);
						continue;
					}
					Entity entity2 = Entity.Null;
					WarThreat warThreat = default;
					ThreatPosition threatPosition = default;
					ThreatMotion threatMotion = default;
					RadarContact radarContact = default;
					float x = float.MaxValue;
					for (int j = 0; j < nativeArray2.Length; j++)
					{
						Entity entity3 = nativeArray2[j];
						if (!EntityManager.Exists(entity3))
						{
							continue;
						}
						WarThreat componentData3 = EntityManager.GetComponentData<WarThreat>(entity3);
						if (componentData3.State != ThreatFlightState.Ingress || !EngagementPolicy.CanEngage(text2, componentData3) || !DefenseTargetPolicy.Allows(EntityManager, entity, componentData3.Class))
						{
							continue;
						}
						ThreatPosition componentData4 = EntityManager.GetComponentData<ThreatPosition>(entity3);
						float num3 = math.distancesq(componentData2.Value, componentData4.Value);
						if (num3 > componentData.EngagementRange * componentData.EngagementRange)
						{
							continue;
						}
						float num4 = math.sqrt(num3);
						RadarContact componentData5 = EntityManager.GetComponentData<RadarContact>(entity3);
						if ((int)componentData5.State < 2)
						{
							if (num4 > num2)
							{
								continue;
							}
							float num5 = 1f - math.saturate(num4 / math.max(1f, num2));
							componentData5.State = RadarContactState.Tracked;
							componentData5.RadarRuntimeId = -componentData.RuntimeId;
							componentData5.Distance = num4;
							componentData5.TrackQuality = math.saturate(0.55f + num5 * 0.4f);
							componentData5.SecondsObserved = 1f;
						}
						if (!(entity2 != Entity.Null) || EngagementPolicy.IsHigherPriority(text2, componentData3, num4, componentData5.TrackQuality, warThreat, math.sqrt(x), radarContact.TrackQuality))
						{
							x = num3;
							entity2 = entity3;
							warThreat = componentData3;
							threatPosition = componentData4;
							threatMotion = EntityManager.GetComponentData<ThreatMotion>(entity3);
							radarContact = componentData5;
						}
					}
					int targetRuntimeId = componentData.TargetRuntimeId;
					if (entity2 == Entity.Null)
					{
						componentData.State = DefenseCombatState.Idle;
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						if (targetRuntimeId != 0)
						{
							WarLog.Info(text3.ToUpperInvariant() + " TARGET LOST: #" + componentData.RuntimeId + " previous threat #" + targetRuntimeId + ".");
						}
						EntityManager.SetComponentData(entity, componentData);
						continue;
					}
					componentData.Target = entity2;
					componentData.TargetRuntimeId = warThreat.RuntimeId;
					componentData.State = DefenseCombatState.Tracking;
					if (targetRuntimeId != warThreat.RuntimeId)
					{
						WarLog.Info(text3.ToUpperInvariant() + " TARGET ACQUIRED: #" + componentData.RuntimeId + " -> threat #" + warThreat.RuntimeId + " range=" + math.sqrt(x).ToString("0") + "m sensor=" + ((radarContact.RadarRuntimeId < 0) ? "Local" : radarContact.State.ToString()) + " quality=" + (radarContact.TrackQuality * 100f).ToString("0") + "%.");
					}
					float3 float5 = componentData2.Value + new float3(0f, 2.8f, 0f);
					float3 float6 = SolveInterceptDirection(float5, threatPosition.Value, threatMotion.Velocity, componentData.ProjectileSpeed);
					if (!_aimDirections.TryGetValue(componentData.RuntimeId, out var value))
					{
						value = new float3(0f, 0f, 1f);
					}
					value = WeaponAccuracyUtility.RotateToward(value, float6, degreesPerSecond, num);
					_aimDirections[componentData.RuntimeId] = value;
					float num6 = WeaponAccuracyUtility.AngleDegrees(value, float6);
					int num7 = DefenseRuntimeRules.GunPacket(componentData.Ammo, requested);
					if (componentData.CooldownRemaining <= 0f && num7 > 0 && num6 <= 1.25f)
					{
						SpawnProjectile(entity, componentData, entity2, warThreat, float5, value, profile2, text3, spreadMrad);
						componentData.Ammo -= num7;
						if (componentData.Ammo <= 0)
						{
							UiTelemetryRevision.MarkDefense();
						}
						componentData.BurstsFired++;
						DefenseStatisticsLedger.RecordGunRounds(num7);
						DefenseCrewExperienceService.RecordGunBurst(EntityManager, entity, num7);
						componentData.CooldownRemaining = componentData.BurstCooldown;
						componentData.State = DefenseCombatState.Firing;
					}
					EntityManager.SetComponentData(entity, componentData);
				}
			}
		}

		private void SpawnProjectile(Entity ownerEntity, WarGepardInstallation gepard, Entity targetEntity, WarThreat targetThreat, float3 muzzle, float3 direction, WeaponProfile weaponProfile, string defenseLabel, float spreadMrad)
		{
			int num = s_nextProjectileId++;
			direction = WeaponAccuracyUtility.ApplyGunSpread(direction, spreadMrad, num);
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarGunProjectile>(entity);
			EntityManager.SetName(entity, "WSII " + defenseLabel + " Burst #" + num);
			EntityManager.SetComponentData(entity, new WarGunProjectile
			{
				RuntimeId = num,
				OwnerRuntimeId = gepard.RuntimeId,
				TargetRuntimeId = targetThreat.RuntimeId,
				OwnerKind = GunOwnerKind.Gepard,
				Owner = ownerEntity,
				Target = targetEntity,
				Position = muzzle,
				PreviousPosition = muzzle,
				Velocity = direction * gepard.ProjectileSpeed,
				Damage = 1f,
				HitRadius = ((weaponProfile.FireType == WeaponFireType.Airburst && weaponProfile.DetonationRadius > 0f) ? weaponProfile.DetonationRadius : ((targetThreat.Kind == ThreatKind.A10) ? 6.5f : ((targetThreat.Kind == ThreatKind.Shahed) ? 2.8f : ((targetThreat.Kind == ThreatKind.BallisticMissile || targetThreat.Kind == ThreatKind.HypersonicMissile || targetThreat.Kind == ThreatKind.CruiseMissile) ? 2.2f : 3.5f)))),
				LifeRemaining = math.max(1.5f, gepard.EngagementRange / math.max(1f, gepard.ProjectileSpeed) + 0.45f),
				DistanceTravelled = 0f,
				MaxTravelDistance = gepard.EngagementRange,
				AirburstMode = ((weaponProfile.FireType == WeaponFireType.Airburst) ? ((byte)1) : ((byte)0))
			});
			WarEventBus.Publish(EntityManager, new WarEvent
			{
				Type = WarEventType.WeaponFired,
				SubjectId = gepard.RuntimeId,
				RelatedId = targetThreat.RuntimeId,
				Position = muzzle,
				Value = gepard.ProjectileSpeed,
				Wave = 0
			});
			int num2 = DefenseRuntimeRules.GunPacket(gepard.Ammo, (weaponProfile.RoundsPerPacket > 0) ? weaponProfile.RoundsPerPacket : 10);
			WarLog.Info(defenseLabel.ToUpperInvariant() + " FIRE: #" + gepard.RuntimeId + " burst #" + num + " -> threat #" + targetThreat.RuntimeId + " ammoAfter=" + (gepard.Ammo - num2) + ".");
		}

		private static float3 SolveInterceptDirection(float3 shooter, float3 target, float3 targetVelocity, float projectileSpeed)
		{
			float3 x = target - shooter;
			float num = math.lengthsq(targetVelocity) - projectileSpeed * projectileSpeed;
			float num2 = 2f * math.dot(x, targetVelocity);
			float num3 = math.lengthsq(x);
			float num4 = 0f;
			if (math.abs(num) < 0.001f)
			{
				if (math.abs(num2) > 0.001f)
				{
					num4 = (0f - num3) / num2;
				}
			}
			else
			{
				float num5 = num2 * num2 - 4f * num * num3;
				if (num5 >= 0f)
				{
					float num6 = math.sqrt(num5);
					float num7 = (0f - num2 - num6) / (2f * num);
					float num8 = (0f - num2 + num6) / (2f * num);
					bool flag = num7 > 0f;
					bool flag2 = num8 > 0f;
					if (flag & flag2)
					{
						num4 = math.min(num7, num8);
					}
					else if (flag)
					{
						num4 = num7;
					}
					else if (flag2)
					{
						num4 = num8;
					}
				}
			}
			return math.normalizesafe(((num4 > 0f) ? (target + targetVelocity * num4) : target) - shooter, math.normalizesafe(x, new float3(0f, 0f, 1f)));
		}

		[Preserve]
		public GepardFireControlSystem()
		{
		}
	}
}
