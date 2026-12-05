using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Threats;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class PatriotMissileVisualSystem : SystemBase
	{
		private sealed class MissileVisual
		{
			public GameObject Root;

			public GameObject Body;

			public float NextBodyCheck;

			public byte BodyCheckAttempts;

			public GameObject Exhaust;

			public Light ExhaustLight;

			public Entity Proxy;

			public float NextSmoke;
		}

		private sealed class TimedFx
		{
			public GameObject Root;

			public float Life;

			public float MaxLife;

			public Vector3 BaseScale;
		}

		private sealed class InterceptionFx
		{
			public ExplosionSpriteVisuals.Effect Explosion;

			public Light FlashLight;

			public float Life;

			public float MaxLife;

			public float BaseIntensity;
		}

		private sealed class AttachedDebrisStreak
		{
			public GameObject Root;

			public Renderer Renderer;

			public Light Glow;

			public float BaseSize;

			public int Seed;
		}

		private EntityQuery _missiles;

		private EntityQuery _launchRequests;

		private EntityQuery _interceptRequests;

		private EntityQuery _missileDebris;

		private EntityQuery _droneDebris;

		private EntityQuery _aircraftDebris;

		private readonly Dictionary<Entity, MissileVisual> _visuals = new Dictionary<Entity, MissileVisual>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private readonly List<TimedFx> _timedFx = new List<TimedFx>();

		private readonly List<InterceptionFx> _interceptionFx = new List<InterceptionFx>();

		private readonly Dictionary<Entity, AttachedDebrisStreak> _attachedDebris = new Dictionary<Entity, AttachedDebrisStreak>();

		private readonly HashSet<Entity> _seenDebris = new HashSet<Entity>();

		private PrefabSystem _prefabSystem;

		private Entity _interceptorPrefab = Entity.Null;

		private MethodInfo _createEntityFromArchetypeMethod;

		private float _nextPrefabResolve;

		private bool _loggedPrefabReady;

		private readonly Texture2D[] _debrisStreakTextures = new Texture2D[4];

		private readonly Material[] _debrisStreakMaterials = new Material[4];

		private bool _debrisStreakReady;

		private const string InterceptorPrefabName = "mim104missile";

		private const int MaxSmoke = 1100;

		private const int MaxDebrisGlowLights = 8;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_missiles = GetEntityQuery(ComponentType.ReadOnly<WarPatriotMissile>());
			_launchRequests = GetEntityQuery(ComponentType.ReadOnly<WarSamLaunchVisualRequest>());
			_interceptRequests = GetEntityQuery(ComponentType.ReadOnly<WarAirInterceptionVisualRequest>());
			_missileDebris = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<WarMissileThreat>(), ComponentType.ReadOnly<MissileDebrisState>());
			_droneDebris = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ShahedCrashState>());
			_aircraftDebris = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<A10CrashState>());
			_debrisStreakReady = LoadDebrisStreakFrames();
			bool ready = SmokeCircleVisuals.Ready;
			bool ready2 = ExplosionSpriteVisuals.Ready;
			WarLog.Info("PATRIOT MISSILE VISUAL READY v0.1.1.40: supplied missilelaunch_1 sheet + smoke launch effect; interception fireball animation accelerated, flash light retained, and a large dark smoke remnant now lingers/fades after contact; smoke=" + (ready ? "ready" : "fallback") + "; explosion=" + (ready2 ? "ready" : "fallback") + "; flamingDebrisStreak=" + (_debrisStreakReady ? "ready" : "fallback") + ".");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_missiles.IsEmptyIgnoreFilter && _launchRequests.IsEmptyIgnoreFilter && _interceptRequests.IsEmptyIgnoreFilter && _missileDebris.IsEmptyIgnoreFilter && _droneDebris.IsEmptyIgnoreFilter && _aircraftDebris.IsEmptyIgnoreFilter && _visuals.Count == 0 && _smoke.Count == 0 && _timedFx.Count == 0 && _interceptionFx.Count == 0 && _attachedDebris.Count == 0)
			{
				return;
			}
			ResolveInterceptorPrefab();
			ConsumeLaunchRequests();
			ConsumeInterceptRequests();
			UpdateMissiles();
			UpdateFallingDebrisStreaks();
			float num = UnityEngine.Time.deltaTime;
			if (num <= 0f)
			{
				num = 0.016f;
			}
			if (num > 0.1f)
			{
				num = 0.1f;
			}
			for (int num2 = _smoke.Count - 1; num2 >= 0; num2--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num2], num))
				{
					_smoke.RemoveAt(num2);
				}
			}
			for (int num3 = _timedFx.Count - 1; num3 >= 0; num3--)
			{
				TimedFx timedFx = _timedFx[num3];
				if (timedFx == null || timedFx.Root == null)
				{
					_timedFx.RemoveAt(num3);
				}
				else
				{
					timedFx.Life -= num;
					float t = Mathf.Clamp01(timedFx.Life / Mathf.Max(0.001f, timedFx.MaxLife));
					timedFx.Root.transform.localScale = timedFx.BaseScale * Mathf.Lerp(1.8f, 0.55f, t);
					if (timedFx.Life <= 0f)
					{
						UnityEngine.Object.Destroy(timedFx.Root);
						_timedFx.RemoveAt(num3);
					}
				}
			}
			for (int num4 = _interceptionFx.Count - 1; num4 >= 0; num4--)
			{
				InterceptionFx interceptionFx = _interceptionFx[num4];
				if (interceptionFx == null || interceptionFx.Explosion == null)
				{
					_interceptionFx.RemoveAt(num4);
				}
				else
				{
					interceptionFx.Life -= num;
					float num5 = Mathf.Clamp01(interceptionFx.Life / Mathf.Max(0.001f, interceptionFx.MaxLife));
					if (interceptionFx.FlashLight != null)
					{
						float num6 = Mathf.Clamp01((num5 - 0.62f) / 0.38f);
						interceptionFx.FlashLight.intensity = interceptionFx.BaseIntensity * num6 * num6;
					}
					bool flag = ExplosionSpriteVisuals.Update(interceptionFx.Explosion, num);
					if (!flag || interceptionFx.Life <= 0f)
					{
						if (flag)
						{
							ExplosionSpriteVisuals.Destroy(interceptionFx.Explosion);
						}
						_interceptionFx.RemoveAt(num4);
					}
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (MissileVisual value in _visuals.Values)
			{
				DestroyVisual(value);
			}
			_visuals.Clear();
			for (int i = 0; i < _smoke.Count; i++)
			{
				SmokeCircleVisuals.Destroy(_smoke[i]);
			}
			_smoke.Clear();
			for (int j = 0; j < _timedFx.Count; j++)
			{
				if (_timedFx[j] != null && _timedFx[j].Root != null)
				{
					UnityEngine.Object.Destroy(_timedFx[j].Root);
				}
			}
			_timedFx.Clear();
			for (int k = 0; k < _interceptionFx.Count; k++)
			{
				if (_interceptionFx[k] != null && _interceptionFx[k].Explosion != null)
				{
					ExplosionSpriteVisuals.Destroy(_interceptionFx[k].Explosion);
				}
			}
			_interceptionFx.Clear();
			foreach (AttachedDebrisStreak value2 in _attachedDebris.Values)
			{
				if (value2 != null && value2.Root != null)
				{
					UnityEngine.Object.Destroy(value2.Root);
				}
			}
			_attachedDebris.Clear();
			for (int l = 0; l < _debrisStreakMaterials.Length; l++)
			{
				if (_debrisStreakMaterials[l] != null)
				{
					UnityEngine.Object.Destroy(_debrisStreakMaterials[l]);
				}
			}
			for (int m = 0; m < _debrisStreakTextures.Length; m++)
			{
				if (_debrisStreakTextures[m] != null)
				{
					UnityEngine.Object.Destroy(_debrisStreakTextures[m]);
				}
			}
			base.OnDestroy();
		}

		private void UpdateMissiles()
		{
			_seen.Clear();
			if (!_missiles.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _missiles.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity))
					{
						_seen.Add(entity);
						WarPatriotMissile componentData = EntityManager.GetComponentData<WarPatriotMissile>(entity);
						if (!_visuals.TryGetValue(entity, out var value) || value == null || value.Root == null)
						{
							value = CreateMissileVisual(componentData.RuntimeId);
							_visuals[entity] = value;
							WarLog.Info("PATRIOT MISSILE VISUAL LIVE v0.0.25.2: missile #" + componentData.RuntimeId + " body=" + ((_interceptorPrefab != Entity.Null && EntityManager.Exists(_interceptorPrefab)) ? "external-pending" : "generated") + " exhaust/light=generated.");
						}
						Vector3 vector = new Vector3(componentData.Position.x, componentData.Position.y, componentData.Position.z);
						Vector3 vector2 = new Vector3(componentData.Velocity.x, componentData.Velocity.y, componentData.Velocity.z);
						value.Root.transform.position = vector;
						if (vector2.sqrMagnitude > 0.001f)
						{
							value.Root.transform.rotation = Quaternion.LookRotation(vector2.normalized, Vector3.up);
						}
						EnsureExternalProxy(value, componentData.RuntimeId);
						if (value.Proxy != Entity.Null && EntityManager.Exists(value.Proxy))
						{
							ExternalStaticPrefabUtility.SyncProxy(EntityManager, value.Proxy, componentData.Position, componentData.Velocity, 0f, 0f, 0f, hasDebris: false, quaternion.identity);
							ExternalStaticPrefabUtility.UpdateFallbackBody(EntityManager, value.Proxy, value.Body, ref value.NextBodyCheck, ref value.BodyCheckAttempts);
						}
						float num = UnityEngine.Time.deltaTime;
						if (num <= 0f)
						{
							num = 0.016f;
						}
						value.NextSmoke -= num;
						if (value.NextSmoke <= 0f)
						{
							value.NextSmoke = (WarRuntimeSettings.UltraCombatEffects ? 0.03f : 0.045f);
							Vector3 vector3 = ((vector2.sqrMagnitude > 0.001f) ? (-vector2.normalized) : Vector3.back);
							AddSmoke(SmokeCircleVisuals.Create(vector + vector3 * 4.2f, UnityEngine.Random.Range(3.7f, 6.3f), UnityEngine.Random.Range(1.2f, 2f), vector3 * 3f + Vector3.up * UnityEngine.Random.Range(0.5f, 2f), new Color(0.76f, 0.76f, 0.72f, 0.56f), 1.65f, UnityEngine.Random.Range(-28f, 28f)));
						}
					}
				}
			}
			if (_visuals.Count <= 0)
			{
				return;
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, MissileVisual> item in _visuals)
			{
				if (!_seen.Contains(item.Key) || !EntityManager.Exists(item.Key))
				{
					if (list == null)
					{
						list = new List<Entity>();
					}
					list.Add(item.Key);
				}
			}
			if (list == null)
			{
				return;
			}
			for (int j = 0; j < list.Count; j++)
			{
				if (_visuals.TryGetValue(list[j], out var value2))
				{
					DestroyVisual(value2);
				}
				_visuals.Remove(list[j]);
			}
		}

		private void ConsumeLaunchRequests()
		{
			if (_launchRequests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _launchRequests.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					WarSamLaunchVisualRequest componentData = EntityManager.GetComponentData<WarSamLaunchVisualRequest>(entity);
					Vector3 vector = new Vector3(componentData.Position.x, componentData.Position.y, componentData.Position.z);
					Entity entity2 = EntityManager.CreateEntity();
					EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
					EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
					{
						Position = componentData.Position,
						Scale = 0.9f,
						Kind = WarImpactVisualKind.MissileLaunch,
						VanillaFireRequested = 0
					});
					for (int j = 0; j < WarRuntimeSettings.ScaleEffectCount(9); j++)
					{
						AddSmoke(SmokeCircleVisuals.Create(velocity: new Vector3(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(3f, 7f), UnityEngine.Random.Range(-3f, 3f)), position: vector + Vector3.up * UnityEngine.Random.Range(0f, 3f), size: UnityEngine.Random.Range(6f, 11f), life: UnityEngine.Random.Range(2.2f, 3.5f), tint: new Color(0.72f, 0.72f, 0.68f, 0.62f), endScaleMultiplier: 2f, spin: UnityEngine.Random.Range(-40f, 40f)));
					}
					EntityManager.DestroyEntity(entity);
				}
			}
		}

		private void ConsumeInterceptRequests()
		{
			if (_interceptRequests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _interceptRequests.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					WarAirInterceptionVisualRequest componentData = EntityManager.GetComponentData<WarAirInterceptionVisualRequest>(entity);
					Vector3 vector = new Vector3(componentData.Position.x, componentData.Position.y, componentData.Position.z);
					float num = Mathf.Max(0.7f, componentData.Scale);
					float num2 = num * WarRuntimeSettings.CombatEffectSizeMultiplier;
					float num3 = (WarRuntimeSettings.UltraCombatEffects ? 0.72f : 0.6f);
					ExplosionSpriteVisuals.Effect effect = ExplosionSpriteVisuals.Create(vector, 32f * num2, num3, new Color(1f, 1f, 1f, 1f), 1.3f, UnityEngine.Random.Range(-10f, 10f), "missileinterception_1.png");
					if (effect != null && effect.Object != null)
					{
						Light light = CombatVfxBudget.AttachLight(effect.Object);
						light.type = LightType.Point;
						light.color = new Color(1f, 0.72f, 0.34f, 1f);
						light.intensity = 38f * num * WarRuntimeSettings.CombatEffectLightMultiplier;
						light.range = 285f * num * (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
						light.shadows = LightShadows.None;
						List<InterceptionFx> list = _interceptionFx;
						InterceptionFx interceptionFx = new InterceptionFx();
						interceptionFx.Explosion = effect;
						interceptionFx.FlashLight = light;
						interceptionFx.Life = num3;
						interceptionFx.MaxLife = num3;
						interceptionFx.BaseIntensity = light.intensity;
						list.Add(interceptionFx);
					}
					int num4 = Mathf.Max(1, WarRuntimeSettings.ScaleEffectCount(3));
					for (int j = 0; j < num4; j++)
					{
						float f = (float)j / (float)Mathf.Max(1, num4) * MathF.PI * 2f + UnityEngine.Random.Range(-0.35f, 0.35f);
						Vector3 vector2 = new Vector3(Mathf.Cos(f), UnityEngine.Random.Range(-0.15f, 0.45f), Mathf.Sin(f)) * UnityEngine.Random.Range(1.5f, 5f) * num2;
						AddSmoke(SmokeCircleVisuals.Create(velocity: new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0.7f, 1.8f), UnityEngine.Random.Range(-0.35f, 0.35f)), position: vector + vector2, size: UnityEngine.Random.Range(27f, 36f) * num2, life: UnityEngine.Random.Range(5.2f, 7.4f), tint: new Color(0.16f, 0.17f, 0.17f, 0.72f), endScaleMultiplier: UnityEngine.Random.Range(1.6f, 1.95f), spin: UnityEngine.Random.Range(-32f, 32f)));
					}
					EntityManager.DestroyEntity(entity);
				}
			}
		}

		private MissileVisual CreateMissileVisual(int runtimeId)
		{
			GameObject gameObject = new GameObject("WSII Patriot Missile Visual #" + runtimeId)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			gameObject2.name = "Interceptor Body";
			gameObject2.hideFlags = HideFlags.HideAndDontSave;
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			gameObject2.transform.localScale = new Vector3(0.65f, 4.1f, 0.65f);
			Component component = gameObject2.GetComponent("Collider");
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component2 = gameObject2.GetComponent<Renderer>();
			if (component2 != null)
			{
				Shader shader = Shader.Find("Unlit/Color");
				if (shader != null)
				{
					component2.material = new Material(shader);
				}
				if (component2.material != null)
				{
					component2.material.color = new Color(0.88f, 0.89f, 0.87f, 1f);
				}
			}
			GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject3.name = "Interceptor Exhaust";
			gameObject3.hideFlags = HideFlags.HideAndDontSave;
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = new Vector3(0f, 0f, -4.5f);
			gameObject3.transform.localScale = new Vector3(1.6f, 1.6f, 3.8f) * (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
			component = gameObject3.GetComponent("Collider");
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component3 = gameObject3.GetComponent<Renderer>();
			if (component3 != null)
			{
				Shader shader2 = Shader.Find("Sprites/Default");
				if (shader2 == null)
				{
					shader2 = Shader.Find("Unlit/Color");
				}
				if (shader2 != null)
				{
					component3.material = new Material(shader2);
				}
				if (component3.material != null)
				{
					component3.material.color = new Color(1f, 0.48f, 0.05f, 0.96f);
				}
			}
			Light light = CombatVfxBudget.AttachLight(gameObject3);
			light.type = LightType.Point;
			light.color = new Color(1f, 0.43f, 0.08f, 1f);
			light.intensity = 8.5f * WarRuntimeSettings.CombatEffectLightMultiplier;
			light.range = 95f * (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
			light.shadows = LightShadows.None;
			MissileVisual missileVisual = new MissileVisual();
			missileVisual.Root = gameObject;
			missileVisual.Body = gameObject2;
			missileVisual.Exhaust = gameObject3;
			missileVisual.ExhaustLight = light;
			missileVisual.Proxy = Entity.Null;
			missileVisual.NextSmoke = 0f;
			return missileVisual;
		}

		private void ResolveInterceptorPrefab()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if ((realtimeSinceStartup < _nextPrefabResolve && _interceptorPrefab != Entity.Null && EntityManager.Exists(_interceptorPrefab)) || realtimeSinceStartup < _nextPrefabResolve)
			{
				return;
			}
			_nextPrefabResolve = realtimeSinceStartup + 2f;
			if (_prefabSystem == null)
			{
				_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			if (_prefabSystem != null)
			{
				_interceptorPrefab = ExternalStaticPrefabUtility.FindPrefabEntity(_prefabSystem, EntityManager, "mim104missile");
				if (_interceptorPrefab != Entity.Null && EntityManager.Exists(_interceptorPrefab) && !_loggedPrefabReady)
				{
					_loggedPrefabReady = true;
					WarLog.Info("INTERCEPTOR MISSILE ASSET READY v0.0.25.2: prefab='mim104missile' entity=" + _interceptorPrefab.Index + ":" + _interceptorPrefab.Version + ".");
				}
			}
		}

		private void EnsureExternalProxy(MissileVisual visual, int runtimeId)
		{
			if (visual != null && !(visual.Proxy != Entity.Null) && !(_interceptorPrefab == Entity.Null) && EntityManager.Exists(_interceptorPrefab))
			{
				Entity entity = ExternalStaticPrefabUtility.CreateProxy(EntityManager, _interceptorPrefab, ref _createEntityFromArchetypeMethod, out var mode, preferInstantiate: false);
				if (!(entity == Entity.Null) && EntityManager.Exists(entity))
				{
					visual.Proxy = entity;
					WarLog.Info("PATRIOT INTERCEPTOR EXTERNAL VISUAL LIVE v0.0.25.2: missile #" + runtimeId + " prefab='mim104missile' proxy=" + entity.Index + ":" + entity.Version + " mode=" + mode + ".");
				}
			}
		}

		private void SpawnLitBurst(string name, Vector3 pos, float size, Color color, float life, float intensity, float range)
		{
			size *= WarRuntimeSettings.CombatEffectSizeMultiplier;
			intensity *= WarRuntimeSettings.CombatEffectLightMultiplier;
			range *= (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
			if (WarRuntimeSettings.UltraCombatEffects)
			{
				life *= 1.2f;
			}
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.position = pos;
			gameObject.transform.localScale = Vector3.one * size;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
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
			light.color = color;
			light.intensity = intensity;
			light.range = range;
			light.shadows = LightShadows.None;
			List<TimedFx> list = _timedFx;
			TimedFx timedFx = new TimedFx();
			timedFx.Root = gameObject;
			timedFx.Life = life;
			timedFx.MaxLife = life;
			timedFx.BaseScale = Vector3.one * size;
			list.Add(timedFx);
		}

		private void UpdateFallingDebrisStreaks()
		{
			_seenDebris.Clear();
			Camera main = Camera.main;
			if (_debrisStreakReady)
			{
				if (!_missileDebris.IsEmptyIgnoreFilter)
				{
					using NativeArray<Entity> nativeArray = _missileDebris.ToEntityArray(Allocator.Temp);
					for (int i = 0; i < nativeArray.Length; i++)
					{
						Entity entity = nativeArray[i];
						if (EntityManager.Exists(entity) && EntityManager.GetComponentData<MissileDebrisState>(entity).Impacted == 0)
						{
							UpdateAttachedDebris(entity, 44f, main);
						}
					}
				}
				if (!_droneDebris.IsEmptyIgnoreFilter)
				{
					using NativeArray<Entity> nativeArray2 = _droneDebris.ToEntityArray(Allocator.Temp);
					for (int j = 0; j < nativeArray2.Length; j++)
					{
						Entity entity2 = nativeArray2[j];
						if (EntityManager.Exists(entity2) && EntityManager.GetComponentData<ShahedCrashState>(entity2).Impacted == 0)
						{
							UpdateAttachedDebris(entity2, 18f, main);
						}
					}
				}
				if (!_aircraftDebris.IsEmptyIgnoreFilter)
				{
					using NativeArray<Entity> nativeArray3 = _aircraftDebris.ToEntityArray(Allocator.Temp);
					for (int k = 0; k < nativeArray3.Length; k++)
					{
						Entity entity3 = nativeArray3[k];
						if (EntityManager.Exists(entity3) && EntityManager.GetComponentData<A10CrashState>(entity3).Impacted == 0)
						{
							UpdateAttachedDebris(entity3, 26f, main);
						}
					}
				}
			}
			if (_attachedDebris.Count == 0)
			{
				return;
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, AttachedDebrisStreak> item in _attachedDebris)
			{
				if (!_seenDebris.Contains(item.Key) || !EntityManager.Exists(item.Key))
				{
					if (list == null)
					{
						list = new List<Entity>();
					}
					list.Add(item.Key);
				}
			}
			if (list == null)
			{
				return;
			}
			for (int l = 0; l < list.Count; l++)
			{
				if (_attachedDebris.TryGetValue(list[l], out var value) && value != null && value.Root != null)
				{
					UnityEngine.Object.Destroy(value.Root);
				}
				_attachedDebris.Remove(list[l]);
			}
		}

		private void UpdateAttachedDebris(Entity entity, float baseSize, Camera activeCamera)
		{
			_seenDebris.Add(entity);
			ThreatPosition componentData = EntityManager.GetComponentData<ThreatPosition>(entity);
			WarThreat componentData2 = EntityManager.GetComponentData<WarThreat>(entity);
			if (!_attachedDebris.TryGetValue(entity, out var value) || value == null || value.Root == null)
			{
				value = CreateAttachedDebris(baseSize, componentData2.RuntimeId);
				if (value == null)
				{
					return;
				}
				_attachedDebris[entity] = value;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			value.Root.transform.position = new Vector3(componentData.Value.x, componentData.Value.y, componentData.Value.z);
			if (activeCamera != null)
			{
				value.Root.transform.rotation = activeCamera.transform.rotation;
			}
			float num = 1f + 0.18f * Mathf.Sin(realtimeSinceStartup * 10f + (float)value.Seed * 0.37f);
			value.Root.transform.localScale = new Vector3(value.BaseSize * num, value.BaseSize * num, 1f);
			int num2 = (Mathf.FloorToInt(realtimeSinceStartup * 12f) + value.Seed) & 3;
			if (value.Renderer != null)
			{
				value.Renderer.sharedMaterial = _debrisStreakMaterials[num2];
			}
			if (value.Glow != null)
			{
				value.Glow.intensity = 6.5f + 2.8f * (0.5f + 0.5f * Mathf.Sin(realtimeSinceStartup * 10f + (float)value.Seed));
			}
		}

		private AttachedDebrisStreak CreateAttachedDebris(float baseSize, int seed)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
			gameObject.name = "WSII Falling Flaming Debris Streak #" + seed;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				return null;
			}
			component2.sharedMaterial = _debrisStreakMaterials[Mathf.Abs(seed) & 3];
			component2.shadowCastingMode = ShadowCastingMode.Off;
			component2.receiveShadows = false;
			Light light = null;
			if (CountActiveDebrisGlowLights() < 8)
			{
				light = CombatVfxBudget.AttachLight(gameObject);
				light.type = LightType.Point;
				light.color = new Color(1f, 0.36f, 0.04f, 1f);
				light.intensity = 7f;
				light.range = baseSize * 2.8f;
				light.shadows = LightShadows.None;
			}
			AttachedDebrisStreak attachedDebrisStreak = new AttachedDebrisStreak();
			attachedDebrisStreak.Root = gameObject;
			attachedDebrisStreak.Renderer = component2;
			attachedDebrisStreak.Glow = light;
			attachedDebrisStreak.BaseSize = baseSize;
			attachedDebrisStreak.Seed = seed;
			return attachedDebrisStreak;
		}

		private int CountActiveDebrisGlowLights()
		{
			int num = 0;
			foreach (AttachedDebrisStreak value in _attachedDebris.Values)
			{
				if (value != null && value.Glow != null && ++num >= 8)
				{
					break;
				}
			}
			return num;
		}

		private bool LoadDebrisStreakFrames()
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (shader == null)
			{
				shader = Shader.Find("Unlit/Transparent");
			}
			if (shader == null)
			{
				WarLog.Warn("FLAMING DEBRIS STREAK DISABLED v0.0.27.6: no transparent shader was available.");
				return false;
			}
			Assembly executingAssembly = Assembly.GetExecutingAssembly();
			for (int i = 0; i < _debrisStreakTextures.Length; i++)
			{
				string name = "WarSkylinesII.Assets.VFX.flaming_debris_streak_0" + (i + 1) + ".png";
				byte[] array;
				using (Stream stream = executingAssembly.GetManifestResourceStream(name))
				{
					if (stream == null)
					{
						WarLog.Warn("FLAMING DEBRIS STREAK DISABLED v0.0.27.6: missing embedded frame " + (i + 1) + ".");
						return false;
					}
					array = new byte[stream.Length];
					int j;
					int num;
					for (j = 0; j < array.Length; j += num)
					{
						num = stream.Read(array, j, array.Length - j);
						if (num <= 0)
						{
							break;
						}
					}
					if (j != array.Length)
					{
						return false;
					}
				}
				Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: false)
				{
					name = "WSII Flaming Debris Streak Frame " + (i + 1),
					hideFlags = HideFlags.HideAndDontSave,
					wrapMode = TextureWrapMode.Clamp,
					filterMode = FilterMode.Bilinear
				};
				if (!texture2D.LoadImage(array, markNonReadable: true))
				{
					UnityEngine.Object.Destroy(texture2D);
					WarLog.Warn("FLAMING DEBRIS STREAK DISABLED v0.0.27.6: frame " + (i + 1) + " could not be decoded.");
					return false;
				}
				Material material = new Material(shader)
				{
					name = "WSII Flaming Debris Streak Material " + (i + 1),
					hideFlags = HideFlags.HideAndDontSave,
					mainTexture = texture2D,
					color = Color.white
				};
				_debrisStreakTextures[i] = texture2D;
				_debrisStreakMaterials[i] = material;
			}
			return true;
		}

		private void AddSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 1100)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
		}

		private void DestroyVisual(MissileVisual v)
		{
			if (v != null)
			{
				if (v.Proxy != Entity.Null)
				{
					ExternalStaticPrefabUtility.DeleteProxy(EntityManager, v.Proxy);
				}
				if (v.Root != null)
				{
					UnityEngine.Object.Destroy(v.Root);
				}
			}
		}

		[Preserve]
		public PatriotMissileVisualSystem()
		{
		}
	}
}
