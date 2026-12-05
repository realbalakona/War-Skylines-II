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
	public sealed class PatriotVisualSystem : SystemBase
	{
		private const string PrefabName = "patriotm901ws2";

		private EntityQuery _patriots;

		private PrefabSystem _prefabSystem;

		private Entity _prefab;

		private MethodInfo _createEntityFromArchetypeMethod;

		private readonly Dictionary<Entity, Entity> _proxyByInstallation = new Dictionary<Entity, Entity>();

		private readonly Dictionary<Entity, GameObject> _fallbackByInstallation = new Dictionary<Entity, GameObject>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private float _nextResolve;

		private bool _loggedReady;

		public static bool Ready { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_patriots = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarPatriotInstallation>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[1] { ComponentType.ReadOnly<WarNativePlacedDefense>() }
			});
			WarLog.Info("PATRIOT VISUAL SYSTEM READY v0.0.10.1: resolving standalone PatriotM901 StaticObjectPrefab.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_patriots.IsEmptyIgnoreFilter && _proxyByInstallation.Count == 0 && _fallbackByInstallation.Count == 0)
			{
				return;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup >= _nextResolve && (_prefab == Entity.Null || !EntityManager.Exists(_prefab)))
			{
				_nextResolve = realtimeSinceStartup + 2f;
				ResolvePrefab();
			}
			_seen.Clear();
			if (!_patriots.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _patriots.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seen.Add(entity);
					DefensePosition componentData = EntityManager.GetComponentData<DefensePosition>(entity);
					WarPatriotInstallation componentData2 = EntityManager.GetComponentData<WarPatriotInstallation>(entity);
					if (Ready)
					{
						DestroyFallback(entity);
						Entity entity2 = EnsureProxy(entity, componentData2.RuntimeId);
						if (entity2 != Entity.Null && EntityManager.Exists(entity2))
						{
							SyncProxy(entity2, componentData.Value);
						}
					}
					else
					{
						DestroyProxy(entity);
						UpdateFallback(entity, componentData2.RuntimeId, componentData.Value);
					}
				}
			}
			CleanupStale();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (KeyValuePair<Entity, Entity> item in _proxyByInstallation)
			{
				DeleteProxy(item.Value);
			}
			foreach (GameObject value in _fallbackByInstallation.Values)
			{
				if (value != null)
				{
					UnityEngine.Object.Destroy(value);
				}
			}
			_proxyByInstallation.Clear();
			_fallbackByInstallation.Clear();
			Ready = false;
			base.OnDestroy();
		}

		private void ResolvePrefab()
		{
			if (_prefabSystem == null)
			{
				_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			if (_prefabSystem != null)
			{
				_prefab = FindPrefabEntity("patriotm901ws2");
				Ready = _prefab != Entity.Null && EntityManager.Exists(_prefab);
				if (Ready && !_loggedReady)
				{
					_loggedReady = true;
					WarLog.Info("PATRIOT ASSET READY v0.0.10.1: prefab='patriotm901ws2' entity=" + Label(_prefab) + ".");
				}
			}
		}

		private Entity FindPrefabEntity(string wantedName)
		{
			try
			{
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
				WarLog.Warn("PATRIOT PREFAB RESOLVE WARNING: " + ex.GetBaseException().Message);
			}
			return Entity.Null;
		}

		private Entity EnsureProxy(Entity installation, int runtimeId)
		{
			if (_proxyByInstallation.TryGetValue(installation, out var value))
			{
				if (value != Entity.Null && EntityManager.Exists(value))
				{
					return value;
				}
				_proxyByInstallation.Remove(installation);
			}
			Entity entity = Entity.Null;
			string text = "none";
			try
			{
				if (EntityManager.HasComponent<ObjectData>(_prefab))
				{
					ObjectData componentData = EntityManager.GetComponentData<ObjectData>(_prefab);
					ResolveCreateEntityMethod();
					if (_createEntityFromArchetypeMethod != null)
					{
						object obj = EntityManager;
						object obj2 = _createEntityFromArchetypeMethod.Invoke(obj, new object[1] { componentData.m_Archetype });
						if (obj2 is Entity)
						{
							entity = (Entity)obj2;
						}
						text = "ObjectData archetype";
					}
				}
				if (entity == Entity.Null)
				{
					entity = EntityManager.Instantiate(_prefab);
					text = "Instantiate fallback";
				}
				if (entity == Entity.Null || !EntityManager.Exists(entity))
				{
					return Entity.Null;
				}
				PrefabRef componentData2 = new PrefabRef
				{
					m_Prefab = _prefab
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
				_proxyByInstallation[installation] = entity;
				WarLog.Info("PATRIOT VISUAL LIVE: patriot #" + runtimeId + " proxy=" + Label(entity) + " mode=" + text + ".");
				return entity;
			}
			catch (Exception ex)
			{
				WarLog.Warn("PATRIOT VISUAL CREATE WARNING: patriot #" + runtimeId + " " + ex.GetBaseException().Message);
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
				WarLog.Warn("PATRIOT VISUAL TRANSFORM WARNING: " + ex.GetBaseException().Message);
			}
		}

		private void UpdateFallback(Entity installation, int runtimeId, float3 position)
		{
			if (!_fallbackByInstallation.TryGetValue(installation, out var value) || value == null)
			{
				value = new GameObject("WSII Patriot Fallback #" + runtimeId)
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				CreatePart(value.transform, new Vector3(0f, 1.2f, 0f), new Vector3(3.6f, 1.4f, 6.5f), new UnityEngine.Color(0.22f, 0.27f, 0.16f));
				CreatePart(value.transform, new Vector3(0f, 3f, -0.4f), new Vector3(3.2f, 2f, 4.2f), new UnityEngine.Color(0.28f, 0.33f, 0.19f));
				value.transform.rotation = Quaternion.Euler(-22f, 0f, 0f);
				_fallbackByInstallation[installation] = value;
			}
			value.transform.position = new Vector3(position.x, position.y, position.z);
		}

		private static void CreatePart(UnityEngine.Transform parent, Vector3 localPosition, Vector3 scale, UnityEngine.Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = localPosition;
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

		private void CleanupStale()
		{
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, Entity> item in _proxyByInstallation)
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
			foreach (KeyValuePair<Entity, GameObject> item2 in _fallbackByInstallation)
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

		private void DestroyProxy(Entity installation)
		{
			if (_proxyByInstallation.TryGetValue(installation, out var value))
			{
				_proxyByInstallation.Remove(installation);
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

		private void DestroyFallback(Entity installation)
		{
			if (_fallbackByInstallation.TryGetValue(installation, out var value))
			{
				_fallbackByInstallation.Remove(installation);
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
		public PatriotVisualSystem()
		{
		}
	}
}
