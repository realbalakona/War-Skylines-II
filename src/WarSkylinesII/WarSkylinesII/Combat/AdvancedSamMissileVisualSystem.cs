using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Prefabs;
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
	public sealed class AdvancedSamMissileVisualSystem : SystemBase
	{
		private sealed class Visual
		{
			public GameObject Root;

			public GameObject Body;

			public float NextBodyCheck;

			public byte BodyCheckAttempts;

			public GameObject Exhaust;

			public Entity Proxy;

			public Light Light;

			public float NextSmoke;
		}

		private EntityQuery _query;

		private readonly Dictionary<Entity, Visual> _visuals = new Dictionary<Entity, Visual>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private PrefabSystem _prefabSystem;

		private Entity _interceptorPrefab = Entity.Null;

		private MethodInfo _createEntityFromArchetypeMethod;

		private float _nextResolve;

		private bool _loggedPrefab;

		private const string InterceptorPrefabName = "mim104missile";

		private const int MaxSmoke = 900;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_query = GetEntityQuery(ComponentType.ReadOnly<WarAdvancedSamMissile>());
			WarLog.Info("ADVANCED SAM VISUAL READY v0.0.26.1: shared external interceptor body 'mim104missile' used when available for Pantsir/M-SAM/THAAD; generated fallback retained.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_query.IsEmptyIgnoreFilter && _visuals.Count == 0 && _smoke.Count == 0)
			{
				return;
			}
			ResolveInterceptorPrefab();
			_seen.Clear();
			if (!_query.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _query.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity))
					{
						_seen.Add(entity);
						WarAdvancedSamMissile componentData = EntityManager.GetComponentData<WarAdvancedSamMissile>(entity);
						if (!_visuals.TryGetValue(entity, out var value) || value == null || value.Root == null)
						{
							value = CreateVisual(componentData);
							_visuals[entity] = value;
							WarLog.Info("ADVANCED SAM VISUAL LIVE: missile #" + componentData.RuntimeId + " owner=" + componentData.OwnerKind.ToString() + " weapon=" + componentData.WeaponProfileId.ToString() + ".");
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
						if (num > 0.1f)
						{
							num = 0.1f;
						}
						value.NextSmoke -= num;
						if (value.NextSmoke <= 0f)
						{
							ref float reference = ref value.NextSmoke;
							float num2;
							if (WarRuntimeSettings.UltraCombatEffects)
							{
								num2 = ((componentData.OwnerKind == AdvancedSamOwnerKind.Thaad) ? 0.028f : 0.036f);
							}
							else
							{
								num2 = ((componentData.OwnerKind == AdvancedSamOwnerKind.Thaad) ? 0.042f : 0.055f);
							}
							reference = num2;
							Vector3 vector3 = ((vector2.sqrMagnitude > 0.001f) ? (-vector2.normalized) : Vector3.back);
							AddSmoke(SmokeCircleVisuals.Create(vector + vector3 * 4f, UnityEngine.Random.Range(3.8f, 6.5f), UnityEngine.Random.Range(1.2f, 2f), vector3 * 2.5f + Vector3.up * UnityEngine.Random.Range(0.4f, 1.6f), new Color(0.76f, 0.76f, 0.72f, 0.56f), 1.7f, UnityEngine.Random.Range(-30f, 30f)));
						}
					}
				}
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, Visual> item in _visuals)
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
			if (list != null)
			{
				for (int j = 0; j < list.Count; j++)
				{
					DestroyVisual(_visuals[list[j]]);
					_visuals.Remove(list[j]);
				}
			}
			float num3 = UnityEngine.Time.deltaTime;
			if (num3 <= 0f)
			{
				num3 = 0.016f;
			}
			if (num3 > 0.1f)
			{
				num3 = 0.1f;
			}
			for (int num4 = _smoke.Count - 1; num4 >= 0; num4--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num4], num3))
				{
					_smoke.RemoveAt(num4);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (Visual value in _visuals.Values)
			{
				DestroyVisual(value);
			}
			_visuals.Clear();
			for (int i = 0; i < _smoke.Count; i++)
			{
				SmokeCircleVisuals.Destroy(_smoke[i]);
			}
			_smoke.Clear();
			base.OnDestroy();
		}

		private void ResolveInterceptorPrefab()
		{
			if (_interceptorPrefab != Entity.Null && EntityManager.Exists(_interceptorPrefab))
			{
				return;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup < _nextResolve)
			{
				return;
			}
			_nextResolve = realtimeSinceStartup + 2f;
			if (_prefabSystem == null)
			{
				_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			if (_prefabSystem != null)
			{
				_interceptorPrefab = ExternalStaticPrefabUtility.FindPrefabEntity(_prefabSystem, EntityManager, "mim104missile");
				if (_interceptorPrefab != Entity.Null && EntityManager.Exists(_interceptorPrefab) && !_loggedPrefab)
				{
					_loggedPrefab = true;
					WarLog.Info("ADVANCED INTERCEPTOR ASSET READY v0.0.26.1: prefab='mim104missile' entity=" + _interceptorPrefab.Index + ":" + _interceptorPrefab.Version + ".");
				}
			}
		}

		private void EnsureExternalProxy(Visual v, int runtimeId)
		{
			if (v != null && !(v.Proxy != Entity.Null) && !(_interceptorPrefab == Entity.Null) && EntityManager.Exists(_interceptorPrefab))
			{
				Entity entity = ExternalStaticPrefabUtility.CreateProxy(EntityManager, _interceptorPrefab, ref _createEntityFromArchetypeMethod, out var mode, preferInstantiate: false);
				if (!(entity == Entity.Null) && EntityManager.Exists(entity))
				{
					v.Proxy = entity;
					WarLog.Info("ADVANCED INTERCEPTOR EXTERNAL VISUAL LIVE v0.0.26.1: missile #" + runtimeId + " proxy=" + entity.Index + ":" + entity.Version + " mode=" + mode + ".");
				}
			}
		}

		private static Visual CreateVisual(WarAdvancedSamMissile m)
		{
			bool flag = m.OwnerKind == AdvancedSamOwnerKind.Thaad;
			GameObject gameObject = new GameObject("WSII Advanced SAM #" + m.RuntimeId)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			gameObject2.hideFlags = HideFlags.HideAndDontSave;
			gameObject2.name = "Interceptor Body";
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			gameObject2.transform.localScale = (flag ? new Vector3(0.72f, 5.4f, 0.72f) : new Vector3(0.48f, 3.7f, 0.48f));
			Component component = gameObject2.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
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
			gameObject3.hideFlags = HideFlags.HideAndDontSave;
			gameObject3.name = "Interceptor Exhaust";
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject3.transform.localPosition = new Vector3(0f, 0f, flag ? (-5.9f) : (-4.1f));
			gameObject3.transform.localScale = (flag ? new Vector3(1.6f, 1.6f, 4.2f) : new Vector3(1.25f, 1.25f, 3.2f)) * (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
			component = gameObject3.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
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
					component3.material.color = new Color(1f, 0.45f, 0.05f, 0.96f);
				}
			}
			Light light = CombatVfxBudget.AttachLight(gameObject3);
			light.type = LightType.Point;
			light.color = new Color(1f, 0.42f, 0.06f, 1f);
			light.intensity = (flag ? 12f : 8f) * WarRuntimeSettings.CombatEffectLightMultiplier;
			light.range = (flag ? 130f : 90f) * (WarRuntimeSettings.UltraCombatEffects ? 1.35f : 1f);
			light.shadows = LightShadows.None;
			Visual visual = new Visual();
			visual.Root = gameObject;
			visual.Body = gameObject2;
			visual.Exhaust = gameObject3;
			visual.Proxy = Entity.Null;
			visual.Light = light;
			visual.NextSmoke = 0f;
			return visual;
		}

		private void AddSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 900)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
		}

		private void DestroyVisual(Visual v)
		{
			if (v != null)
			{
				if (v.Proxy != Entity.Null)
				{
					ExternalStaticPrefabUtility.DeleteProxy(EntityManager, v.Proxy);
				}
				if (v.Root != null)
				{
					Object.Destroy(v.Root);
				}
			}
		}

		[Preserve]
		public AdvancedSamMissileVisualSystem()
		{
		}
	}
}
