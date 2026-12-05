using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class MissileDebrisSystem : SystemBase
	{
		private EntityQuery _debris;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_debris = GetEntityQuery(ComponentType.ReadWrite<WarThreat>(), ComponentType.ReadOnly<WarMissileThreat>(), ComponentType.ReadWrite<ThreatPosition>(), ComponentType.ReadWrite<ThreatMotion>(), ComponentType.ReadWrite<MissileDebrisState>());
			RequireForUpdate(_debris);
			WarAudioService.Initialize();
			WarLog.Info("MISSILE DEBRIS SYSTEM READY v0.1.1.40: intercepted ballistic/hypersonic bodies retain momentum, tumble, terrain-contact and use missile ground-impact VFX/audio.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_debris.IsEmptyIgnoreFilter)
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
			using NativeArray<Entity> nativeArray = _debris.ToEntityArray(Allocator.Temp);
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
				MissileDebrisState componentData4 = EntityManager.GetComponentData<MissileDebrisState>(entity);
				WarMissileThreat componentData5 = EntityManager.GetComponentData<WarMissileThreat>(entity);
				if (componentData4.Impacted != 0)
				{
					componentData4.SecondsSinceImpact += num;
					EntityManager.SetComponentData(entity, componentData4);
					if (componentData4.SecondsSinceImpact >= 2.6f)
					{
						EntityManager.DestroyEntity(entity);
					}
					continue;
				}
				componentData4.SecondsSinceHit += num;
				componentData3.Velocity.y -= 34f * num;
				componentData3.Velocity.x *= math.max(0.94f, 1f - 0.08f * num);
				componentData3.Velocity.z *= math.max(0.94f, 1f - 0.08f * num);
				componentData2.Value += componentData3.Velocity * num;
				componentData3.Speed = math.length(componentData3.Velocity);
				float3 xyz = math.radians(componentData4.AngularVelocityDegrees) * num;
				componentData4.Rotation = math.normalize(math.mul(componentData4.Rotation, quaternion.EulerXYZ(xyz)));
				if (VisibleSurfaceResolver.TrySample(componentData2.Value, out var height, out var water) && componentData2.Value.y <= height + 0.38f)
				{
					componentData2.Value.y = height + 0.38f;
					componentData3.Velocity = float3.zero;
					componentData3.Speed = 0f;
					componentData4.Impacted = 1;
					componentData4.SecondsSinceImpact = 0f;
					componentData.State = ThreatFlightState.Destroyed;
					WarAudioService.Play3D(water ? WarAudioCue.WaterImpact : WarAudioCue.MissileImpact, new Vector3(componentData2.Value.x, componentData2.Value.y, componentData2.Value.z), 0.92f, 70f, 9000f);
					Entity entity2 = EntityManager.CreateEntity();
					EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
					EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
					{
						Position = componentData2.Value,
						Scale = ((componentData5.Variant == MissileThreatVariant.Hypersonic) ? 0.95f : 1.05f),
						Kind = (water ? WarImpactVisualKind.Water : ((componentData5.Variant == MissileThreatVariant.Hypersonic) ? WarImpactVisualKind.HypersonicGround : WarImpactVisualKind.MissileGround)),
						VanillaFireRequested = 0
					});
					if (!water)
					{
						NativeImpactConsequenceBridge.Enqueue(componentData2.Value, (componentData5.Variant == MissileThreatVariant.Hypersonic) ? NativeImpactKind.HypersonicDebris : NativeImpactKind.BallisticDebris, entity, Entity.Null);
					}
					WarLog.Info("MISSILE DEBRIS " + (water ? "WATER" : "GROUND") + " IMPACT: threat #" + componentData.RuntimeId + " class=" + componentData.Class.ToString() + " pos=(" + componentData2.Value.x.ToString("0.0") + "," + componentData2.Value.y.ToString("0.0") + "," + componentData2.Value.z.ToString("0.0") + ") surfaceMode=" + (water ? WaterSurfaceResolver.Mode : TerrainHeightResolver.Mode) + ".");
				}
				EntityManager.SetComponentData(entity, componentData);
				EntityManager.SetComponentData(entity, componentData2);
				EntityManager.SetComponentData(entity, componentData3);
				EntityManager.SetComponentData(entity, componentData4);
			}
		}

		[Preserve]
		public MissileDebrisSystem()
		{
		}
	}
}
