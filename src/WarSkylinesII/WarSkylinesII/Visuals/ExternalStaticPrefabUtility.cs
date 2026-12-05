using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Visuals
{
	internal static class ExternalStaticPrefabUtility
	{
		private static PrefabSystem s_indexOwner;

		private static readonly FieldInfo PrefabListField = typeof(PrefabSystem).GetField("m_Prefabs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

		private static readonly Dictionary<string, PrefabBase> NameIndex = new Dictionary<string, PrefabBase>(StringComparer.OrdinalIgnoreCase);

		private static int s_indexCursor;

		private static int s_indexFrame = -1;

		private static float s_nextIndexRefresh;

		internal static void RememberBundledPrefab(PrefabSystem owner, PrefabBase prefab)
		{
			if (s_indexOwner != owner)
			{
				s_indexOwner = owner;
				NameIndex.Clear();
				s_indexCursor = 0;
				s_indexFrame = -1;
				s_nextIndexRefresh = 0f;
			}
			if (prefab != null)
			{
				NameIndex[prefab.name] = prefab;
			}
		}

		internal static PrefabBase FindPrefabBase(PrefabSystem prefabSystem, string wantedName)
		{
			if (prefabSystem == null || string.IsNullOrEmpty(wantedName))
			{
				return null;
			}
			if (s_indexOwner != prefabSystem)
			{
				s_indexOwner = prefabSystem;
				NameIndex.Clear();
				s_indexCursor = 0;
				s_indexFrame = -1;
				s_nextIndexRefresh = 0f;
			}
			if (NameIndex.TryGetValue(wantedName, out var value) && value != null)
			{
				return value;
			}
			if (prefabSystem.TryGetPrefab(new PrefabID("StaticObjectPrefab", wantedName), out value) && value != null)
			{
				return value;
			}
			if (s_indexFrame != Time.frameCount)
			{
				s_indexFrame = Time.frameCount;
				if (PrefabListField?.GetValue(prefabSystem) is IList<PrefabBase> list)
				{
					if (s_indexCursor > list.Count)
					{
						NameIndex.Clear();
						s_indexCursor = 0;
					}
					if (s_indexCursor == list.Count && Time.realtimeSinceStartup >= s_nextIndexRefresh)
					{
						s_indexCursor = 0;
					}
					Stopwatch stopwatch = Stopwatch.StartNew();
					int num = 0;
					while (s_indexCursor < list.Count && num++ < 512 && stopwatch.Elapsed.TotalMilliseconds < 1.0)
					{
						PrefabBase prefabBase = list[s_indexCursor++];
						if (prefabBase != null)
						{
							NameIndex[prefabBase.name] = prefabBase;
						}
					}
					if (s_indexCursor == list.Count && num > 0)
					{
						s_nextIndexRefresh = Time.realtimeSinceStartup + 5f;
					}
				}
			}
			if (!NameIndex.TryGetValue(wantedName, out var value2) || !(value2 != null))
			{
				return null;
			}
			return value2;
		}

		internal static Entity FindPrefabEntity(PrefabSystem prefabSystem, EntityManager entityManager, string wantedName)
		{
			PrefabBase prefabBase = FindPrefabBase(prefabSystem, wantedName);
			if (!(prefabBase != null) || !prefabSystem.TryGetEntity(prefabBase, out var entity) || !entityManager.Exists(entity))
			{
				return Entity.Null;
			}
			return entity;
		}

		internal static Entity CreateProxy(EntityManager entityManager, Entity prefab, ref MethodInfo createEntityFromArchetypeMethod, out string mode)
		{
			return CreateProxy(entityManager, prefab, ref createEntityFromArchetypeMethod, out mode, preferInstantiate: false);
		}

		internal static Entity CreateProxy(EntityManager entityManager, Entity prefab, ref MethodInfo createEntityFromArchetypeMethod, out string mode, bool preferInstantiate)
		{
			mode = "none";
			if (prefab == Entity.Null || !entityManager.Exists(prefab))
			{
				return Entity.Null;
			}
			Entity entity = Entity.Null;
			try
			{
				if (preferInstantiate)
				{
					try
					{
						entity = entityManager.Instantiate(prefab);
						if (entity != Entity.Null)
						{
							mode = "Instantiate preferred";
						}
					}
					catch
					{
						entity = Entity.Null;
					}
				}
				if (entity == Entity.Null && entityManager.HasComponent<ObjectData>(prefab))
				{
					ObjectData componentData = entityManager.GetComponentData<ObjectData>(prefab);
					if (createEntityFromArchetypeMethod == null)
					{
						MethodInfo[] methods = typeof(EntityManager).GetMethods(BindingFlags.Instance | BindingFlags.Public);
						foreach (MethodInfo methodInfo in methods)
						{
							if (!(methodInfo.Name != "CreateEntity") && !(methodInfo.ReturnType != typeof(Entity)))
							{
								ParameterInfo[] parameters = methodInfo.GetParameters();
								if (parameters.Length == 1 && parameters[0].ParameterType == typeof(EntityArchetype))
								{
									createEntityFromArchetypeMethod = methodInfo;
									break;
								}
							}
						}
					}
					if (createEntityFromArchetypeMethod != null)
					{
						object obj2 = entityManager;
						object obj3 = createEntityFromArchetypeMethod.Invoke(obj2, new object[1] { componentData.m_Archetype });
						if (obj3 is Entity)
						{
							entity = (Entity)obj3;
						}
						if (entity != Entity.Null)
						{
							mode = (preferInstantiate ? "ObjectData fallback" : "ObjectData archetype");
						}
					}
				}
				if (entity == Entity.Null)
				{
					entity = entityManager.Instantiate(prefab);
					mode = (preferInstantiate ? "Instantiate retry" : "Instantiate fallback");
				}
				if (entity == Entity.Null || !entityManager.Exists(entity))
				{
					return Entity.Null;
				}
				PrefabRef componentData2 = new PrefabRef
				{
					m_Prefab = prefab
				};
				if (entityManager.HasComponent<PrefabRef>(entity))
				{
					entityManager.SetComponentData(entity, componentData2);
				}
				else
				{
					entityManager.AddComponentData(entity, componentData2);
				}
				if (!entityManager.HasComponent<WarVisualProxyTag>(entity))
				{
					entityManager.AddComponent<WarVisualProxyTag>(entity);
				}
				NormalizeLiveEntity(entityManager, entity);
				if (!entityManager.HasComponent<Created>(entity))
				{
					entityManager.AddComponent<Created>(entity);
				}
				return entity;
			}
			catch
			{
				try
				{
					if (entity != Entity.Null && entityManager.Exists(entity))
					{
						entityManager.DestroyEntity(entity);
					}
				}
				catch
				{
				}
				return Entity.Null;
			}
		}

		internal static Entity CreateLiveInstanceProxy(EntityManager entityManager, Entity prefab, out string mode)
		{
			mode = "none";
			if (prefab == Entity.Null || !entityManager.Exists(prefab))
			{
				return Entity.Null;
			}
			Entity entity = Entity.Null;
			try
			{
				entity = entityManager.Instantiate(prefab);
				if (entity == Entity.Null || !entityManager.Exists(entity))
				{
					return Entity.Null;
				}
				NormalizeLiveInstance(entityManager, entity);
				PrefabRef componentData = new PrefabRef
				{
					m_Prefab = prefab
				};
				if (entityManager.HasComponent<PrefabRef>(entity))
				{
					entityManager.SetComponentData(entity, componentData);
				}
				else
				{
					entityManager.AddComponentData(entity, componentData);
				}
				if (!entityManager.HasComponent<WarVisualProxyTag>(entity))
				{
					entityManager.AddComponent<WarVisualProxyTag>(entity);
				}
				mode = "Normalized full Instantiate";
				return entity;
			}
			catch
			{
				try
				{
					if (entity != Entity.Null && entityManager.Exists(entity))
					{
						entityManager.DestroyEntity(entity);
					}
				}
				catch
				{
				}
				return Entity.Null;
			}
		}

		private static void NormalizeLiveInstance(EntityManager entityManager, Entity root)
		{
			if (root == Entity.Null || !entityManager.Exists(root))
			{
				return;
			}
			NormalizeLiveEntity(entityManager, root);
			try
			{
				if (!entityManager.HasBuffer<LinkedEntityGroup>(root))
				{
					return;
				}
				DynamicBuffer<LinkedEntityGroup> buffer = entityManager.GetBuffer<LinkedEntityGroup>(root);
				for (int i = 0; i < buffer.Length; i++)
				{
					Entity value = buffer[i].Value;
					if (value != Entity.Null && entityManager.Exists(value))
					{
						NormalizeLiveEntity(entityManager, value);
					}
				}
			}
			catch
			{
			}
		}

		private static void NormalizeLiveEntity(EntityManager entityManager, Entity e)
		{
			try
			{
				if (entityManager.HasComponent<Unspawned>(e))
				{
					entityManager.RemoveComponent<Unspawned>(e);
				}
			}
			catch
			{
			}
			try
			{
				if (entityManager.HasComponent<Temp>(e))
				{
					entityManager.RemoveComponent<Temp>(e);
				}
			}
			catch
			{
			}
			try
			{
				if (entityManager.HasComponent<Prefab>(e))
				{
					entityManager.RemoveComponent<Prefab>(e);
				}
			}
			catch
			{
			}
			try
			{
				if (!entityManager.HasComponent<Updated>(e))
				{
					entityManager.AddComponent<Updated>(e);
				}
			}
			catch
			{
			}
		}

		internal static void SyncProxy(EntityManager entityManager, Entity proxy, float3 position, float3 velocity, float yawDegrees, float pitchDegrees, float rollDegrees, bool hasDebris, quaternion debrisRotation)
		{
			if (!(proxy == Entity.Null) && entityManager.Exists(proxy))
			{
				float3 forward = math.normalizesafe(velocity, new float3(0f, 0f, 1f));
				quaternion a = quaternion.RotateY(math.radians(yawDegrees));
				quaternion a2 = quaternion.RotateX(math.radians(pitchDegrees));
				quaternion b = quaternion.RotateZ(math.radians(rollDegrees));
				quaternion b2 = math.normalize(math.mul(a, math.mul(a2, b)));
				quaternion rotation = (hasDebris ? math.normalize(math.mul(debrisRotation, b2)) : math.normalize(math.mul(quaternion.LookRotationSafe(forward, new float3(0f, 1f, 0f)), b2)));
				Game.Objects.Transform componentData = new Game.Objects.Transform
				{
					m_Position = position,
					m_Rotation = rotation
				};
				if (entityManager.HasComponent<Game.Objects.Transform>(proxy))
				{
					entityManager.SetComponentData(proxy, componentData);
				}
				else
				{
					entityManager.AddComponentData(proxy, componentData);
				}
				if (!entityManager.HasComponent<Updated>(proxy))
				{
					entityManager.AddComponent<Updated>(proxy);
				}
			}
		}

		internal static void UpdateFallbackBody(EntityManager em, Entity proxy, GameObject body, ref float nextCheck, ref byte attempts)
		{
			if (body == null || !body.activeSelf || attempts >= 20 || proxy == Entity.Null)
			{
				return;
			}
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (!(realtimeSinceStartup < nextCheck))
			{
				nextCheck = realtimeSinceStartup + 0.25f;
				attempts++;
				if (em.Exists(proxy) && em.HasBuffer<MeshBatch>(proxy) && em.GetBuffer<MeshBatch>(proxy).Length > 0)
				{
					body.SetActive(value: false);
				}
				else if (attempts == 20)
				{
					WarLog.Warn("MOVING MODEL RENDER NOT READY: proxy=" + proxy.Index + ":" + proxy.Version + " fallback retained after bounded initialization checks.");
				}
			}
		}

		internal static void DeleteProxy(EntityManager entityManager, Entity proxy)
		{
			try
			{
				if (proxy != Entity.Null && entityManager.Exists(proxy) && !entityManager.HasComponent<Deleted>(proxy))
				{
					entityManager.AddComponent<Deleted>(proxy);
				}
			}
			catch
			{
				try
				{
					if (proxy != Entity.Null && entityManager.Exists(proxy))
					{
						entityManager.DestroyEntity(proxy);
					}
				}
				catch
				{
				}
			}
		}
	}
}
