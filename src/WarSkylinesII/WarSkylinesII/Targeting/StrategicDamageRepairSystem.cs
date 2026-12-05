using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Defense;

namespace WarSkylinesII.Targeting
{
	[CompilerGenerated]
	public sealed class StrategicDamageRepairSystem : SystemBase
	{
		private EntityQuery _damaged;

		private EntityQuery _liveBuildings;

		private TimeSystem _timeSystem;

		private long _lastHourKey = long.MinValue;

		private int _lastDamageRevision = -1;

		private int _lastPruneRequestRevision;

		private static int s_pruneRequestRevision = 1;

		public static int DamagedAssets { get; private set; }

		public static int CriticalAssets { get; private set; }

		public static int DestroyedAssets { get; private set; }

		public static int AssetsUnderRepair { get; private set; }

		public static long RepairTicksCompleted { get; private set; }

		public static int OfflinePowerAssets { get; private set; }

		public static int OfflineWaterAssets { get; private set; }

		public static int OfflineMedicalAssets { get; private set; }

		public static int OfflineEmergencyServiceAssets { get; private set; }

		public static int OfflineTransportAssets { get; private set; }

		public static int OfflineRadarAssets { get; private set; }

		public static int OfflineAirDefenseAssets { get; private set; }

		public static int CityDisruptionScore { get; private set; }

		public static void RequestDestroyedRecordPrune()
		{
			Interlocked.Increment(ref s_pruneRequestRevision);
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_damaged = GetEntityQuery(ComponentType.ReadWrite<WarStrategicDamage>());
			_liveBuildings = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<Building>(),
					ComponentType.ReadOnly<Transform>()
				},
				None = new ComponentType[4]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Destroyed>(),
					ComponentType.ReadOnly<Unspawned>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_timeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
			_lastPruneRequestRevision = s_pruneRequestRevision;
			WarLog.Info("STRATEGIC DAMAGE & REPAIR READY v0.0.27.1: repair/count telemetry is damage-driven; expensive destroyed-building replacement scans run only when explicitly requested by the Defense UI.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("StrategicDamageRepair"))
			{
				bool flag = false;
				int revision = StrategicDamageService.Revision;
				if (revision != _lastDamageRevision)
				{
					_lastDamageRevision = revision;
					flag = true;
				}
				int num = s_pruneRequestRevision;
				if (num != _lastPruneRequestRevision)
				{
					_lastPruneRequestRevision = num;
					if (PruneResolvedDestroyedRecords(scanReplacements: true))
					{
						StrategicDamageService.MarkChanged();
						_lastDamageRevision = StrategicDamageService.Revision;
						flag = true;
					}
				}
				if (_damaged.IsEmptyIgnoreFilter)
				{
					if (flag || DamagedAssets != 0 || CriticalAssets != 0 || DestroyedAssets != 0 || AssetsUnderRepair != 0)
					{
						UpdateCounts();
					}
					return;
				}
				if (!TryGetHourKey(out var key))
				{
					if (flag)
					{
						UpdateCounts();
					}
					return;
				}
				if (_lastHourKey == long.MinValue)
				{
					_lastHourKey = key;
					if (flag)
					{
						UpdateCounts();
					}
					return;
				}
				if (key == _lastHourKey)
				{
					if (flag)
					{
						UpdateCounts();
					}
					return;
				}
				long num2 = key - _lastHourKey;
				if (num2 < 0 || num2 > 72)
				{
					num2 = 1L;
				}
				_lastHourKey = key;
				bool flag2 = false;
				using (NativeArray<Entity> nativeArray = _damaged.ToEntityArray(Allocator.Temp))
				{
					for (int i = 0; i < nativeArray.Length; i++)
					{
						Entity entity = nativeArray[i];
						if (entity == Entity.Null || !EntityManager.Exists(entity))
						{
							continue;
						}
						WarStrategicDamage componentData = EntityManager.GetComponentData<WarStrategicDamage>(entity);
						WarStrategicDamage warStrategicDamage = componentData;
						if (EntityManager.HasComponent<Building>(entity) && EntityManager.HasComponent<Destroyed>(entity))
						{
							if (componentData.State != StrategicDamageState.Destroyed || componentData.Integrity > 0f)
							{
								componentData.State = StrategicDamageState.Destroyed;
								componentData.Integrity = 0f;
								componentData.RepairDelayHours = 0;
								StrategicDamageService.LastRepairSummary = componentData.Name.ToString() + " requires reconstruction";
								WarLog.Info("STRATEGIC NATIVE DESTROYED SYNC v0.0.27.1: target='" + componentData.Name.ToString() + "' is a vanilla burned-down building; automatic repair disabled.");
							}
							componentData.LastProcessedHourKey = key;
							EntityManager.SetComponentData(entity, componentData);
							if (componentData.State != warStrategicDamage.State || math.abs(componentData.Integrity - warStrategicDamage.Integrity) > 0.001f)
							{
								flag2 = true;
							}
							continue;
						}
						if (componentData.Integrity >= 100f)
						{
							componentData.Integrity = 100f;
							componentData.State = StrategicDamageState.Operational;
							EntityManager.SetComponentData(entity, componentData);
							if (componentData.State != warStrategicDamage.State || math.abs(componentData.Integrity - warStrategicDamage.Integrity) > 0.001f)
							{
								flag2 = true;
							}
							continue;
						}
						int num3 = (int)Math.Min(24L, num2);
						if (componentData.RepairDelayHours > 0)
						{
							int num4 = math.min(componentData.RepairDelayHours, num3);
							componentData.RepairDelayHours -= num4;
							num3 -= num4;
						}
						if (num3 > 0)
						{
							StrategicDamageState state = componentData.State;
							float integrity = componentData.Integrity;
							float num5 = StrategicDamageService.RepairPerHour(componentData.State);
							componentData.Integrity = math.min(100f, componentData.Integrity + num5 * (float)num3);
							componentData.State = StrategicDamageService.StateFromIntegrity(componentData.Integrity);
							RepairTicksCompleted += num3;
							StrategicDamageService.LastRepairSummary = componentData.Name.ToString() + " " + integrity.ToString("0") + "% -> " + componentData.Integrity.ToString("0") + "%";
							if (state != componentData.State || componentData.Integrity >= 100f)
							{
								WarLog.Info("STRATEGIC REPAIR v0.0.27.1: target='" + componentData.Name.ToString() + "' integrity=" + integrity.ToString("0.0") + "->" + componentData.Integrity.ToString("0.0") + " state=" + state.ToString() + "->" + componentData.State.ToString() + ".");
							}
						}
						componentData.LastProcessedHourKey = key;
						EntityManager.SetComponentData(entity, componentData);
						if (componentData.State != warStrategicDamage.State || (warStrategicDamage.Integrity < 100f && componentData.Integrity >= 100f))
						{
							flag2 = true;
						}
					}
				}
				if (PruneResolvedDestroyedRecords(scanReplacements: false))
				{
					flag2 = true;
				}
				if (flag2)
				{
					StrategicDamageService.MarkChanged();
					_lastDamageRevision = StrategicDamageService.Revision;
				}
				if (flag | flag2)
				{
					UpdateCounts();
				}
			}
		}

		private bool PruneResolvedDestroyedRecords(bool scanReplacements)
		{
			if (_damaged.IsEmptyIgnoreFilter)
			{
				return false;
			}
			List<Entity> list = new List<Entity>();
			NativeArray<Entity> nativeArray = default;
			NativeArray<Transform> nativeArray2 = default;
			try
			{
				if (scanReplacements && !_liveBuildings.IsEmptyIgnoreFilter)
				{
					nativeArray = _liveBuildings.ToEntityArray(Allocator.Temp);
					nativeArray2 = _liveBuildings.ToComponentDataArray<Transform>(Allocator.Temp);
				}
				using NativeArray<Entity> nativeArray3 = _damaged.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray3.Length; i++)
				{
					Entity entity = nativeArray3[i];
					if (entity == Entity.Null || !EntityManager.Exists(entity) || EntityManager.GetComponentData<WarStrategicDamage>(entity).State != StrategicDamageState.Destroyed || EntityManager.HasComponent<WarDefenseIdentity>(entity))
					{
						continue;
					}
					if (EntityManager.HasComponent<Deleted>(entity) || EntityManager.HasComponent<Unspawned>(entity))
					{
						list.Add(entity);
					}
					else if (!EntityManager.HasComponent<Building>(entity))
					{
						list.Add(entity);
					}
					else if (!EntityManager.HasComponent<Destroyed>(entity))
					{
						list.Add(entity);
					}
					else
					{
						if (!scanReplacements || !EntityManager.HasComponent<Transform>(entity) || !nativeArray.IsCreated)
						{
							continue;
						}
						float3 position = EntityManager.GetComponentData<Transform>(entity).m_Position;
						int num = math.min(nativeArray.Length, nativeArray2.Length);
						for (int j = 0; j < num; j++)
						{
							if (!(nativeArray[j] == entity))
							{
								float3 position2 = nativeArray2[j].m_Position;
								float num2 = position2.x - position.x;
								float num3 = position2.z - position.z;
								if (num2 * num2 + num3 * num3 <= 4f && math.abs(position2.y - position.y) <= 24f)
								{
									list.Add(entity);
									break;
								}
							}
						}
					}
				}
			}
			finally
			{
				if (nativeArray.IsCreated)
				{
					nativeArray.Dispose();
				}
				if (nativeArray2.IsCreated)
				{
					nativeArray2.Dispose();
				}
			}
			bool result = false;
			for (int k = 0; k < list.Count; k++)
			{
				Entity entity2 = list[k];
				if (EntityManager.Exists(entity2) && EntityManager.HasComponent<WarStrategicDamage>(entity2))
				{
					string text = EntityManager.GetComponentData<WarStrategicDamage>(entity2).Name.ToString();
					EntityManager.RemoveComponent<WarStrategicDamage>(entity2);
					StrategicTargetingSystem.InvalidateTarget(entity2);
					result = true;
					WarLog.Info("STRATEGIC DESTROYED RECORD CLEARED v0.0.27.1: target='" + text + "' bulldozed/rebuilt/replaced; removed from Needs Attention.");
				}
			}
			return result;
		}

		private bool TryGetHourKey(out long key)
		{
			key = 0L;
			if (_timeSystem == null)
			{
				return false;
			}
			try
			{
				key = _timeSystem.GetCurrentDateTime().Ticks / 36000000000L;
				return true;
			}
			catch
			{
				return false;
			}
		}

		private void UpdateCounts()
		{
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			int num7 = 0;
			int num8 = 0;
			int num9 = 0;
			int num10 = 0;
			int num11 = 0;
			int num12 = 0;
			if (!_damaged.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _damaged.ToEntityArray(Allocator.Temp);
				using NativeArray<WarStrategicDamage> nativeArray2 = _damaged.ToComponentDataArray<WarStrategicDamage>(Allocator.Temp);
				int num13 = math.min(nativeArray.Length, nativeArray2.Length);
				for (int i = 0; i < num13; i++)
				{
					Entity entity = nativeArray[i];
					if (entity == Entity.Null || !EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity) || EntityManager.HasComponent<Unspawned>(entity) || (nativeArray2[i].State == StrategicDamageState.Destroyed && EntityManager.HasComponent<Building>(entity) && !EntityManager.HasComponent<Destroyed>(entity)))
					{
						continue;
					}
					switch (nativeArray2[i].State)
					{
					case StrategicDamageState.Damaged:
						num++;
						break;
					case StrategicDamageState.Critical:
						num2++;
						break;
					case StrategicDamageState.Destroyed:
						num3++;
						break;
					}
					bool flag = nativeArray[i] != Entity.Null && EntityManager.Exists(nativeArray[i]) && EntityManager.HasComponent<Building>(nativeArray[i]) && EntityManager.HasComponent<Destroyed>(nativeArray[i]);
					if (nativeArray2[i].Integrity < 100f && !flag)
					{
						num4++;
					}
					if (nativeArray2[i].State == StrategicDamageState.Critical || nativeArray2[i].State == StrategicDamageState.Destroyed)
					{
						int num14 = ((nativeArray2[i].State != StrategicDamageState.Destroyed) ? 1 : 2);
						switch (nativeArray2[i].Category)
						{
						case StrategicAssetCategory.Power:
							num5++;
							num12 += 18 * num14;
							break;
						case StrategicAssetCategory.Water:
							num6++;
							num12 += 16 * num14;
							break;
						case StrategicAssetCategory.Medical:
							num7++;
							num12 += 14 * num14;
							break;
						case StrategicAssetCategory.FireService:
						case StrategicAssetCategory.Police:
							num8++;
							num12 += 12 * num14;
							break;
						case StrategicAssetCategory.Transport:
							num9++;
							num12 += 10 * num14;
							break;
						case StrategicAssetCategory.Radar:
							num10++;
							num12 += 8 * num14;
							break;
						case StrategicAssetCategory.AirDefense:
							num11++;
							num12 += 6 * num14;
							break;
						default:
							num12 += 5 * num14;
							break;
						}
					}
				}
			}
			DamagedAssets = num;
			CriticalAssets = num2;
			DestroyedAssets = num3;
			AssetsUnderRepair = num4;
			OfflinePowerAssets = num5;
			OfflineWaterAssets = num6;
			OfflineMedicalAssets = num7;
			OfflineEmergencyServiceAssets = num8;
			OfflineTransportAssets = num9;
			OfflineRadarAssets = num10;
			OfflineAirDefenseAssets = num11;
			CityDisruptionScore = math.clamp(num12, 0, 100);
		}

		[Preserve]
		public StrategicDamageRepairSystem()
		{
		}
	}
}
