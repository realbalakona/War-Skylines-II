using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Colossal.Mathematics;
using Game.Buildings;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using GroundInvasion;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using WarSkylinesII.Defense;

namespace WarSkylinesII.GroundIntegration
{
	internal sealed partial class GroundWorldAdapter : IGroundTerrain, IGroundPreferredRoutes, ICollisionWorld, IDisposable, IGroundNavigationLayers, IIncrementalGroundTerrain, IGroundTravelCostBounds
	{
		internal sealed class Site
		{
			internal Entity Entity;

			internal int Id;

			internal System.Numerics.Vector3 Position;

			internal System.Numerics.Vector3 Min;

			internal System.Numerics.Vector3 Max;

			internal OrientedBox Box;

			internal bool Defense;
		}

		internal static class GroundRaidMapDriver
		{
			public static GroundRaidBounds Bounds(GroundWorldAdapter world)
			{
				if (!world.Ready)
				{
					return null;
				}
				return new GroundRaidBounds
				{
					MinX = world.minX,
					MaxX = world.maxX,
					MinZ = world.minZ,
					MaxZ = world.maxZ
				};
			}
		}

		private readonly EntityManager em;

		private readonly TerrainSystem terrain;

		private readonly WaterSystem water;

		private readonly EntityQuery buildings;

		private readonly EntityQuery defenses;

		private readonly EntityQuery roads;

		internal readonly RoadNetwork Roads = new RoadNetwork();

		internal IList<GroundVehicle> GroundDefenses;

		private int roadRefreshCounter;

		private readonly Dictionary<Entity, int> ids = new Dictionary<Entity, int>();

		private readonly Dictionary<int, Site> byId = new Dictionary<int, Site>();

		private readonly Dictionary<long, List<Site>> cells = new Dictionary<long, List<Site>>();

		private readonly List<Site> nearby = new List<Site>();

		private readonly HashSet<int> seen = new HashSet<int>();

		private readonly SimpleCollisionWorld localCollision = new SimpleCollisionWorld();

		private TerrainHeightData heights;

		private WaterSurfaceData<SurfaceWater> waterData;

		private bool ready;

		private int nextId = 1000000;

		private float minX;

		private float maxX;

		private float minZ;

		private float maxZ;

		internal readonly List<Site> Defenses = new List<Site>();

		internal readonly List<Site> CitySites = new List<Site>();

		internal System.Numerics.Vector3 CityCenter { get; private set; }

		internal float CityRadius { get; private set; }

		internal int BuildingCount { get; private set; }

		public int Revision { get; private set; }

		internal bool Ready => ready;

		internal string Failure { get; private set; }

		internal void Invalidate()
		{
			GroundSurfaceDriver.InvalidateSpawnGeometry(this);
			Revision++;
		}

		internal GroundWorldAdapter(World world)
		{
			em = world.EntityManager;
			terrain = world.GetExistingSystemManaged<TerrainSystem>();
			water = world.GetExistingSystemManaged<WaterSystem>();
			buildings = em.CreateEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[3]
				{
					ComponentType.ReadOnly<Building>(),
					ComponentType.ReadOnly<Game.Objects.Transform>(),
					ComponentType.ReadOnly<PrefabRef>()
				},
				None = new ComponentType[3]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>(),
					ComponentType.ReadOnly<Unspawned>()
				}
			});
			defenses = em.CreateEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarDefenseIdentity>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			localCollision.GroundHeight = null;
			roads = em.CreateEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[4]
				{
					ComponentType.ReadOnly<Road>(),
					ComponentType.ReadOnly<Curve>(),
					ComponentType.ReadOnly<Edge>(),
					ComponentType.ReadOnly<PrefabRef>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
		}

		internal bool BeginFrame()
		{
			ready = false;
			if (terrain == null || water == null)
			{
				Failure = "Terrain or water system is unavailable.";
				return false;
			}
			heights = terrain.GetHeightData();
			waterData = water.GetSurfaceData(out var deps);
			deps.Complete();
			if (!heights.heights.IsCreated || heights.resolution.x < 4 || !waterData.depths.IsCreated || !waterData.hasDepths)
			{
				Failure = "Waiting for terrain and water data.";
				return false;
			}
			Bounds3 bounds = TerrainUtils.GetBounds(ref heights);
			minX = bounds.min.x + 8f;
			maxX = bounds.max.x - 8f;
			minZ = bounds.min.z + 8f;
			maxZ = bounds.max.z - 8f;
			ready = true;
			Failure = "";
			return true;
		}

		internal void EndFrame()
		{
			ready = false;
			heights = default;
			waterData = default;
		}

		internal bool Surface(System.Numerics.Vector3 position, out float height, out System.Numerics.Vector3 normal, out float depth)
		{
			height = 0f;
			normal = System.Numerics.Vector3.UnitY;
			depth = 0f;
			if (!ready || position.X < minX || position.X > maxX || position.Z < minZ || position.Z > maxZ)
			{
				return false;
			}
			float3 worldPosition = new float3(position.X, position.Y, position.Z);
			height = TerrainUtils.SampleHeight(ref heights, worldPosition, out var normal2);
			depth = WaterUtils.SampleDepth(ref waterData, worldPosition);
			if (!math.isfinite(height) || !math.isfinite(depth) || !math.all(math.isfinite(normal2)) || math.lengthsq(normal2) < 1E-06f)
			{
				return false;
			}
			normal = System.Numerics.Vector3.Normalize(new System.Numerics.Vector3(normal2.x, normal2.y, normal2.z));
			if (normal.Y < 0f)
			{
				normal = -normal;
			}
			return true;
		}

		public bool TrySample(System.Numerics.Vector3 position, float clearanceRadius, out GroundTerrainSample sample)
		{
			return GroundSurfaceDriver.Sample(this, position, clearanceRadius, out sample);
		}

		public bool TryPreferredRoute(System.Numerics.Vector3 start, System.Numerics.Vector3 goal, float radius, out List<System.Numerics.Vector3> route)
		{
			return GroundSurfaceDriver.Preferred(this, start, goal, radius, out route);
		}

		private void RefreshRoads()
		{
			GroundSurfaceDriver.RefreshRoads(this);
		}

		internal void RefreshObjects()
		{
			GroundSurfaceDriver.BeginObjectRefresh(this);
			if (!ready)
			{
				GroundSurfaceDriver.FinishObjectRefresh(this);
				return;
			}
			byId.Clear();
			cells.Clear();
			Defenses.Clear();
			CitySites.Clear();
			System.Numerics.Vector3 zero = System.Numerics.Vector3.Zero;
			BuildingCount = 0;
			using (NativeArray<Entity> nativeArray = buildings.ToEntityArray(Allocator.Temp))
			{
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!GroundInvasionSystem.GroundTargetNativeDriver.PlayerBuilding(em, entity))
					{
						continue;
					}
					Game.Objects.Transform componentData = em.GetComponentData<Game.Objects.Transform>(entity);
					if (math.all(math.isfinite(componentData.m_Position)))
					{
						System.Numerics.Vector3 vector = ToN(componentData.m_Position);
						if (!(vector.X < minX) && !(vector.X > maxX) && !(vector.Z < minZ) && !(vector.Z > maxZ))
						{
							bool defense = em.HasComponent<WarDefenseIdentity>(entity);
							Site item = AddSite(entity, vector, new System.Numerics.Quaternion(componentData.m_Rotation.value.x, componentData.m_Rotation.value.y, componentData.m_Rotation.value.z, componentData.m_Rotation.value.w), defense);
							CitySites.Add(item);
							zero += vector;
							BuildingCount++;
						}
					}
				}
			}
			CityCenter = ((BuildingCount > 0) ? (zero / BuildingCount) : System.Numerics.Vector3.Zero);
			CityRadius = 0f;
			foreach (Site value2 in byId.Values)
			{
				System.Numerics.Vector3 vector2 = value2.Position - CityCenter;
				vector2.Y = 0f;
				CityRadius = Math.Max(CityRadius, vector2.Length());
			}
			using (NativeArray<Entity> nativeArray2 = defenses.ToEntityArray(Allocator.Temp))
			{
				for (int j = 0; j < nativeArray2.Length; j++)
				{
					Entity entity2 = nativeArray2[j];
					if (!ids.ContainsKey(entity2) || !byId.ContainsKey(ids[entity2]))
					{
						System.Numerics.Vector3 position = ToN(em.GetComponentData<DefensePosition>(entity2).Value);
						System.Numerics.Quaternion rotation = System.Numerics.Quaternion.Identity;
						if (em.HasComponent<Game.Objects.Transform>(entity2))
						{
							float4 value = em.GetComponentData<Game.Objects.Transform>(entity2).m_Rotation.value;
							rotation = new System.Numerics.Quaternion(value.x, value.y, value.z, value.w);
						}
						AddSite(entity2, position, rotation, defense: true);
					}
				}
			}
			List<Entity> list = new List<Entity>();
			foreach (KeyValuePair<Entity, int> id in ids)
			{
				if (!byId.ContainsKey(id.Value))
				{
					list.Add(id.Key);
				}
			}
			foreach (Entity item2 in list)
			{
				ids.Remove(item2);
			}
			if (roadRefreshCounter++ % 3 == 0)
			{
				RefreshRoads();
			}
			Revision++;
			GroundSurfaceDriver.FinishObjectRefresh(this);
		}

		private Site AddSite(Entity entity, System.Numerics.Vector3 position, System.Numerics.Quaternion rotation, bool defense)
		{
			if (!ids.TryGetValue(entity, out var value))
			{
				value = nextId++;
				ids.Add(entity, value);
			}
			System.Numerics.Vector3 vector = (defense ? new System.Numerics.Vector3(2f, 1.6f, 4f) : new System.Numerics.Vector3(6f, 6f, 6f));
			System.Numerics.Vector3 value2 = new System.Numerics.Vector3(0f, vector.Y, 0f);
			System.Numerics.Vector3 vector2 = vector;
			if (em.HasComponent<PrefabRef>(entity))
			{
				Entity prefab = em.GetComponentData<PrefabRef>(entity).m_Prefab;
				if (em.Exists(prefab) && em.HasComponent<ObjectGeometryData>(prefab))
				{
					Bounds3 bounds = em.GetComponentData<ObjectGeometryData>(prefab).m_Bounds;
					System.Numerics.Vector3 vector3 = ToN(bounds.max - bounds.min);
					if (vector3.X > 0.1f && vector3.Y > 0.1f && vector3.Z > 0.1f && math.all(math.isfinite(bounds.min)) && math.all(math.isfinite(bounds.max)))
					{
						vector = System.Numerics.Vector3.Min(vector3 * 0.5f, new System.Numerics.Vector3(512f, 512f, 512f));
						value2 = ToN((bounds.min + bounds.max) * 0.5f);
						vector2 = vector;
					}
				}
				if (em.Exists(prefab) && em.HasComponent<BuildingData>(prefab))
				{
					int2 lotSize = em.GetComponentData<BuildingData>(prefab).m_LotSize;
					vector2.X = Math.Max(vector2.X, Math.Min(512f, (float)lotSize.x * 4f));
					vector2.Z = Math.Max(vector2.Z, Math.Min(512f, (float)lotSize.y * 4f));
				}
			}
			if (rotation.LengthSquared() < 0.1f)
			{
				rotation = System.Numerics.Quaternion.Identity;
			}
			rotation = System.Numerics.Quaternion.Normalize(rotation);
			System.Numerics.Vector3 vector4 = position + System.Numerics.Vector3.Transform(value2, rotation);
			System.Numerics.Vector3 vector5 = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(vector2.X, 0f, 0f), rotation);
			System.Numerics.Vector3 vector6 = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(0f, 0f, vector2.Z), rotation);
			System.Numerics.Vector3 vector7 = new System.Numerics.Vector3(Math.Abs(vector5.X) + Math.Abs(vector6.X), vector.Y, Math.Abs(vector5.Z) + Math.Abs(vector6.Z));
			System.Numerics.Vector3 vector8 = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(vector.X, 0f, 0f), rotation);
			System.Numerics.Vector3 vector9 = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(0f, 0f, vector.Z), rotation);
			System.Numerics.Vector3 vector10 = new System.Numerics.Vector3(Math.Abs(vector8.X) + Math.Abs(vector9.X), vector.Y, Math.Abs(vector8.Z) + Math.Abs(vector9.Z));
			Site site = new Site
			{
				Entity = entity,
				Id = value,
				Position = vector4,
				Min = System.Numerics.Vector3.Min(position - vector7, vector4 - vector10),
				Max = System.Numerics.Vector3.Max(position + vector7, vector4 + vector10),
				Defense = defense,
				Box = new OrientedBox
				{
					EntityId = value,
					Center = vector4,
					HalfExtents = vector,
					Rotation = rotation,
					Part = HitPart.Obstacle
				}
			};
			byId[value] = site;
			if (defense)
			{
				Defenses.Add(site);
			}
			for (int i = Cell(site.Min.X); i <= Cell(site.Max.X); i++)
			{
				for (int j = Cell(site.Min.Z); j <= Cell(site.Max.Z); j++)
				{
					long key = Key(i, j);
					if (!cells.TryGetValue(key, out var value3))
					{
						value3 = new List<Site>();
						cells.Add(key, value3);
					}
					value3.Add(site);
				}
			}
			return GroundSurfaceDriver.RecordObject(site, this);
		}

		internal bool TryGetSite(int id, out Site site)
		{
			if (byId.TryGetValue(id, out site))
			{
				return em.Exists(site.Entity);
			}
			return false;
		}

		internal bool Operational(Site site)
		{
			return GroundInvasionSystem.GroundTargetNativeDriver.Targetable(em, site);
		}

		public bool Sweep(System.Numerics.Vector3 start, System.Numerics.Vector3 end, float radius, int ignoredEntityId, out HitResult hit)
		{
			hit = default;
			FindNearby(System.Numerics.Vector3.Min(start, end) - new System.Numerics.Vector3(radius), System.Numerics.Vector3.Max(start, end) + new System.Numerics.Vector3(radius));
			localCollision.Boxes.Clear();
			foreach (Site item in nearby)
			{
				localCollision.Boxes.Add(item.Box);
			}
			bool flag = localCollision.Sweep(start, end, radius, ignoredEntityId, out hit);
			int num = Math.Max(1, Math.Min(256, (int)Math.Ceiling(System.Numerics.Vector3.Distance(start, end) / 2f)));
			float num2 = 0f;
			for (int i = 0; i <= num; i++)
			{
				float num3 = (float)i / (float)num;
				if (flag && num3 > hit.Fraction + 1f / (float)num)
				{
					break;
				}
				System.Numerics.Vector3 position = System.Numerics.Vector3.Lerp(start, end, num3);
				if (!Surface(position, out var height, out var normal, out var depth))
				{
					continue;
				}
				float num4 = height + Math.Max(0f, depth);
				if (position.Y - radius > num4)
				{
					num2 = num3;
					continue;
				}
				float num5 = num2;
				float num6 = num3;
				for (int j = 0; j < 8; j++)
				{
					float num7 = (num5 + num6) * 0.5f;
					System.Numerics.Vector3 position2 = System.Numerics.Vector3.Lerp(start, end, num7);
					if (Surface(position2, out var height2, out var _, out var depth2) && position2.Y - radius <= height2 + Math.Max(0f, depth2))
					{
						num6 = num7;
					}
					else
					{
						num5 = num7;
					}
				}
				if (!flag || num6 < hit.Fraction)
				{
					System.Numerics.Vector3 vector = System.Numerics.Vector3.Lerp(start, end, num6);
					if (Surface(vector, out var _, out var normal3, out var depth3))
					{
						normal = ((depth3 > 0.12f) ? System.Numerics.Vector3.UnitY : normal3);
					}
					hit = new HitResult
					{
						EntityId = 0,
						Part = HitPart.Terrain,
						Face = HitFace.Top,
						Fraction = num6,
						Point = vector - normal * radius,
						Normal = normal
					};
					flag = true;
				}
				break;
			}
			bool originalHit = flag;
			return GroundInvasionSystem.GroundTargetNativeDriver.SweepCars(this, start, end, radius, ignoredEntityId, ref hit, originalHit);
		}

		private void FindNearby(System.Numerics.Vector3 min, System.Numerics.Vector3 max)
		{
			nearby.Clear();
			seen.Clear();
			for (int i = Cell(min.X); i <= Cell(max.X); i++)
			{
				for (int j = Cell(min.Z); j <= Cell(max.Z); j++)
				{
					if (!cells.TryGetValue(Key(i, j), out var value))
					{
						continue;
					}
					foreach (Site item in value)
					{
						if (seen.Add(item.Id))
						{
							nearby.Add(item);
						}
					}
				}
			}
		}

		private static int Cell(float v)
		{
			return (int)Math.Floor(v / 64f);
		}

		private static long Key(int x, int z)
		{
			return ((long)x << 32) ^ (uint)z;
		}

		internal static System.Numerics.Vector3 ToN(float3 p)
		{
			return new System.Numerics.Vector3(p.x, p.y, p.z);
		}

		public void Dispose()
		{
			GroundInvasionSystem.GroundTargetNativeDriver.Dispose(this);
			buildings.Dispose();
			defenses.Dispose();
			roads.Dispose();
			Roads.Clear();
			EndFrame();
			byId.Clear();
			cells.Clear();
			Defenses.Clear();
			CitySites.Clear();
		}

		public void SampleLayers(System.Numerics.Vector3 position, float radius, float verticalReach, List<GroundTerrainSample> results)
		{
			GroundSurfaceDriver.Layers(this, position, radius, verticalReach, results);
		}

		public IEnumerator<int> BeginSample(System.Numerics.Vector3 point, float radius, NavigationSample result)
		{
			return GroundSurfaceDriver.SampleSteps(this, point, radius, result);
		}

		public double MinimumTravelMultiplier()
		{
			return GroundSurfaceDriver.MinimumTravelMultiplier(this);
		}
	}
}
