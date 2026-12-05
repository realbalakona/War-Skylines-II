using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;
using WarSkylinesII.Targeting;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class ShahedFlightSystem : SystemBase
	{
		private EntityQuery _shaheds;

		private float _simulationTime;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_shaheds = GetEntityQuery(ComponentType.ReadWrite<WarThreat>(), ComponentType.ReadWrite<ThreatPosition>(), ComponentType.ReadWrite<ThreatMotion>(), ComponentType.ReadWrite<TerrainFlightNavigation>(), ComponentType.ReadOnly<ShahedThreat>());
			RequireForUpdate(_shaheds);
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_shaheds.IsEmptyIgnoreFilter)
			{
				return;
			}
			float deltaTime = World.Time.DeltaTime;
			if (deltaTime <= 0f)
			{
				return;
			}
			_simulationTime += deltaTime;
			using NativeArray<Entity> nativeArray = _shaheds.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
				ShahedThreat componentData2 = EntityManager.GetComponentData<ShahedThreat>(entity);
				ThreatPosition componentData3 = EntityManager.GetComponentData<ThreatPosition>(entity);
				ThreatMotion componentData4 = EntityManager.GetComponentData<ThreatMotion>(entity);
				TerrainFlightNavigation componentData5 = EntityManager.GetComponentData<TerrainFlightNavigation>(entity);
				if (componentData.State != ThreatFlightState.Ingress)
				{
					continue;
				}
				float3 float5 = componentData4.Destination - componentData3.Value;
				float num = math.length(float5);
				float num2 = math.length(new float2(float5.x, float5.z));
				float num3 = math.max(0.1f, componentData4.Speed) * deltaTime;
				if (num <= math.max(8f, num3))
				{
					componentData3.Value = componentData4.Destination;
					componentData4.DistanceRemaining = 0f;
					if (EntityManager.HasComponent<WarStrategicTargetAssignment>(entity))
					{
						WarStrategicTargetAssignment componentData6 = EntityManager.GetComponentData<WarStrategicTargetAssignment>(entity);
						if (VisibleSurfaceResolver.TrySample(componentData3.Value, out var height, out var water))
						{
							componentData3.Value.y = height + 0.38f;
						}
						componentData.State = ThreatFlightState.Escaped;
						EntityManager.SetComponentData(entity, componentData3);
						EntityManager.SetComponentData(entity, componentData4);
						EntityManager.SetComponentData(entity, componentData);
						bool flag = !water && componentData6.Kind == StrategicTargetKind.WarDefense && componentData6.Target != Entity.Null && EntityManager.Exists(componentData6.Target);
						if (!water)
						{
							NativeImpactConsequenceBridge.Enqueue(componentData3.Value, NativeImpactKind.DroneStrike, entity, componentData6.Target);
						}
						bool flag2 = !water && !flag;
						if (flag)
						{
							WarLog.Info("STRATEGIC DEFENSE HIT v0.0.24.1: '" + componentData6.Name.ToString() + "' by Shahed #" + componentData.RuntimeId + "; persistent damage system will determine operational state.");
						}
						Entity entity2 = EntityManager.CreateEntity();
						EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
						EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
						{
							Position = componentData3.Value,
							Scale = 1.15f,
							Kind = ((!water) ? WarImpactVisualKind.DroneGround : WarImpactVisualKind.Water),
							VanillaFireRequested = (flag2 ? ((byte)1) : ((byte)0))
						});
						WarAudioService.Play3D(water ? WarAudioCue.WaterImpact : WarAudioCue.DroneImpact, new Vector3(componentData3.Value.x, componentData3.Value.y, componentData3.Value.z), 1f, 45f, 5200f);
						int relatedId = ((componentData6.Target != Entity.Null) ? componentData6.Target.Index : 0);
						WarEventBus.Publish(EntityManager, new WarEvent
						{
							Type = WarEventType.ThreatEscaped,
							SubjectId = componentData.RuntimeId,
							RelatedId = relatedId,
							Position = componentData3.Value,
							Value = 0f,
							Wave = componentData.WaveNumber
						});
						if (!water)
						{
							WarEventBus.Publish(EntityManager, new WarEvent
							{
								Type = WarEventType.StrategicHit,
								SubjectId = componentData.RuntimeId,
								RelatedId = relatedId,
								Position = componentData3.Value,
								Value = 1f,
								Wave = componentData.WaveNumber
							});
							WarLog.Info("SHAHED STRATEGIC HIT v0.1.1.40: #" + componentData.RuntimeId + " target='" + componentData6.Name.ToString() + "' entity=" + relatedId + " nativeFire=" + (flag2 ? "queued" : "not-applied") + ".");
						}
						else
						{
							WarLog.Info("SHAHED STRATEGIC WATER MISS v0.1.1.40: #" + componentData.RuntimeId + " intendedTarget='" + componentData6.Name.ToString() + "' splash=" + Format(componentData3.Value) + "; StrategicHit suppressed.");
						}
						EntityManager.DestroyEntity(entity);
					}
					else
					{
						componentData.State = ThreatFlightState.Escaped;
						EntityManager.SetComponentData(entity, componentData3);
						EntityManager.SetComponentData(entity, componentData4);
						EntityManager.SetComponentData(entity, componentData);
						WarEventBus.Publish(EntityManager, new WarEvent
						{
							Type = WarEventType.ThreatEscaped,
							SubjectId = componentData.RuntimeId,
							RelatedId = 0,
							Position = componentData3.Value,
							Value = 0f,
							Wave = componentData.WaveNumber
						});
						WarLog.Info("SHAHED ROUTE COMPLETE: #" + componentData.RuntimeId + " variant=" + ShahedSpawnService.GetDisplayName(componentData2.Variant) + " reached its debug destination and was removed.");
						EntityManager.DestroyEntity(entity);
					}
					continue;
				}
				float3 float6 = float5 / math.max(num, 0.001f);
				float num4 = _simulationTime;
				if (num2 > 520f)
				{
					if (componentData5.Valid == 0 || num4 >= componentData5.NextSampleTime)
					{
						if (TerrainFlightAvoidance.Sample(componentData3.Value, componentData4.Velocity, componentData4.Destination, 210f, 760f, 330f, 950f, out var desiredAltitude, out var minimumAltitude, out var avoidanceBias))
						{
							componentData5.DesiredAltitude = desiredAltitude;
							componentData5.MinimumAltitude = minimumAltitude;
							componentData5.AvoidanceBias = avoidanceBias;
							componentData5.Valid = 1;
						}
						componentData5.NextSampleTime = num4 + 0.42f + (float)(componentData.RuntimeId % 5) * 0.025f;
					}
					if (componentData5.Valid != 0)
					{
						float6 = TerrainFlightAvoidance.Apply(float6, componentData3.Value, componentData5.DesiredAltitude, componentData5.AvoidanceBias, 0.48f);
					}
				}
				if (num2 > 560f && EntityManager.HasComponent<ShahedSwarmMember>(entity))
				{
					ShahedSwarmMember componentData7 = EntityManager.GetComponentData<ShahedSwarmMember>(entity);
					float num5 = math.saturate((num2 - 560f) / 1900f);
					float3 y = math.normalizesafe(new float3(float6.x, 0f, float6.z), new float3(0f, 0f, 1f));
					float3 float7 = math.normalizesafe(math.cross(new float3(0f, 1f, 0f), y), new float3(1f, 0f, 0f));
					float num6 = num4 * componentData7.WeaveFrequency + componentData7.Phase;
					float num7 = math.sin(num6) * componentData7.WeaveStrength * num5;
					float y2 = math.sin(num6 * 0.63f + (float)componentData7.SlotIndex * 0.47f) * componentData7.AltitudeStrength * num5;
					float num8 = (float)(componentData7.SlotIndex % 5 - 2) * 0.018f * num5;
					float6 = math.normalizesafe(float6 + float7 * (num7 + num8) + new float3(0f, y2, 0f), float6);
				}
				componentData4.Velocity = float6 * componentData4.Speed;
				componentData4.DistanceRemaining = math.max(0f, num - num3);
				componentData3.Value += componentData4.Velocity * deltaTime;
				if (num2 > 520f && componentData5.Valid != 0 && componentData3.Value.y < componentData5.MinimumAltitude)
				{
					componentData3.Value.y = componentData5.MinimumAltitude;
				}
				EntityManager.SetComponentData(entity, componentData3);
				EntityManager.SetComponentData(entity, componentData4);
				EntityManager.SetComponentData(entity, componentData5);
			}
		}

		private static string Format(float3 value)
		{
			return "(" + value.x.ToString("0.0") + ", " + value.y.ToString("0.0") + ", " + value.z.ToString("0.0") + ")";
		}

		[Preserve]
		public ShahedFlightSystem()
		{
		}
	}
}
