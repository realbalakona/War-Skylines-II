using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;

namespace WarSkylinesII.Targeting
{
	[CompilerGenerated]
	public sealed class StrategicTargetingSystem : SystemBase
	{
		private struct Candidate
		{
			public Entity Entity;

			public float3 Position;

			public string Name;

			public StrategicTargetKind Kind;
		}

		private static readonly List<Candidate> s_candidates = new List<Candidate>();

		private static readonly List<Candidate> s_vanillaCandidates = new List<Candidate>();

		private static readonly Dictionary<Entity, long> s_lastAssignedSerial = new Dictionary<Entity, long>();

		private static long s_assignmentSerial;

		private static readonly object s_sync = new object();

		private EntityQuery _objects;

		private EntityQuery _gepards;

		private EntityQuery _patriots;

		private EntityQuery _pantsirs;

		private EntityQuery _thaads;

		private EntityQuery _crams;

		private EntityQuery _msams;

		private EntityQuery _registeredDefenses;

		private PrefabSystem _prefabSystem;

		private static int s_refreshRevision = 1;

		private int _lastRefreshRevision;

		private int _lastTopologyRevision = int.MinValue;

		private static readonly Dictionary<Entity, string> s_prefabNames = new Dictionary<Entity, string>();

		private static readonly HashSet<Entity> s_nonStrategicPrefabs = new HashSet<Entity>();

		private int _lastLoggedCount = -1;

		private int _lastLoggedDefenseCount = -1;

		private static readonly string[] StrategicNameTokens = new string[48]
		{
			"city hall", "central bank", "bank", "airport", "airfield", "cargo airport", "cargo harbor", "harbor", "port", "rail yard",
			"railyard", "railway depot", "rail depot", "rail", "train", "cargo rail", "cargo train", "radio telescope", "telecom", "an/fps-132",
			"power", "substation", "transformer", "battery", "wind", "solar", "nuclear", "coal", "gas plant", "dam",
			"water", "sewage", "sewer", "wastewater", "water tower", "water pumping", "pump station", "reservoir", "hospital", "medical",
			"clinic", "fire station", "firehouse", "fire headquarters", "police headquarters", "police station", "police hq", "police"
		};

		public static int CachedTargetCount
		{
			get
			{
				lock (s_sync)
				{
					return s_candidates.Count;
				}
			}
		}

		public static int CachedVanillaTargetCount
		{
			get
			{
				lock (s_sync)
				{
					int num = 0;
					for (int i = 0; i < s_candidates.Count; i++)
					{
						if (s_candidates[i].Kind == StrategicTargetKind.VanillaBuilding)
						{
							num++;
						}
					}
					return num;
				}
			}
		}

		public static int CachedDefenseTargetCount
		{
			get
			{
				lock (s_sync)
				{
					int num = 0;
					for (int i = 0; i < s_candidates.Count; i++)
					{
						if (s_candidates[i].Kind == StrategicTargetKind.WarDefense)
						{
							num++;
						}
					}
					return num;
				}
			}
		}

		public static string LastSelectedTargetName { get; private set; } = "None";

		public static void RequestRefresh()
		{
			Interlocked.Increment(ref s_refreshRevision);
		}

		public static bool TryGetCachedPrefabName(Entity prefabEntity, out string name)
		{
			name = string.Empty;
			if (prefabEntity == Entity.Null)
			{
				return false;
			}
			lock (s_sync)
			{
				return s_prefabNames.TryGetValue(prefabEntity, out name) && !string.IsNullOrEmpty(name);
			}
		}

		public static bool TryGetCachedTargetName(Entity entity, out string name)
		{
			name = string.Empty;
			if (entity == Entity.Null)
			{
				return false;
			}
			lock (s_sync)
			{
				for (int i = 0; i < s_candidates.Count; i++)
				{
					if (!(s_candidates[i].Entity != entity))
					{
						name = s_candidates[i].Name;
						return !string.IsNullOrEmpty(name);
					}
				}
			}
			return false;
		}

		public static void InvalidateTarget(Entity entity)
		{
			if (entity == Entity.Null)
			{
				return;
			}
			lock (s_sync)
			{
				for (int num = s_candidates.Count - 1; num >= 0; num--)
				{
					if (s_candidates[num].Entity == entity)
					{
						s_candidates.RemoveAt(num);
					}
				}
				for (int num2 = s_vanillaCandidates.Count - 1; num2 >= 0; num2--)
				{
					if (s_vanillaCandidates[num2].Entity == entity)
					{
						s_vanillaCandidates.RemoveAt(num2);
					}
				}
				s_lastAssignedSerial.Remove(entity);
			}
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			lock (s_sync)
			{
				s_prefabNames.Clear();
				s_nonStrategicPrefabs.Clear();
				s_candidates.Clear();
				s_vanillaCandidates.Clear();
				s_lastAssignedSerial.Clear();
				s_assignmentSerial = 0L;
			}
			_objects = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[3]
				{
					ComponentType.ReadOnly<Building>(),
					ComponentType.ReadOnly<Transform>(),
					ComponentType.ReadOnly<PrefabRef>()
				},
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Destroyed>()
				}
			});
			_gepards = GetEntityQuery(ComponentType.ReadOnly<WarGepardInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_patriots = GetEntityQuery(ComponentType.ReadOnly<WarPatriotInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_pantsirs = GetEntityQuery(ComponentType.ReadOnly<WarPantsirInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_thaads = GetEntityQuery(ComponentType.ReadOnly<WarThaadInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_crams = GetEntityQuery(ComponentType.ReadOnly<WarCramInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_msams = GetEntityQuery(ComponentType.ReadOnly<WarMsamInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_registeredDefenses = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<WarDefenseIdentity>(),
					ComponentType.ReadOnly<DefensePosition>()
				},
				None = new ComponentType[1] { ComponentType.ReadOnly<Deleted>() }
			});
			_prefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			WarLog.Info("STRATEGIC TARGETING READY v0.1.1.11: public PrefabSystem lookup + registered WarDefenseIdentity targets enabled; deleted/destroyed buildings are excluded in-query.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			int revision = DefenseTopologyRevision.Revision;
			int num = s_refreshRevision;
			bool flag = num != _lastRefreshRevision;
			bool flag2 = revision != _lastTopologyRevision;
			if (flag || flag2)
			{
				_lastRefreshRevision = num;
				_lastTopologyRevision = revision;
				RefreshCandidates(flag);
			}
		}

		private void RefreshCandidates(bool refreshVanilla)
		{
			using (WarPerformanceProbe.Measure("StrategicTargetCache"))
			{
				List<Candidate> list = (refreshVanilla ? new List<Candidate>() : null);
				int num = 0;
				if (refreshVanilla && !_objects.IsEmptyIgnoreFilter)
				{
					using NativeArray<Entity> nativeArray = _objects.ToEntityArray(Allocator.Temp);
					using NativeArray<Transform> nativeArray2 = _objects.ToComponentDataArray<Transform>(Allocator.Temp);
					using NativeArray<PrefabRef> prefabRefs = _objects.ToComponentDataArray<PrefabRef>(Allocator.Temp);
					int num2 = math.min(nativeArray.Length, math.min(nativeArray2.Length, prefabRefs.Length));
					ResolvePrefabNames(prefabRefs);
					for (int i = 0; i < num2; i++)
					{
						Entity entity = nativeArray[i];
						if (!(entity == Entity.Null) && s_prefabNames.TryGetValue(prefabRefs[i].m_Prefab, out var value) && !string.IsNullOrEmpty(value) && IsStrategicName(value) && (!EntityManager.HasComponent<WarStrategicDamage>(entity) || EntityManager.GetComponentData<WarStrategicDamage>(entity).State != StrategicDamageState.Destroyed))
						{
							list.Add(new Candidate
							{
								Entity = entity,
								Position = nativeArray2[i].m_Position,
								Name = value,
								Kind = StrategicTargetKind.VanillaBuilding
							});
						}
					}
				}
				List<Candidate> list2;
				lock (s_sync)
				{
					if (refreshVanilla)
					{
						s_vanillaCandidates.Clear();
						if (list != null)
						{
							s_vanillaCandidates.AddRange(list);
						}
					}
					list2 = new List<Candidate>(s_vanillaCandidates);
				}
				num += AddDefenseCandidates(list2, _gepards, "Gepard");
				num += AddDefenseCandidates(list2, _patriots, "Patriot");
				num += AddDefenseCandidates(list2, _pantsirs, "Pantsir");
				num += AddDefenseCandidates(list2, _thaads, "THAAD");
				num += AddDefenseCandidates(list2, _crams, "C-RAM");
				num += AddDefenseCandidates(list2, _msams, "M-SAM");
				num += AddRegisteredDefenseCandidates(list2);
				lock (s_sync)
				{
					s_candidates.Clear();
					s_candidates.AddRange(list2);
					if (s_lastAssignedSerial.Count > list2.Count + 32)
					{
						HashSet<Entity> hashSet = new HashSet<Entity>();
						for (int j = 0; j < list2.Count; j++)
						{
							hashSet.Add(list2[j].Entity);
						}
						List<Entity> list3 = new List<Entity>();
						foreach (Entity key in s_lastAssignedSerial.Keys)
						{
							if (!hashSet.Contains(key))
							{
								list3.Add(key);
							}
						}
						for (int k = 0; k < list3.Count; k++)
						{
							s_lastAssignedSerial.Remove(list3[k]);
						}
					}
				}
				if (_lastLoggedCount != list2.Count || _lastLoggedDefenseCount != num)
				{
					_lastLoggedCount = list2.Count;
					_lastLoggedDefenseCount = num;
					WarLog.Info("STRATEGIC TARGET CACHE v0.1.1.11: totalCandidates=" + list2.Count + " vanillaTargets=" + (list2.Count - num) + " defenseTargets=" + num + " buildingFilter=direct Game.Buildings.Building refresh=event-driven.");
				}
			}
		}

		private int AddRegisteredDefenseCandidates(List<Candidate> next)
		{
			if (_registeredDefenses.IsEmptyIgnoreFilter)
			{
				return 0;
			}
			HashSet<Entity> hashSet = new HashSet<Entity>();
			for (int i = 0; i < next.Count; i++)
			{
				hashSet.Add(next[i].Entity);
			}
			int num = 0;
			using NativeArray<Entity> nativeArray = _registeredDefenses.ToEntityArray(Allocator.Temp);
			using NativeArray<DefensePosition> nativeArray2 = _registeredDefenses.ToComponentDataArray<DefensePosition>(Allocator.Temp);
			using NativeArray<WarDefenseIdentity> nativeArray3 = _registeredDefenses.ToComponentDataArray<WarDefenseIdentity>(Allocator.Temp);
			int num2 = math.min(nativeArray.Length, math.min(nativeArray2.Length, nativeArray3.Length));
			for (int j = 0; j < num2; j++)
			{
				Entity entity = nativeArray[j];
				if (!(entity == Entity.Null) && EntityManager.Exists(entity) && !hashSet.Contains(entity) && StrategicDamageService.IsCombatOperational(EntityManager, entity))
				{
					string text = nativeArray3[j].ProfileId.ToString();
					string text2 = ((DefenseRegistry.TryGet(text, out var profile) && profile != null && !string.IsNullOrEmpty(profile.DisplayName)) ? profile.DisplayName : text);
					string text3 = nativeArray3[j].CustomName.ToString().Trim();
					string name = ((!string.IsNullOrEmpty(text3)) ? text3 : (text2 + " #" + entity.Index));
					next.Add(new Candidate
					{
						Entity = entity,
						Position = nativeArray2[j].Value,
						Name = name,
						Kind = StrategicTargetKind.WarDefense
					});
					hashSet.Add(entity);
					num++;
				}
			}
			return num;
		}

		private int AddDefenseCandidates(List<Candidate> next, EntityQuery query, string label)
		{
			int num = 0;
			if (query.IsEmptyIgnoreFilter)
			{
				return 0;
			}
			using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
			using NativeArray<DefensePosition> nativeArray2 = query.ToComponentDataArray<DefensePosition>(Allocator.Temp);
			int num2 = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num2; i++)
			{
				Entity entity = nativeArray[i];
				if (!(entity == Entity.Null) && EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity) && StrategicDamageService.IsCombatOperational(EntityManager, entity))
				{
					string name = label + " #" + entity.Index;
					next.Add(new Candidate
					{
						Entity = entity,
						Position = nativeArray2[i].Value,
						Name = name,
						Kind = StrategicTargetKind.WarDefense
					});
					num++;
				}
			}
			return num;
		}

		public static bool TryChooseForThreat(string profileId, float3 anchor, int wave, int sequence, out Entity target, out float3 position, out string name)
		{
			StrategicTargetKind kind;
			return TryChooseForThreat(profileId, anchor, wave, sequence, forceSelection: false, out target, out position, out name, out kind);
		}

		public static bool TryChooseForThreat(string profileId, float3 anchor, int wave, int sequence, bool forceSelection, out Entity target, out float3 position, out string name, out StrategicTargetKind kind)
		{
			target = Entity.Null;
			position = anchor;
			name = string.Empty;
			kind = StrategicTargetKind.VanillaBuilding;
			int chancePermille = GetChancePermille(profileId);
			if (chancePermille <= 0 && !string.Equals(profileId, "hypersonic_missile", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			int num = StableHash(profileId, wave, sequence);
			if (!forceSelection && PositiveMod(num, 1000) >= chancePermille)
			{
				return false;
			}
			Candidate[] array;
			lock (s_sync)
			{
				array = s_candidates.ToArray();
			}
			if (array.Length == 0)
			{
				return false;
			}
			float num2 = 144000000f;
			List<Candidate> list = new List<Candidate>();
			List<Candidate> list2 = new List<Candidate>();
			List<Candidate> list3 = new List<Candidate>();
			for (int i = 0; i < array.Length; i++)
			{
				float num3 = array[i].Position.x - anchor.x;
				float num4 = array[i].Position.z - anchor.z;
				if (!(num3 * num3 + num4 * num4 > num2))
				{
					list.Add(array[i]);
					if (array[i].Kind == StrategicTargetKind.WarDefense)
					{
						list2.Add(array[i]);
					}
					else
					{
						list3.Add(array[i]);
					}
				}
			}
			if (list.Count == 0)
			{
				return false;
			}
			bool flag = list2.Count > 0 && PositiveMod(num / 13 + wave * 43 + sequence * 5, 1000) < 80;
			List<Candidate> list4;
			if (!WarRuntimeSettings.CityDamageEnabled)
			{
				if (list2.Count == 0)
				{
					return false;
				}
				list4 = list2;
			}
			else if (flag)
			{
				list4 = list2;
			}
			else
			{
				list4 = ((list3.Count > 0) ? list3 : list);
			}
			int num5 = PositiveMod(num / 7 + sequence * 31 + wave * 17, list4.Count);
			Candidate candidate = list4[num5];
			lock (s_sync)
			{
				long num6 = long.MaxValue;
				for (int j = 0; j < list4.Count; j++)
				{
					Candidate candidate2 = list4[(num5 + j) % list4.Count];
					if (!s_lastAssignedSerial.TryGetValue(candidate2.Entity, out var value))
					{
						value = long.MinValue;
					}
					if (value < num6)
					{
						num6 = value;
						candidate = candidate2;
					}
				}
				s_assignmentSerial++;
				s_lastAssignedSerial[candidate.Entity] = s_assignmentSerial;
			}
			target = candidate.Entity;
			position = candidate.Position;
			name = candidate.Name;
			kind = candidate.Kind;
			LastSelectedTargetName = candidate.Name;
			return true;
		}

		public static bool TryChooseClosestForA10(float3 aircraftPosition, Entity excludeTarget, out Entity target, out float3 position, out string name, out StrategicTargetKind kind)
		{
			target = Entity.Null;
			position = aircraftPosition;
			name = string.Empty;
			kind = StrategicTargetKind.VanillaBuilding;
			Candidate[] array;
			lock (s_sync)
			{
				array = s_candidates.ToArray();
			}
			if (array.Length == 0)
			{
				return false;
			}
			bool flag = false;
			float num = float.MaxValue;
			Candidate candidate = default;
			for (int i = 0; i < array.Length; i++)
			{
				Candidate candidate2 = array[i];
				if (!(candidate2.Entity == Entity.Null) && !(candidate2.Entity == excludeTarget) && (WarRuntimeSettings.CityDamageEnabled || candidate2.Kind == StrategicTargetKind.WarDefense))
				{
					float num2 = candidate2.Position.x - aircraftPosition.x;
					float num3 = candidate2.Position.z - aircraftPosition.z;
					float num4 = num2 * num2 + num3 * num3;
					if (!(num4 >= num))
					{
						num = num4;
						candidate = candidate2;
						flag = true;
					}
				}
			}
			if (!flag)
			{
				return false;
			}
			lock (s_sync)
			{
				s_assignmentSerial++;
				s_lastAssignedSerial[candidate.Entity] = s_assignmentSerial;
			}
			target = candidate.Entity;
			position = candidate.Position;
			name = candidate.Name;
			kind = candidate.Kind;
			LastSelectedTargetName = candidate.Name;
			return true;
		}

		private static int GetChancePermille(string profileId)
		{
			switch (profileId)
			{
			case "shahed136":
			case "shahed238":
			case "shahed":
				return 180;
			case "ballistic_missile":
				return 140;
			case "glide_bomb":
				return 250;
			default:
				return 0;
			}
		}

		private void ResolvePrefabNames(NativeArray<PrefabRef> prefabRefs)
		{
			if (_prefabSystem == null || !prefabRefs.IsCreated)
			{
				return;
			}
			try
			{
				for (int i = 0; i < prefabRefs.Length; i++)
				{
					Entity prefab = prefabRefs[i].m_Prefab;
					if (!(prefab == Entity.Null) && !s_prefabNames.ContainsKey(prefab) && !s_nonStrategicPrefabs.Contains(prefab))
					{
						string prefabName = _prefabSystem.GetPrefabName(prefab);
						if (!string.IsNullOrEmpty(prefabName) && IsStrategicName(prefabName))
						{
							s_prefabNames[prefab] = prefabName;
						}
						else
						{
							s_nonStrategicPrefabs.Add(prefab);
						}
					}
				}
			}
			catch (Exception ex)
			{
				WarLog.Warn("STRATEGIC TARGET PREFAB MAP FAILED v0.0.27.3: " + ex.GetType().Name + ": " + ex.Message);
			}
		}

		private static bool IsStrategicName(string value)
		{
			string text = value.ToLowerInvariant();
			for (int i = 0; i < StrategicNameTokens.Length; i++)
			{
				if (text.Contains(StrategicNameTokens[i]))
				{
					return true;
				}
			}
			return false;
		}

		private static int StableHash(string profileId, int wave, int sequence)
		{
			int num = 17;
			if (!string.IsNullOrEmpty(profileId))
			{
				for (int i = 0; i < profileId.Length; i++)
				{
					num = num * 31 + profileId[i];
				}
			}
			num = num * 31 + wave;
			return num * 31 + sequence;
		}

		private static int PositiveMod(int value, int modulus)
		{
			if (modulus <= 0)
			{
				return 0;
			}
			int num = value % modulus;
			if (num >= 0)
			{
				return num;
			}
			return num + modulus;
		}

		[Preserve]
		public StrategicTargetingSystem()
		{
		}
	}
}
