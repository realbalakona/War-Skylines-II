using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class A10RocketSystem : SystemBase
	{
		private EntityQuery _rockets;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_rockets = GetEntityQuery(ComponentType.ReadWrite<WarA10Rocket>());
			RequireForUpdate(_rockets);
			WarAudioService.Initialize();
			WarLog.Info("A10 ROCKET SYSTEM READY v0.1.1.40: physical 640m/s light rockets + terrain-aware ground contact + strategic-target damage enabled.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_rockets.IsEmptyIgnoreFilter)
			{
				return;
			}
			float num = World.Time.DeltaTime;
			if (num <= 0f)
			{
				return;
			}
			if (num > 0.06f)
			{
				num = 0.06f;
			}
			using NativeArray<Entity> nativeArray = _rockets.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarA10Rocket componentData = EntityManager.GetComponentData<WarA10Rocket>(entity);
				componentData.LifeRemaining -= num;
				componentData.PreviousPosition = componentData.Position;
				componentData.Velocity.y -= 5.5f * num;
				componentData.Position += componentData.Velocity * num;
				bool flag = VisibleSurfaceResolver.TrySample(componentData.Position, out var height, out var water);
				bool flag2 = math.distance(componentData.Position, componentData.TargetPoint) <= math.max(12f, math.length(componentData.Velocity) * num * 1.15f);
				bool flag3 = flag && componentData.Position.y <= height + 0.28f;
				if (flag2 | flag3)
				{
					float3 float5 = componentData.Position;
					if (flag)
					{
						float5.y = height + 0.3f;
					}
					else
					{
						float5 = componentData.TargetPoint;
					}
					WarAudioService.Play3D(water ? WarAudioCue.WaterImpact : WarAudioCue.MissileImpact, new Vector3(float5.x, float5.y, float5.z), 0.86f, 55f, 6500f);
					Entity entity2 = EntityManager.CreateEntity();
					EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
					EntityManager.SetName(entity2, "WSII A-10 Rocket Ground Impact #" + componentData.RuntimeId);
					EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
					{
						Position = float5,
						Scale = 0.72f,
						Kind = (water ? WarImpactVisualKind.Water : WarImpactVisualKind.MissileGround),
						VanillaFireRequested = 0
					});
					if (!water)
					{
						NativeImpactConsequenceBridge.Enqueue(float5, NativeImpactKind.RocketStrike, (componentData.Owner != Entity.Null) ? componentData.Owner : entity, componentData.PrimaryTarget);
					}
					WarLog.Info("A10 ROCKET IMPACT: aircraft #" + componentData.OwnerRuntimeId + " rocket #" + componentData.RuntimeId + " pos=" + Format(float5) + " surface=" + (water ? ("water/" + WaterSurfaceResolver.Mode) : (flag ? ("terrain/" + TerrainHeightResolver.Mode) : "aimpoint-fallback")) + ".");
					EntityManager.DestroyEntity(entity);
				}
				else if (componentData.LifeRemaining <= 0f)
				{
					WarLog.Info("A10 ROCKET EXPIRED: aircraft #" + componentData.OwnerRuntimeId + " rocket #" + componentData.RuntimeId + " timed out before ground contact.");
					EntityManager.DestroyEntity(entity);
				}
				else
				{
					EntityManager.SetComponentData(entity, componentData);
				}
			}
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + "," + value.y.ToString("0.0") + "," + value.z.ToString("0.0") + ")";
		}

		[Preserve]
		public A10RocketSystem()
		{
		}
	}
}
