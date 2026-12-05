using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Game;
using Game.City;
using Game.Economy;
using Game.Prefabs;
using Game.Simulation;
using GroundInvasion;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Economy
{
	[CompilerGenerated]
	public sealed class WarEconomySystem : GameSystemBase
	{
		[StructLayout(LayoutKind.Sequential, Size = 1)]
		protected internal struct WarMilitaryUpkeepServiceTag : IComponentData, IQueryTypeParameter
		{
		}

		[StructLayout(LayoutKind.Sequential, Size = 1)]
		protected internal struct WarMilitaryUpkeepPrefabTag : IComponentData, IQueryTypeParameter
		{
		}

		[StructLayout(LayoutKind.Sequential, Size = 1)]
		protected internal struct WarMilitaryUpkeepInstanceTag : IComponentData, IQueryTypeParameter
		{
		}

		internal static class EconomySettlementNativeDriver
		{
			private sealed class Session
			{
				internal Entity City;

				internal EconomySettlementRestoreGate Restore = new EconomySettlementRestoreGate();
			}

			private static readonly ConditionalWeakTable<WarEconomySystem, Session> Sessions = new ConditionalWeakTable<WarEconomySystem, Session>();

			private static Session Get(WarEconomySystem self)
			{
				if (!Sessions.TryGetValue(self, out var value))
				{
					value = new Session();
					Sessions.Add(self, value);
				}
				return value;
			}

			public static bool BeforeUpdate(WarEconomySystem self)
			{
				EntityManager entityManager = self.EntityManager;
				Entity entity = ((self._citySystem == null) ? Entity.Null : self._citySystem.City);
				Session session = Get(self);
				if (session.City != Entity.Null && session.City != entity)
				{
					Checkpoint(self, session, synchronizeFunds: false);
					self.DestroyNativeUpkeepBridge();
					session.City = Entity.Null;
					session.Restore = new EconomySettlementRestoreGate();
				}
				if (entity == Entity.Null || !entityManager.Exists(entity) || !entityManager.HasComponent<PlayerMoney>(entity))
				{
					return true;
				}
				if (self._stateQuery.IsEmptyIgnoreFilter)
				{
					return true;
				}
				if (!WarDebugUISystem.EconomySettlementPreferencesBridge.Ready(self.World.GetExistingSystemManaged<WarDebugUISystem>(), entity))
				{
					return false;
				}
				if (!session.Restore.Restored)
				{
					EconomySettlementSnapshot snapshot = default;
					if (entityManager.HasComponent<WarEconomySettlementSave>(entity))
					{
						WarEconomySettlementSave componentData = entityManager.GetComponentData<WarEconomySettlementSave>(entity);
						snapshot.Pending = componentData.Pending;
						snapshot.Applications = componentData.Applications;
					}
					if (session.Restore.TryRestore(snapshot, out var pending, out var applications))
					{
						self._pendingNativeDebit = pending;
						self._nativeApplicationsSinceSettlement = applications;
						session.City = entity;
						Entity singletonEntity = self._stateQuery.GetSingletonEntity();
						WarEconomyState componentData2 = entityManager.GetComponentData<WarEconomyState>(singletonEntity);
						componentData2.NativeDebitPending = pending;
						entityManager.SetComponentData(singletonEntity, componentData2);
					}
				}
				return true;
			}

			public static void AfterUpdate(WarEconomySystem self)
			{
				Session session = Get(self);
				Entity entity = ((self._citySystem == null) ? Entity.Null : self._citySystem.City);
				if (session.Restore.Restored && session.City == entity)
				{
					Checkpoint(self, session, synchronizeFunds: true);
				}
			}

			public static void BeforeDestroy(WarEconomySystem self)
			{
				if (Sessions.TryGetValue(self, out var value) && value.Restore.Restored)
				{
					Checkpoint(self, value, synchronizeFunds: false);
					value.City = Entity.Null;
					value.Restore = new EconomySettlementRestoreGate();
				}
			}

			private static void Checkpoint(WarEconomySystem self, Session session, bool synchronizeFunds)
			{
				EntityManager entityManager = self.EntityManager;
				if (session.City == Entity.Null || !entityManager.Exists(session.City))
				{
					return;
				}
				EconomySettlementSnapshot economySettlementSnapshot = new EconomySettlementSnapshot
				{
					Pending = self._pendingNativeDebit,
					Applications = self._nativeApplicationsSinceSettlement
				};
				if (!economySettlementSnapshot.Valid)
				{
					throw new InvalidOperationException("Invalid live military settlement checkpoint.");
				}
				if (synchronizeFunds)
				{
					if (self._stateQuery.IsEmptyIgnoreFilter || !entityManager.HasComponent<WarSavePreferences>(session.City))
					{
						throw new InvalidOperationException("Military settlement has no initialized city preference owner.");
					}
					WarState componentData = entityManager.GetComponentData<WarState>(self._stateQuery.GetSingletonEntity());
					WarSavePreferences componentData2 = entityManager.GetComponentData<WarSavePreferences>(session.City);
					if (componentData2.MilitaryFunds != componentData.MilitaryFunds)
					{
						componentData2.MilitaryFunds = componentData.MilitaryFunds;
						entityManager.SetComponentData(session.City, componentData2);
					}
				}
				WarEconomySettlementSave componentData3 = new WarEconomySettlementSave
				{
					Pending = economySettlementSnapshot.Pending,
					Applications = economySettlementSnapshot.Applications
				};
				if (entityManager.HasComponent<WarEconomySettlementSave>(session.City))
				{
					entityManager.SetComponentData(session.City, componentData3);
				}
				else
				{
					entityManager.AddComponentData(session.City, componentData3);
				}
			}
		}

		private const int NativeBudgetApplicationsPerDay = 1024;

		private const int NativeApplicationsPerMilitarySettlement = 16;

		private EntityQuery _stateQuery;

		private CityServiceBudgetSystem _budgetSystem;

		private CitySystem _citySystem;

		private TimeSystem _timeSystem;

		private Entity _upkeepService = Entity.Null;

		private Entity _upkeepPrefab = Entity.Null;

		private Entity _upkeepInstance = Entity.Null;

		private int _requestedMonthlyUpkeep = -1;

		private int _configuredRawMonthlyUpkeep = -1;

		private int _nativeApplicationsSinceSettlement;

		private long _pendingNativeDebit;

		private bool _bridgeLogged;

		private float _nextWaitingWarning;

		private long _lastRefreshHourKey = long.MinValue;

		private int _lastRefreshRevision;

		private static int s_refreshRevision = 1;

		public static void RequestRefresh()
		{
			Interlocked.Increment(ref s_refreshRevision);
		}

		public override int GetUpdateInterval(SystemUpdatePhase phase)
		{
			return 256;
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_stateQuery = GetEntityQuery(ComponentType.ReadWrite<WarState>(), ComponentType.ReadWrite<WarEconomyState>());
			_budgetSystem = World.GetOrCreateSystemManaged<CityServiceBudgetSystem>();
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			_timeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
			WarLog.Info("WAR ECONOMY READY v0.0.28.2: native upkeep creation is deferred until CitySystem exposes a loaded city with PlayerMoney.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (!EconomySettlementNativeDriver.BeforeUpdate(this))
			{
				return;
			}
			using (WarPerformanceProbe.Measure("EconomyRefresh", 3.0))
			{
				Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
				bool flag = entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<PlayerMoney>(entity);
				if (!flag)
				{
					DestroyNativeUpkeepBridge();
				}
				else
				{
					if (_stateQuery.IsEmptyIgnoreFilter)
					{
						return;
					}
					EnsureNativeUpkeepBridge();
					Entity singletonEntity = _stateQuery.GetSingletonEntity();
					WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
					WarEconomyState componentData2 = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
					componentData2.SampleAccumulatorSeconds = 0f;
					bool flag2 = TryGetEconomicClock(out var monthKey, out var hourKey);
					int lastRefreshRevision = s_refreshRevision;
					if (flag2)
					{
						_lastRefreshHourKey = hourKey;
					}
					_lastRefreshRevision = lastRefreshRevision;
					if (TryReadTaxes(out var taxes))
					{
						componentData2.LastObservedTaxRevenue = math.max(0, taxes);
						componentData2.TaxTelemetryReady = 1;
					}
					else
					{
						componentData2.TaxTelemetryReady = 0;
					}
					if (flag2 && (componentData2.MonthBaselineReady == 0 || componentData2.LastObservedMonthKey != monthKey))
					{
						componentData2.LastObservedMonthKey = monthKey;
						componentData2.MonthBaselineReady = 1;
					}
					float percent = math.clamp(componentData2.MilitaryTaxAllocationPercent, 0f, 100f);
					componentData2.CurrentMonthlyMilitaryTaxAllocation = CalculateAllocation(componentData2.LastObservedTaxRevenue, percent);
					int num = ((componentData2.Mode == WarEconomyMode.Integrated && componentData2.TaxTelemetryReady != 0) ? ClampToNativeMoney(componentData2.CurrentMonthlyMilitaryTaxAllocation) : 0);
					ConfigureNativeMonthlyUpkeep(num, entity, forceRecheck: false);
					componentData2.CityTreasuryBridgeReady = (flag ? ((byte)1) : ((byte)0));
					if (flag)
					{
						componentData2.LastObservedCityTreasury = EntityManager.GetComponentData<PlayerMoney>(entity).money;
					}
					int num2 = ReadNativeMilitaryUpkeep();
					if (num2 != num)
					{
						ConfigureNativeMonthlyUpkeep(num, entity, forceRecheck: true);
					}
					componentData2.NativeMilitaryUpkeepMonthly = num2;
					componentData2.NativeUpkeepBridgeReady = ((num2 == num) ? ((byte)1) : ((byte)0));
					if (flag && num2 > 0)
					{
						long num3 = CalculateNativeAttributableDebit(num2);
						if (num3 > 0)
						{
							_pendingNativeDebit = SafeAdd(_pendingNativeDebit, num3);
						}
					}
					_nativeApplicationsSinceSettlement++;
					if (_nativeApplicationsSinceSettlement >= 16)
					{
						_nativeApplicationsSinceSettlement = 0;
						componentData2.NativeSettlementSlices++;
						componentData2.LastMilitaryTaxTransfer = 0L;
						if (_pendingNativeDebit > 0)
						{
							long num4 = _pendingNativeDebit;
							_pendingNativeDebit = 0L;
							componentData.MilitaryFunds = SafeAdd(componentData.MilitaryFunds, num4);
							componentData2.LastMilitaryTaxTransfer = num4;
							componentData2.TotalMilitaryTaxAllocated = SafeAdd(componentData2.TotalMilitaryTaxAllocated, num4);
							UiTelemetryRevision.MarkLauncher();
						}
					}
					componentData2.NativeDebitPending = _pendingNativeDebit;
					componentData2.LastObservedMilitaryTaxHourKey = hourKey;
					componentData2.HourBaselineReady = (flag2 ? ((byte)1) : ((byte)0));
					if ((!_bridgeLogged & flag) && componentData2.TaxTelemetryReady != 0 && componentData2.NativeUpkeepBridgeReady != 0)
					{
						_bridgeLogged = true;
						WarLog.Info("VANILLA MILITARY UPKEEP BRIDGE READY v0.0.28.1-hotfix: collected native Service Upkeep equals the live requested allocation; BudgetApplySystem remains the sole recurring PlayerMoney writer; WSII settlementSlices=64.");
					}
					if (componentData2.Mode == WarEconomyMode.Integrated && (componentData2.TaxTelemetryReady == 0 || !flag) && UnityEngine.Time.realtimeSinceStartup >= _nextWaitingWarning)
					{
						_nextWaitingWarning = UnityEngine.Time.realtimeSinceStartup + 30f;
						WarLog.Warn("INTEGRATED NATIVE UPKEEP WAITING v0.0.28.1-hotfix: taxes=" + ((componentData2.TaxTelemetryReady != 0) ? "ready" : "unavailable") + " treasury=" + (flag ? "ready" : "unavailable") + ".");
					}
					EntityManager.SetComponentData(singletonEntity, componentData);
					EntityManager.SetComponentData(singletonEntity, componentData2);
					EconomySettlementNativeDriver.AfterUpdate(this);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			DestroyNativeUpkeepBridge();
			base.OnDestroy();
		}

		private void DestroyNativeUpkeepBridge()
		{
			EconomySettlementNativeDriver.BeforeDestroy(this);
			DestroyBridgeEntity(_upkeepInstance);
			DestroyBridgeEntity(_upkeepPrefab);
			DestroyBridgeEntity(_upkeepService);
			_upkeepInstance = Entity.Null;
			_upkeepPrefab = Entity.Null;
			_upkeepService = Entity.Null;
			_requestedMonthlyUpkeep = -1;
			_configuredRawMonthlyUpkeep = -1;
			_nativeApplicationsSinceSettlement = 0;
			_pendingNativeDebit = 0L;
			_bridgeLogged = false;
		}

		private void EnsureNativeUpkeepBridge()
		{
			if (!IsBridgeEntityValid(_upkeepService, typeof(WarMilitaryUpkeepServiceTag)) || !IsBridgeEntityValid(_upkeepPrefab, typeof(WarMilitaryUpkeepPrefabTag)) || !IsBridgeEntityValid(_upkeepInstance, typeof(WarMilitaryUpkeepInstanceTag)))
			{
				_upkeepService = EntityManager.CreateEntity(typeof(CollectedCityServiceBudgetData), typeof(WarMilitaryUpkeepServiceTag));
				EntityManager.AddBuffer<CollectedCityServiceUpkeepData>(_upkeepService);
				EntityManager.SetName(_upkeepService, "WSII Military Upkeep Service Ledger");
				_upkeepPrefab = EntityManager.CreateEntity(typeof(ServiceObjectData), typeof(WarMilitaryUpkeepPrefabTag));
				EntityManager.SetComponentData(_upkeepPrefab, new ServiceObjectData
				{
					m_Service = _upkeepService
				});
				EntityManager.AddBuffer<ServiceUpkeepData>(_upkeepPrefab).Add(CreateMoneyUpkeep(0));
				EntityManager.SetName(_upkeepPrefab, "WSII Military Upkeep Data");
				_upkeepInstance = EntityManager.CreateEntity(typeof(CityServiceUpkeep), typeof(PrefabRef), typeof(WarMilitaryUpkeepInstanceTag));
				EntityManager.SetComponentData(_upkeepInstance, new PrefabRef
				{
					m_Prefab = _upkeepPrefab
				});
				EntityManager.SetName(_upkeepInstance, "WSII Military Upkeep");
				_requestedMonthlyUpkeep = 0;
				_configuredRawMonthlyUpkeep = 0;
			}
		}

		private bool IsBridgeEntityValid(Entity entity, Type markerType)
		{
			if (entity != Entity.Null && EntityManager.Exists(entity))
			{
				return EntityManager.HasComponent(entity, ComponentType.ReadOnly(markerType));
			}
			return false;
		}

		private void DestroyBridgeEntity(Entity entity)
		{
			if (entity != Entity.Null && EntityManager.Exists(entity))
			{
				EntityManager.DestroyEntity(entity);
			}
		}

		private void ConfigureNativeMonthlyUpkeep(int requestedAmount, Entity city, bool forceRecheck)
		{
			requestedAmount = math.max(0, requestedAmount);
			if (!forceRecheck && _requestedMonthlyUpkeep == requestedAmount)
			{
				return;
			}
			int num = ResolveRawUpkeepForNativeCost(requestedAmount, city);
			_requestedMonthlyUpkeep = requestedAmount;
			if (_configuredRawMonthlyUpkeep != num && !(_upkeepPrefab == Entity.Null) && EntityManager.Exists(_upkeepPrefab))
			{
				DynamicBuffer<ServiceUpkeepData> buffer = EntityManager.GetBuffer<ServiceUpkeepData>(_upkeepPrefab);
				if (buffer.Length == 0)
				{
					buffer.Add(CreateMoneyUpkeep(num));
				}
				else
				{
					buffer[0] = CreateMoneyUpkeep(num);
				}
				_configuredRawMonthlyUpkeep = num;
			}
		}

		private int ResolveRawUpkeepForNativeCost(int targetCost, Entity city)
		{
			if (targetCost <= 0)
			{
				return 0;
			}
			if (city == Entity.Null || !EntityManager.Exists(city) || !EntityManager.HasBuffer<CityModifier>(city))
			{
				return targetCost;
			}
			DynamicBuffer<CityModifier> buffer = EntityManager.GetBuffer<CityModifier>(city, isReadOnly: true);
			int num = 0;
			int num2 = math.max(1, targetCost);
			while (EvaluateNativeUpkeepCost(num2, buffer) < targetCost && num2 < int.MaxValue)
			{
				num2 = ((num2 > 1073741823) ? int.MaxValue : (num2 * 2));
			}
			while (num < num2)
			{
				int num3 = num + (int)(((long)num2 - (long)num) / 2);
				if (EvaluateNativeUpkeepCost(num3, buffer) < targetCost)
				{
					num = num3 + 1;
				}
				else
				{
					num2 = num3;
				}
			}
			int num4 = EvaluateNativeUpkeepCost(num, buffer);
			if (num4 == targetCost || num == 0)
			{
				return num;
			}
			int num5 = num - 1;
			int num6 = EvaluateNativeUpkeepCost(num5, buffer);
			if (targetCost - num6 > num4 - targetCost)
			{
				return num;
			}
			return num5;
		}

		private static int EvaluateNativeUpkeepCost(int rawAmount, DynamicBuffer<CityModifier> modifiers)
		{
			float value = math.max(0, rawAmount);
			CityUtils.ApplyModifier(ref value, modifiers, CityModifierType.CityServiceBuildingBaseUpkeepCost);
			if (value <= 0f)
			{
				return 0;
			}
			if (value >= 2.1474836E+09f)
			{
				return int.MaxValue;
			}
			return math.max(0, Mathf.RoundToInt(value));
		}

		private static ServiceUpkeepData CreateMoneyUpkeep(int amount)
		{
			return new ServiceUpkeepData
			{
				m_Upkeep = new ResourceStack
				{
					m_Resource = Resource.Money,
					m_Amount = math.max(0, amount)
				},
				m_ScaleWithUsage = false
			};
		}

		private int ReadNativeMilitaryUpkeep()
		{
			if (_upkeepService == Entity.Null || !EntityManager.Exists(_upkeepService) || !EntityManager.HasBuffer<CollectedCityServiceUpkeepData>(_upkeepService))
			{
				return 0;
			}
			DynamicBuffer<CollectedCityServiceUpkeepData> buffer = EntityManager.GetBuffer<CollectedCityServiceUpkeepData>(_upkeepService, isReadOnly: true);
			for (int i = 0; i < buffer.Length; i++)
			{
				CollectedCityServiceUpkeepData collectedCityServiceUpkeepData = buffer[i];
				if (collectedCityServiceUpkeepData.m_Resource == Resource.Money)
				{
					return math.max(0, collectedCityServiceUpkeepData.m_Cost);
				}
			}
			return 0;
		}

		private long CalculateNativeAttributableDebit(int nativeMonthly)
		{
			if (_budgetSystem == null || nativeMonthly <= 0)
			{
				return 0L;
			}
			try
			{
				int totalIncome = _budgetSystem.GetTotalIncome();
				int totalExpenses = _budgetSystem.GetTotalExpenses();
				long num = (long)totalExpenses - (long)nativeMonthly;
				long num2 = totalIncome - num;
				long num3 = (long)totalIncome - (long)totalExpenses;
				long num4 = num2 / 1024;
				long num5 = num3 / 1024;
				return math.max(0L, num4 - num5);
			}
			catch (Exception ex)
			{
				if (UnityEngine.Time.realtimeSinceStartup >= _nextWaitingWarning)
				{
					_nextWaitingWarning = UnityEngine.Time.realtimeSinceStartup + 30f;
					WarLog.Warn("NATIVE MILITARY UPKEEP ATTRIBUTION FAILED v0.0.28.1-hotfix: " + ex.GetType().Name + ": " + ex.Message);
				}
				return 0L;
			}
		}

		private bool TryReadTaxes(out int taxes)
		{
			taxes = 0;
			if (_budgetSystem == null)
			{
				return false;
			}
			try
			{
				NativeArray<int> incomeArray = _budgetSystem.GetIncomeArray(out var deps);
				deps.Complete();
				long num = (long)CityServiceBudgetSystem.GetIncome(IncomeSource.TaxCommercial, incomeArray) + (long)CityServiceBudgetSystem.GetIncome(IncomeSource.TaxIndustrial, incomeArray) + CityServiceBudgetSystem.GetIncome(IncomeSource.TaxResidential, incomeArray) + CityServiceBudgetSystem.GetIncome(IncomeSource.TaxOffice, incomeArray);
				taxes = (int)((num > 0) ? ((num >= int.MaxValue) ? int.MaxValue : num) : 0);
				return true;
			}
			catch (Exception ex)
			{
				if (UnityEngine.Time.realtimeSinceStartup >= _nextWaitingWarning)
				{
					_nextWaitingWarning = UnityEngine.Time.realtimeSinceStartup + 30f;
					WarLog.Warn("DIRECT TAX READ FAILED v0.0.28.1-hotfix: " + ex.GetType().Name + ": " + ex.Message);
				}
				return false;
			}
		}

		private bool TryGetEconomicClock(out int monthKey, out long hourKey)
		{
			monthKey = 0;
			hourKey = 0L;
			if (_timeSystem == null)
			{
				return false;
			}
			try
			{
				DateTime currentDateTime = _timeSystem.GetCurrentDateTime();
				monthKey = currentDateTime.Year * 100 + currentDateTime.Month;
				hourKey = currentDateTime.Ticks / 36000000000L;
				return monthKey > 0;
			}
			catch
			{
				return false;
			}
		}

		private static int ClampToNativeMoney(long value)
		{
			if (value <= 0)
			{
				return 0;
			}
			if (value < int.MaxValue)
			{
				return (int)value;
			}
			return int.MaxValue;
		}

		private static long CalculateAllocation(long taxes, float percent)
		{
			if (taxes <= 0 || percent <= 0f)
			{
				return 0L;
			}
			double num = (double)taxes * (double)percent / 100.0;
			if (num >= 9.223372036854776E+18)
			{
				return long.MaxValue;
			}
			return (long)Math.Floor(num);
		}

		private static long SafeAdd(long a, long b)
		{
			if (b > 0 && a > long.MaxValue - b)
			{
				return long.MaxValue;
			}
			if (b < 0 && a < long.MinValue - b)
			{
				return long.MinValue;
			}
			return a + b;
		}

		[Preserve]
		public WarEconomySystem()
		{
		}
	}
}
