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
	public sealed class GepardDebugVisualSystem : SystemBase
	{
		private const string PrefabName = "gepardnewws2";

		private EntityQuery _gepards;

		private PrefabSystem _prefabSystem;

		private Entity _prefab;

		private MethodInfo _createEntityFromArchetypeMethod;

		private readonly Dictionary<Entity, Entity> _proxies = new Dictionary<Entity, Entity>();

		private readonly Dictionary<Entity, GameObject> _visuals = new Dictionary<Entity, GameObject>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private float _nextResolve;

		private bool _loggedReady;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_gepards = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarGepardInstallation>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[1] { ComponentType.ReadOnly<WarNativePlacedDefense>() }
			});
			WarLog.Info("GEPARD VISUAL READY v0.0.20.0: trying external StaticObjectPrefab 'gepardnewws2' with generated fallback retained.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_gepards.IsEmptyIgnoreFilter && _proxies.Count == 0 && _visuals.Count == 0)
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
			if (!_gepards.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _gepards.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seen.Add(entity);
					DefensePosition componentData = EntityManager.GetComponentData<DefensePosition>(entity);
					WarGepardInstallation componentData2 = EntityManager.GetComponentData<WarGepardInstallation>(entity);
					if (_prefab != Entity.Null && EntityManager.Exists(_prefab))
					{
						DestroyFallback(entity);
						Entity entity2 = EnsureProxy(entity, componentData2.RuntimeId);
						if (entity2 != Entity.Null)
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
			Cleanup();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (Entity value in _proxies.Values)
			{
				ExternalStaticPrefabUtility.DeleteProxy(EntityManager, value);
			}
			foreach (GameObject value2 in _visuals.Values)
			{
				if (value2 != null)
				{
					UnityEngine.Object.Destroy(value2);
				}
			}
			_proxies.Clear();
			_visuals.Clear();
			base.OnDestroy();
		}

		private void ResolvePrefab()
		{
			if (_prefabSystem == null)
			{
				_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			_prefab = ExternalStaticPrefabUtility.FindPrefabEntity(_prefabSystem, EntityManager, "gepardnewws2");
			if (_prefab != Entity.Null && EntityManager.Exists(_prefab) && !_loggedReady)
			{
				_loggedReady = true;
				WarLog.Info("GEPARD ASSET READY v0.0.20.0: prefab='gepardnewws2' entity=" + Label(_prefab) + ".");
			}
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
			Entity entity = ExternalStaticPrefabUtility.CreateProxy(EntityManager, _prefab, ref _createEntityFromArchetypeMethod, out var mode);
			if (entity == Entity.Null)
			{
				return Entity.Null;
			}
			_proxies[installation] = entity;
			WarLog.Info("GEPARD VISUAL LIVE v0.0.20.0: gepard #" + runtimeId + " proxy=" + Label(entity) + " mode=" + mode + ".");
			return entity;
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
			catch
			{
			}
		}

		private void UpdateFallback(Entity entity, int id, float3 position)
		{
			if (!_visuals.TryGetValue(entity, out var value) || value == null)
			{
				value = CreateVisual(id);
				_visuals[entity] = value;
			}
			value.transform.position = new Vector3(position.x, position.y, position.z);
		}

		private static GameObject CreateVisual(int id)
		{
			GameObject gameObject = new GameObject("WSII Gepard Debug #" + id)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			UnityEngine.Color color = new UnityEngine.Color(0.24f, 0.32f, 0.16f);
			UnityEngine.Color color2 = new UnityEngine.Color(0.12f, 0.16f, 0.1f);
			CreatePart(gameObject.transform, "Hull", new Vector3(0f, 1f, 0f), new Vector3(3.2f, 1.2f, 5.8f), color);
			CreatePart(gameObject.transform, "Turret", new Vector3(0f, 2f, -0.1f), new Vector3(2.3f, 0.9f, 2.4f), color);
			CreatePart(gameObject.transform, "Left Barrel", new Vector3(-0.75f, 2.15f, 2.25f), new Vector3(0.16f, 0.16f, 3.8f), color2);
			CreatePart(gameObject.transform, "Right Barrel", new Vector3(0.75f, 2.15f, 2.25f), new Vector3(0.16f, 0.16f, 3.8f), color2);
			CreatePart(gameObject.transform, "Radar", new Vector3(0f, 3.05f, -1f), new Vector3(1.8f, 1.3f, 0.15f), color2);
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

		private void Cleanup()
		{
			if (_proxies.Count > 0)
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
			}
			if (_visuals.Count == 0)
			{
				return;
			}
			List<Entity> list2 = null;
			foreach (KeyValuePair<Entity, GameObject> item2 in _visuals)
			{
				if (!_seen.Contains(item2.Key) || !EntityManager.Exists(item2.Key))
				{
					if (list2 == null)
					{
						list2 = new List<Entity>();
					}
					list2.Add(item2.Key);
				}
			}
			if (list2 != null)
			{
				for (int j = 0; j < list2.Count; j++)
				{
					DestroyFallback(list2[j]);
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
			if (_visuals.TryGetValue(installation, out var value))
			{
				_visuals.Remove(installation);
				if (value != null)
				{
					UnityEngine.Object.Destroy(value);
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
		public GepardDebugVisualSystem()
		{
		}
	}
}
