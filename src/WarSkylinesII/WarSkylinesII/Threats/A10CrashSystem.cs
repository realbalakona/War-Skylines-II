using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;
using WarSkylinesII.Stats;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class A10CrashSystem : SystemBase
	{
		private EntityQuery _crashes;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_crashes = GetEntityQuery(ComponentType.ReadWrite<WarThreat>(), ComponentType.ReadWrite<ThreatPosition>(), ComponentType.ReadWrite<ThreatMotion>(), ComponentType.ReadWrite<A10Threat>(), ComponentType.ReadWrite<A10CrashState>());
			RequireForUpdate(_crashes);
			WarLog.Info("A10 CRASH SYSTEM READY v0.1.1.40: terminal aircraft retain forward momentum, tumble/burn, sample current terrain X/Z and physically ground-impact.");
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
				A10Threat componentData4 = EntityManager.GetComponentData<A10Threat>(entity);
				A10CrashState componentData5 = EntityManager.GetComponentData<A10CrashState>(entity);
				if (componentData5.Impacted == 0)
				{
					componentData5.SecondsSinceHit += num;
					float num2 = math.max(0.992f, 1f - 0.02f * num);
					componentData3.Velocity.x *= num2;
					componentData3.Velocity.z *= num2;
					componentData3.Velocity.y -= (18f + math.min(24f, componentData5.SecondsSinceHit * 4f)) * num;
					componentData2.Value += componentData3.Velocity * num;
					componentData3.Speed = math.length(componentData3.Velocity);
					float3 xyz = math.radians(componentData5.AngularVelocityDegrees) * num;
					componentData5.Rotation = math.normalize(math.mul(componentData5.Rotation, quaternion.EulerXYZ(xyz)));
					componentData4.BankDegrees = math.clamp(componentData4.BankDegrees + componentData5.AngularVelocityDegrees.z * num, -180f, 180f);
					bool flag = VisibleSurfaceResolver.TrySample(componentData2.Value, out var height, out var water);
					if (flag)
					{
						componentData5.GroundHeight = height;
					}
					float num3 = componentData5.GroundHeight + 0.55f;
					if (componentData2.Value.y <= num3)
					{
						componentData2.Value.y = num3;
						componentData5.Impacted = 1;
						componentData5.ImpactedOnWater = (water ? ((byte)1) : ((byte)0));
						componentData5.SecondsSinceImpact = 0f;
						componentData.State = ThreatFlightState.Destroyed;
						componentData3.Velocity *= 0.05f;
						componentData3.Speed = math.length(componentData3.Velocity);
						if (componentData5.KillerRuntimeId > 0)
						{
							DefenseStatisticsLedger.RecordAircraftDestroyed();
						}
						WarEventBus.Publish(EntityManager, new WarEvent
						{
							Type = WarEventType.ThreatDestroyed,
							SubjectId = componentData.RuntimeId,
							RelatedId = componentData5.KillerRuntimeId,
							Position = componentData2.Value,
							Value = 1f,
							Wave = componentData.WaveNumber
						});
						WarAudioService.Play3D(water ? WarAudioCue.WaterImpact : WarAudioCue.DroneImpact, new Vector3(componentData2.Value.x, componentData2.Value.y, componentData2.Value.z), 1.15f, 55f, 6500f);
						Entity entity2 = EntityManager.CreateEntity();
						EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
						EntityManager.SetName(entity2, "WSII A-10 Ground Impact FX #" + componentData.RuntimeId);
						EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
						{
							Position = componentData2.Value,
							Scale = 1.65f,
							Kind = (water ? WarImpactVisualKind.Water : WarImpactVisualKind.AircraftGround),
							VanillaFireRequested = 0
						});
						if (!water)
						{
							NativeImpactConsequenceBridge.Enqueue(componentData2.Value, NativeImpactKind.AircraftCrash, entity, Entity.Null);
						}
						WarLog.Info("A10 GROUND IMPACT: #" + componentData.RuntimeId + " killer=#" + componentData5.KillerRuntimeId + " pos=" + Format(componentData2.Value) + " surface=" + componentData5.GroundHeight.ToString("0.00") + "m surfaceMode=" + (water ? WaterSurfaceResolver.Mode : (flag ? TerrainHeightResolver.Mode : "carried-fallback")) + " fallTime=" + componentData5.SecondsSinceHit.ToString("0.00") + "s.");
					}
				}
				else
				{
					componentData5.SecondsSinceImpact += num;
					if (componentData5.SecondsSinceImpact >= 4f)
					{
						WarLog.Info("A10 WRECK CLEANUP: #" + componentData.RuntimeId + " removed " + componentData5.SecondsSinceImpact.ToString("0.0") + "s after ground impact.");
						EntityManager.DestroyEntity(entity);
						continue;
					}
				}
				EntityManager.SetComponentData(entity, componentData);
				EntityManager.SetComponentData(entity, componentData2);
				EntityManager.SetComponentData(entity, componentData3);
				EntityManager.SetComponentData(entity, componentData4);
				EntityManager.SetComponentData(entity, componentData5);
			}
		}

		private static string Format(float3 p)
		{
			return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
		}

		[Preserve]
		public A10CrashSystem()
		{
		}
	}
}
