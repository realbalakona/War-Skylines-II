using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Stats;
using WarSkylinesII.Targeting;
using WarSkylinesII.Threats;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Conflict
{
	[CompilerGenerated]
	public sealed class AttackWaveSystem : SystemBase
	{
		private sealed class PendingSpawn
		{
			public string ProfileId;

			public float DueTime;

			public float RelativeDelay;

			public int Sequence;

			public float3 Anchor;

			public float3 Direction;

			public int Wave;

			public int GroupIndex;

			public bool SwarmCohorts;

			public int SwarmSeed;

			public int SwarmSlot;
		}

		private EntityQuery _requests;

		private EntityQuery _state;

		private EntityQuery _threats;

		private readonly List<PendingSpawn> _pending = new List<PendingSpawn>();

		private readonly List<List<PendingSpawn>> _groupTemplates = new List<List<PendingSpawn>>();

		private readonly List<int> _groupPlannedCounts = new List<int>();

		private float _clock;

		private string _activePackage = string.Empty;

		private int _activeWave;

		private bool _activeWaveHasHypersonics;

		private int _plannedGroups;

		private int _releasedGroups;

		private int _plannedSpawnTotal;

		private float _nextGroupReleaseCheck;

		public static string ActivePackageId { get; private set; } = string.Empty;

		public static string ActivePackageDisplay { get; private set; } = "None";

		public static int PendingSpawnCount { get; private set; }

		public static int ActiveGroupIndex { get; private set; }

		public static int PlannedGroupCount { get; private set; }

		public static bool ThaadHypersonicReserveActive { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_requests = GetEntityQuery(ComponentType.ReadOnly<WarAttackPackageRequest>());
			_state = GetEntityQuery(ComponentType.ReadWrite<WarState>());
			_threats = GetEntityQuery(ComponentType.ReadOnly<WarThreat>());
			ThaadHypersonicReserveActive = false;
			ActiveGroupIndex = 0;
			PlannedGroupCount = 0;
			WarLog.Info("ATTACK WAVE SYSTEM READY v0.1.1.10: probabilistic escalation-staged threat groups enabled; later groups release at 25% remaining. High escalation favors 2-3 groups, sometimes 4, rarely 1; THAAD reserve includes unreleased hypersonics.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("AttackWave"))
			{
				float deltaTime = World.Time.DeltaTime;
				if (deltaTime > 0f)
				{
					_clock += deltaTime;
					ConsumePackageRequests();
					SpawnDueThreats();
					TryReleaseNextGroup();
				}
				PendingSpawnCount = _pending.Count + CountUnreleasedSpawns();
				ActiveGroupIndex = ((_releasedGroups > 0) ? _releasedGroups : 0);
				PlannedGroupCount = _plannedGroups;
				UpdateThaadHypersonicReserve();
				TryEndWave();
			}
		}

		private void ConsumePackageRequests()
		{
			if (_requests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _requests.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity) && string.IsNullOrEmpty(_activePackage) && !_state.IsEmptyIgnoreFilter)
				{
					WarAttackPackageRequest componentData = EntityManager.GetComponentData<WarAttackPackageRequest>(entity);
					WarAttackStrategicModifiers modifiers = default;
					bool flag = EntityManager.HasComponent<WarAttackStrategicModifiers>(entity);
					if (flag)
					{
						modifiers = EntityManager.GetComponentData<WarAttackStrategicModifiers>(entity);
					}
					StrategicTargetingSystem.RequestRefresh();
					QueuePackage(componentData.PackageId.ToString(), componentData.Anchor, componentData.Direction, modifiers, flag);
					EntityManager.DestroyEntity(entity);
				}
			}
		}

		private void SpawnDueThreats()
		{
			for (int num = _pending.Count - 1; num >= 0; num--)
			{
				PendingSpawn pendingSpawn = _pending[num];
				if (!(pendingSpawn.DueTime > _clock))
				{
					ThreatSpawnContext context = new ThreatSpawnContext
					{
						Anchor = pendingSpawn.Anchor,
						Direction = pendingSpawn.Direction,
						SequenceIndex = pendingSpawn.Sequence,
						WaveNumber = pendingSpawn.Wave,
						SwarmCohorts = pendingSpawn.SwarmCohorts,
						SwarmSeed = pendingSpawn.SwarmSeed,
						SwarmSlot = pendingSpawn.SwarmSlot
					};
					Entity entity = ThreatSpawnRouter.Spawn(EntityManager, pendingSpawn.ProfileId, context);
					if (entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<WarThreat>(entity))
					{
						WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
						componentData.WaveNumber = pendingSpawn.Wave;
						EntityManager.SetComponentData(entity, componentData);
						WarThreatWaveGroup componentData2 = new WarThreatWaveGroup
						{
							Wave = pendingSpawn.Wave,
							GroupIndex = pendingSpawn.GroupIndex
						};
						if (EntityManager.HasComponent<WarThreatWaveGroup>(entity))
						{
							EntityManager.SetComponentData(entity, componentData2);
						}
						else
						{
							EntityManager.AddComponentData(entity, componentData2);
						}
					}
					WarLog.Info("WAVE SPAWN v0.1.1.10: wave=" + pendingSpawn.Wave + " group=" + (pendingSpawn.GroupIndex + 1) + "/" + _plannedGroups + " package='" + _activePackage + "' profile='" + pendingSpawn.ProfileId + "' sequence=" + pendingSpawn.Sequence + " result=" + ((entity == Entity.Null) ? "failed" : (entity.Index + ":" + entity.Version)) + ".");
					_pending.RemoveAt(num);
				}
			}
		}

		private void QueuePackage(string packageId, float3 anchor, float3 direction, WarAttackStrategicModifiers modifiers, bool hasStrategicModifiers)
		{
			if (!AttackPackageRegistry.TryGet(packageId, out var profile) || profile == null)
			{
				WarLog.Warn("ATTACK PACKAGE REFUSED: unknown package='" + packageId + "'.");
			}
			else
			{
				if (_state.IsEmptyIgnoreFilter)
				{
					return;
				}
				Entity singletonEntity = _state.GetSingletonEntity();
				WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
				if (componentData.ActiveAttack != 0 && !string.IsNullOrEmpty(_activePackage))
				{
					WarLog.Warn("ATTACK PACKAGE REFUSED: wave=" + _activeWave + " package='" + _activePackage + "' is still active.");
					return;
				}
				componentData.WaveNumber++;
				componentData.ActiveAttack = 1;
				EntityManager.SetComponentData(singletonEntity, componentData);
				int num = (_activeWave = componentData.WaveNumber);
				_pending.Clear();
				_groupTemplates.Clear();
				_groupPlannedCounts.Clear();
				_activeWaveHasHypersonics = false;
				_activePackage = profile.DisplayName;
				ActivePackageId = profile.Id;
				_plannedGroups = ResolveGroupCount(profile, componentData.Intensity, num);
				_releasedGroups = 0;
				_plannedSpawnTotal = 0;
				_nextGroupReleaseCheck = _clock + 0.25f;
				PlannedGroupCount = _plannedGroups;
				int num2 = 0;
				int num3 = 0;
				int num4 = 0;
				int num5 = 0;
				int num6 = 0;
				int num7 = 0;
				for (int i = 0; i < _plannedGroups; i++)
				{
					List<PendingSpawn> list = new List<PendingSpawn>();
					int num8 = 0;
					if (profile.Entries != null)
					{
						for (int j = 0; j < profile.Entries.Length; j++)
						{
							AttackPackageEntry attackPackageEntry = profile.Entries[j];
							if (attackPackageEntry == null || string.IsNullOrEmpty(attackPackageEntry.ThreatProfileId) || attackPackageEntry.Count <= 0)
							{
								continue;
							}
							bool flag = ThreatRegistry.TryGet(attackPackageEntry.ThreatProfileId, out var profile2) && profile2 != null;
							if (flag && profile2.Class == ThreatClass.Hypersonic)
							{
								_activeWaveHasHypersonics = true;
							}
							int num9 = WarRuntimeSettings.ScaleThreatCount(attackPackageEntry.Count);
							if ((hasStrategicModifiers & flag) && num9 > 0)
							{
								float num10 = StrategicAttritionForClass(profile2.Class, modifiers);
								if (num10 > 0f)
								{
									float num11 = (float)num9 * math.saturate(num10);
									int num12 = (int)math.floor(num11);
									float num13 = num11 - (float)num12;
									if (num13 > 0f && StableAttritionRoll(profile.Id, num, i, j) < num13)
									{
										num12++;
									}
									num12 = math.clamp(num12, 0, num9);
									if (num12 > 0)
									{
										WarLog.Info("STRATEGIC ALLIED ATTRITION v0.1.1.26: wave=" + num + " group=" + (i + 1) + " profile='" + attackPackageEntry.ThreatProfileId + "' removed=" + num12 + "/" + num9 + " rate=" + (num10 * 100f).ToString("0.0") + "%.");
										num9 -= num12;
									}
								}
							}
							num8 += num9;
							_plannedSpawnTotal += num9;
							if (flag)
							{
								if (profile2.Kind == ThreatKind.BallisticMissile)
								{
									num3 += num9;
								}
								else if (profile2.Kind == ThreatKind.HypersonicMissile)
								{
									num4 += num9;
								}
								else if (profile2.Kind == ThreatKind.CruiseMissile || profile2.Kind == ThreatKind.GlideBomb)
								{
									num5 += num9;
								}
								else if (profile2.Kind == ThreatKind.Shahed)
								{
									num6 += num9;
								}
								else if (profile2.Kind == ThreatKind.A10)
								{
									num7 += num9;
								}
							}
							bool flag2 = (attackPackageEntry.SwarmCohorts & flag) && profile2.Kind == ThreatKind.Shahed;
							int num14 = DroneSwarmRules.Seed(num, i, j);
							for (int k = 0; k < num9; k++)
							{
								PendingSpawn pendingSpawn = new PendingSpawn();
								pendingSpawn.ProfileId = attackPackageEntry.ThreatProfileId;
								pendingSpawn.RelativeDelay = DroneSwarmRules.SpawnDelay(flag2, num14, k, attackPackageEntry.InitialDelaySeconds, attackPackageEntry.IntervalSeconds);
								pendingSpawn.DueTime = 0f;
								pendingSpawn.Sequence = num2++;
								pendingSpawn.Anchor = anchor;
								pendingSpawn.Direction = direction;
								pendingSpawn.Wave = num;
								pendingSpawn.GroupIndex = i;
								pendingSpawn.SwarmCohorts = flag2;
								pendingSpawn.SwarmSeed = num14;
								pendingSpawn.SwarmSlot = k;
								list.Add(pendingSpawn);
							}
						}
					}
					_groupTemplates.Add(list);
					_groupPlannedCounts.Add(num8);
				}
				ActivePackageDisplay = profile.DisplayName + " · Wave " + num + ((_plannedGroups > 1) ? (" · " + _plannedGroups + " groups") : string.Empty);
				ReleaseGroup(0, first: true);
				PendingSpawnCount = _pending.Count + CountUnreleasedSpawns();
				ThaadHypersonicReserveActive = _activeWaveHasHypersonics;
				WarStatisticsSystem.BeginWaveComposition(num, num3, num4, num5, num6, num7);
				WarEventBus.Publish(EntityManager, new WarEvent
				{
					Type = WarEventType.WaveStarted,
					SubjectId = num,
					RelatedId = 0,
					Position = anchor,
					Value = _plannedSpawnTotal,
					Wave = num
				});
				WarSirenService.PlaySelected();
				WarLog.Info("ATTACK PACKAGE QUEUED v0.1.1.10: wave=" + num + " id='" + profile.Id + "' name='" + profile.DisplayName + "' groups=" + _plannedGroups + " plannedSpawns=" + _plannedSpawnTotal + " firstGroup=" + ((_groupPlannedCounts.Count > 0) ? _groupPlannedCounts[0] : 0) + " releaseThreshold=25% thaadHypersonicReserve=" + (ThaadHypersonicReserveActive ? "ACTIVE" : "off") + " strategicSupport=" + (hasStrategicModifiers ? "applied" : "none") + ".");
			}
		}

		private static float StrategicAttritionForClass(ThreatClass threatClass, WarAttackStrategicModifiers modifiers)
		{
			return threatClass switch
			{
				ThreatClass.Drone => math.clamp(modifiers.DroneAttrition, 0f, 0.4f), 
				ThreatClass.Aircraft => math.clamp(modifiers.AircraftAttrition, 0f, 0.4f), 
				ThreatClass.CruiseMissile => math.clamp(modifiers.CruiseAttrition, 0f, 0.3f), 
				ThreatClass.BallisticMissile => math.clamp(modifiers.BallisticAttrition, 0f, 0.2f), 
				ThreatClass.Hypersonic => math.clamp(modifiers.HypersonicAttrition, 0f, 0.1f), 
				_ => 0f, 
			};
		}

		private static float StableAttritionRoll(string packageId, int wave, int group, int entry)
		{
			uint num = 2166136261u;
			if (!string.IsNullOrEmpty(packageId))
			{
				for (int i = 0; i < packageId.Length; i++)
				{
					num ^= packageId[i];
					num *= 16777619;
				}
			}
			num ^= (uint)(wave * 73856093);
			num ^= (uint)(group * 19349663);
			num ^= (uint)(entry * 83492791);
			num ^= num >> 16;
			num *= 2146121005;
			num ^= num >> 15;
			return (float)(num & 0xFFFFFF) / 16777216f;
		}

		private static int ResolveGroupCount(AttackPackageProfile package, float intensity, int wave)
		{
			return ResolveGroupCountCore(package, intensity, wave, writeLog: true);
		}

		public static int PreviewGroupCount(AttackPackageProfile package, float intensity, int wave)
		{
			return ResolveGroupCountCore(package, intensity, wave, writeLog: false);
		}

		private static int ResolveGroupCountCore(AttackPackageProfile package, float intensity, int wave, bool writeLog)
		{
			if (package == null || !package.EscalationGroupsEnabled)
			{
				return 1;
			}
			float num = StableGroupRoll(package.Id, wave);
			string text;
			int valueToClamp;
			if (intensity < 0.2f)
			{
				text = "very-low";
				valueToClamp = ((num < 0.92f) ? 1 : 2);
			}
			else if (intensity < 0.35f)
			{
				text = "low";
				valueToClamp = ((num < 0.72f) ? 1 : ((num < 0.97f) ? 2 : 3));
			}
			else if (intensity < 0.6f)
			{
				text = "medium";
				valueToClamp = ((num < 0.25f) ? 1 : ((num < 0.85f) ? 2 : ((num < 0.99f) ? 3 : 4)));
			}
			else if (intensity < 0.8f)
			{
				text = "high";
				valueToClamp = ((num < 0.1f) ? 1 : ((num < 0.45f) ? 2 : ((num < 0.9f) ? 3 : 4)));
			}
			else
			{
				text = "very-high";
				valueToClamp = ((num < 0.05f) ? 1 : ((num < 0.4f) ? 2 : ((num < 0.85f) ? 3 : 4)));
			}
			int valueToClamp2 = ((package.MaxGroups > 0) ? package.MaxGroups : 4);
			int result = math.clamp(valueToClamp, 1, math.clamp(valueToClamp2, 1, 4));
			if (writeLog)
			{
				WarLog.Info("THREAT GROUP PLAN v0.1.1.10: wave=" + wave + " package='" + package.Id + "' escalation=" + (math.saturate(intensity) * 100f).ToString("0") + "% band=" + text + " roll=" + num.ToString("0.000") + " selectedGroups=" + result + " max=" + math.clamp(valueToClamp2, 1, 4) + ".");
			}
			return result;
		}

		private static float StableGroupRoll(string packageId, int wave)
		{
			uint num = 2166136261u;
			if (!string.IsNullOrEmpty(packageId))
			{
				for (int i = 0; i < packageId.Length; i++)
				{
					num ^= packageId[i];
					num *= 16777619;
				}
			}
			num ^= (uint)(wave * -1640531527);
			num ^= num >> 16;
			num *= 2146121005;
			num ^= num >> 15;
			num *= 2221713035u;
			num ^= num >> 16;
			return (float)(num & 0xFFFFFF) / 16777216f;
		}

		private void ReleaseGroup(int groupIndex, bool first)
		{
			if (groupIndex >= 0 && groupIndex < _groupTemplates.Count && groupIndex >= _releasedGroups)
			{
				List<PendingSpawn> list = _groupTemplates[groupIndex];
				float num = _clock + (first ? 0f : 0.2f);
				for (int i = 0; i < list.Count; i++)
				{
					PendingSpawn pendingSpawn = list[i];
					List<PendingSpawn> list2 = _pending;
					PendingSpawn pendingSpawn2 = new PendingSpawn();
					pendingSpawn2.ProfileId = pendingSpawn.ProfileId;
					pendingSpawn2.RelativeDelay = pendingSpawn.RelativeDelay;
					pendingSpawn2.DueTime = num + pendingSpawn.RelativeDelay;
					pendingSpawn2.Sequence = pendingSpawn.Sequence;
					pendingSpawn2.Anchor = pendingSpawn.Anchor;
					pendingSpawn2.Direction = pendingSpawn.Direction;
					pendingSpawn2.Wave = pendingSpawn.Wave;
					pendingSpawn2.GroupIndex = pendingSpawn.GroupIndex;
					pendingSpawn2.SwarmCohorts = pendingSpawn.SwarmCohorts;
					pendingSpawn2.SwarmSeed = pendingSpawn.SwarmSeed;
					pendingSpawn2.SwarmSlot = pendingSpawn.SwarmSlot;
					list2.Add(pendingSpawn2);
				}
				_releasedGroups = groupIndex + 1;
				ActiveGroupIndex = _releasedGroups;
				int num2 = ((groupIndex < _groupPlannedCounts.Count) ? _groupPlannedCounts[groupIndex] : list.Count);
				WarLog.Info("THREAT GROUP RELEASE v0.1.1.10: wave=" + _activeWave + " group=" + (groupIndex + 1) + "/" + _plannedGroups + " plannedThreats=" + num2 + (first ? " initial=yes" : " trigger=previous-group-at-or-below-25%") + ".");
			}
		}

		private void TryReleaseNextGroup()
		{
			if (_activeWave <= 0 || _plannedGroups <= 1 || _releasedGroups <= 0 || _releasedGroups >= _plannedGroups || _clock < _nextGroupReleaseCheck)
			{
				return;
			}
			_nextGroupReleaseCheck = _clock + 0.25f;
			int num = _releasedGroups - 1;
			int num2 = ((num < _groupPlannedCounts.Count) ? _groupPlannedCounts[num] : 0);
			if (num2 <= 0)
			{
				ReleaseGroup(_releasedGroups, first: false);
				return;
			}
			int num3 = CountPendingForGroup(num) + CountLiveForGroup(num);
			int num4 = math.max(1, (int)math.ceil((float)num2 * 0.25f));
			if (num3 <= num4)
			{
				WarLog.Info("THREAT GROUP THRESHOLD v0.1.1.10: wave=" + _activeWave + " group=" + (num + 1) + " remaining=" + num3 + "/" + num2 + " threshold=" + num4 + "; releasing group " + (_releasedGroups + 1) + ".");
				ReleaseGroup(_releasedGroups, first: false);
			}
		}

		private int CountPendingForGroup(int groupIndex)
		{
			int num = 0;
			for (int i = 0; i < _pending.Count; i++)
			{
				if (_pending[i].GroupIndex == groupIndex && _pending[i].Wave == _activeWave)
				{
					num++;
				}
			}
			return num;
		}

		private int CountLiveForGroup(int groupIndex)
		{
			if (_threats.IsEmptyIgnoreFilter)
			{
				return 0;
			}
			int num = 0;
			using NativeArray<Entity> nativeArray = _threats.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity) && EntityManager.HasComponent<WarThreatWaveGroup>(entity))
				{
					WarThreatWaveGroup componentData = EntityManager.GetComponentData<WarThreatWaveGroup>(entity);
					if (componentData.Wave == _activeWave && componentData.GroupIndex == groupIndex && EntityManager.GetComponentData<WarThreat>(entity).State == ThreatFlightState.Ingress)
					{
						num++;
					}
				}
			}
			return num;
		}

		private int CountUnreleasedSpawns()
		{
			int num = 0;
			for (int i = _releasedGroups; i < _groupTemplates.Count; i++)
			{
				num += _groupTemplates[i].Count;
			}
			return num;
		}

		private void TryEndWave()
		{
			if (_activeWave <= 0 || string.IsNullOrEmpty(_activePackage) || _releasedGroups < _plannedGroups || _pending.Count > 0)
			{
				return;
			}
			bool flag = false;
			if (!_threats.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _threats.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity))
					{
						WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
						if (componentData.WaveNumber == _activeWave && componentData.State != ThreatFlightState.Destroyed && componentData.State != ThreatFlightState.Escaped)
						{
							flag = true;
							break;
						}
					}
				}
			}
			if (!flag)
			{
				if (!_state.IsEmptyIgnoreFilter)
				{
					Entity singletonEntity = _state.GetSingletonEntity();
					WarState componentData2 = EntityManager.GetComponentData<WarState>(singletonEntity);
					componentData2.ActiveAttack = 0;
					EntityManager.SetComponentData(singletonEntity, componentData2);
				}
				WarEventBus.Publish(EntityManager, new WarEvent
				{
					Type = WarEventType.WaveEnded,
					SubjectId = _activeWave,
					RelatedId = 0,
					Position = float3.zero,
					Value = 0f,
					Wave = _activeWave
				});
				WarLog.Info("ATTACK WAVE ENDED v0.1.1.10: wave=" + _activeWave + " package='" + _activePackage + "' groups=" + _plannedGroups + " has no remaining wave threats.");
				_activePackage = string.Empty;
				ActivePackageId = string.Empty;
				_activeWave = 0;
				_activeWaveHasHypersonics = false;
				_plannedGroups = 0;
				_releasedGroups = 0;
				_plannedSpawnTotal = 0;
				_pending.Clear();
				_groupTemplates.Clear();
				_groupPlannedCounts.Clear();
				PendingSpawnCount = 0;
				ActiveGroupIndex = 0;
				PlannedGroupCount = 0;
				ThaadHypersonicReserveActive = false;
				ActivePackageDisplay = "None";
			}
		}

		private void UpdateThaadHypersonicReserve()
		{
			if (!_activeWaveHasHypersonics || _activeWave <= 0)
			{
				ThaadHypersonicReserveActive = false;
				return;
			}
			bool flag = false;
			for (int i = 0; i < _pending.Count; i++)
			{
				if (flag)
				{
					break;
				}
				if (ThreatRegistry.TryGet(_pending[i].ProfileId, out var profile) && profile != null && profile.Class == ThreatClass.Hypersonic)
				{
					flag = true;
				}
			}
			for (int j = _releasedGroups; j < _groupTemplates.Count; j++)
			{
				if (flag)
				{
					break;
				}
				List<PendingSpawn> list = _groupTemplates[j];
				for (int k = 0; k < list.Count; k++)
				{
					if (ThreatRegistry.TryGet(list[k].ProfileId, out var profile2) && profile2 != null && profile2.Class == ThreatClass.Hypersonic)
					{
						flag = true;
						break;
					}
				}
			}
			bool flag2 = false;
			if (!_threats.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _threats.ToEntityArray(Allocator.Temp);
				for (int l = 0; l < nativeArray.Length; l++)
				{
					Entity entity = nativeArray[l];
					if (EntityManager.Exists(entity))
					{
						WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
						if (componentData.WaveNumber == _activeWave && componentData.Class == ThreatClass.Hypersonic && componentData.State == ThreatFlightState.Ingress)
						{
							flag2 = true;
							break;
						}
					}
				}
			}
			bool flag3 = flag | flag2;
			if (ThaadHypersonicReserveActive != flag3)
			{
				WarLog.Info("THAAD WAVE RESERVE v0.1.1.10: wave=" + _activeWave + " state=" + (flag3 ? "ACTIVE" : "RELEASED") + " pendingOrWithheldHypersonic=" + flag + " liveHypersonic=" + flag2 + ".");
			}
			ThaadHypersonicReserveActive = flag3;
		}

		[Preserve]
		public AttackWaveSystem()
		{
		}
	}
}
