using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Threats;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class ShahedImpactEffectsSystem : SystemBase
	{
		private EntityQuery _impacts;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_impacts = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ShahedThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ShahedCrashState>());
			RequireForUpdate(_impacts);
			WarAudioService.Initialize();
			WarLog.Info("IMPACT EFFECTS SYSTEM READY v0.1.1.40: Shahed wreck impact audio/VFX + native consequence queue; raw fire-target scanning removed.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_impacts.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _impacts.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity) || EntityManager.HasComponent<WarImpactEffectsTriggered>(entity))
				{
					continue;
				}
				ShahedCrashState componentData = EntityManager.GetComponentData<ShahedCrashState>(entity);
				if (componentData.Impacted != 0)
				{
					WarThreat componentData2 = EntityManager.GetComponentData<WarThreat>(entity);
					float3 value = EntityManager.GetComponentData<ThreatPosition>(entity).Value;
					EntityManager.AddComponent<WarImpactEffectsTriggered>(entity);
					bool flag = componentData.ImpactedOnWater != 0;
					bool flag2 = WarAudioService.Play3D(flag ? WarAudioCue.WaterImpact : WarAudioCue.DroneImpact, new Vector3(value.x, value.y, value.z), 1f, 45f, 5200f);
					if (!flag)
					{
						NativeImpactConsequenceBridge.Enqueue(value, NativeImpactKind.DroneDebris, entity, Entity.Null);
					}
					Entity entity2 = EntityManager.CreateEntity();
					EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
					EntityManager.SetName(entity2, "WSII Drone Ground Impact FX #" + componentData2.RuntimeId);
					EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
					{
						Position = value,
						Scale = 0.65f,
						Kind = ((!flag) ? WarImpactVisualKind.DroneGround : WarImpactVisualKind.Water),
						VanillaFireRequested = ((!flag) ? ((byte)1) : ((byte)0))
					});
					WarLog.Info("DRONE IMPACT EFFECTS v0.0.22.0: threat #" + componentData2.RuntimeId + " audio=" + (flag2 ? "played" : "missing") + " nativeConsequences=" + (flag ? "suppressed-water" : "queued") + " visual=queued.");
				}
			}
		}

		[Preserve]
		public ShahedImpactEffectsSystem()
		{
		}
	}
}
