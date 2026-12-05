using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Game.Common;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Targeting;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class A10FlightSystem : SystemBase
	{
		private sealed class MissionMemory
		{
			public float Age;

			public float NextGun;

			public float NextRocket;
		}

		private readonly Dictionary<Entity, MissionMemory> _missionAge = new Dictionary<Entity, MissionMemory>();

		private EntityQuery _aircraft;

		private EntityQuery _gepardGuns;

		private EntityQuery _pantsirGuns;

		private EntityQuery _cramGuns;

		private static int s_nextRocketId = 1;

		private static readonly float[] GunRanges = new float[4] { 1650f, 1350f, 1050f, 750f };

		private static readonly float[] RocketRanges = new float[2] { 2400f, 1800f };

		private const byte MaxAggressiveAttackPasses = 3;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_aircraft = GetEntityQuery(ComponentType.ReadWrite<WarThreat>(), ComponentType.ReadWrite<ThreatPosition>(), ComponentType.ReadWrite<ThreatMotion>(), ComponentType.ReadWrite<A10Threat>(), ComponentType.ReadWrite<AircraftDefensiveState>(), ComponentType.ReadWrite<TerrainFlightNavigation>());
			RequireForUpdate(_aircraft);
			_gepardGuns = GetEntityQuery(ComponentType.ReadOnly<WarGepardInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_pantsirGuns = GetEntityQuery(ComponentType.ReadOnly<WarPantsirInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_cramGuns = GetEntityQuery(ComponentType.ReadOnly<WarCramInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			WarLog.Info("A10 FLIGHT SYSTEM READY v0.1.1.10: nearest-value/AA target selection + aggressive repeat attack runs + 50/50 post-kill breakoff/retarget; non-attack legs route around live Gepard/Pantsir/C-RAM gun envelopes and SAM break/re-attack remains active.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_aircraft.IsEmptyIgnoreFilter)
			{
				_missionAge.Clear();
				return;
			}
			List<Entity> list = new List<Entity>();
			foreach (KeyValuePair<Entity, MissionMemory> item in _missionAge)
			{
				if (!EntityManager.Exists(item.Key))
				{
					list.Add(item.Key);
				}
			}
			foreach (Entity item2 in list)
			{
				_missionAge.Remove(item2);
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
			using NativeArray<Entity> nativeArray = _aircraft.ToEntityArray(Allocator.Temp);
			using NativeArray<Entity> gepards = _gepardGuns.ToEntityArray(Allocator.Temp);
			using NativeArray<Entity> pantsirs = _pantsirGuns.ToEntityArray(Allocator.Temp);
			using NativeArray<Entity> crams = _cramGuns.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
				if (componentData.State != ThreatFlightState.Ingress)
				{
					continue;
				}
				ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
				ThreatMotion motion = EntityManager.GetComponentData<ThreatMotion>(entity);
				A10Threat aircraft = EntityManager.GetComponentData<A10Threat>(entity);
				AircraftDefensiveState componentData3 = EntityManager.GetComponentData<AircraftDefensiveState>(entity);
				TerrainFlightNavigation navigation = EntityManager.GetComponentData<TerrainFlightNavigation>(entity);
				aircraft.PhaseClock += num;
				if (!_missionAge.TryGetValue(entity, out var value))
				{
					value = new MissionMemory();
					_missionAge[entity] = value;
				}
				float num2 = (value.Age += num);
				if (num2 >= 120f && aircraft.Phase != A10FlightPhase.Egress)
				{
					BeginEgress(ref aircraft, ref motion);
				}
				if (aircraft.Phase != A10FlightPhase.Egress && aircraft.PhaseClock > 35f)
				{
					BeginEgress(ref aircraft, ref motion);
				}
				ThreatProfile profile = null;
				ThreatRegistry.TryGet(componentData.ProfileId.ToString(), out profile);
				float num3 = ((profile != null && profile.EvasionTopSpeed > 0f) ? profile.EvasionTopSpeed : 545f);
				float num4 = ((profile != null && profile.EvasionBankLimitDegrees > 0f) ? profile.EvasionBankLimitDegrees : 78f);
				float num5 = ((profile != null && profile.EvasionLateralStrength > 0f) ? profile.EvasionLateralStrength : 0.64f);
				float num6 = ((profile != null && profile.EvasionVerticalStrength > 0f) ? profile.EvasionVerticalStrength : 0.2f);
				float num7 = ((profile != null && profile.DefensiveBreakDistance > 0f) ? profile.DefensiveBreakDistance : 3400f);
				float num8 = ((profile != null && profile.DefensiveBreakDuration > 0f) ? profile.DefensiveBreakDuration : 5.8f);
				float x = ((profile != null && profile.ReattackOrbitRadius > 0f) ? profile.ReattackOrbitRadius : 3100f);
				float angleDegrees = ((profile != null && profile.ReattackAngleDegrees > 0f) ? profile.ReattackAngleDegrees : 118f);
				byte b = (byte)((aircraft.MaxReattackAttempts > 0) ? aircraft.MaxReattackAttempts : 2);
				bool flag = aircraft.RocketsFired < RocketRanges.Length || aircraft.GunBurstsFired < GunRanges.Length;
				Entity assignedPrimaryTarget = GetAssignedPrimaryTarget(entity);
				float radius = math.max(x, GetSafeRepositionRadius(assignedPrimaryTarget));
				if (componentData3.BreakAttackRequested != 0 && aircraft.Phase != A10FlightPhase.DefensiveBreak && aircraft.Phase != A10FlightPhase.Egress)
				{
					if (flag && aircraft.ReattackAttempts < b)
					{
						BeginDefensiveBreak(ref aircraft, ref motion, componentData2.Value, componentData3, num7, componentData.RuntimeId);
					}
					else
					{
						A10FlightPhase phase = aircraft.Phase;
						BeginEgress(ref aircraft, ref motion);
						WarLog.Info("A10 DEFENSIVE EGRESS: #" + componentData.RuntimeId + " " + phase.ToString() + " -> Egress; no re-attack available (ordnance=" + flag + " attempts=" + aircraft.ReattackAttempts + "/" + b + ").");
					}
				}
				if (aircraft.Phase == A10FlightPhase.Ingress)
				{
					float num9 = math.length(aircraft.AttackPoint - componentData2.Value);
					float attackRunCommitDistance = GetAttackRunCommitDistance(assignedPrimaryTarget, 2900f);
					if (num9 <= attackRunCommitDistance)
					{
						aircraft.Phase = A10FlightPhase.AttackRun;
						aircraft.PhaseClock = 0f;
						motion.Destination = aircraft.AttackPoint;
						WarLog.Info("A10 ATTACK PHASE v0.1.1.10: #" + componentData.RuntimeId + " Ingress -> AttackRun distance=" + num9.ToString("0") + "m commit=" + attackRunCommitDistance.ToString("0") + "m; gun-envelope avoidance suspended for committed run.");
					}
				}
				if (aircraft.Phase == A10FlightPhase.DefensiveBreak)
				{
					float num10 = math.length(aircraft.DefensiveBreakPoint - componentData2.Value);
					bool flag2 = componentData3.IncomingMissileCount == 0 && componentData3.EvasionTimeRemaining <= 0.55f;
					if (num10 <= 260f && !flag2)
					{
						aircraft.DefensiveBreakPoint = ComputeDefensiveBreakPoint(componentData2.Value, motion.Velocity, componentData3, num7 * 0.72f);
						aircraft.PhaseClock = math.max(0f, num8 * 0.45f);
						motion.Destination = aircraft.DefensiveBreakPoint;
						WarLog.Info("A10 DEFENSIVE BREAK EXTEND: #" + componentData.RuntimeId + " inbound SAM pressure remains; continuing curved break leg.");
					}
					else if (((aircraft.PhaseClock >= num8) & flag2) || ((num10 <= 260f) & flag2))
					{
						if (flag && aircraft.ReattackAttempts <= b)
						{
							aircraft.RepositionPoint = ComputeRepositionPoint(componentData2.Value, aircraft.GroundTarget, componentData3.EvasionSign, radius, angleDegrees);
							aircraft.Phase = A10FlightPhase.Reposition;
							aircraft.PhaseClock = 0f;
							motion.Destination = aircraft.RepositionPoint;
							WarLog.Info("A10 DEFENSIVE REPOSITION: #" + componentData.RuntimeId + " break complete; curving around target to new attack azimuth, attempt=" + aircraft.ReattackAttempts + "/" + b + ".");
						}
						else
						{
							BeginEgress(ref aircraft, ref motion);
						}
					}
				}
				if (aircraft.Phase == A10FlightPhase.Reposition && math.length(aircraft.RepositionPoint - componentData2.Value) <= 340f)
				{
					aircraft.Phase = A10FlightPhase.ReAttack;
					aircraft.PhaseClock = 0f;
					motion.Destination = aircraft.AttackPoint;
					WarLog.Info("A10 RE-ATTACK COMMIT: #" + componentData.RuntimeId + " reached offset position; turning back toward target from new angle.");
				}
				if (aircraft.Phase == A10FlightPhase.ReAttack)
				{
					float num11 = math.length(aircraft.AttackPoint - componentData2.Value);
					float attackRunCommitDistance2 = GetAttackRunCommitDistance(assignedPrimaryTarget, 2900f);
					if (num11 <= attackRunCommitDistance2)
					{
						aircraft.Phase = A10FlightPhase.AttackRun;
						aircraft.PhaseClock = 0f;
						motion.Destination = aircraft.AttackPoint;
						WarLog.Info("A10 RE-ATTACK RUN v0.1.1.10: #" + componentData.RuntimeId + " new-azimuth attack run established distance=" + num11.ToString("0") + "m commit=" + attackRunCommitDistance2.ToString("0") + "m.");
					}
				}
				if (aircraft.Phase == A10FlightPhase.AttackRun)
				{
					float3 x2 = aircraft.GroundTarget - componentData2.Value;
					x2.y = 0f;
					float num12 = math.length(x2);
					Entity primaryTarget = assignedPrimaryTarget;
					if (num2 >= value.NextRocket && aircraft.RocketsFired < RocketRanges.Length && num12 <= RocketRanges[aircraft.RocketsFired] && math.dot(math.normalizesafe(motion.Velocity), math.normalizesafe(aircraft.GroundTarget - componentData2.Value)) > 0.9f)
					{
						SpawnRocket(entity, primaryTarget, componentData.RuntimeId, aircraft.RocketsFired, componentData2.Value, motion.Velocity, aircraft.GroundTarget);
						aircraft.RocketsFired++;
						value.NextRocket = num2 + 0.8f;
					}
					if (num2 >= value.NextGun && aircraft.GunBurstsFired < GunRanges.Length && num12 <= GunRanges[aircraft.GunBurstsFired] && math.dot(math.normalizesafe(motion.Velocity), math.normalizesafe(aircraft.GroundTarget - componentData2.Value)) > 0.94f)
					{
						SpawnGunBurst(entity, primaryTarget, componentData.RuntimeId, aircraft.GunBurstsFired, componentData2.Value, aircraft.GroundTarget);
						aircraft.GunBurstsFired++;
						value.NextGun = num2 + 0.35f;
					}
					float num13 = math.length(aircraft.AttackPoint - componentData2.Value);
					float3 float5 = math.normalizesafe(motion.Velocity, new float3(0f, 0f, 1f));
					float3 float6 = aircraft.GroundTarget - componentData2.Value;
					bool flag3 = math.dot(new float3(float5.x, 0f, float5.z), new float3(float6.x, 0f, float6.z)) < 0f;
					if ((num13 <= 150f) | flag3)
					{
						aircraft.AttackPassesCompleted++;
						HandleCompletedAttackPass(entity, componentData.RuntimeId, componentData2.Value, ref aircraft, ref motion, ref navigation, componentData3, primaryTarget);
					}
				}
				float3 destination = GetDestination(aircraft);
				float3 x3 = destination - componentData2.Value;
				float num14 = math.length(x3);
				bool flag4 = aircraft.Phase == A10FlightPhase.DefensiveBreak || componentData3.EvasionTimeRemaining > 0f || componentData3.IncomingMissileCount > 0;
				float num15;
				if (aircraft.Phase == A10FlightPhase.DefensiveBreak)
				{
					num15 = num3;
				}
				else if (aircraft.Phase == A10FlightPhase.Reposition)
				{
					num15 = math.max(495f, num3 * 0.94f);
				}
				else if (aircraft.Phase == A10FlightPhase.ReAttack)
				{
					num15 = 470f;
				}
				else if (aircraft.Phase == A10FlightPhase.AttackRun)
				{
					num15 = 350f;
				}
				else
				{
					num15 = ((aircraft.Phase != A10FlightPhase.Egress) ? 412.5f : 450f);
				}
				if (flag4)
				{
					num15 = math.max(num15, num3);
				}
				motion.Speed = math.lerp(motion.Speed, num15, math.saturate(num * (flag4 ? 3.8f : 1.8f)));
				float num16 = math.max(1f, motion.Speed) * num;
				if (aircraft.Phase == A10FlightPhase.Egress && (num14 <= math.max(350f, num16) || aircraft.PhaseClock > 45f))
				{
					componentData.State = ThreatFlightState.Escaped;
					componentData2.Value = destination;
					motion.DistanceRemaining = 0f;
					EntityManager.SetComponentData(entity, componentData);
					EntityManager.SetComponentData(entity, componentData2);
					EntityManager.SetComponentData(entity, motion);
					EntityManager.SetComponentData(entity, aircraft);
					WarEventBus.Publish(EntityManager, new WarEvent
					{
						Type = WarEventType.ThreatEscaped,
						SubjectId = componentData.RuntimeId,
						RelatedId = 2,
						Position = componentData2.Value,
						Value = 0f,
						Wave = componentData.WaveNumber
					});
					WarLog.Info("A10 EGRESS COMPLETE: #" + componentData.RuntimeId + " left the combat area after mission/defensive cycle.");
					EntityManager.DestroyEntity(entity);
					continue;
				}
				float3 float7 = math.normalizesafe(x3, new float3(0f, 0f, 1f));
				float3 start = math.normalizesafe(motion.Velocity, float7);
				float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
				float3 float8 = destination - componentData2.Value;
				float num17 = math.length(new float2(float8.x, float8.z));
				int num18;
				if (aircraft.Phase == A10FlightPhase.AttackRun)
				{
					num18 = ((num17 < 620f) ? 1 : 0);
					if (num18 != 0)
					{
						goto IL_0e4a;
					}
				}
				else
				{
					num18 = 0;
				}
				if (navigation.Valid == 0 || realtimeSinceStartup >= navigation.NextSampleTime)
				{
					if (TerrainFlightAvoidance.Sample(clearance: (aircraft.Phase == A10FlightPhase.AttackRun) ? 145f : 360f, lookAhead: (aircraft.Phase == A10FlightPhase.AttackRun) ? 620f : 1280f, lateralProbe: (aircraft.Phase == A10FlightPhase.AttackRun) ? 230f : 520f, position: componentData2.Value, velocity: motion.Velocity, destination: destination, terminalBlendDistance: (aircraft.Phase == A10FlightPhase.AttackRun) ? 900f : 1500f, desiredAltitude: out var desiredAltitude, minimumAltitude: out var minimumAltitude, avoidanceBias: out var avoidanceBias))
					{
						navigation.DesiredAltitude = desiredAltitude;
						navigation.MinimumAltitude = minimumAltitude;
						navigation.AvoidanceBias = avoidanceBias;
						navigation.Valid = 1;
					}
					navigation.NextSampleTime = realtimeSinceStartup + 0.32f + (float)(componentData.RuntimeId % 7) * 0.018f;
				}
				goto IL_0e4a;
				IL_0e4a:
				float num19 = ((componentData3.EvasionSign == 0f) ? 1f : componentData3.EvasionSign);
				if (aircraft.Phase == A10FlightPhase.DefensiveBreak)
				{
					float3 float9 = math.normalizesafe(math.cross(y: math.normalizesafe(new float3(start.x, 0f, start.z), new float3(0f, 0f, 1f)), x: new float3(0f, 1f, 0f)), new float3(1f, 0f, 0f));
					float num20 = math.sin(componentData3.EvasionClock * 1.15f) * num5 * 0.2f * num19;
					float y = 0.01f + math.sin(componentData3.EvasionClock * 1.35f) * num6 * 0.06f;
					float7 = math.normalizesafe(float7 + float9 * num20 + new float3(0f, y, 0f), float7);
				}
				else if (flag4)
				{
					float3 float10 = math.normalizesafe(math.cross(y: math.normalizesafe(new float3(start.x, 0f, start.z), new float3(0f, 0f, 1f)), x: new float3(0f, 1f, 0f)), new float3(1f, 0f, 0f));
					float num21 = (math.sin(componentData3.EvasionClock * 3f) * 0.7f + math.sin(componentData3.EvasionClock * 5.8f) * 0.3f) * num5 * num19;
					float y2 = 0.008f + math.cos(componentData3.EvasionClock * 2.4f) * num6 * 0.09f;
					float7 = math.normalizesafe(float7 + float10 * num21 + new float3(0f, y2, 0f), float7);
				}
				if (aircraft.Phase != A10FlightPhase.AttackRun && aircraft.Phase != A10FlightPhase.Egress && TryComputeGunRangeAvoidance(componentData2.Value, destination, componentData.RuntimeId, gepards, pantsirs, crams, out var avoidance, out var pressure))
				{
					float num22 = math.lerp(0.7f, 1.65f, pressure);
					float7 = math.normalizesafe(float7 + avoidance * num22, float7);
				}
				if (num18 == 0 && navigation.Valid != 0)
				{
					float3 float11 = TerrainFlightAvoidance.Apply(verticalStrength: (aircraft.Phase == A10FlightPhase.AttackRun) ? 0.42f : 0.62f, baseDirection: float7, position: componentData2.Value, desiredAltitude: navigation.DesiredAltitude, avoidanceBias: navigation.AvoidanceBias);
					float7 = math.normalizesafe(math.lerp(float7, float11, (aircraft.Phase == A10FlightPhase.AttackRun) ? 0.62f : 0.88f), float11);
				}
				float num23;
				if (aircraft.Phase == A10FlightPhase.DefensiveBreak)
				{
					num23 = 1.18f;
				}
				else if (aircraft.Phase == A10FlightPhase.Reposition)
				{
					num23 = 1.55f;
				}
				else if (aircraft.Phase != A10FlightPhase.ReAttack)
				{
					if (flag4)
					{
						num23 = 4.2f;
					}
					else
					{
						num23 = ((aircraft.Phase == A10FlightPhase.AttackRun) ? 3f : 2.2f);
					}
				}
				else
				{
					num23 = 1.85f;
				}
				float3 direction = math.normalizesafe(math.lerp(t: math.saturate(num * num23), start: start, end: float7), float7);
				if (aircraft.Phase == A10FlightPhase.DefensiveBreak)
				{
					direction = ClampFlightPathPitch(direction, 4f, 4f);
				}
				else if (aircraft.Phase == A10FlightPhase.Reposition)
				{
					direction = ClampFlightPathPitch(direction, 5f, 5f);
				}
				else if (aircraft.Phase == A10FlightPhase.ReAttack)
				{
					direction = ClampFlightPathPitch(direction, 6f, 8f);
				}
				else if (aircraft.Phase == A10FlightPhase.AttackRun)
				{
					direction = ClampFlightPathPitch(direction, 9f, 13f);
				}
				else
				{
					direction = ((!flag4) ? ClampFlightPathPitch(direction, 7f, 7f) : ClampFlightPathPitch(direction, 5f, 5f));
				}
				float num24 = start.x * direction.z - start.z * direction.x;
				float num25;
				if (flag4)
				{
					num25 = num4;
				}
				else
				{
					num25 = ((aircraft.Phase == A10FlightPhase.Reposition) ? 62f : 38f);
				}
				float num26 = math.clamp((0f - num24) * ((aircraft.Phase == A10FlightPhase.DefensiveBreak) ? 260f : 110f), 0f - num25, num25);
				if (aircraft.Phase == A10FlightPhase.DefensiveBreak && math.abs(num26) < num25 * 0.72f)
				{
					num26 = (0f - num19) * num25 * 0.82f;
				}
				aircraft.BankDegrees = math.lerp(aircraft.BankDegrees, num26, math.saturate(num * ((aircraft.Phase == A10FlightPhase.DefensiveBreak) ? 2.1f : 3.2f)));
				motion.Velocity = direction * motion.Speed;
				motion.DistanceRemaining = math.max(0f, num14 - num16);
				componentData2.Value += motion.Velocity * num;
				if (num18 == 0 && navigation.Valid != 0 && componentData2.Value.y < navigation.MinimumAltitude)
				{
					componentData2.Value.y = navigation.MinimumAltitude;
				}
				EntityManager.SetComponentData(entity, componentData2);
				EntityManager.SetComponentData(entity, motion);
				EntityManager.SetComponentData(entity, aircraft);
				EntityManager.SetComponentData(entity, navigation);
			}
		}

		private Entity GetAssignedPrimaryTarget(Entity aircraftEntity)
		{
			if (aircraftEntity == Entity.Null || !EntityManager.Exists(aircraftEntity) || !EntityManager.HasComponent<WarStrategicTargetAssignment>(aircraftEntity))
			{
				return Entity.Null;
			}
			return EntityManager.GetComponentData<WarStrategicTargetAssignment>(aircraftEntity).Target;
		}

		private bool IsMissionTargetDestroyed(Entity target)
		{
			if (target == Entity.Null)
			{
				return false;
			}
			if (!EntityManager.Exists(target))
			{
				return true;
			}
			if (EntityManager.HasComponent<Deleted>(target) || EntityManager.HasComponent<Destroyed>(target))
			{
				return true;
			}
			if (EntityManager.HasComponent<WarStrategicDamage>(target))
			{
				return EntityManager.GetComponentData<WarStrategicDamage>(target).State == StrategicDamageState.Destroyed;
			}
			return false;
		}

		private void HandleCompletedAttackPass(Entity aircraftEntity, int runtimeId, float3 position, ref A10Threat aircraft, ref ThreatMotion motion, ref TerrainFlightNavigation navigation, AircraftDefensiveState defense, Entity primaryTarget)
		{
			if (aircraft.GunBurstsFired >= GunRanges.Length && aircraft.RocketsFired >= RocketRanges.Length)
			{
				BeginEgress(ref aircraft, ref motion);
			}
			else if (primaryTarget != Entity.Null && IsMissionTargetDestroyed(primaryTarget))
			{
				aircraft.TargetsDestroyed++;
				Entity target;
				float3 position2;
				string name;
				StrategicTargetKind kind;
				if (ShouldBreakOffAfterKill(runtimeId, aircraft.TargetsDestroyed))
				{
					BeginEgress(ref aircraft, ref motion);
					WarLog.Info("A10 TARGET DESTROYED: #" + runtimeId + " kill=" + aircraft.TargetsDestroyed + " -> 50/50 result BREAK OFF; leaving map.");
				}
				else if (StrategicTargetingSystem.TryChooseClosestForA10(position, primaryTarget, out target, out position2, out name, out kind))
				{
					if (TerrainHeightResolver.TrySample(position2, out var height))
					{
						position2.y = height + 0.35f;
					}
					aircraft.GroundTarget = position2;
					aircraft.AttackPoint = new float3(position2.x, position2.y + 205f, position2.z);
					ThreatSpawnRouter.AttachStrategicAssignment(EntityManager, aircraftEntity, strategic: true, target, position2, name, kind);
					BeginAggressiveReposition(ref aircraft, ref motion, ref navigation, position, defense.EvasionSign, runtimeId, target, "new target '" + name + "'");
					WarLog.Info("A10 TARGET DESTROYED: #" + runtimeId + " kill=" + aircraft.TargetsDestroyed + " -> 50/50 result CONTINUE; retargeted closest " + kind.ToString() + " '" + name + "'.");
				}
				else
				{
					BeginEgress(ref aircraft, ref motion);
					WarLog.Info("A10 TARGET DESTROYED: #" + runtimeId + " chose to continue but no valid high-value/AA target remains -> Egress.");
				}
			}
			else if (primaryTarget != Entity.Null && aircraft.AttackPassesCompleted < 3 && (aircraft.GunBurstsFired < GunRanges.Length || aircraft.RocketsFired < RocketRanges.Length))
			{
				BeginAggressiveReposition(ref aircraft, ref motion, ref navigation, position, defense.EvasionSign, runtimeId, primaryTarget, "target still operational");
				WarLog.Info("A10 AGGRESSIVE PURSUIT: #" + runtimeId + " pass=" + aircraft.AttackPassesCompleted + " target survived; committing another attack run.");
			}
			else
			{
				BeginEgress(ref aircraft, ref motion);
				WarLog.Info("A10 ATTACK PHASE: #" + runtimeId + " AttackRun -> Egress passes=" + aircraft.AttackPassesCompleted + " gunBursts=" + aircraft.GunBurstsFired + " rockets=" + aircraft.RocketsFired + ".");
			}
		}

		private void BeginAggressiveReposition(ref A10Threat aircraft, ref ThreatMotion motion, ref TerrainFlightNavigation navigation, float3 position, float evasionSign, int runtimeId, Entity missionTarget, string reason)
		{
			float num = evasionSign;
			if (num == 0f)
			{
				num = ((((runtimeId + aircraft.AttackPassesCompleted) & 1) == 0) ? 1f : (-1f));
			}
			float safeRepositionRadius = GetSafeRepositionRadius(missionTarget);
			aircraft.RepositionPoint = ComputeRepositionPoint(position, aircraft.GroundTarget, num, safeRepositionRadius, 112f);
			aircraft.Phase = A10FlightPhase.Reposition;
			aircraft.PhaseClock = 0f;
			motion.Destination = aircraft.RepositionPoint;
			navigation.Valid = 0;
			WarLog.Info("A10 MISSION REPOSITION v0.1.1.10: #" + runtimeId + " " + reason + "; orbitRadius=" + safeRepositionRadius.ToString("0") + "m keeps the setup leg outside target gun range before the next committed run.");
		}

		private float GetSafeRepositionRadius(Entity target)
		{
			if (TryGetLiveGunRange(target, out var range))
			{
				return math.max(3100f, range + 650f);
			}
			return 3100f;
		}

		private float GetAttackRunCommitDistance(Entity target, float minimumDistance)
		{
			if (TryGetLiveGunRange(target, out var range))
			{
				return math.max(minimumDistance, range + 650f);
			}
			return minimumDistance;
		}

		private bool TryGetLiveGunRange(Entity entity, out float range)
		{
			range = 0f;
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				return false;
			}
			if (EntityManager.HasComponent<Deleted>(entity) || EntityManager.HasComponent<Destroyed>(entity))
			{
				return false;
			}
			if (EntityManager.HasComponent<WarStrategicDamage>(entity) && EntityManager.GetComponentData<WarStrategicDamage>(entity).State == StrategicDamageState.Destroyed)
			{
				return false;
			}
			if (EntityManager.HasComponent<WarGepardInstallation>(entity))
			{
				WarGepardInstallation componentData = EntityManager.GetComponentData<WarGepardInstallation>(entity);
				if (componentData.State == DefenseCombatState.Disabled || componentData.Ammo <= 0)
				{
					return false;
				}
				range = math.max(0f, componentData.EngagementRange);
				return range > 1f;
			}
			if (EntityManager.HasComponent<WarPantsirInstallation>(entity))
			{
				WarPantsirInstallation componentData2 = EntityManager.GetComponentData<WarPantsirInstallation>(entity);
				if (componentData2.State == AdvancedDefenseState.Disabled || componentData2.GunAmmo <= 0)
				{
					return false;
				}
				range = math.max(0f, componentData2.GunRange);
				return range > 1f;
			}
			if (EntityManager.HasComponent<WarCramInstallation>(entity))
			{
				WarCramInstallation componentData3 = EntityManager.GetComponentData<WarCramInstallation>(entity);
				if (componentData3.State == AdvancedDefenseState.Disabled || componentData3.GunAmmo <= 0)
				{
					return false;
				}
				range = math.max(0f, componentData3.GunRange);
				return range > 1f;
			}
			return false;
		}

		private bool TryComputeGunRangeAvoidance(float3 position, float3 destination, int runtimeId, NativeArray<Entity> gepards, NativeArray<Entity> pantsirs, NativeArray<Entity> crams, out float3 avoidance, out float pressure)
		{
			float3 accumulated = float3.zero;
			pressure = 0f;
			bool active = false;
			AccumulateGunAvoidance(gepards, position, destination, runtimeId, ref accumulated, ref pressure, ref active);
			AccumulateGunAvoidance(pantsirs, position, destination, runtimeId, ref accumulated, ref pressure, ref active);
			AccumulateGunAvoidance(crams, position, destination, runtimeId, ref accumulated, ref pressure, ref active);
			avoidance = (active ? math.normalizesafe(accumulated, new float3(1f, 0f, 0f)) : float3.zero);
			avoidance.y = 0f;
			return active;
		}

		private void AccumulateGunAvoidance(NativeArray<Entity> guns, float3 position, float3 destination, int runtimeId, ref float3 accumulated, ref float pressure, ref bool active)
		{
			float2 float5 = new float2(position.x, position.z);
			float2 float6 = new float2(destination.x - position.x, destination.z - position.z);
			float num = math.length(float6);
			float2 float7 = ((num > 0.01f) ? (float6 / num) : new float2(0f, 1f));
			float num2 = math.min(1900f, math.max(800f, num));
			float2 b = float5 + float7 * num2;
			for (int i = 0; i < guns.Length; i++)
			{
				Entity entity = guns[i];
				if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<DefensePosition>(entity) || !TryGetLiveGunRange(entity, out var range))
				{
					continue;
				}
				DefensePosition componentData = EntityManager.GetComponentData<DefensePosition>(entity);
				float2 float8 = new float2(componentData.Value.x, componentData.Value.z);
				float num3 = range + 520f;
				float num4 = math.distance(float5, float8);
				float y = DistancePointToSegment(float8, float5, b, out var closest);
				float num5 = math.min(num4, y);
				if (!(num5 >= num3))
				{
					active = true;
					float num6 = math.saturate((num3 - num5) / math.max(1f, num3 * 0.55f));
					pressure = math.max(pressure, num6);
					float2 x = ((num4 < num3) ? float5 : closest) - float8;
					float num7 = math.length(x);
					if (num7 < 0.01f)
					{
						float num8 = ((((runtimeId + entity.Index) & 1) == 0) ? 1f : (-1f));
						x = new float2((0f - float7.y) * num8, float7.x * num8);
					}
					else
					{
						x /= num7;
					}
					float2 float9 = new float2(0f - x.y, x.x);
					if (math.dot(float9, float7) < 0f)
					{
						float9 = -float9;
					}
					float num9 = ((num4 < num3) ? 1f : 0f);
					float num10 = 0.7f + num6 * 1.45f + num9 * 0.45f;
					float num11 = 1.15f + (1f - num6) * 0.45f;
					accumulated += new float3(x.x * num10 + float9.x * num11, 0f, x.y * num10 + float9.y * num11);
				}
			}
		}

		private static float DistancePointToSegment(float2 point, float2 a, float2 b, out float2 closest)
		{
			float2 float5 = b - a;
			float num = math.lengthsq(float5);
			if (num <= 0.0001f)
			{
				closest = a;
				return math.distance(point, a);
			}
			float num2 = math.saturate(math.dot(point - a, float5) / num);
			closest = a + float5 * num2;
			return math.distance(point, closest);
		}

		private static bool ShouldBreakOffAfterKill(int runtimeId, int kills)
		{
			int num = (runtimeId * 73856093) ^ (kills * 19349663);
			uint num2 = ((uint)num ^ ((uint)num >> 16)) * 2146121005;
			return ((num2 ^ (num2 >> 15)) & 1) == 0;
		}

		private static void BeginDefensiveBreak(ref A10Threat aircraft, ref ThreatMotion motion, float3 position, AircraftDefensiveState defense, float breakDistance, int runtimeId)
		{
			A10FlightPhase phase = aircraft.Phase;
			aircraft.ReattackAttempts++;
			aircraft.Phase = A10FlightPhase.DefensiveBreak;
			aircraft.PhaseClock = 0f;
			aircraft.DefensiveBreakPoint = ComputeDefensiveBreakPoint(position, motion.Velocity, defense, breakDistance);
			motion.Destination = aircraft.DefensiveBreakPoint;
			WarLog.Info("A10 DEFENSIVE BREAK: #" + runtimeId + " " + phase.ToString() + " -> DefensiveBreak; long perpendicular curve armed, reattackAttempt=" + aircraft.ReattackAttempts + ".");
		}

		private static void BeginEgress(ref A10Threat aircraft, ref ThreatMotion motion)
		{
			aircraft.Phase = A10FlightPhase.Egress;
			aircraft.PhaseClock = 0f;
			motion.Destination = aircraft.EgressPoint;
		}

		private static float3 GetDestination(A10Threat aircraft)
		{
			if (aircraft.Phase == A10FlightPhase.DefensiveBreak)
			{
				return aircraft.DefensiveBreakPoint;
			}
			if (aircraft.Phase == A10FlightPhase.Reposition)
			{
				return aircraft.RepositionPoint;
			}
			if (aircraft.Phase == A10FlightPhase.Egress)
			{
				return aircraft.EgressPoint;
			}
			return aircraft.AttackPoint;
		}

		private static float3 ComputeDefensiveBreakPoint(float3 position, float3 velocity, AircraftDefensiveState defense, float distance)
		{
			float num = ((defense.EvasionSign == 0f) ? 1f : defense.EvasionSign);
			float3 float5 = math.normalizesafe(new float3(velocity.x, 0f, velocity.z), new float3(0f, 0f, 1f));
			float3 x = position - defense.PrimaryThreatPosition;
			x.y = 0f;
			x = math.normalizesafe(x, -float5);
			float3 float6 = math.normalizesafe(math.cross(new float3(0f, 1f, 0f), x), new float3(1f, 0f, 0f)) * num;
			float3 float7 = math.normalizesafe(float6 * 0.84f + float5 * 0.34f + x * 0.2f, float6);
			return position + float7 * distance + new float3(0f, 55f, 0f);
		}

		private static float3 ComputeRepositionPoint(float3 position, float3 groundTarget, float evasionSign, float radius, float angleDegrees)
		{
			float num = ((evasionSign == 0f) ? 1f : evasionSign);
			float3 x = position - groundTarget;
			x.y = 0f;
			x = math.normalizesafe(x, new float3(0f, 0f, 1f));
			float x2 = math.radians(angleDegrees * num);
			float num2 = math.cos(x2);
			float num3 = math.sin(x2);
			float3 float5 = new float3(x.x * num2 - x.z * num3, 0f, x.x * num3 + x.z * num2);
			float y = math.max(position.y + 20f, groundTarget.y + 260f);
			return new float3(groundTarget.x + float5.x * radius, y, groundTarget.z + float5.z * radius);
		}

		private static float3 ClampFlightPathPitch(float3 direction, float maxUpDegrees, float maxDownDegrees)
		{
			float3 x = math.normalizesafe(direction, new float3(0f, 0f, 1f));
			float num = math.max(0.001f, math.length(new float2(x.x, x.z)));
			float upperBound = math.tan(math.radians(maxUpDegrees)) * num;
			float num2 = math.tan(math.radians(maxDownDegrees)) * num;
			x.y = math.clamp(x.y, 0f - num2, upperBound);
			return math.normalizesafe(x, new float3(0f, 0f, 1f));
		}

		private void SpawnGunBurst(Entity owner, Entity primaryTarget, int ownerRuntimeId, int burstIndex, float3 origin, float3 groundTarget)
		{
			float3 float5 = DeterministicSpread(ownerRuntimeId, burstIndex, 17f);
			float3 float6 = groundTarget + float5;
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarA10GunBurstVisualRequest>(entity);
			EntityManager.SetName(entity, "WSII A-10 GAU-8 Burst #" + ownerRuntimeId + "/" + (burstIndex + 1));
			EntityManager.SetComponentData(entity, new WarA10GunBurstVisualRequest
			{
				OwnerRuntimeId = ownerRuntimeId,
				Origin = origin,
				TargetPoint = float6,
				Scale = 1f
			});
			NativeImpactConsequenceBridge.Enqueue(float6, NativeImpactKind.AircraftGunStrike, owner, primaryTarget);
			WarLog.Info("A10 GAU8 BURST: aircraft #" + ownerRuntimeId + " burst=" + (burstIndex + 1) + " target=" + Format(float6) + " strategic=" + ((primaryTarget != Entity.Null) ? primaryTarget.Index.ToString() : "none") + ".");
		}

		private void SpawnRocket(Entity owner, Entity primaryTarget, int ownerRuntimeId, int rocketIndex, float3 origin, float3 aircraftVelocity, float3 groundTarget)
		{
			float3 float5 = DeterministicSpread(ownerRuntimeId + 91, rocketIndex, 24f);
			float3 float6 = groundTarget + float5;
			float3 float7 = math.normalizesafe(float6 - origin, math.normalizesafe(aircraftVelocity, new float3(0f, -0.15f, 1f)));
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarA10Rocket>(entity);
			int runtimeId = s_nextRocketId++;
			EntityManager.SetName(entity, "WSII A-10 Light Rocket #" + runtimeId);
			EntityManager.SetComponentData(entity, new WarA10Rocket
			{
				RuntimeId = runtimeId,
				OwnerRuntimeId = ownerRuntimeId,
				Owner = owner,
				PrimaryTarget = primaryTarget,
				Position = origin,
				PreviousPosition = origin,
				Velocity = float7 * 640f,
				TargetPoint = float6,
				LifeRemaining = 8f
			});
			WarLog.Info("A10 ROCKET LAUNCH: aircraft #" + ownerRuntimeId + " rocket #" + runtimeId + " slot=" + (rocketIndex + 1) + " target=" + Format(float6) + " speed=640m/s.");
		}

		private static float3 DeterministicSpread(int a, int b, float radius)
		{
			int num = (a * 73856093) ^ ((b + 1) * 19349663);
			float x = ((float)(uint)(num & 0x3FF) / 1023f * 2f - 1f) * radius;
			float z = ((float)(((uint)num >> 10) & 0x3FF) / 1023f * 2f - 1f) * radius;
			return new float3(x, 0f, z);
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + "," + value.y.ToString("0.0") + "," + value.z.ToString("0.0") + ")";
		}

		[Preserve]
		public A10FlightSystem()
		{
		}
	}
}
