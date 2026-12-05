using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Game.Common;
using Game.Objects;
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
	public sealed class A10VisualSystem : SystemBase
	{
		private static readonly string[] PrefabNames = new string[6] { "A-10 Warthog (copy) (copy)", "A-10 Warthog (copy)", "A-10 Warthog_disick (copy) (copy)", "A-10 Warthog_disick (copy)", "A-10 Warthog_disick", "A-10 Warthog" };

		private const float VisualYawCorrectionDegrees = 90f;

		private const float MaxVisualBankDegrees = 72f;

		private EntityQuery _aircraft;

		private readonly Dictionary<Entity, Entity> _proxyByThreat = new Dictionary<Entity, Entity>();

		private readonly Dictionary<Entity, GameObject> _fallbackByThreat = new Dictionary<Entity, GameObject>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private PrefabSystem _prefabSystem;

		private Entity _prefab;

		private string _resolvedPrefabName = "";

		private MethodInfo _createEntityFromArchetypeMethod;

		private float _nextResolveAttempt;

		private bool _loggedReady;

		private bool _warnedWaiting;

		private bool _warnedMissingRender;

		private Material _body;

		private Material _dark;

		public static bool ExternalA10Ready { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_aircraft = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<A10Threat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>());
			_body = MakeMaterial(new UnityEngine.Color(0.34f, 0.38f, 0.31f, 1f));
			_dark = MakeMaterial(new UnityEngine.Color(0.12f, 0.13f, 0.12f, 1f));
			WarLog.Info("A10 VISUAL SYSTEM READY v0.1.1.29: resolving registered A-10 StaticObjectPrefab aliases; generated fallback is last-resort only.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_aircraft.IsEmptyIgnoreFilter && _proxyByThreat.Count == 0 && _fallbackByThreat.Count == 0)
			{
				return;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup >= _nextResolveAttempt && (_prefab == Entity.Null || !EntityManager.Exists(_prefab)))
			{
				_nextResolveAttempt = realtimeSinceStartup + 2f;
				ResolvePrefab();
			}
			_seen.Clear();
			if (!_aircraft.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _aircraft.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seen.Add(entity);
					WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
					ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
					ThreatMotion componentData3 = EntityManager.GetComponentData<ThreatMotion>(entity);
					A10Threat componentData4 = EntityManager.GetComponentData<A10Threat>(entity);
					bool flag = EntityManager.HasComponent<A10CrashState>(entity);
					quaternion crashRotation = (flag ? EntityManager.GetComponentData<A10CrashState>(entity).Rotation : quaternion.identity);
					if (_prefab != Entity.Null && EntityManager.Exists(_prefab))
					{
						Entity entity2 = EnsureProxy(entity, componentData.RuntimeId);
						if (entity2 != Entity.Null && EntityManager.Exists(entity2))
						{
							DestroyFallback(entity);
							SyncProxy(entity2, componentData2.Value, componentData3.Velocity, componentData4.BankDegrees, flag, crashRotation);
						}
						else
						{
							UpdateFallback(entity, componentData.RuntimeId, componentData2.Value, componentData3.Velocity, componentData4.BankDegrees, flag, crashRotation);
						}
					}
					else
					{
						DestroyProxy(entity);
						UpdateFallback(entity, componentData.RuntimeId, componentData2.Value, componentData3.Velocity, componentData4.BankDegrees, flag, crashRotation);
					}
				}
			}
			CleanupStale();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (KeyValuePair<Entity, Entity> item in _proxyByThreat)
			{
				DeleteProxy(item.Value);
			}
			_proxyByThreat.Clear();
			foreach (GameObject value in _fallbackByThreat.Values)
			{
				if (value != null)
				{
					UnityEngine.Object.Destroy(value);
				}
			}
			_fallbackByThreat.Clear();
			if (_body != null)
			{
				UnityEngine.Object.Destroy(_body);
			}
			if (_dark != null)
			{
				UnityEngine.Object.Destroy(_dark);
			}
			ExternalA10Ready = false;
			base.OnDestroy();
		}

		private void ResolvePrefab()
		{
			if (_prefabSystem == null)
			{
				_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			if (_prefabSystem == null)
			{
				return;
			}
			_prefab = Entity.Null;
			_resolvedPrefabName = "";
			bool flag = false;
			for (int i = 0; i < PrefabNames.Length; i++)
			{
				string text = PrefabNames[i];
				PrefabBase prefabBase = ExternalStaticPrefabUtility.FindPrefabBase(_prefabSystem, text);
				if (prefabBase == null)
				{
					continue;
				}
				_resolvedPrefabName = ((!string.IsNullOrEmpty(prefabBase.name)) ? prefabBase.name : text);
				if (!HasLoadedRenderMesh(prefabBase))
				{
					flag = true;
					continue;
				}
				Entity entity = ExternalStaticPrefabUtility.FindPrefabEntity(_prefabSystem, EntityManager, text);
				if (!(entity == Entity.Null) && EntityManager.Exists(entity))
				{
					_prefab = entity;
					break;
				}
			}
			ExternalA10Ready = _prefab != Entity.Null && EntityManager.Exists(_prefab);
			if (ExternalA10Ready && !_loggedReady)
			{
				_loggedReady = true;
				_warnedWaiting = false;
				_warnedMissingRender = false;
				WarLog.Info("A10 ASSET READY v0.1.1.29: registeredPrefab='" + _resolvedPrefabName + "' entity=" + Label(_prefab) + ". Imported render mesh is resolved; generated fallback is not selected while this prefab remains valid.");
			}
			else if (flag && !_warnedMissingRender && UnityEngine.Time.realtimeSinceStartup > 9f)
			{
				_warnedMissingRender = true;
				WarLog.Warn("A10 RENDER DEPENDENCY MISSING v0.1.1.29: StaticObjectPrefab '" + _resolvedPrefabName + "' is registered, but its RenderPrefab mesh is unresolved. Verify the rebuilt A-10 package (mesh CID bbe35b8d62db6ff1a9daffcb25a16895) is installed; it now includes its render dependencies. Generated fallback remains active until the mesh resolves.");
			}
			else if (!flag && !ExternalA10Ready && !_warnedWaiting && UnityEngine.Time.realtimeSinceStartup > 9f)
			{
				_warnedWaiting = true;
				WarLog.Warn("A10 ASSET WAITING v0.1.1.29: none of the known registered prefab names were found ('" + string.Join("', '", PrefabNames) + "'). Generated fallback will be used until the asset is registered.");
			}
		}

		private static bool HasLoadedRenderMesh(PrefabBase prefab)
		{
			if (prefab == null)
			{
				return false;
			}
			try
			{
				FieldInfo field = prefab.GetType().GetField("m_Meshes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field == null)
				{
					return true;
				}
				if (!(field.GetValue(prefab) is IEnumerable enumerable))
				{
					return false;
				}
				foreach (object item in enumerable)
				{
					if (item == null)
					{
						continue;
					}
					Type type = item.GetType();
					FieldInfo field2 = type.GetField("m_Mesh", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					PropertyInfo propertyInfo = type.GetProperty("m_Mesh", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? type.GetProperty("Mesh", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					object obj = null;
					try
					{
						if (field2 != null)
						{
							obj = field2.GetValue(item);
						}
						else if (propertyInfo != null && propertyInfo.CanRead)
						{
							obj = propertyInfo.GetValue(item, null);
						}
					}
					catch
					{
					}
					if (obj != null)
					{
						return true;
					}
				}
				return false;
			}
			catch
			{
				return true;
			}
		}

		private Entity EnsureProxy(Entity threatEntity, int runtimeId)
		{
			if (_proxyByThreat.TryGetValue(threatEntity, out var value))
			{
				if (value != Entity.Null && EntityManager.Exists(value))
				{
					return value;
				}
				_proxyByThreat.Remove(threatEntity);
			}
			Entity entity = Entity.Null;
			string mode = "none";
			try
			{
				entity = ExternalStaticPrefabUtility.CreateProxy(EntityManager, _prefab, ref _createEntityFromArchetypeMethod, out mode, preferInstantiate: false);
				if (entity == Entity.Null || !EntityManager.Exists(entity))
				{
					return Entity.Null;
				}
				_proxyByThreat[threatEntity] = entity;
				WarLog.Info("A10 VISUAL LIVE v0.1.1.29: threat #" + runtimeId + " prefab='" + _resolvedPrefabName + "' proxy=" + Label(entity) + " mode=" + mode + " yawCorrection=+90deg bankOrder=flight-frame.");
				return entity;
			}
			catch (Exception ex)
			{
				WarLog.Warn("A10 VISUAL CREATE WARNING v0.1.1.29: threat #" + runtimeId + " prefab='" + _resolvedPrefabName + "' " + ex.GetBaseException().Message);
				ExternalStaticPrefabUtility.DeleteProxy(EntityManager, entity);
				return Entity.Null;
			}
		}

		private void SyncProxy(Entity proxy, float3 position, float3 velocity, float bankDegrees, bool hasCrash, quaternion crashRotation)
		{
			try
			{
				quaternion a = quaternion.LookRotationSafe(math.normalizesafe(velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
				quaternion b = quaternion.RotateY(math.radians(90f));
				quaternion a2 = quaternion.RotateZ(math.radians(math.clamp(bankDegrees, -72f, 72f)));
				quaternion rotation = (hasCrash ? math.normalize(math.mul(crashRotation, b)) : math.normalize(math.mul(a, math.mul(a2, b))));
				Game.Objects.Transform componentData = new Game.Objects.Transform
				{
					m_Position = position,
					m_Rotation = rotation
				};
				if (EntityManager.HasComponent<Game.Objects.Transform>(proxy))
				{
					EntityManager.SetComponentData(proxy, componentData);
				}
				else
				{
					EntityManager.AddComponentData(proxy, componentData);
				}
				if (!EntityManager.HasComponent<Updated>(proxy))
				{
					EntityManager.AddComponent<Updated>(proxy);
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("A10 VISUAL TRANSFORM WARNING: proxy=" + Label(proxy) + " " + ex.GetBaseException().Message);
			}
		}

		private void UpdateFallback(Entity threatEntity, int runtimeId, float3 position, float3 velocity, float bankDegrees, bool hasCrash, quaternion crashRotation)
		{
			if (!_fallbackByThreat.TryGetValue(threatEntity, out var value) || value == null)
			{
				value = CreateFallback(runtimeId);
				_fallbackByThreat[threatEntity] = value;
				WarLog.Warn("A10 VISUAL FALLBACK v0.1.1.29: threat #" + runtimeId + " generated renderer created because no usable imported A-10 proxy was available.");
			}
			value.transform.position = new Vector3(position.x, position.y, position.z);
			Vector3 vector = new Vector3(velocity.x, velocity.y, velocity.z);
			if (vector.sqrMagnitude < 0.001f)
			{
				vector = Vector3.forward;
			}
			if (hasCrash)
			{
				value.transform.rotation = new Quaternion(crashRotation.value.x, crashRotation.value.y, crashRotation.value.z, crashRotation.value.w);
				return;
			}
			float angle = Mathf.Clamp(bankDegrees, -72f, 72f);
			value.transform.rotation = Quaternion.LookRotation(vector.normalized, Vector3.up) * Quaternion.AngleAxis(angle, Vector3.forward);
		}

		private GameObject CreateFallback(int id)
		{
			GameObject gameObject = new GameObject("WSII A-10 Fallback #" + id)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			AddPart(gameObject.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(2.4f, 7.2f, 2.4f), Quaternion.Euler(90f, 0f, 0f), _body);
			AddPart(gameObject.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.3f), new Vector3(16.5f, 0.7f, 3f), Quaternion.identity, _body);
			AddPart(gameObject.transform, PrimitiveType.Cube, new Vector3(0f, 1.1f, -4.4f), new Vector3(6.6f, 0.55f, 2f), Quaternion.identity, _body);
			AddPart(gameObject.transform, PrimitiveType.Cube, new Vector3(-1.8f, 1.5f, -2.6f), new Vector3(1.45f, 1.45f, 4.1f), Quaternion.identity, _dark);
			AddPart(gameObject.transform, PrimitiveType.Cube, new Vector3(1.8f, 1.5f, -2.6f), new Vector3(1.45f, 1.45f, 4.1f), Quaternion.identity, _dark);
			return gameObject;
		}

		private static void AddPart(UnityEngine.Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Quaternion rotation, Material material)
		{
			GameObject gameObject = GameObject.CreatePrimitive(type);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = localPos;
			gameObject.transform.localRotation = rotation;
			gameObject.transform.localScale = scale;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 != null)
			{
				component2.sharedMaterial = material;
			}
		}

		private void CleanupStale()
		{
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, Entity> item in _proxyByThreat)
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
				for (int i = 0; i < list.Count; i++)
				{
					DestroyProxy(list[i]);
				}
			}
			list = null;
			foreach (KeyValuePair<Entity, GameObject> item2 in _fallbackByThreat)
			{
				if (!_seen.Contains(item2.Key) || !EntityManager.Exists(item2.Key))
				{
					if (list == null)
					{
						list = new List<Entity>();
					}
					list.Add(item2.Key);
				}
			}
			if (list != null)
			{
				for (int j = 0; j < list.Count; j++)
				{
					DestroyFallback(list[j]);
				}
			}
		}

		private void DestroyProxy(Entity threatEntity)
		{
			if (_proxyByThreat.TryGetValue(threatEntity, out var value))
			{
				_proxyByThreat.Remove(threatEntity);
				DeleteProxy(value);
			}
		}

		private void DeleteProxy(Entity proxy)
		{
			try
			{
				if (proxy != Entity.Null && EntityManager.Exists(proxy) && !EntityManager.HasComponent<Deleted>(proxy))
				{
					EntityManager.AddComponent<Deleted>(proxy);
				}
			}
			catch
			{
				try
				{
					if (proxy != Entity.Null && EntityManager.Exists(proxy))
					{
						EntityManager.DestroyEntity(proxy);
					}
				}
				catch
				{
				}
			}
		}

		private void DestroyFallback(Entity threatEntity)
		{
			if (_fallbackByThreat.TryGetValue(threatEntity, out var value))
			{
				_fallbackByThreat.Remove(threatEntity);
				if (value != null)
				{
					UnityEngine.Object.Destroy(value);
				}
			}
		}

		private void ResolveCreateEntityMethod()
		{
			if (_createEntityFromArchetypeMethod != null)
			{
				return;
			}
			MethodInfo[] methods = typeof(EntityManager).GetMethods(BindingFlags.Instance | BindingFlags.Public);
			foreach (MethodInfo methodInfo in methods)
			{
				if (!(methodInfo.Name != "CreateEntity") && !(methodInfo.ReturnType != typeof(Entity)))
				{
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length == 1 && parameters[0].ParameterType == typeof(EntityArchetype))
					{
						_createEntityFromArchetypeMethod = methodInfo;
						break;
					}
				}
			}
		}

		private static Material MakeMaterial(UnityEngine.Color color)
		{
			return new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default"))
			{
				color = color
			};
		}

		private static string Label(Entity e)
		{
			if (!(e == Entity.Null))
			{
				return e.Index + ":" + e.Version;
			}
			return "null";
		}

		[Preserve]
		public A10VisualSystem()
		{
		}
	}
}
