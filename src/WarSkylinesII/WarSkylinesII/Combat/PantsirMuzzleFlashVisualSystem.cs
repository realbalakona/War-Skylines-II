using System.Collections.Generic;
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
	public sealed class PantsirMuzzleFlashVisualSystem : SystemBase
	{
		private sealed class Flash
		{
			public GameObject Root;

			public float Life;
		}

		private EntityQuery _query;

		private readonly Dictionary<Entity, int> _lastBursts = new Dictionary<Entity, int>();

		private readonly Dictionary<Entity, float> _lastAudio = new Dictionary<Entity, float>();

		private readonly List<Flash> _flashes = new List<Flash>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_query = GetEntityQuery(ComponentType.ReadOnly<WarPantsirInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			WarAudioService.Initialize();
			WarLog.Info("PANTSIR MUZZLE EFFECTS READY v0.0.12: lit 30mm flashes + smoke_circle + 3D gun audio.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (!_query.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _query.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					WarPantsirInstallation componentData = EntityManager.GetComponentData<WarPantsirInstallation>(entity);
					int value = 0;
					_lastBursts.TryGetValue(entity, out value);
					if (componentData.GunBurstsFired > value)
					{
						DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
						Spawn(componentData2.Value, componentData);
						_lastBursts[entity] = componentData.GunBurstsFired;
						float value2 = -999f;
						_lastAudio.TryGetValue(entity, out value2);
						if (realtimeSinceStartup - value2 > 2.2f)
						{
							WarAudioService.Play3D(WarAudioCue.Aa30mmFire, new Vector3(componentData2.Value.x, componentData2.Value.y + 3f, componentData2.Value.z), 0.82f, 55f, 6500f);
							_lastAudio[entity] = realtimeSinceStartup;
						}
					}
				}
			}
			float num = UnityEngine.Time.deltaTime;
			if (num <= 0f)
			{
				num = 0.016f;
			}
			if (num > 0.1f)
			{
				num = 0.1f;
			}
			for (int num2 = _flashes.Count - 1; num2 >= 0; num2--)
			{
				Flash flash = _flashes[num2];
				if (flash == null || flash.Root == null)
				{
					_flashes.RemoveAt(num2);
				}
				else
				{
					flash.Life -= num;
					if (flash.Life <= 0f)
					{
						Object.Destroy(flash.Root);
						_flashes.RemoveAt(num2);
					}
				}
			}
			for (int num3 = _smoke.Count - 1; num3 >= 0; num3--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num3], num))
				{
					_smoke.RemoveAt(num3);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			for (int i = 0; i < _flashes.Count; i++)
			{
				if (_flashes[i] != null && _flashes[i].Root != null)
				{
					Object.Destroy(_flashes[i].Root);
				}
			}
			for (int j = 0; j < _smoke.Count; j++)
			{
				SmokeCircleVisuals.Destroy(_smoke[j]);
			}
			base.OnDestroy();
		}

		private void Spawn(float3 basePos, WarPantsirInstallation p)
		{
			Vector3 vector = new Vector3(basePos.x, basePos.y + 3.1f, basePos.z);
			Vector3 vector2 = Vector3.forward;
			if (p.Target != Entity.Null && EntityManager.Exists(p.Target) && EntityManager.HasComponent<ThreatPosition>(p.Target))
			{
				ThreatPosition componentData = EntityManager.GetComponentData<ThreatPosition>(p.Target);
				Vector3 vector3 = new Vector3(componentData.Value.x - basePos.x, componentData.Value.y - (basePos.y + 3.1f), componentData.Value.z - basePos.z);
				if (vector3.sqrMagnitude > 0.001f)
				{
					vector2 = vector3.normalized;
				}
			}
			vector += vector2 * 4f;
			for (int i = -1; i <= 1; i += 2)
			{
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.name = "WSII Pantsir Muzzle Flash";
				gameObject.transform.position = vector + Vector3.Cross(vector2, Vector3.up).normalized * i * 0.7f;
				gameObject.transform.localScale = Vector3.one * 2.2f * WarRuntimeSettings.CombatEffectSizeMultiplier;
				Component component = gameObject.GetComponent("Collider");
				if (component != null)
				{
					Object.Destroy(component);
				}
				Renderer component2 = gameObject.GetComponent<Renderer>();
				if (component2 != null)
				{
					Shader shader = Shader.Find("Sprites/Default");
					if (shader == null)
					{
						shader = Shader.Find("Unlit/Color");
					}
					if (shader != null)
					{
						component2.material = new Material(shader);
					}
					if (component2.material != null)
					{
						component2.material.color = new Color(1f, 0.5f, 0.06f, 1f);
					}
				}
				Light light = CombatVfxBudget.AttachLight(gameObject);
				light.type = LightType.Point;
				light.color = new Color(1f, 0.46f, 0.08f, 1f);
				light.intensity = 9f * WarRuntimeSettings.CombatEffectLightMultiplier;
				light.range = 82f * (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
				light.shadows = LightShadows.None;
				List<Flash> list = _flashes;
				Flash flash = new Flash();
				flash.Root = gameObject;
				flash.Life = (WarRuntimeSettings.UltraCombatEffects ? 0.14f : 0.1f);
				list.Add(flash);
			}
			float size = (WarRuntimeSettings.UltraCombatEffects ? 4.8f : 3.4f);
			SmokeCircleVisuals.Puff puff = SmokeCircleVisuals.Create(vector, size, WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f, Vector3.up * 3f + vector2 * 1.1f, new Color(0.58f, 0.59f, 0.55f, 0.52f), WarRuntimeSettings.UltraCombatEffects ? 2.5f : 2f, UnityEngine.Random.Range(-30f, 30f));
			if (puff != null)
			{
				_smoke.Add(puff);
			}
			if (WarRuntimeSettings.UltraCombatEffects)
			{
				puff = SmokeCircleVisuals.Create(vector - vector2 * 1.1f, 5.6f, 1.45f, Vector3.up * 4f + vector2 * 1.4f, new Color(0.65f, 0.65f, 0.61f, 0.54f), 2.7f, UnityEngine.Random.Range(-35f, 35f));
				if (puff != null)
				{
					_smoke.Add(puff);
				}
			}
		}

		[Preserve]
		public PantsirMuzzleFlashVisualSystem()
		{
		}
	}
}
