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

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class RadarDebugVisualSystem : SystemBase
	{
		private const string PrefabName = "giraffeambws2";

		private EntityQuery _radars;

		private PrefabSystem _prefabSystem;

		private Entity _prefab;

		private MethodInfo _createEntityFromArchetypeMethod;

		private readonly Dictionary<Entity, Entity> _proxies = new Dictionary<Entity, Entity>();

		private readonly Dictionary<Entity, GameObject> _fallbacks = new Dictionary<Entity, GameObject>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private float _nextResolve;

		private bool _loggedReady;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_radars = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarRadarInstallation>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarNativePlacedDefense>(),
					ComponentType.ReadOnly<WarRadarBuildingTag>()
				}
			});
			WarLog.Info("RADAR VISUAL READY v0.0.25.2: standalone Spawn Radar uses external StaticObjectPrefab 'radar' with generated fallback retained.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_radars.IsEmptyIgnoreFilter && _proxies.Count == 0 && _fallbacks.Count == 0)
			{
				return;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup >= _nextResolve && (_prefab == Entity.Null || !EntityManager.Exists(_prefab)))
			{
				_nextResolve = realtimeSinceStartup + 2f;
				if (_prefabSystem == null)
				{
					_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
				}
				if (_prefabSystem != null)
				{
					_prefab = ExternalStaticPrefabUtility.FindPrefabEntity(_prefabSystem, EntityManager, "giraffeambws2");
				}
				if (_prefab != Entity.Null && EntityManager.Exists(_prefab) && !_loggedReady)
				{
					_loggedReady = true;
					WarLog.Info("RADAR EXTERNAL ASSET READY v0.0.25.2: prefab='giraffeambws2' entity=" + Label(_prefab) + ".");
				}
			}
			_seen.Clear();
			if (!_radars.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _radars.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seen.Add(entity);
					WarRadarInstallation componentData = EntityManager.GetComponentData<WarRadarInstallation>(entity);
					DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
					if (_prefab != Entity.Null && EntityManager.Exists(_prefab))
					{
						DestroyFallback(entity);
						Entity entity2 = EnsureProxy(entity, componentData.RuntimeId);
						if (entity2 != Entity.Null && EntityManager.Exists(entity2))
						{
							SyncProxy(entity2, componentData2.Value);
						}
					}
					else
					{
						DestroyProxy(entity);
						UpdateFallback(entity, componentData.RuntimeId, componentData2.Value);
					}
				}
			}
			Cleanup();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (Entity value in _proxies.Values)
			{
				ExternalStaticPrefabUtility.DeleteProxy(EntityManager, value);
			}
			foreach (GameObject value2 in _fallbacks.Values)
			{
				if (value2 != null)
				{
					UnityEngine.Object.Destroy(value2);
				}
			}
			_proxies.Clear();
			_fallbacks.Clear();
			base.OnDestroy();
		}

		private Entity EnsureProxy(Entity installation, int runtimeId)
		{
			if (_proxies.TryGetValue(installation, out var value))
			{
				if (value != Entity.Null && EntityManager.Exists(value))
				{
					return value;
				}
				_proxies.Remove(installation);
			}
			Entity entity = ExternalStaticPrefabUtility.CreateProxy(EntityManager, _prefab, ref _createEntityFromArchetypeMethod, out var mode, preferInstantiate: false);
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				return Entity.Null;
			}
			_proxies[installation] = entity;
			WarLog.Info("RADAR EXTERNAL VISUAL LIVE v0.0.25.2: radar #" + runtimeId + " proxy=" + Label(entity) + " mode=" + mode + ".");
			return entity;
		}

		private void SyncProxy(Entity proxy, float3 position)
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

		private void UpdateFallback(Entity installation, int runtimeId, float3 position)
		{
			if (!_fallbacks.TryGetValue(installation, out var value) || value == null)
			{
				value = CreateRadarPlaceholder(runtimeId);
				_fallbacks[installation] = value;
			}
			value.transform.position = new Vector3(position.x, position.y, position.z);
			UnityEngine.Transform transform = value.transform.Find("DishPivot");
			if (transform != null)
			{
				transform.localRotation = Quaternion.Euler(0f, UnityEngine.Time.realtimeSinceStartup * 38f, 0f);
			}
		}

		private void Cleanup()
		{
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, Entity> item in _proxies)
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
			foreach (KeyValuePair<Entity, GameObject> item2 in _fallbacks)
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
			if (_proxies.TryGetValue(installation, out var value))
			{
				_proxies.Remove(installation);
				ExternalStaticPrefabUtility.DeleteProxy(EntityManager, value);
			}
		}

		private void DestroyFallback(Entity installation)
		{
			if (_fallbacks.TryGetValue(installation, out var value))
			{
				_fallbacks.Remove(installation);
				if (value != null)
				{
					UnityEngine.Object.Destroy(value);
				}
			}
		}

		private static GameObject CreateRadarPlaceholder(int runtimeId)
		{
			GameObject gameObject = new GameObject("WSII Radar Debug Visual #" + runtimeId)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			CreatePart(gameObject.transform, "Base", new Vector3(0f, 1f, 0f), new Vector3(5.5f, 2f, 5.5f), new UnityEngine.Color(0.16f, 0.2f, 0.13f));
			CreatePart(gameObject.transform, "Mast", new Vector3(0f, 5.5f, 0f), new Vector3(0.65f, 9f, 0.65f), new UnityEngine.Color(0.2f, 0.25f, 0.16f));
			GameObject gameObject2 = new GameObject("DishPivot");
			gameObject2.hideFlags = HideFlags.HideAndDontSave;
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = new Vector3(0f, 10f, 0f);
			CreatePart(gameObject2.transform, "Array", Vector3.zero, new Vector3(7.5f, 3.2f, 0.45f), new UnityEngine.Color(0.27f, 0.34f, 0.2f));
			return gameObject;
		}

		private static void CreatePart(UnityEngine.Transform parent, string name, Vector3 localPosition, Vector3 localScale, UnityEngine.Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = localPosition;
			gameObject.transform.localScale = localScale;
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

		private static string Label(Entity e)
		{
			if (!(e == Entity.Null))
			{
				return e.Index + ":" + e.Version;
			}
			return "null";
		}

		[Preserve]
		public RadarDebugVisualSystem()
		{
		}
	}
}
