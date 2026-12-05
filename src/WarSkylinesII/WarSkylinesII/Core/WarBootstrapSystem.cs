using System.Runtime.CompilerServices;
using Game.Simulation;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.API;
using WarSkylinesII.Combat;
using WarSkylinesII.Conflict;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Core
{
	[CompilerGenerated]
	public sealed class WarBootstrapSystem : SystemBase
	{
		private EntityQuery _stateQuery;

		private CitySystem _citySystem;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_stateQuery = GetEntityQuery(ComponentType.ReadOnly<WarState>());
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			ThreatRegistry.ResetToBuiltIns();
			DefenseRegistry.ResetToBuiltIns();
			WeaponRegistry.ResetToBuiltIns();
			DefenseAmmoAdapterRegistry.ResetToBuiltIns();
			AttackPackageRegistry.ResetToBuiltIns();
			WarSkylinesExtensionApi.ReapplyExtensions();
		}

		[Preserve]
		protected override void OnUpdate()
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (!(entity == Entity.Null) && EntityManager.Exists(entity))
			{
				if (!_stateQuery.IsEmptyIgnoreFilter)
				{
					Entity singletonEntity = _stateQuery.GetSingletonEntity();
					DefenseLogisticsService.Initialize(singletonEntity);
					WarEconomyService.Initialize(singletonEntity);
					Enabled = false;
					return;
				}
				Entity entity2 = EntityManager.CreateEntity();
				EntityManager.AddComponent<WarState>(entity2);
				EntityManager.AddComponent<WarRuntimeFlags>(entity2);
				EntityManager.AddComponent<WarLogisticsState>(entity2);
				EntityManager.AddComponent<WarEconomyState>(entity2);
				EntityManager.AddComponent<WarDirectorControl>(entity2);
				EntityManager.SetName(entity2, "War Skylines II State");
				EntityManager.SetComponentData(entity2, new WarState
				{
					SchemaVersion = 5,
					Phase = ConflictPhase.Tension,
					Intensity = 0f,
					WaveNumber = 0,
					WarElapsedSeconds = 0.0,
					MilitaryFunds = 50000L,
					TotalManpower = 220,
					AssignedManpower = 0,
					DefenseRating = 0,
					ActiveAttack = 0
				});
				EntityManager.SetComponentData(entity2, new WarRuntimeFlags
				{
					Initialized = 1,
					RegistriesReady = 1,
					SaveRestorePending = 1
				});
				EntityManager.SetComponentData(entity2, new WarLogisticsState
				{
					AutoResupplyEnabled = 1,
					ActiveResupplies = 0,
					CompletedResupplies = 0,
					CompletedPurchases = 0,
					FailedPurchases = 0,
					LastWaveReward = 0L
				});
				EntityManager.SetComponentData(entity2, new WarEconomyState
				{
					Mode = WarEconomyMode.Integrated,
					MilitaryTaxAllocationPercent = 10f,
					CityTreasuryBridgeReady = 0,
					TaxTelemetryReady = 0,
					MonthBaselineReady = 0,
					HourBaselineReady = 0,
					LastObservedCityTreasury = 0L,
					LastObservedTaxRevenue = 0L,
					CurrentMonthlyMilitaryTaxAllocation = 0L,
					LastMilitaryTaxTransfer = 0L,
					TotalMilitaryTaxAllocated = 0L,
					NationalDefenseSupportLastAward = 0L,
					LastObservedMonthKey = 0,
					LastObservedMilitaryTaxHourKey = 0L,
					MilitaryTaxHourlyRemainder = 0.0,
					SampleAccumulatorSeconds = 0f,
					NativeUpkeepBridgeReady = 0,
					NativeMilitaryUpkeepMonthly = 0,
					NativeSettlementSlices = 0,
					NativeDebitPending = 0L
				});
				DefenseLogisticsService.Initialize(entity2);
				WarEconomyService.Initialize(entity2);
				EntityManager.SetComponentData(entity2, new WarDirectorControl
				{
					Enabled = 0,
					Anchor = float3.zero,
					Direction = new float3(0f, 0f, 1f),
					NextAttackSeconds = 0f,
					NextAttackHourKey = 0L,
					LastObservedHourKey = 0L,
					AutomaticWavesQueued = 0
				});
				WarLog.Info("FOUNDATION READY v0.0.28.2: loaded-city boundary passed; standalone registries and transient war state initialized.");
				Enabled = false;
			}
		}

		[Preserve]
		public WarBootstrapSystem()
		{
		}
	}
}
