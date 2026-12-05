using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Core;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class ShahedCrashSystem : SystemBase
	{
		private EntityQuery _crashes;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_crashes = GetEntityQuery(ComponentType.ReadWrite<WarThreat>(), ComponentType.ReadWrite<ThreatPosition>(), ComponentType.ReadWrite<ThreatMotion>(), ComponentType.ReadWrite<ShahedCrashState>(), ComponentType.ReadOnly<ShahedThreat>());
			RequireForUpdate(_crashes);
			WarLog.Info("SHAHED CRASH SYSTEM READY v0.1.1.40: burning wreck momentum/tumble enabled; impact Y now samples current terrain X/Z when the game terrain API is available.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_crashes.IsEmptyIgnoreFilter)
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
			using NativeArray<Entity> nativeArray = _crashes.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
				ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
				ThreatMotion componentData3 = EntityManager.GetComponentData<ThreatMotion>(entity);
				ShahedCrashState componentData4 = EntityManager.GetComponentData<ShahedCrashState>(entity);
				ShahedThreat componentData5 = EntityManager.GetComponentData<ShahedThreat>(entity);
				if (componentData4.Impacted == 0)
				{
					componentData4.SecondsSinceHit += num;
					float num2 = math.max(0.985f, 1f - 0.045f * num);
					componentData3.Velocity.x *= num2;
					componentData3.Velocity.z *= num2;
					componentData3.Velocity.y -= 31f * num;
					componentData2.Value += componentData3.Velocity * num;
					componentData3.Speed = math.length(componentData3.Velocity);
					quaternion b = quaternion.EulerXYZ(math.radians(componentData4.AngularVelocityDegrees) * num);
					componentData4.Rotation = math.normalize(math.mul(componentData4.Rotation, b));
					bool flag = VisibleSurfaceResolver.TrySample(componentData2.Value, out var height, out var water);
					if (flag)
					{
						componentData4.GroundHeight = height;
					}
					float num3 = componentData4.GroundHeight + 0.38f;
					if (componentData2.Value.y <= num3)
					{
						componentData2.Value.y = num3;
						componentData4.Impacted = 1;
						componentData4.ImpactedOnWater = (water ? ((byte)1) : ((byte)0));
						componentData4.SecondsSinceImpact = 0f;
						componentData.State = ThreatFlightState.Destroyed;
						componentData3.Velocity *= 0.08f;
						componentData3.Speed = math.length(componentData3.Velocity);
						WarEventBus.Publish(EntityManager, new WarEvent
						{
							Type = WarEventType.ThreatDestroyed,
							SubjectId = componentData.RuntimeId,
							RelatedId = componentData4.KillerRuntimeId,
							Position = componentData2.Value,
							Value = 1f,
							Wave = componentData.WaveNumber
						});
						WarLog.Info("SHAHED GROUND IMPACT: #" + componentData.RuntimeId + " variant=" + ShahedSpawnService.GetDisplayName(componentData5.Variant) + " killer=#" + componentData4.KillerRuntimeId + " pos=" + Format(componentData2.Value) + " surface=" + componentData4.GroundHeight.ToString("0.00") + "m surfaceMode=" + (water ? WaterSurfaceResolver.Mode : (flag ? TerrainHeightResolver.Mode : "carried-fallback")) + " fallTime=" + componentData4.SecondsSinceHit.ToString("0.00") + "s.");
					}
				}
				else
				{
					componentData4.SecondsSinceImpact += num;
					if (componentData4.SecondsSinceImpact >= 2.4f)
					{
						WarLog.Info("SHAHED WRECK CLEANUP: #" + componentData.RuntimeId + " removed " + componentData4.SecondsSinceImpact.ToString("0.0") + "s after ground impact.");
						EntityManager.DestroyEntity(entity);
						continue;
					}
				}
				EntityManager.SetComponentData(entity, componentData);
				EntityManager.SetComponentData(entity, componentData2);
				EntityManager.SetComponentData(entity, componentData3);
				EntityManager.SetComponentData(entity, componentData4);
			}
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + ", " + value.y.ToString("0.0") + ", " + value.z.ToString("0.0") + ")";
		}

		[Preserve]
		public ShahedCrashSystem()
		{
		}
	}
}
