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

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class ShahedVisualSystem : SystemBase
	{
		private const string Prefab136Name = "shahed136ws2";

		private const string Prefab238Name = "shahed238ws2";

		private const float RequestedVisualScale = 2f;

		private EntityQuery _shaheds;

		private readonly Dictionary<Entity, Entity> _proxyByThreat = new Dictionary<Entity, Entity>();

		private readonly Dictionary<Entity, GameObject> _fallbackByThreat = new Dictionary<Entity, GameObject>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private PrefabSystem _prefabSystem;

		private Entity _prefab136;

		private Entity _prefab238;

		private MethodInfo _createEntityFromArchetypeMethod;

		private float _nextResolveAttempt;

		private bool _logged136;

		private bool _logged238;

		private bool _warned136;

		private bool _warned238;

		public static bool Shahed136Ready { get; private set; }

		public static bool Shahed238Ready { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_shaheds = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ShahedThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>());
			_nextResolveAttempt = 0f;
			WarLog.Info("SHAHED VISUAL SYSTEM READY: waiting for standalone Shahed136/Shahed238 StaticObjectPrefabs; generated fallback remains available.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_shaheds.IsEmptyIgnoreFilter && _proxyByThreat.Count == 0 && _fallbackByThreat.Count == 0)
			{
				return;
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup >= _nextResolveAttempt && (_prefab136 == Entity.Null || _prefab238 == Entity.Null))
			{
				_nextResolveAttempt = realtimeSinceStartup + 2f;
				ResolvePrefabs();
			}
			_seen.Clear();
			if (!_shaheds.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _shaheds.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seen.Add(entity);
					WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
					ShahedThreat componentData2 = EntityManager.GetComponentData<ShahedThreat>(entity);
					ThreatPosition componentData3 = EntityManager.GetComponentData<ThreatPosition>(entity);
					ThreatMotion componentData4 = EntityManager.GetComponentData<ThreatMotion>(entity);
					Entity entity2 = ((componentData2.Variant == ShahedVariant.Shahed238) ? _prefab238 : _prefab136);
					if (entity2 != Entity.Null && EntityManager.Exists(entity2))
					{
						DestroyFallback(entity);
						Entity entity3 = EnsureProxy(entity, componentData, componentData2.Variant, entity2);
						if (entity3 != Entity.Null && EntityManager.Exists(entity3))
						{
							SyncProxy(entity3, entity, componentData3.Value, componentData4.Velocity);
						}
					}
					else
					{
						DestroyProxy(entity);
						UpdateFallback(entity, componentData, componentData2.Variant, componentData3.Value, componentData4.Velocity);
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
			Shahed136Ready = false;
			Shahed238Ready = false;
			base.OnDestroy();
		}

		private void ResolvePrefabs()
		{
			if (_prefabSystem == null)
			{
				_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			if (_prefabSystem != null)
			{
				if (_prefab136 == Entity.Null || !EntityManager.Exists(_prefab136))
				{
					_prefab136 = FindPrefabEntity("shahed136ws2");
				}
				if (_prefab238 == Entity.Null || !EntityManager.Exists(_prefab238))
				{
					_prefab238 = FindPrefabEntity("shahed238ws2");
				}
				Shahed136Ready = _prefab136 != Entity.Null && EntityManager.Exists(_prefab136);
				Shahed238Ready = _prefab238 != Entity.Null && EntityManager.Exists(_prefab238);
				if (Shahed136Ready && !_logged136)
				{
					_logged136 = true;
					WarLog.Info("SHAHED ASSET READY: prefab='shahed136ws2' entity=" + EntityLabel(_prefab136) + " " + GeometrySummary(_prefab136) + ".");
				}
				else if (!Shahed136Ready && !_warned136 && UnityEngine.Time.realtimeSinceStartup > 8f)
				{
					_warned136 = true;
					WarLog.Warn("SHAHED ASSET WAITING: prefab 'shahed136ws2' has not appeared in PrefabSystem yet; using generated fallback visual.");
				}
				if (Shahed238Ready && !_logged238)
				{
					_logged238 = true;
					WarLog.Info("SHAHED ASSET READY: prefab='shahed238ws2' entity=" + EntityLabel(_prefab238) + " " + GeometrySummary(_prefab238) + ".");
				}
				else if (!Shahed238Ready && !_warned238 && UnityEngine.Time.realtimeSinceStartup > 8f)
				{
					_warned238 = true;
					WarLog.Warn("SHAHED ASSET WAITING: prefab 'shahed238ws2' has not appeared in PrefabSystem yet; using generated fallback visual.");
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
				WarLog.Warn("SHAHED PREFAB RESOLVE WARNING: '" + wantedName + "' " + ex.GetBaseException().Message);
			}
			return Entity.Null;
		}

		private Entity EnsureProxy(Entity threatEntity, WarThreat threat, ShahedVariant variant, Entity prefab)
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
			string text = "none";
			try
			{
				if (EntityManager.HasComponent<ObjectData>(prefab))
				{
					ObjectData componentData = EntityManager.GetComponentData<ObjectData>(prefab);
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
					entity = EntityManager.Instantiate(prefab);
					text = "Instantiate fallback";
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("SHAHED VISUAL CREATE WARNING: threat #" + threat.RuntimeId + " " + ex.GetBaseException().Message);
				entity = Entity.Null;
			}
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				return Entity.Null;
			}
			try
			{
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
				TryApplyRuntimeScaleHint(entity, threat.RuntimeId);
				_proxyByThreat[threatEntity] = entity;
				WarLog.Info("SHAHED VISUAL LIVE: threat #" + threat.RuntimeId + " variant=" + ShahedSpawnService.GetDisplayName(variant) + " proxy=" + EntityLabel(entity) + " mode=" + text + " requestedScale=2.0x.");
				return entity;
			}
			catch (Exception ex2)
			{
				WarLog.Warn("SHAHED VISUAL ATTACH WARNING: threat #" + threat.RuntimeId + " " + ex2.GetBaseException().Message);
				DeleteProxy(entity);
				return Entity.Null;
			}
		}

		private void TryApplyRuntimeScaleHint(Entity proxy, int threatRuntimeId)
		{
			try
			{
				if (EntityManager.HasComponent<ObjectGeometryData>(proxy))
				{
					ObjectGeometryData componentData = EntityManager.GetComponentData<ObjectGeometryData>(proxy);
					if (!(math.lengthsq(componentData.m_Size) <= 0.0001f))
					{
						componentData.m_Size *= 2f;
						EntityManager.SetComponentData(proxy, componentData);
						WarLog.Info("SHAHED SCALE HINT: threat #" + threatRuntimeId + " ObjectGeometryData size doubled for 2.0x presentation. Static-mesh authored scale remains asset-defined if the renderer ignores this hint.");
					}
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("SHAHED SCALE HINT WARNING: threat #" + threatRuntimeId + " " + ex.GetBaseException().Message);
			}
		}

		private void SyncProxy(Entity proxy, Entity threatEntity, float3 position, float3 velocity)
		{
			try
			{
				quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(velocity, new float3(0f, 0f, 1f)), new float3(0f, 1f, 0f));
				if (EntityManager.HasComponent<ShahedCrashState>(threatEntity))
				{
					rotation = EntityManager.GetComponentData<ShahedCrashState>(threatEntity).Rotation;
				}
				if (EntityManager.HasComponent<Game.Objects.Transform>(proxy))
				{
					Game.Objects.Transform componentData = EntityManager.GetComponentData<Game.Objects.Transform>(proxy);
					componentData.m_Position = position;
					componentData.m_Rotation = rotation;
					EntityManager.SetComponentData(proxy, componentData);
				}
				else
				{
					Game.Objects.Transform componentData = new Game.Objects.Transform
					{
						m_Position = position,
						m_Rotation = rotation
					};
					EntityManager.AddComponentData(proxy, componentData);
				}
				if (!EntityManager.HasComponent<Updated>(proxy))
				{
					EntityManager.AddComponent<Updated>(proxy);
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("SHAHED VISUAL TRANSFORM WARNING: proxy=" + EntityLabel(proxy) + " " + ex.GetBaseException().Message);
			}
		}

		private void UpdateFallback(Entity threatEntity, WarThreat threat, ShahedVariant variant, float3 position, float3 velocity)
		{
			if (!_fallbackByThreat.TryGetValue(threatEntity, out var value) || value == null)
			{
				value = CreateFallback(threat.RuntimeId, variant);
				_fallbackByThreat[threatEntity] = value;
			}
			value.transform.position = new Vector3(position.x, position.y, position.z);
			if (EntityManager.HasComponent<ShahedCrashState>(threatEntity))
			{
				quaternion rotation = EntityManager.GetComponentData<ShahedCrashState>(threatEntity).Rotation;
				value.transform.rotation = new Quaternion(rotation.value.x, rotation.value.y, rotation.value.z, rotation.value.w);
				return;
			}
			Vector3 vector = new Vector3(velocity.x, velocity.y, velocity.z);
			if (vector.sqrMagnitude > 0.001f)
			{
				value.transform.rotation = Quaternion.LookRotation(vector.normalized, Vector3.up);
			}
		}

		private static GameObject CreateFallback(int runtimeId, ShahedVariant variant)
		{
			string displayName = ShahedSpawnService.GetDisplayName(variant);
			GameObject gameObject = new GameObject("WSII " + displayName + " Fallback #" + runtimeId);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			UnityEngine.Color color = ((variant == ShahedVariant.Shahed238) ? new UnityEngine.Color(0.24f, 0.27f, 0.19f) : new UnityEngine.Color(0.18f, 0.2f, 0.15f));
			gameObject.transform.localScale = Vector3.one * 2f;
			CreatePart(gameObject.transform, "Body", new Vector3(0f, 0f, 0f), new Vector3(0.7f, 0.28f, 4.2f), Quaternion.identity, color);
			CreatePart(gameObject.transform, "Left Wing", new Vector3(-1.55f, 0f, -0.25f), new Vector3(3.2f, 0.16f, 1.25f), Quaternion.Euler(0f, -18f, 0f), color);
			CreatePart(gameObject.transform, "Right Wing", new Vector3(1.55f, 0f, -0.25f), new Vector3(3.2f, 0.16f, 1.25f), Quaternion.Euler(0f, 18f, 0f), color);
			return gameObject;
		}

		private static void CreatePart(UnityEngine.Transform parent, string name, Vector3 localPosition, Vector3 localScale, Quaternion localRotation, UnityEngine.Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = localPosition;
			gameObject.transform.localScale = localScale;
			gameObject.transform.localRotation = localRotation;
			Renderer component = gameObject.GetComponent<Renderer>();
			if (component != null && component.material != null)
			{
				component.material.color = color;
			}
		}

		private void CleanupStale()
		{
			if (_proxyByThreat.Count > 0)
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
			}
			if (_fallbackByThreat.Count <= 0)
			{
				return;
			}
			List<Entity> list2 = null;
			foreach (KeyValuePair<Entity, GameObject> item2 in _fallbackByThreat)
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
				if (!(proxy == Entity.Null) && EntityManager.Exists(proxy) && !EntityManager.HasComponent<Deleted>(proxy))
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
			try
			{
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
			catch
			{
				_createEntityFromArchetypeMethod = null;
			}
		}

		private string GeometrySummary(Entity prefab)
		{
			try
			{
				if (EntityManager.HasComponent<ObjectGeometryData>(prefab))
				{
					ObjectGeometryData componentData = EntityManager.GetComponentData<ObjectGeometryData>(prefab);
					return "size=(" + componentData.m_Size.x.ToString("0.00") + "," + componentData.m_Size.y.ToString("0.00") + "," + componentData.m_Size.z.ToString("0.00") + ")";
				}
			}
			catch
			{
			}
			return "geometry=unknown";
		}

		private static string EntityLabel(Entity entity)
		{
			if (!(entity == Entity.Null))
			{
				return entity.Index + ":" + entity.Version;
			}
			return "null";
		}

		[Preserve]
		public ShahedVisualSystem()
		{
		}
	}
}
