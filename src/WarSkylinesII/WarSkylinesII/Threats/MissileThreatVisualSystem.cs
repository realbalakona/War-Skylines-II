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

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class MissileThreatVisualSystem : SystemBase
	{
		private sealed class Visual
		{
			public GameObject Root;

			public GameObject Body;

			public float NextBodyCheck;

			public byte BodyCheckAttempts;

			public GameObject Exhaust;

			public Light Light;

			public Entity Proxy;

			public string ExternalPrefabName;

			public float ExternalYaw;

			public float ExternalPitch;

			public float ExternalRoll;

			public bool External;

			public float NextSmoke;

			public float NextProxyAttempt;
		}

		private EntityQuery _query;

		private readonly Dictionary<Entity, Visual> _visuals = new Dictionary<Entity, Visual>();

		private readonly Dictionary<string, Entity> _externalPrefabs = new Dictionary<string, Entity>();

		private readonly HashSet<string> _loggedExternalReady = new HashSet<string>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private PrefabSystem _prefabSystem;

		private MethodInfo _createEntityFromArchetypeMethod;

		private float _nextResolveAttempt;

		private int _resolvedRegistryRevision = int.MinValue;

		private int _resolveAttempts;

		private const int MaxSmoke = 1200;

		public static bool ExternalHypersonicReady { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_query = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<WarMissileThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>());
			WarLog.Info("MISSILE THREAT VISUAL READY v0.0.26.1: ballistic and hypersonic models use lightweight ObjectData live objects with bounded proxy retries.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_query.IsEmptyIgnoreFilter && _visuals.Count == 0 && _smoke.Count == 0)
			{
				return;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			int revision = ThreatRegistry.Revision;
			if (revision != _resolvedRegistryRevision && _nextResolveAttempt == float.MaxValue)
			{
				_nextResolveAttempt = 0f;
				_resolveAttempts = 0;
			}
			if (revision != _resolvedRegistryRevision && realtimeSinceStartup >= _nextResolveAttempt && _resolveAttempts < 30)
			{
				_nextResolveAttempt = realtimeSinceStartup + 2f;
				_resolveAttempts++;
				if (ResolveRequestedPrefabs())
				{
					_resolvedRegistryRevision = revision;
					_resolveAttempts = 0;
					_nextResolveAttempt = float.MaxValue;
				}
				else if (_resolveAttempts >= 30)
				{
					_resolvedRegistryRevision = revision;
					WarLog.Info("MISSILE THREAT ASSET SEARCH STOPPED v0.0.27.2: unresolved optional prefabs exhausted the bounded load window; no recurring reflection search remains until the threat registry changes.");
				}
			}
			_seen.Clear();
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
					_seen.Add(entity);
					WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
					WarMissileThreat componentData2 = EntityManager.GetComponentData<WarMissileThreat>(entity);
					ThreatPosition componentData3 = EntityManager.GetComponentData<ThreatPosition>(entity);
					ThreatMotion componentData4 = EntityManager.GetComponentData<ThreatMotion>(entity);
					ThreatProfile profile = null;
					string text = componentData.ProfileId.ToString();
					if (!string.IsNullOrEmpty(text))
					{
						ThreatRegistry.TryGet(text, out profile);
					}
					if (!_visuals.TryGetValue(entity, out var value) || value == null || value.Root == null)
					{
						value = CreateVisual(componentData.RuntimeId, componentData2.Variant, profile);
						_visuals[entity] = value;
					}
					bool flag = EntityManager.HasComponent<MissileDebrisState>(entity);
					quaternion debrisRotation = (flag ? EntityManager.GetComponentData<MissileDebrisState>(entity).Rotation : quaternion.identity);
					Vector3 vector = new Vector3(componentData3.Value.x, componentData3.Value.y, componentData3.Value.z);
					Vector3 vector2 = new Vector3(componentData4.Velocity.x, componentData4.Velocity.y, componentData4.Velocity.z);
					value.Root.transform.position = vector;
					if (vector2.sqrMagnitude > 0.001f && !flag)
					{
						value.Root.transform.rotation = Quaternion.LookRotation(vector2.normalized, Vector3.up);
					}
					else if (flag)
					{
						value.Root.transform.rotation = new Quaternion(debrisRotation.value.x, debrisRotation.value.y, debrisRotation.value.z, debrisRotation.value.w);
					}
					if (value.External)
					{
						if ((value.Proxy == Entity.Null || !EntityManager.Exists(value.Proxy)) && realtimeSinceStartup >= value.NextProxyAttempt)
						{
							value.NextProxyAttempt = realtimeSinceStartup + 2f;
							TryCreateExternalProxy(entity, componentData, value);
						}
						if (value.Proxy != Entity.Null && EntityManager.Exists(value.Proxy))
						{
							ExternalStaticPrefabUtility.SyncProxy(EntityManager, value.Proxy, componentData3.Value, componentData4.Velocity, value.ExternalYaw, value.ExternalPitch, value.ExternalRoll, flag, debrisRotation);
						}
						ExternalStaticPrefabUtility.UpdateFallbackBody(EntityManager, value.Proxy, value.Body, ref value.NextBodyCheck, ref value.BodyCheckAttempts);
					}
					if (flag || componentData2.Variant == MissileThreatVariant.GlideBomb)
					{
						if (value.Exhaust != null)
						{
							value.Exhaust.SetActive(value: false);
						}
						if (value.Light != null)
						{
							value.Light.enabled = false;
						}
					}
					else
					{
						if (value.Exhaust != null)
						{
							value.Exhaust.SetActive(value: true);
						}
						if (value.Light != null)
						{
							value.Light.enabled = true;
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
					value.NextSmoke -= num;
					if (value.NextSmoke <= 0f && ((componentData2.Variant != MissileThreatVariant.GlideBomb) | flag))
					{
						value.NextSmoke = ((componentData.State == ThreatFlightState.Terminal) ? 0.07f : 0.045f);
						Vector3 vector3 = ((vector2.sqrMagnitude > 0.001f) ? (-vector2.normalized) : Vector3.back);
						Color tint = ((componentData.State == ThreatFlightState.Terminal) ? new Color(0.2f, 0.2f, 0.18f, 0.72f) : new Color(0.72f, 0.72f, 0.69f, 0.58f));
						AddSmoke(SmokeCircleVisuals.Create(vector + vector3 * 4f, UnityEngine.Random.Range(4f, 7f), UnityEngine.Random.Range(1.4f, 2.3f), vector3 * 4f + Vector3.up * UnityEngine.Random.Range(0.5f, 2f), tint, 1.8f, UnityEngine.Random.Range(-30f, 30f)));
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
			float num2 = UnityEngine.Time.deltaTime;
			if (num2 <= 0f)
			{
				num2 = 0.016f;
			}
			if (num2 > 0.1f)
			{
				num2 = 0.1f;
			}
			for (int num3 = _smoke.Count - 1; num3 >= 0; num3--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num3], num2))
				{
					_smoke.RemoveAt(num3);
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
			ExternalHypersonicReady = false;
			base.OnDestroy();
		}

		private bool ResolveRequestedPrefabs()
		{
			if (_prefabSystem == null)
			{
				_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			if (_prefabSystem == null)
			{
				return false;
			}
			bool result = true;
			foreach (ThreatProfile item in ThreatRegistry.All)
			{
				if (item != null && !string.IsNullOrEmpty(item.ExternalPrefabName) && (!_externalPrefabs.TryGetValue(item.ExternalPrefabName, out var value) || !(value != Entity.Null) || !EntityManager.Exists(value)))
				{
					Entity entity = ExternalStaticPrefabUtility.FindPrefabEntity(_prefabSystem, EntityManager, item.ExternalPrefabName);
					_externalPrefabs[item.ExternalPrefabName] = entity;
					if (entity == Entity.Null || !EntityManager.Exists(entity))
					{
						result = false;
					}
					if (entity != Entity.Null && EntityManager.Exists(entity) && !_loggedExternalReady.Contains(item.ExternalPrefabName))
					{
						_loggedExternalReady.Add(item.ExternalPrefabName);
						WarLog.Info("MISSILE THREAT EXTERNAL ASSET READY v0.0.25.3: prefab='" + item.ExternalPrefabName + "' entity=" + entity.Index + ":" + entity.Version + " profile=" + item.Id + ".");
					}
				}
			}
			ExternalHypersonicReady = _externalPrefabs.TryGetValue("rgm90halbardws2", out var value2) && value2 != Entity.Null && EntityManager.Exists(value2);
			return result;
		}

		private Visual CreateVisual(int runtimeId, MissileThreatVariant variant, ThreatProfile profile)
		{
			bool flag = profile != null && !string.IsNullOrEmpty(profile.ExternalPrefabName);
			Entity value = Entity.Null;
			if (flag)
			{
				_externalPrefabs.TryGetValue(profile.ExternalPrefabName, out value);
			}
			bool flag2 = flag && value != Entity.Null && EntityManager.Exists(value);
			GameObject gameObject = new GameObject("WSII Enemy Missile #" + runtimeId)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			GameObject gameObject2 = null;
			gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			gameObject2.hideFlags = HideFlags.HideAndDontSave;
			gameObject2.name = "Missile Body";
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			gameObject2.transform.localScale = variant switch
			{
				MissileThreatVariant.Hypersonic => new Vector3(0.5f, 4.8f, 0.5f), 
				MissileThreatVariant.Cruise => new Vector3(0.45f, 3.8f, 0.45f), 
				MissileThreatVariant.GlideBomb => new Vector3(0.65f, 2f, 0.65f), 
				_ => new Vector3(0.72f, 5.8f, 0.72f), 
			};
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
					component2.material.color = new Color(0.82f, 0.83f, 0.81f, 1f);
				}
			}
			if (variant == MissileThreatVariant.Cruise || variant == MissileThreatVariant.GlideBomb)
			{
				GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
				gameObject3.name = "Cruise missile wings";
				gameObject3.hideFlags = HideFlags.HideAndDontSave;
				gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
				gameObject3.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
				gameObject3.transform.localScale = new Vector3(4.2f / gameObject2.transform.localScale.x, 0.12f / gameObject2.transform.localScale.z, 1.05f / gameObject2.transform.localScale.y);
				Component component3 = gameObject3.GetComponent("Collider");
				if (component3 != null)
				{
					Object.Destroy(component3);
				}
				gameObject3.GetComponent<Renderer>().sharedMaterial = gameObject2.GetComponent<Renderer>().sharedMaterial;
			}
			GameObject gameObject4 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject4.hideFlags = HideFlags.HideAndDontSave;
			gameObject4.name = "Enemy Missile Exhaust";
			gameObject4.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject4.transform.localPosition = new Vector3(0f, 0f, (variant == MissileThreatVariant.Hypersonic) ? (-5.2f) : (-6.1f));
			gameObject4.transform.localScale = ((variant == MissileThreatVariant.Hypersonic) ? new Vector3(0.72f, 0.72f, 2f) : new Vector3(1.25f, 1.25f, 3.2f));
			Component component4 = gameObject4.GetComponent("Collider");
			if (component4 != null)
			{
				Object.Destroy(component4);
			}
			Renderer component5 = gameObject4.GetComponent<Renderer>();
			if (component5 != null)
			{
				Shader shader2 = Shader.Find("Sprites/Default");
				if (shader2 == null)
				{
					shader2 = Shader.Find("Unlit/Color");
				}
				if (shader2 != null)
				{
					component5.material = new Material(shader2);
				}
				if (component5.material != null)
				{
					component5.material.color = new Color(1f, 0.32f, 0.03f, 0.95f);
				}
			}
			if (variant == MissileThreatVariant.GlideBomb)
			{
				gameObject4.SetActive(value: false);
			}
			Light light = gameObject4.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = new Color(1f, 0.28f, 0.04f, 1f);
			light.intensity = ((variant == MissileThreatVariant.Hypersonic) ? 11f : 8f);
			light.range = ((variant == MissileThreatVariant.Hypersonic) ? 115f : 95f);
			light.shadows = LightShadows.None;
			Visual visual = new Visual();
			visual.Root = gameObject;
			visual.Body = gameObject2;
			visual.Exhaust = gameObject4;
			visual.Light = light;
			visual.Proxy = Entity.Null;
			visual.ExternalPrefabName = (flag ? profile.ExternalPrefabName : null);
			visual.ExternalYaw = profile?.ExternalVisualYawDegrees ?? 0f;
			visual.ExternalPitch = profile?.ExternalVisualPitchDegrees ?? 0f;
			visual.ExternalRoll = profile?.ExternalVisualRollDegrees ?? 0f;
			visual.External = flag;
			visual.NextSmoke = 0f;
			Visual result = visual;
			WarLog.Info("MISSILE THREAT VISUAL LIVE: threat #" + runtimeId + " variant=" + variant.ToString() + " body=" + (flag2 ? ("external:'" + profile.ExternalPrefabName + "'") : "generated") + " exhaust=generated.");
			return result;
		}

		private void TryCreateExternalProxy(Entity threatEntity, WarThreat threat, Visual visual)
		{
			if (visual != null && !string.IsNullOrEmpty(visual.ExternalPrefabName) && _externalPrefabs.TryGetValue(visual.ExternalPrefabName, out var value) && !(value == Entity.Null) && EntityManager.Exists(value))
			{
				Entity entity = ExternalStaticPrefabUtility.CreateProxy(EntityManager, value, ref _createEntityFromArchetypeMethod, out var mode, preferInstantiate: false);
				if (entity != Entity.Null && EntityManager.Exists(entity))
				{
					visual.Proxy = entity;
					WarLog.Info("MISSILE THREAT EXTERNAL VISUAL LIVE v0.0.26.1: threat #" + threat.RuntimeId + " prefab='" + visual.ExternalPrefabName + "' proxy=" + entity.Index + ":" + entity.Version + " mode=" + mode + " fallbackBody=retained-until-render-ready correction(yaw,pitch,roll)=(" + visual.ExternalYaw.ToString("0") + "," + visual.ExternalPitch.ToString("0") + "," + visual.ExternalRoll.ToString("0") + ")deg.");
				}
			}
		}

		private void AddSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 1200)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
		}

		private void DestroyVisual(Visual visual)
		{
			if (visual != null)
			{
				if (visual.Proxy != Entity.Null)
				{
					ExternalStaticPrefabUtility.DeleteProxy(EntityManager, visual.Proxy);
				}
				if (visual.Root != null)
				{
					Object.Destroy(visual.Root);
				}
			}
		}

		[Preserve]
		public MissileThreatVisualSystem()
		{
		}
	}
}
