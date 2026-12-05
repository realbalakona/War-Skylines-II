using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Conflict;
using WarSkylinesII.Core;
using WarSkylinesII.Targeting;

namespace WarSkylinesII.Threats
{
	public static class ThreatSpawnRouter
	{
		private static readonly Dictionary<string, ThreatSpawnHandler> ExtensionHandlers = new Dictionary<string, ThreatSpawnHandler>();

		public static void Register(string profileId, ThreatSpawnHandler handler)
		{
			if (!string.IsNullOrEmpty(profileId) && handler != null)
			{
				ExtensionHandlers[profileId] = handler;
			}
		}

		public static Entity Spawn(EntityManager entityManager, string profileId, ThreatSpawnContext context)
		{
			if (ExtensionHandlers.TryGetValue(profileId, out var value) && value != null)
			{
				return value(entityManager, context);
			}
			float3 float5 = math.normalizesafe(new float3(context.Direction.x, 0f, context.Direction.z), new float3(0f, 0f, 1f));
			float3 float6 = math.normalizesafe(math.cross(new float3(0f, 1f, 0f), float5), new float3(1f, 0f, 0f));
			float num = (float)(context.SequenceIndex % 7 - 3) * 72f;
			float3 float7 = context.Anchor + float6 * num;
			bool forceSelection = context.WaveNumber > 0;
			bool flag = StrategicTargetingSystem.TryChooseForThreat(profileId, context.Anchor, context.WaveNumber, context.SequenceIndex, forceSelection, out var target, out var position, out var name, out var kind);
			switch (profileId)
			{
			case "glide_bomb":
			{
				float3 float10 = (flag ? position : (float7 + float5 * 1200f));
				float3 start3 = float10 - float5 * 6500f + float6 * num;
				start3.y = math.max(context.Anchor.y, float10.y) + 1800f;
				Entity entity4 = MissileThreatSpawnService.SpawnGlideBomb(entityManager, start3, float10);
				AttachStrategicAssignment(entityManager, entity4, flag, target, position, name, kind);
				return entity4;
			}
			case "cruise_missile":
			{
				float3 start2 = float7 - float5 * 6500f;
				start2.y = context.Anchor.y + 150f;
				float3 target2 = (flag ? position : (float7 + float5 * 1200f));
				Entity entity3 = MissileThreatSpawnService.SpawnCruise(entityManager, start2, target2);
				AttachStrategicAssignment(entityManager, entity3, flag, target, position, name, kind);
				return entity3;
			}
			case "shahed136":
			case "shahed238":
			case "shahed":
			{
				ShahedVariant shahedVariant = ((!(profileId == "shahed238")) ? ShahedVariant.Shahed136 : ShahedVariant.Shahed238);
				float num2 = (float)(context.SequenceIndex % 11 - 5) * 92f;
				DroneSwarmSlot droneSwarmSlot = default;
				if (context.SwarmCohorts)
				{
					droneSwarmSlot = DroneSwarmRules.Slot(context.SwarmSeed, context.SwarmSlot);
					float num3 = math.sin(droneSwarmSlot.ApproachRadians);
					float num4 = math.cos(droneSwarmSlot.ApproachRadians);
					float5 = math.normalizesafe(float5 * num4 + float6 * num3, float5);
					float6 = math.normalizesafe(math.cross(new float3(0f, 1f, 0f), float5), float6);
					num2 = droneSwarmSlot.LateralMetres;
				}
				float3 float11 = context.Anchor + float6 * num2;
				float num5 = (context.SwarmCohorts ? droneSwarmSlot.DepthMetres : ((float)(context.SequenceIndex % 3) * 160f));
				float3 start5 = float11 - float5 * (4300f + num5);
				float3 float12 = (flag ? position : (float11 + float5 * 4300f));
				start5.y = context.Anchor.y + 240f + (context.SwarmCohorts ? droneSwarmSlot.AltitudeMetres : ((float)(context.SequenceIndex % 3) * 22f));
				if (!flag)
				{
					float12.y = start5.y;
				}
				else
				{
					float12.y += 1.5f;
				}
				Entity entity6 = ShahedSpawnService.Spawn(entityManager, start5, float12, shahedVariant, context.Anchor.y);
				if (entity6 != Entity.Null && entityManager.Exists(entity6) && context.WaveNumber > 0)
				{
					entityManager.AddComponent<ShahedSwarmMember>(entity6);
					float phase = (context.SwarmCohorts ? droneSwarmSlot.Phase : ((float)(context.SequenceIndex % 17) * 0.71f + (float)(context.WaveNumber % 11) * 0.39f));
					entityManager.SetComponentData(entity6, new ShahedSwarmMember
					{
						WaveNumber = context.WaveNumber,
						SlotIndex = context.SequenceIndex,
						Phase = phase,
						WeaveStrength = ((shahedVariant == ShahedVariant.Shahed136) ? 0.075f : 0.045f),
						WeaveFrequency = ((shahedVariant == ShahedVariant.Shahed136) ? 0.58f : 0.74f),
						AltitudeStrength = ((shahedVariant == ShahedVariant.Shahed136) ? 0.03f : 0.02f)
					});
				}
				AttachStrategicAssignment(entityManager, entity6, flag, target, float12, name, kind);
				return entity6;
			}
			case "a10":
			{
				float3 float8 = float7 - float5 * (6500f + (float)(context.SequenceIndex % 2) * 450f);
				float8.y = context.Anchor.y + 520f + (float)(context.SequenceIndex % 2) * 85f;
				flag = StrategicTargetingSystem.TryChooseClosestForA10(float8, Entity.Null, out target, out position, out name, out kind);
				float3 float9 = (flag ? position : (float7 + float5 * 120f));
				if (!flag)
				{
					float9.y = context.Anchor.y;
				}
				float3 destination = float7 + float5 * 6500f;
				destination.y = float8.y;
				Entity entity2 = A10SpawnService.Spawn(entityManager, float8, float9, destination, context.Anchor.y);
				AttachStrategicAssignment(entityManager, entity2, flag, target, float9, name, kind);
				return entity2;
			}
			case "ballistic_missile":
			{
				float3 start4 = float7 - float5 * (7200f + (float)(context.SequenceIndex % 3) * 500f);
				start4.y = context.Anchor.y + 820f + (float)(context.SequenceIndex % 3) * 160f;
				float3 impactPoint2 = (flag ? position : (float7 + float6 * num * 0.35f));
				if (!flag)
				{
					impactPoint2.y = context.Anchor.y;
				}
				float accuracyHitRadius2 = ((flag && kind == StrategicTargetKind.WarDefense) ? 45f : 80f);
				Entity entity5 = MissileThreatSpawnService.SpawnBallistic(entityManager, start4, impactPoint2, accuracyHitRadius2);
				AttachStrategicAssignment(entityManager, entity5, flag, target, position, name, kind);
				return entity5;
			}
			case "hypersonic_missile":
			{
				float3 start = float7 - float5 * (7600f + (float)(context.SequenceIndex % 3) * 600f);
				start.y = context.Anchor.y + 980f + (float)(context.SequenceIndex % 3) * 90f;
				float3 impactPoint = (flag ? position : (float7 + float6 * num * 0.4f));
				if (!flag)
				{
					impactPoint.y = context.Anchor.y;
				}
				float accuracyHitRadius = ((flag && kind == StrategicTargetKind.WarDefense) ? 45f : 80f);
				Entity entity = MissileThreatSpawnService.SpawnHypersonic(entityManager, start, impactPoint, accuracyHitRadius);
				AttachStrategicAssignment(entityManager, entity, flag, target, position, name, kind);
				return entity;
			}
			default:
				WarLog.Warn("THREAT SPAWN ROUTER: no spawn handler registered for profile='" + profileId + "'. A submod can register one through WarSkylinesExtensionApi.RegisterThreatSpawner().");
				return Entity.Null;
			}
		}

		public static bool TryAssignStrategicTarget(EntityManager entityManager, Entity spawned, string profileId, float3 anchor, int wave, int sequence, bool forceSelection)
		{
			if (spawned == Entity.Null || !entityManager.Exists(spawned))
			{
				return false;
			}
			if (!StrategicTargetingSystem.TryChooseForThreat(profileId, anchor, wave, sequence, forceSelection, out var target, out var position, out var name, out var kind))
			{
				return false;
			}
			switch (profileId)
			{
			case "shahed136":
			case "shahed238":
			case "shahed":
				if (entityManager.HasComponent<ThreatMotion>(spawned))
				{
					ThreatMotion componentData = entityManager.GetComponentData<ThreatMotion>(spawned);
					componentData.Destination = position;
					componentData.Destination.y += 1.5f;
					if (entityManager.HasComponent<ThreatPosition>(spawned))
					{
						componentData.DistanceRemaining = math.distance(entityManager.GetComponentData<ThreatPosition>(spawned).Value, componentData.Destination);
					}
					entityManager.SetComponentData(spawned, componentData);
				}
				break;
			case "ballistic_missile":
			case "hypersonic_missile":
			case "cruise_missile":
			case "glide_bomb":
			{
				float accuracyHitRadius = ((kind == StrategicTargetKind.WarDefense) ? 45f : 80f);
				MissileThreatSpawnService.Retarget(entityManager, spawned, position, accuracyHitRadius);
				break;
			}
			}
			AttachStrategicAssignment(entityManager, spawned, strategic: true, target, position, name, kind);
			return true;
		}

		public static bool TryAssignClosestA10Target(EntityManager entityManager, Entity spawned, float3 aircraftPosition, Entity excludeTarget)
		{
			if (spawned == Entity.Null || !entityManager.Exists(spawned) || !entityManager.HasComponent<A10Threat>(spawned))
			{
				return false;
			}
			if (!StrategicTargetingSystem.TryChooseClosestForA10(aircraftPosition, excludeTarget, out var target, out var position, out var name, out var kind))
			{
				return false;
			}
			if (TerrainHeightResolver.TrySample(position, out var height))
			{
				position.y = height + 0.35f;
			}
			A10Threat componentData = entityManager.GetComponentData<A10Threat>(spawned);
			componentData.GroundTarget = position;
			componentData.AttackPoint = new float3(position.x, position.y + 205f, position.z);
			entityManager.SetComponentData(spawned, componentData);
			if (entityManager.HasComponent<ThreatMotion>(spawned))
			{
				ThreatMotion componentData2 = entityManager.GetComponentData<ThreatMotion>(spawned);
				componentData2.Destination = componentData.AttackPoint;
				if (entityManager.HasComponent<ThreatPosition>(spawned))
				{
					componentData2.DistanceRemaining = math.distance(entityManager.GetComponentData<ThreatPosition>(spawned).Value, componentData2.Destination);
				}
				entityManager.SetComponentData(spawned, componentData2);
			}
			AttachStrategicAssignment(entityManager, spawned, strategic: true, target, position, name, kind);
			return true;
		}

		public static void AttachStrategicAssignment(EntityManager entityManager, Entity spawned, bool strategic, Entity target, float3 position, string name, StrategicTargetKind kind)
		{
			if (strategic && !(spawned == Entity.Null) && entityManager.Exists(spawned) && !(target == Entity.Null))
			{
				if (!entityManager.HasComponent<WarStrategicTargetAssignment>(spawned))
				{
					entityManager.AddComponent<WarStrategicTargetAssignment>(spawned);
				}
				entityManager.SetComponentData(spawned, new WarStrategicTargetAssignment
				{
					Target = target,
					Position = position,
					Kind = kind,
					Name = new FixedString64Bytes(ToFixedTargetName(name))
				});
				WarThreat componentData = entityManager.GetComponentData<WarThreat>(spawned);
				WarLog.Info("STRATEGIC TARGET ASSIGNED v0.0.20.0: threat #" + componentData.RuntimeId + " profile='" + componentData.ProfileId.ToString() + "' kind=" + kind.ToString() + " target='" + name + "' entity=" + target.Index + ":" + target.Version + ".");
			}
		}

		private static string ToFixedTargetName(string value)
		{
			string text = (string.IsNullOrEmpty(value) ? "Strategic Target" : value);
			if (text.Length > 56)
			{
				return text.Substring(0, 56);
			}
			return text;
		}
	}
}
