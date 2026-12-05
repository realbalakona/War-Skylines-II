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
	public sealed class PatriotMissileSystem : SystemBase
	{
		private EntityQuery _missiles;

		private EntityQuery _chaffClouds;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_missiles = GetEntityQuery(ComponentType.ReadWrite<WarPatriotMissile>());
			RequireForUpdate(_missiles);
			_chaffClouds = GetEntityQuery(ComponentType.ReadOnly<WarChaffCloud>());
			WarLog.Info("PATRIOT MISSILE SYSTEM READY v0.0.14: boost/loft/physical contact retained; radar chaff can bias guidance and missed/lost interceptors physically coast into terrain impacts.");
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
			if (num > 0.08f)
			{
				num = 0.08f;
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
				WarPatriotMissile missile = EntityManager.GetComponentData<WarPatriotMissile>(entity);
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
				if (missile.FlightPhase == PatriotMissileFlightPhase.BoostClimb)
				{
					float3 x = componentData2.Value - missile.LaunchPosition;
					x.y = 0f;
					x = math.normalizesafe(x, new float3(0f, 0f, 1f));
					float3 to = math.normalizesafe(new float3(x.x * 0.16f, 1f, x.z * 0.16f), new float3(0f, 1f, 0f));
					float6 = RotateToward(float5, to, math.radians(40f) * num);
					float num2 = position.y - missile.LaunchPosition.y;
					if (missile.PhaseTime >= missile.BoostDuration || num2 >= missile.LoftHeight * 0.82f)
					{
						missile.FlightPhase = PatriotMissileFlightPhase.PitchOver;
						missile.PhaseTime = 0f;
						WarLog.Info("PATRIOT FLIGHT PHASE: missile #" + missile.RuntimeId + " BoostClimb -> PitchOver altitudeGain=" + num2.ToString("0") + "m.");
					}
				}
				else if (missile.FlightPhase == PatriotMissileFlightPhase.PitchOver)
				{
					float num3 = math.clamp(math.distance(position, componentData2.Value) / math.max(1f, missile.Speed), 0f, 3.5f);
					float3 finalAimPoint = componentData2.Value + componentData3.Velocity * num3;
					ApplyRadarCountermeasures(ref missile, chaffClouds, finalAimPoint, position, componentData2.Value, out finalAimPoint);
					float num4 = math.saturate(1f - missile.PhaseTime / math.max(0.05f, missile.PitchOverDuration));
					finalAimPoint.y += missile.LoftHeight * 0.55f * num4;
					finalAimPoint += missile.AccuracyAimOffset;
					float3 to2 = math.normalizesafe(finalAimPoint - position, float5);
					float6 = RotateToward(float5, to2, math.radians(95f) * num);
					if (missile.PhaseTime >= missile.PitchOverDuration)
					{
						missile.FlightPhase = PatriotMissileFlightPhase.TerminalGuidance;
						missile.PhaseTime = 0f;
						WarLog.Info("PATRIOT FLIGHT PHASE: missile #" + missile.RuntimeId + " PitchOver -> TerminalGuidance.");
					}
				}
				else
				{
					float num5 = math.distance(position, componentData2.Value);
					float3 finalAimPoint2 = componentData2.Value + componentData3.Velocity * math.clamp(num5 / math.max(1f, missile.Speed), 0f, 2.5f);
					ApplyRadarCountermeasures(ref missile, chaffClouds, finalAimPoint2, position, componentData2.Value, out finalAimPoint2);
					finalAimPoint2 += missile.AccuracyAimOffset;
					float3 to3 = math.normalizesafe(finalAimPoint2 - position, float5);
					float maxRadians = math.radians(missile.MaxTurnRateDegrees) * num;
					float6 = RotateToward(float5, to3, maxRadians);
				}
				missile.Velocity = float6 * missile.Speed;
				float3 float7 = position + missile.Velocity * num;
				missile.PreviousPosition = position;
				missile.Position = float7;
				missile.SmokeTimer -= num;
				if ((missile.FlightPhase != PatriotMissileFlightPhase.BoostClimb || missile.PhaseTime >= 0.2f) && DistancePointToSegment(componentData2.Value, position, float7) <= missile.HitRadius)
				{
					ResolveContact(entity, missile, componentData, componentData2.Value);
				}
				else if (InterceptorGroundImpactUtility.TryExplodeOnTerrain(EntityManager, ref missile.Position, position, missile.RuntimeId, missile.OwnerRuntimeId, "Patriot", 1f))
				{
					if (EntityManager.Exists(entity))
					{
						EntityManager.DestroyEntity(entity);
					}
				}
				else if (missile.LifeRemaining <= 0f)
				{
					ExpireMissile(entity, missile, "lifetime expired in air");
				}
				else
				{
					EntityManager.SetComponentData(entity, missile);
				}
			}
		}

		private void ApplyRadarCountermeasures(ref WarPatriotMissile missile, NativeArray<Entity> chaffClouds, float3 normalAimPoint, float3 missilePosition, float3 targetPosition, out float3 finalAimPoint)
		{
			finalAimPoint = normalAimPoint;
			if (missile.Target == Entity.Null)
			{
				return;
			}
			if (SeekerCountermeasureUtility.TryGetRadarChaffAimPoint(EntityManager, chaffClouds, missile.Target, missilePosition, targetPosition, out var aimPoint, out var cloudOwnerRuntimeId))
			{
				missile.ChaffAimPoint = aimPoint;
				missile.ChaffHoldRemaining = 0.72f;
				finalAimPoint = math.lerp(normalAimPoint, aimPoint, 0.88f);
				if (missile.ChaffDistracted == 0)
				{
					missile.ChaffDistracted = 1;
					WarLog.Info("PATRIOT CHAFF DECOY: missile #" + missile.RuntimeId + " radar seeker biased toward chaff from aircraft #" + cloudOwnerRuntimeId + ". Physical guidance remains authoritative.");
				}
			}
			else if (missile.ChaffHoldRemaining > 0f)
			{
				finalAimPoint = missile.ChaffAimPoint;
			}
			else if (missile.ChaffDistracted != 0)
			{
				missile.ChaffDistracted = 0;
				WarLog.Info("PATRIOT SEEKER REACQUIRED: missile #" + missile.RuntimeId + " returned from chaff bias to its physical target track.");
			}
		}

		private void BeginGuidanceLost(ref WarPatriotMissile missile, string reason)
		{
			if (missile.GuidanceLost == 0)
			{
				missile.GuidanceLost = 1;
				missile.GuidanceLostSeconds = 0f;
				missile.Target = Entity.Null;
				missile.ChaffDistracted = 0;
				missile.ChaffHoldRemaining = 0f;
				WarLog.Info("PATRIOT GUIDANCE LOST: missile #" + missile.RuntimeId + " patriot #" + missile.OwnerRuntimeId + " former threat #" + missile.TargetRuntimeId + " reason=" + reason + ". Interceptor continues as physical unguided body.");
			}
		}

		private bool UpdateUnguidedCoast(Entity missileEntity, ref WarPatriotMissile missile, float dt)
		{
			missile.GuidanceLostSeconds += dt;
			float3 position = missile.Position;
			missile.Velocity.y -= 29f * dt;
			missile.Velocity.x *= math.max(0.985f, 1f - 0.022f * dt);
			missile.Velocity.z *= math.max(0.985f, 1f - 0.022f * dt);
			missile.Speed = math.length(missile.Velocity);
			missile.PreviousPosition = position;
			missile.Position = position + missile.Velocity * dt;
			if (InterceptorGroundImpactUtility.TryExplodeOnTerrain(EntityManager, ref missile.Position, position, missile.RuntimeId, missile.OwnerRuntimeId, "Patriot", 1f))
			{
				if (EntityManager.Exists(missileEntity))
				{
					EntityManager.DestroyEntity(missileEntity);
				}
				return true;
			}
			if (missile.LifeRemaining <= 0f || missile.GuidanceLostSeconds >= 9f)
			{
				ExpireMissile(missileEntity, missile, (missile.LifeRemaining <= 0f) ? "unguided lifetime expired in air" : "unguided coast timeout");
				return true;
			}
			return false;
		}

		private void ResolveContact(Entity missileEntity, WarPatriotMissile missile, WarThreat threat, float3 contact)
		{
			bool flag = EntityManager.HasComponent<WarMissileThreat>(missile.Target) && (threat.Class == ThreatClass.BallisticMissile || threat.Class == ThreatClass.Hypersonic || threat.Class == ThreatClass.CruiseMissile);
			if (flag)
			{
				MissileThreatLifecycle.ArmInterceptedDebris(EntityManager, missile.Target, missile.OwnerRuntimeId, contact, "Patriot");
				threat = EntityManager.GetComponentData<WarThreat>(missile.Target);
			}
			else
			{
				threat.Durability = 0f;
				threat.State = ThreatFlightState.Terminal;
				EntityManager.SetComponentData(missile.Target, threat);
				if (threat.Kind == ThreatKind.Shahed && EntityManager.HasComponent<ThreatMotion>(missile.Target))
				{
					ThreatMotion componentData = EntityManager.GetComponentData<ThreatMotion>(missile.Target);
					quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(componentData.Velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
					float groundHeight = contact.y - 180f;
					if (TerrainHeightResolver.TrySample(contact, out var height))
					{
						groundHeight = height;
					}
					else if (EntityManager.HasComponent<ThreatGroundReference>(missile.Target))
					{
						groundHeight = EntityManager.GetComponentData<ThreatGroundReference>(missile.Target).Height;
					}
					componentData.Velocity = componentData.Velocity * 0.76f + new float3(0f, -12f, 0f);
					componentData.Speed = math.length(componentData.Velocity);
					EntityManager.SetComponentData(missile.Target, componentData);
					ShahedCrashState componentData2 = new ShahedCrashState
					{
						Rotation = rotation,
						AngularVelocityDegrees = new float3(145f + (float)(threat.RuntimeId % 5) * 23f, ((threat.RuntimeId & 1) == 0) ? 72f : (-72f), ((threat.RuntimeId & 2) == 0) ? 310f : (-310f)),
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
				else if (threat.Kind == ThreatKind.A10 && EntityManager.HasComponent<A10Threat>(missile.Target) && EntityManager.HasComponent<ThreatMotion>(missile.Target))
				{
					ThreatMotion componentData3 = EntityManager.GetComponentData<ThreatMotion>(missile.Target);
					quaternion rotation2 = quaternion.LookRotationSafe(math.normalizesafe(componentData3.Velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
					float groundHeight2 = contact.y - 300f;
					if (TerrainHeightResolver.TrySample(contact, out var height2))
					{
						groundHeight2 = height2;
					}
					componentData3.Velocity = componentData3.Velocity * 0.88f + new float3(0f, -5f, 0f);
					componentData3.Speed = math.length(componentData3.Velocity);
					EntityManager.SetComponentData(missile.Target, componentData3);
					A10CrashState componentData4 = new A10CrashState
					{
						Rotation = rotation2,
						AngularVelocityDegrees = new float3(24f + (float)(threat.RuntimeId % 4) * 6f, ((threat.RuntimeId & 1) == 0) ? 18f : (-18f), ((threat.RuntimeId & 2) == 0) ? 86f : (-86f)),
						GroundHeight = groundHeight2,
						SecondsSinceHit = 0f,
						SecondsSinceImpact = 0f,
						KillerRuntimeId = missile.OwnerRuntimeId,
						Impacted = 0
					};
					if (EntityManager.HasComponent<A10CrashState>(missile.Target))
					{
						EntityManager.SetComponentData(missile.Target, componentData4);
					}
					else
					{
						EntityManager.AddComponentData(missile.Target, componentData4);
					}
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
			if (missile.Owner != Entity.Null && EntityManager.Exists(missile.Owner) && EntityManager.HasComponent<WarPatriotInstallation>(missile.Owner))
			{
				WarPatriotInstallation componentData5 = EntityManager.GetComponentData<WarPatriotInstallation>(missile.Owner);
				componentData5.ConfirmedHits++;
				componentData5.ConfirmedKills++;
				EntityManager.SetComponentData(missile.Owner, componentData5);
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
				Scale = ((threat.Kind == ThreatKind.A10) ? 1.35f : (flag ? 1.18f : 1f)),
				MissileRuntimeId = missile.RuntimeId,
				ThreatRuntimeId = threat.RuntimeId
			});
			WarAudioService.Play3D(WarAudioCue.AirInterception, new Vector3(contact.x, contact.y, contact.z), 1f, 90f, 12500f);
			WarLog.Info("PATRIOT INTERCEPT CONTACT: patriot #" + missile.OwnerRuntimeId + " missile #" + missile.RuntimeId + " physically contacted " + threat.Class.ToString() + " threat #" + threat.RuntimeId + " at " + Format(contact) + (flag ? ". Intercepted missile debris fall begins." : ". Terminal crash begins at physical contact."));
			if (EntityManager.Exists(missileEntity))
			{
				EntityManager.DestroyEntity(missileEntity);
			}
		}

		private void ExpireMissile(Entity entity, WarPatriotMissile missile, string reason)
		{
			WarLog.Info("PATRIOT MISSILE EXPIRED: missile #" + missile.RuntimeId + " patriot #" + missile.OwnerRuntimeId + " threat #" + missile.TargetRuntimeId + " reason=" + reason + ".");
			if (EntityManager.Exists(entity))
			{
				EntityManager.DestroyEntity(entity);
			}
		}

		private static float3 RotateToward(float3 from, float3 to, float maxRadians)
		{
			float num = math.acos(math.clamp(math.dot(from, to), -1f, 1f));
			if (num <= 0.0001f || num <= maxRadians)
			{
				return to;
			}
			float t = math.saturate(maxRadians / num);
			return math.normalizesafe(math.lerp(from, to, t), to);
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

		private static string Format(float3 p)
		{
			return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
		}

		[Preserve]
		public PatriotMissileSystem()
		{
		}
	}
}
