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
using WarSkylinesII.Threats;

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class AdvancedDefenseVisualSystem : SystemBase
	{
		private const string PantsirPrefabName = "96K6Pantsir";

		private const string ThaadPrefabName = "thaadws2";

		private EntityQuery _pantsirs;

		private EntityQuery _thaads;

		private PrefabSystem _prefabSystem;

		private Entity _pantsirPrefab;

		private Entity _thaadPrefab;

		private MethodInfo _createEntityFromArchetypeMethod;

		private float _nextResolve;

		private bool _loggedPantsir;

		private bool _loggedThaad;

		private readonly Dictionary<Entity, Entity> _pantsirProxies = new Dictionary<Entity, Entity>();

		private readonly Dictionary<Entity, Entity> _thaadProxies = new Dictionary<Entity, Entity>();

		private readonly Dictionary<Entity, GameObject> _pantsirFallbacks = new Dictionary<Entity, GameObject>();

		private readonly Dictionary<Entity, GameObject> _thaadFallbacks = new Dictionary<Entity, GameObject>();

		private readonly HashSet<Entity> _seenPantsir = new HashSet<Entity>();

		private readonly HashSet<Entity> _seenThaad = new HashSet<Entity>();

		public static bool PantsirReady { get; private set; }

		public static bool ThaadReady { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_pantsirs = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarPantsirInstallation>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[1] { ComponentType.ReadOnly<WarNativePlacedDefense>() }
			});
			_thaads = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarThaadInstallation>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[1] { ComponentType.ReadOnly<WarNativePlacedDefense>() }
			});
			WarLog.Info("ADVANCED DEFENSE VISUAL READY v0.0.11: resolving external prefabs '96K6Pantsir' and 'Thaad'; generated fallbacks remain available.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_pantsirs.IsEmptyIgnoreFilter && _thaads.IsEmptyIgnoreFilter && _pantsirProxies.Count == 0 && _thaadProxies.Count == 0 && _pantsirFallbacks.Count == 0 && _thaadFallbacks.Count == 0)
			{
				return;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup >= _nextResolve)
			{
				_nextResolve = realtimeSinceStartup + 2f;
				if (_pantsirPrefab == Entity.Null || !EntityManager.Exists(_pantsirPrefab))
				{
					_pantsirPrefab = FindPrefabEntity("96K6Pantsir");
				}
				if (_thaadPrefab == Entity.Null || !EntityManager.Exists(_thaadPrefab))
				{
					_thaadPrefab = FindPrefabEntity("thaadws2");
				}
				PantsirReady = _pantsirPrefab != Entity.Null && EntityManager.Exists(_pantsirPrefab);
				ThaadReady = _thaadPrefab != Entity.Null && EntityManager.Exists(_thaadPrefab);
				if (PantsirReady && !_loggedPantsir)
				{
					_loggedPantsir = true;
					WarLog.Info("PANTSIR ASSET READY v0.0.11: prefab='96K6Pantsir' entity=" + Label(_pantsirPrefab) + ".");
				}
				if (ThaadReady && !_loggedThaad)
				{
					_loggedThaad = true;
					WarLog.Info("THAAD ASSET READY v0.0.11: prefab='Thaad' entity=" + Label(_thaadPrefab) + ".");
				}
			}
			_seenPantsir.Clear();
			if (!_pantsirs.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _pantsirs.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seenPantsir.Add(entity);
					DefensePosition componentData = EntityManager.GetComponentData<DefensePosition>(entity);
					WarPantsirInstallation componentData2 = EntityManager.GetComponentData<WarPantsirInstallation>(entity);
					if (PantsirReady)
					{
						DestroyFallback(_pantsirFallbacks, entity);
						Entity entity2 = EnsureProxy(_pantsirProxies, entity, _pantsirPrefab, "Pantsir", componentData2.RuntimeId);
						if (entity2 != Entity.Null)
						{
							SyncProxy(entity2, componentData.Value);
						}
					}
					else
					{
						DestroyProxy(_pantsirProxies, entity);
						UpdateFallback(_pantsirFallbacks, entity, "Pantsir", componentData2.RuntimeId, componentData.Value, tall: false);
					}
				}
			}
			_seenThaad.Clear();
			if (!_thaads.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray2 = _thaads.ToEntityArray(Allocator.Temp);
				for (int j = 0; j < nativeArray2.Length; j++)
				{
					Entity entity3 = nativeArray2[j];
					if (!EntityManager.Exists(entity3))
					{
						continue;
					}
					_seenThaad.Add(entity3);
					DefensePosition componentData3 = EntityManager.GetComponentData<DefensePosition>(entity3);
					WarThaadInstallation componentData4 = EntityManager.GetComponentData<WarThaadInstallation>(entity3);
					if (ThaadReady)
					{
						DestroyFallback(_thaadFallbacks, entity3);
						Entity entity4 = EnsureProxy(_thaadProxies, entity3, _thaadPrefab, "THAAD", componentData4.RuntimeId);
						if (entity4 != Entity.Null)
						{
							SyncProxy(entity4, componentData3.Value);
						}
					}
					else
					{
						DestroyProxy(_thaadProxies, entity3);
						UpdateFallback(_thaadFallbacks, entity3, "THAAD", componentData4.RuntimeId, componentData3.Value, tall: true);
					}
				}
			}
			Cleanup(_pantsirProxies, _pantsirFallbacks, _seenPantsir);
			Cleanup(_thaadProxies, _thaadFallbacks, _seenThaad);
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (Entity value in _pantsirProxies.Values)
			{
				DeleteProxy(value);
			}
			foreach (Entity value2 in _thaadProxies.Values)
			{
				DeleteProxy(value2);
			}
			foreach (GameObject value3 in _pantsirFallbacks.Values)
			{
				if (value3 != null)
				{
					UnityEngine.Object.Destroy(value3);
				}
			}
			foreach (GameObject value4 in _thaadFallbacks.Values)
			{
				if (value4 != null)
				{
					UnityEngine.Object.Destroy(value4);
				}
			}
			_pantsirProxies.Clear();
			_thaadProxies.Clear();
			_pantsirFallbacks.Clear();
			_thaadFallbacks.Clear();
			PantsirReady = false;
			ThaadReady = false;
			base.OnDestroy();
		}

		private Entity FindPrefabEntity(string wantedName)
		{
			try
			{
				if (_prefabSystem == null)
				{
					_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
				}
				if (_prefabSystem == null)
				{
					return Entity.Null;
				}
				BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
				object obj = null;
				FieldInfo field = _prefabSystem.GetType().GetField("m_Prefabs", bindingAttr);
				if (field != null)
				{
					obj = field.GetValue(_prefabSystem);
				}
				if (obj == null)
				{
					PropertyInfo propertyInfo = _prefabSystem.GetType().GetProperty("prefabs", bindingAttr) ?? _prefabSystem.GetType().GetProperty("Prefabs", bindingAttr);
					if (propertyInfo != null && propertyInfo.CanRead)
					{
						obj = propertyInfo.GetValue(_prefabSystem, null);
					}
				}
				if (!(obj is IEnumerable enumerable))
				{
					return Entity.Null;
				}
				foreach (object item in enumerable)
				{
					PrefabBase prefabBase = item as PrefabBase;
					object obj2 = null;
					if (item != null && prefabBase == null)
					{
						Type type = item.GetType();
						PropertyInfo property = type.GetProperty("Value", bindingAttr);
						FieldInfo fieldInfo = type.GetField("value", bindingAttr) ?? type.GetField("m_Value", bindingAttr);
						PropertyInfo property2 = type.GetProperty("Key", bindingAttr);
						FieldInfo fieldInfo2 = type.GetField("key", bindingAttr) ?? type.GetField("m_Key", bindingAttr);
						try
						{
							if (property != null && property.CanRead)
							{
								prefabBase = property.GetValue(item, null) as PrefabBase;
							}
							if (prefabBase == null && fieldInfo != null)
							{
								prefabBase = fieldInfo.GetValue(item) as PrefabBase;
							}
							if (property2 != null && property2.CanRead)
							{
								obj2 = property2.GetValue(item, null);
							}
							if (obj2 == null && fieldInfo2 != null)
							{
								obj2 = fieldInfo2.GetValue(item);
							}
						}
						catch
						{
						}
					}
					if (prefabBase == null || !string.Equals(prefabBase.name, wantedName, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					if (obj2 is Entity entity && entity != Entity.Null && EntityManager.Exists(entity))
					{
						return entity;
					}
					MethodInfo[] methods = _prefabSystem.GetType().GetMethods(bindingAttr);
					foreach (MethodInfo methodInfo in methods)
					{
						if (methodInfo.ReturnType != typeof(Entity))
						{
							continue;
						}
						ParameterInfo[] parameters = methodInfo.GetParameters();
						if (parameters.Length != 1 || !parameters[0].ParameterType.IsAssignableFrom(prefabBase.GetType()))
						{
							continue;
						}
						try
						{
							if (methodInfo.Invoke(_prefabSystem, new object[1] { prefabBase }) is Entity entity2 && entity2 != Entity.Null && EntityManager.Exists(entity2))
							{
								return entity2;
							}
						}
						catch
						{
						}
					}
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("ADVANCED DEFENSE PREFAB RESOLVE WARNING: " + wantedName + " " + ex.GetBaseException().Message);
			}
			return Entity.Null;
		}

		private Entity EnsureProxy(Dictionary<Entity, Entity> map, Entity installation, Entity prefab, string label, int id)
		{
			if (map.TryGetValue(installation, out var value))
			{
				if (value != Entity.Null && EntityManager.Exists(value))
				{
					return value;
				}
				map.Remove(installation);
			}
			Entity entity = Entity.Null;
			string text = "none";
			try
			{
				if (EntityManager.HasComponent<ObjectData>(prefab))
				{
					ObjectData componentData = EntityManager.GetComponentData<ObjectData>(prefab);
					ResolveCreateEntityMethod();
					if (_createEntityFromArchetypeMethod != null)
					{
						object obj = _createEntityFromArchetypeMethod.Invoke(EntityManager, new object[1] { componentData.m_Archetype });
						if (obj is Entity)
						{
							entity = (Entity)obj;
						}
						text = "ObjectData archetype";
					}
				}
				if (entity == Entity.Null)
				{
					entity = EntityManager.Instantiate(prefab);
					text = "Instantiate fallback";
				}
				if (entity == Entity.Null || !EntityManager.Exists(entity))
				{
					return Entity.Null;
				}
				PrefabRef componentData2 = new PrefabRef
				{
					m_Prefab = prefab
				};
				if (EntityManager.HasComponent<PrefabRef>(entity))
				{
					EntityManager.SetComponentData(entity, componentData2);
				}
				else
				{
					EntityManager.AddComponentData(entity, componentData2);
				}
				if (!EntityManager.HasComponent<WarVisualProxyTag>(entity))
				{
					EntityManager.AddComponent<WarVisualProxyTag>(entity);
				}
				map[installation] = entity;
				WarLog.Info(label.ToUpperInvariant() + " VISUAL LIVE: #" + id + " proxy=" + Label(entity) + " mode=" + text + ".");
				return entity;
			}
			catch (Exception ex)
			{
				WarLog.Warn(label.ToUpperInvariant() + " VISUAL CREATE WARNING: #" + id + " " + ex.GetBaseException().Message);
				DeleteProxy(entity);
				return Entity.Null;
			}
		}

		private void SyncProxy(Entity proxy, float3 position)
		{
			try
			{
				Game.Objects.Transform componentData = new Game.Objects.Transform
				{
					m_Position = position,
					m_Rotation = quaternion.identity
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
				WarLog.Warn("ADVANCED DEFENSE VISUAL TRANSFORM WARNING: " + ex.GetBaseException().Message);
			}
		}

		private static void UpdateFallback(Dictionary<Entity, GameObject> map, Entity e, string label, int id, float3 position, bool tall)
		{
			if (!map.TryGetValue(e, out var value) || value == null)
			{
				value = new GameObject("WSII " + label + " Fallback #" + id)
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				CreatePart(value.transform, new Vector3(0f, 1f, 0f), new Vector3(3.5f, 1.4f, 7f), new UnityEngine.Color(0.22f, 0.28f, 0.16f));
				CreatePart(value.transform, new Vector3(0f, tall ? 3.2f : 2.5f, -0.4f), new Vector3(tall ? 3f : 4.1f, tall ? 4.8f : 2.2f, tall ? 2.5f : 4f), new UnityEngine.Color(0.29f, 0.34f, 0.19f));
				map[e] = value;
			}
			value.transform.position = new Vector3(position.x, position.y, position.z);
		}

		private static void CreatePart(UnityEngine.Transform parent, Vector3 pos, Vector3 scale, UnityEngine.Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = pos;
			gameObject.transform.localScale = scale;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 != null && component2.material != null)
			{
				component2.material.color = color;
			}
		}

		private void Cleanup(Dictionary<Entity, Entity> proxies, Dictionary<Entity, GameObject> fallbacks, HashSet<Entity> seen)
		{
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, Entity> proxy in proxies)
			{
				if (!seen.Contains(proxy.Key) || !EntityManager.Exists(proxy.Key))
				{
					if (list == null)
					{
						list = new List<Entity>();
					}
					list.Add(proxy.Key);
				}
			}
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					DestroyProxy(proxies, list[i]);
				}
			}
			list = null;
			foreach (KeyValuePair<Entity, GameObject> fallback in fallbacks)
			{
				if (!seen.Contains(fallback.Key) || !EntityManager.Exists(fallback.Key))
				{
					if (list == null)
					{
						list = new List<Entity>();
					}
					list.Add(fallback.Key);
				}
			}
			if (list != null)
			{
				for (int j = 0; j < list.Count; j++)
				{
					DestroyFallback(fallbacks, list[j]);
				}
			}
		}

		private void DestroyProxy(Dictionary<Entity, Entity> map, Entity key)
		{
			if (map.TryGetValue(key, out var value))
			{
				map.Remove(key);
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

		private static void DestroyFallback(Dictionary<Entity, GameObject> map, Entity key)
		{
			if (map.TryGetValue(key, out var value))
			{
				map.Remove(key);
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

		private static string Label(Entity e)
		{
			if (!(e == Entity.Null))
			{
				return e.Index + ":" + e.Version;
			}
			return "null";
		}

		[Preserve]
		public AdvancedDefenseVisualSystem()
		{
		}
	}
}
