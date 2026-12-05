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
	public sealed class MissileThreatFlightSystem : SystemBase
	{
		private EntityQuery _missiles;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_missiles = GetEntityQuery(ComponentType.ReadWrite<WarThreat>(), ComponentType.ReadWrite<WarMissileThreat>(), ComponentType.ReadWrite<ThreatPosition>(), ComponentType.ReadWrite<ThreatMotion>());
			RequireForUpdate(_missiles);
			WarAudioService.Initialize();
			WarLog.Info("MISSILE THREAT FLIGHT READY: distance-integrated cruise flight, ballistic arcs and hypersonic glide profiles.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_missiles.IsEmptyIgnoreFilter)
			{
				return;
			}
			float deltaTime = World.Time.DeltaTime;
			if (deltaTime <= 0f)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _missiles.ToEntityArray(Allocator.Temp);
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
				WarMissileThreat componentData2 = EntityManager.GetComponentData<WarMissileThreat>(entity);
				bool flag = componentData2.Variant == MissileThreatVariant.Cruise || componentData2.Variant == MissileThreatVariant.GlideBomb;
				float num = (flag ? deltaTime : math.min(deltaTime, 0.08f));
				ThreatPosition componentData3 = EntityManager.GetComponentData<ThreatPosition>(entity);
				ThreatMotion componentData4 = EntityManager.GetComponentData<ThreatMotion>(entity);
				float progress = componentData2.Progress;
				float3 value = componentData3.Value;
				bool flag2 = false;
				float3 float5;
				float3 float6;
				if (flag)
				{
					if (componentData2.CruiseSpeed <= 0f)
					{
						componentData2.CruiseSpeed = 310f;
					}
					CruiseFlightStep cruiseFlightStep = ((componentData2.Variant == MissileThreatVariant.GlideBomb) ? GlideBombFlightRules.Advance(ToCruise(value), ToCruise(componentData2.ImpactPoint), componentData2.CruiseSpeed, num, SampleCruiseSurface) : CruiseFlightRules.Advance(ToCruise(value), ToCruise(componentData2.ImpactPoint), componentData2.CruiseSpeed, num, componentData2.TerminalApproach != 0, SampleCruiseSurface));
					float5 = FromCruise(cruiseFlightStep.Position);
					float6 = FromCruise(cruiseFlightStep.Velocity);
					if (componentData2.Variant == MissileThreatVariant.GlideBomb)
					{
						componentData2.CruiseSpeed = math.length(float6);
					}
					componentData2.TerminalApproach = (cruiseFlightStep.Terminal ? ((byte)1) : ((byte)0));
					componentData2.DistanceTravelled += cruiseFlightStep.DistanceTravelled;
					componentData4.DistanceRemaining = math.distance(float5, componentData2.ImpactPoint);
					componentData2.Progress = componentData2.DistanceTravelled / math.max(0.001f, componentData2.DistanceTravelled + componentData4.DistanceRemaining);
					flag2 = cruiseFlightStep.Impact;
				}
				else
				{
					componentData2.Progress = math.saturate(componentData2.Progress + num / math.max(0.05f, componentData2.Duration));
					float5 = MissileThreatSpawnService.Quadratic(componentData2.Start, componentData2.Control, componentData2.ImpactPoint, componentData2.Progress);
					float6 = (float5 - value) / math.max(0.001f, num);
					if (math.lengthsq(float6) < 0.01f)
					{
						float6 = MissileThreatSpawnService.QuadraticDerivative(componentData2.Start, componentData2.Control, componentData2.ImpactPoint, componentData2.Progress) / math.max(0.05f, componentData2.Duration);
					}
					componentData4.DistanceRemaining = math.max(0f, componentData2.ApproximatePathLength * (1f - componentData2.Progress));
				}
				componentData3.Value = float5;
				componentData4.Velocity = float6;
				componentData4.Speed = math.length(float6);
				EntityManager.SetComponentData(entity, componentData2);
				EntityManager.SetComponentData(entity, componentData3);
				EntityManager.SetComponentData(entity, componentData4);
				bool flag3 = VisibleSurfaceResolver.TrySample(float5, out var height, out var water);
				bool num2;
				if (!flag)
				{
					if (componentData2.Progress >= 0.9999f)
					{
						goto IL_03a1;
					}
					if (!flag3 || !(float5.y <= height + 0.38f))
					{
						continue;
					}
					num2 = progress > 0.72f;
				}
				else
				{
					num2 = flag2;
				}
				if (!num2)
				{
					continue;
				}
				goto IL_03a1;
				IL_03a1:
				float3 float7 = (flag ? float5 : componentData2.ImpactPoint);
				if (flag3 && !flag)
				{
					float7.x = float5.x;
					float7.z = float5.z;
					float7.y = height + 0.38f;
				}
				componentData3.Value = float7;
				componentData.State = ThreatFlightState.Escaped;
				EntityManager.SetComponentData(entity, componentData3);
				EntityManager.SetComponentData(entity, componentData);
				WarAudioService.Play3D(water ? WarAudioCue.WaterImpact : WarAudioCue.MissileImpact, new Vector3(float7.x, float7.y, float7.z), 1f, 90f, 12000f);
				Entity entity2 = EntityManager.CreateEntity();
				EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
				EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
				{
					Position = float7,
					Scale = ((componentData2.Variant == MissileThreatVariant.GlideBomb) ? 1.65f : ((componentData2.Variant == MissileThreatVariant.Cruise) ? 1.8f : ((componentData2.Variant == MissileThreatVariant.Hypersonic) ? 1.45f : 1.7f))),
					Kind = (water ? WarImpactVisualKind.Water : ((componentData2.Variant == MissileThreatVariant.Hypersonic) ? WarImpactVisualKind.HypersonicGround : WarImpactVisualKind.MissileGround)),
					VanillaFireRequested = 0
				});
				int relatedId = 0;
				string text = string.Empty;
				bool flag4 = false;
				bool flag5 = false;
				Entity primaryTarget = Entity.Null;
				float num3 = 0f;
				float num4 = 0f;
				if (EntityManager.HasComponent<WarStrategicTargetAssignment>(entity))
				{
					WarStrategicTargetAssignment componentData5 = EntityManager.GetComponentData<WarStrategicTargetAssignment>(entity);
					text = componentData5.Name.ToString();
					float2 x = new float2(float7.x, float7.z);
					float2 y = new float2(componentData5.Position.x, componentData5.Position.z);
					num3 = math.distance(x, y);
					num4 = ((componentData5.Kind == StrategicTargetKind.WarDefense) ? 45f : 80f);
					flag5 = !water && num3 <= num4 && componentData5.Target != Entity.Null && EntityManager.Exists(componentData5.Target);
					if (flag5)
					{
						primaryTarget = componentData5.Target;
						relatedId = componentData5.Target.Index;
						if (componentData5.Kind == StrategicTargetKind.WarDefense)
						{
							WarLog.Info("STRATEGIC DEFENSE PHYSICAL HIT v0.1.1.1: '" + text + "' by missile #" + componentData.RuntimeId + " impactError=" + num3.ToString("0.0") + "m envelope=" + num4.ToString("0") + "m.");
						}
						else
						{
							flag4 = true;
						}
					}
					else
					{
						WarLog.Info("HOSTILE MISSILE PHYSICAL MISS v0.1.1.1: #" + componentData.RuntimeId + " intendedTarget='" + text + "' impactError=" + num3.ToString("0.0") + "m envelope=" + num4.ToString("0") + "m; nearby ground takes the impact.");
					}
				}
				if (!water)
				{
					NativeImpactConsequenceBridge.Enqueue(float7, (componentData2.Variant == MissileThreatVariant.Hypersonic) ? NativeImpactKind.HypersonicStrike : NativeImpactKind.BallisticStrike, entity, primaryTarget);
				}
				WarEventBus.Publish(EntityManager, new WarEvent
				{
					Type = WarEventType.ThreatEscaped,
					SubjectId = componentData.RuntimeId,
					RelatedId = relatedId,
					Position = float7,
					Value = 0f,
					Wave = componentData.WaveNumber
				});
				if (flag5)
				{
					WarEventBus.Publish(EntityManager, new WarEvent
					{
						Type = WarEventType.StrategicHit,
						SubjectId = componentData.RuntimeId,
						RelatedId = relatedId,
						Position = float7,
						Value = ((componentData2.Variant == MissileThreatVariant.Hypersonic) ? 1.35f : 1f),
						Wave = componentData.WaveNumber
					});
				}
				if (!string.IsNullOrEmpty(text))
				{
					if (flag5)
					{
						WarLog.Info("BALLISTIC STRATEGIC TARGET HIT v0.1.1.1: #" + componentData.RuntimeId + " target='" + text + "' nativeFire=" + (flag4 ? "queued" : "not-applied") + " impactError=" + num3.ToString("0.0") + "m.");
					}
					else
					{
						WarLog.Info("BALLISTIC STRATEGIC TARGET MISS v0.1.1.1: #" + componentData.RuntimeId + " target='" + text + "' impactError=" + num3.ToString("0.0") + "m.");
					}
				}
				WarLog.Info(((componentData2.Variant == MissileThreatVariant.Hypersonic) ? "HYPERSONIC" : ((componentData2.Variant == MissileThreatVariant.Cruise) ? "CRUISE" : ((componentData2.Variant == MissileThreatVariant.GlideBomb) ? "GLIDE BOMB" : "BALLISTIC"))) + " MISSILE " + (water ? "WATER SPLASH" : "GROUND HIT") + ": #" + componentData.RuntimeId + " pos=(" + float7.x.ToString("0.0") + "," + float7.y.ToString("0.0") + "," + float7.z.ToString("0.0") + ") surfaceMode=" + (water ? WaterSurfaceResolver.Mode : (flag3 ? TerrainHeightResolver.Mode : "profile-target")) + ".");
				EntityManager.DestroyEntity(entity);
			}
		}

		private static CruisePoint ToCruise(float3 p)
		{
			return new CruisePoint(p.x, p.y, p.z);
		}

		private static float3 FromCruise(CruisePoint p)
		{
			return new float3(p.X, p.Y, p.Z);
		}

		private static float SampleCruiseSurface(float x, float z)
		{
			if (!VisibleSurfaceResolver.TrySample(new float3(x, 0f, z), out var height, out var _))
			{
				return float.NaN;
			}
			return height;
		}

		[Preserve]
		public MissileThreatFlightSystem()
		{
		}
	}
}
