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
	public sealed class GepardMuzzleFlashVisualSystem : SystemBase
	{
		private sealed class TimedFlash
		{
			public GameObject Object;

			public float Life;

			public float MaxLife;

			public Vector3 Drift;

			public Vector3 StartScale;
		}

		private EntityQuery _gepards;

		private readonly Dictionary<Entity, int> _lastBursts = new Dictionary<Entity, int>();

		private readonly Dictionary<Entity, float> _lastAudioAt = new Dictionary<Entity, float>();

		private readonly List<TimedFlash> _flashes = new List<TimedFlash>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private const int MaxGunSmokePuffs = 360;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_gepards = GetEntityQuery(ComponentType.ReadOnly<WarGepardInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			WarAudioService.Initialize();
			bool ready = SmokeCircleVisuals.Ready;
			WarLog.Info("GEPARD MUZZLE EFFECTS READY v0.0.10.1: lit muzzle flash + smoke_circle=" + (ready ? "enabled" : "fallback unavailable") + " + positional burst audio enabled.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (!_gepards.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _gepards.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity))
					{
						WarGepardInstallation componentData = EntityManager.GetComponentData<WarGepardInstallation>(entity);
						DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
						int value = 0;
						_lastBursts.TryGetValue(entity, out value);
						if (componentData.BurstsFired > value)
						{
							SpawnBurstEffects(componentData2.Value, componentData);
							TryPlayGepardAudio(entity, componentData2.Value, componentData.RuntimeId, realtimeSinceStartup);
							_lastBursts[entity] = componentData.BurstsFired;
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
				TimedFlash timedFlash = _flashes[num2];
				if (timedFlash == null || timedFlash.Object == null)
				{
					_flashes.RemoveAt(num2);
				}
				else
				{
					timedFlash.Life -= num;
					timedFlash.Object.transform.position += timedFlash.Drift * num;
					float num3 = math.saturate(timedFlash.Life / math.max(0.001f, timedFlash.MaxLife));
					timedFlash.Object.transform.localScale = timedFlash.StartScale * (0.65f + (1f - num3) * 1.8f);
					if (timedFlash.Life <= 0f)
					{
						Object.Destroy(timedFlash.Object);
						_flashes.RemoveAt(num2);
					}
				}
			}
			for (int num4 = _smoke.Count - 1; num4 >= 0; num4--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num4], num))
				{
					_smoke.RemoveAt(num4);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			for (int i = 0; i < _flashes.Count; i++)
			{
				if (_flashes[i] != null && _flashes[i].Object != null)
				{
					Object.Destroy(_flashes[i].Object);
				}
			}
			_flashes.Clear();
			for (int j = 0; j < _smoke.Count; j++)
			{
				SmokeCircleVisuals.Destroy(_smoke[j]);
			}
			_smoke.Clear();
			_lastBursts.Clear();
			_lastAudioAt.Clear();
			base.OnDestroy();
		}

		private void SpawnBurstEffects(float3 basePosition, WarGepardInstallation gepard)
		{
			Vector3 vector = new Vector3(basePosition.x, basePosition.y + 2.8f, basePosition.z);
			Vector3 vector2 = Vector3.forward;
			if (gepard.Target != Entity.Null && EntityManager.Exists(gepard.Target) && EntityManager.HasComponent<ThreatPosition>(gepard.Target))
			{
				ThreatPosition componentData = EntityManager.GetComponentData<ThreatPosition>(gepard.Target);
				Vector3 vector3 = new Vector3(componentData.Value.x - basePosition.x, componentData.Value.y - (basePosition.y + 2.8f), componentData.Value.z - basePosition.z);
				if (vector3.sqrMagnitude > 0.001f)
				{
					vector2 = vector3.normalized;
				}
			}
			vector += vector2 * 4.2f;
			float combatEffectSizeMultiplier = WarRuntimeSettings.CombatEffectSizeMultiplier;
			_flashes.Add(CreateFlash("WSII Gepard Muzzle Flash", vector, new Vector3(2.5f, 2.5f, 2.5f) * combatEffectSizeMultiplier, new Color(1f, 0.48f, 0.06f, 1f), WarRuntimeSettings.UltraCombatEffects ? 0.14f : 0.105f, vector2 * 2f));
			AddGunSmoke(SmokeCircleVisuals.Create(vector - vector2 * 0.7f + Vector3.up * 0.2f, UnityEngine.Random.Range(2.7f, 4.2f), UnityEngine.Random.Range(0.75f, 1.15f), Vector3.up * UnityEngine.Random.Range(2.2f, 3.8f) + vector2 * 1.2f, new Color(0.58f, 0.59f, 0.55f, 0.52f), WarRuntimeSettings.UltraCombatEffects ? 2.6f : 2.1f, UnityEngine.Random.Range(-28f, 28f)));
			if (WarRuntimeSettings.UltraCombatEffects)
			{
				AddGunSmoke(SmokeCircleVisuals.Create(vector - vector2 * 1.2f, UnityEngine.Random.Range(4.2f, 6.5f), UnityEngine.Random.Range(1f, 1.5f), Vector3.up * UnityEngine.Random.Range(3f, 5.2f) + vector2 * 1.7f, new Color(0.64f, 0.64f, 0.6f, 0.56f), 2.5f, UnityEngine.Random.Range(-35f, 35f)));
			}
		}

		private void TryPlayGepardAudio(Entity entity, float3 basePosition, int runtimeId, float now)
		{
			float value = -999f;
			_lastAudioAt.TryGetValue(entity, out value);
			if (!(now - value < 2.35f))
			{
				Vector3 position = new Vector3(basePosition.x, basePosition.y + 2.5f, basePosition.z);
				if (WarAudioService.Play3D(WarAudioCue.GepardFire, position, 0.92f, 55f, 6500f))
				{
					_lastAudioAt[entity] = now;
					WarLog.Info("GEPARD AUDIO: gepard #" + runtimeId + " positional firing clip started.");
				}
			}
		}

		private void AddGunSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 360)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
		}

		private static TimedFlash CreateFlash(string name, Vector3 position, Vector3 scale, Color color, float life, Vector3 drift)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.position = position;
			gameObject.transform.localScale = scale;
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
					component2.material.color = color;
				}
			}
			Light light = CombatVfxBudget.AttachLight(gameObject);
			light.type = LightType.Point;
			light.color = new Color(1f, 0.46f, 0.1f, 1f);
			light.intensity = 11f * WarRuntimeSettings.CombatEffectLightMultiplier;
			light.range = 96f * (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
			light.shadows = LightShadows.None;
			TimedFlash timedFlash = new TimedFlash();
			timedFlash.Object = gameObject;
			timedFlash.Life = life;
			timedFlash.MaxLife = life;
			timedFlash.Drift = drift;
			timedFlash.StartScale = scale;
			return timedFlash;
		}

		[Preserve]
		public GepardMuzzleFlashVisualSystem()
		{
		}
	}
}
