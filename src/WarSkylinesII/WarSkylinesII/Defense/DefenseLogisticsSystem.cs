using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Conflict;
using WarSkylinesII.Core;
using WarSkylinesII.Economy;
using WarSkylinesII.Stats;
using WarSkylinesII.UI;

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class DefenseLogisticsSystem : SystemBase
	{
		private EntityQuery _defenses;

		private float _nextFundsWarning;

		private float _accumulatedSeconds;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_defenses = GetEntityQuery(ComponentType.ReadOnly<WarDefenseIdentity>(), ComponentType.ReadWrite<WarDefenseLogistics>());
			WarLog.Info("DEFENSE LOGISTICS READY v0.1.1.1: immediate independent resupply retries; purchase/crew allocation + registry-driven timed resupply + optional auto-resupply enabled.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("DefenseLogistics"))
			{
				if (_defenses.IsEmptyIgnoreFilter)
				{
					_accumulatedSeconds = 0f;
				}
				else
				{
					if (!DefenseLogisticsService.TryGetGlobal(EntityManager, out var state, out var logistics))
					{
						return;
					}
					float num = World.Time.DeltaTime;
					if (num <= 0f)
					{
						return;
					}
					_accumulatedSeconds += math.min(num, 0.25f);
					if (_accumulatedSeconds < 0.25f)
					{
						return;
					}
					float num2 = math.min(_accumulatedSeconds, 1f);
					_accumulatedSeconds = 0f;
					int num3 = 0;
					bool flag = false;
					using (NativeArray<Entity> nativeArray = _defenses.ToEntityArray(Allocator.Temp))
					{
						for (int i = 0; i < nativeArray.Length; i++)
						{
							Entity entity = nativeArray[i];
							if (!EntityManager.Exists(entity))
							{
								continue;
							}
							WarDefenseIdentity componentData = EntityManager.GetComponentData<WarDefenseIdentity>(entity);
							WarDefenseLogistics componentData2 = EntityManager.GetComponentData<WarDefenseLogistics>(entity);
							string text = componentData.ProfileId.ToString();
							if (!DefenseRegistry.TryGet(text, out var profile) || profile == null || !DefenseAmmoAdapterRegistry.TryGet(text, out var adapter) || adapter == null)
							{
								bool flag2 = false;
								if (componentData2.Status == DefenseLogisticsStatus.Resupplying)
								{
									componentData2.Status = DefenseLogisticsStatus.Operational;
									flag2 = true;
								}
								if (componentData2.ManualResupplyRequested != 0)
								{
									componentData2.ManualResupplyRequested = 0;
									flag2 = true;
								}
								if (flag2)
								{
									EntityManager.SetComponentData(entity, componentData2);
								}
								continue;
							}
							if (componentData2.Status == DefenseLogisticsStatus.Resupplying)
							{
								num3++;
								componentData2.ResupplyRemainingSeconds = math.max(0f, componentData2.ResupplyRemainingSeconds - num2 * WarRuntimeSettings.CommandReloadRate);
								if (componentData2.ResupplyRemainingSeconds <= 0f)
								{
									bool flag3 = adapter.Refill(EntityManager, entity);
									componentData2.Status = ((!flag3) ? DefenseLogisticsStatus.Disabled : DefenseLogisticsStatus.Operational);
									componentData2.ResupplyRemainingSeconds = 0f;
									componentData2.ManualResupplyRequested = 0;
									if (flag3)
									{
										logistics.CompletedResupplies++;
										flag = true;
										UiTelemetryRevision.MarkDefense();
										WarLog.Info("DEFENSE RESUPPLY COMPLETE v0.1.1.1: profile='" + text + "' cost=" + WarRuntimeSettings.ApplyResupplyCost(componentData2.ResupplyCost) + ".");
									}
									else
									{
										WarLog.Warn("DEFENSE RESUPPLY FAILED: profile='" + text + "' adapter refill returned false.");
									}
								}
								EntityManager.SetComponentData(entity, componentData2);
								continue;
							}
							if (!adapter.Read(EntityManager, entity, out var snapshot) || !snapshot.HasAnyCapacity || snapshot.IsFull)
							{
								if (componentData2.ManualResupplyRequested != 0)
								{
									componentData2.ManualResupplyRequested = 0;
									EntityManager.SetComponentData(entity, componentData2);
								}
								continue;
							}
							bool flag4 = componentData2.ManualResupplyRequested != 0;
							bool flag5 = logistics.AutoResupplyEnabled != 0 && snapshot.LowestFillRatio <= math.clamp(profile.AutoResupplyThreshold, 0.01f, 1f);
							if ((!flag4 && !flag5) || ((!flag4 & flag5) && text == "thaad" && AttackWaveSystem.ThaadHypersonicReserveActive && snapshot.Primary > 0))
							{
								continue;
							}
							long amount = WarRuntimeSettings.ApplyResupplyCost((profile.ResupplyCost < 0) ? 0 : profile.ResupplyCost);
							if (!WarEconomyService.TrySpendMilitaryFunds(EntityManager, amount, "resupply:" + text, out var fundsAfter))
							{
								if (flag4 || UnityEngine.Time.realtimeSinceStartup >= _nextFundsWarning)
								{
									_nextFundsWarning = UnityEngine.Time.realtimeSinceStartup + 8f;
									WarLog.Warn("DEFENSE RESUPPLY REFUSED: profile='" + text + "' cost=" + amount + " funds=" + fundsAfter + ".");
								}
								EntityManager.SetComponentData(entity, componentData2);
								continue;
							}
							DefenseStatisticsLedger.RecordResupplySpend(amount);
							DefenseLogisticsService.TryGetGlobal(EntityManager, out state, out var _);
							componentData2.Status = DefenseLogisticsStatus.Resupplying;
							componentData2.ResupplyCost = profile.ResupplyCost;
							componentData2.ResupplyDurationSeconds = math.max(0.5f, profile.ResupplySeconds);
							componentData2.ResupplyRemainingSeconds = componentData2.ResupplyDurationSeconds;
							componentData2.ManualResupplyRequested = 0;
							if (adapter.StandDown != null)
							{
								adapter.StandDown(EntityManager, entity);
							}
							num3++;
							UiTelemetryRevision.MarkDefense();
							WarLog.Info("DEFENSE RESUPPLY START v0.1.1.1: profile='" + text + "' duration=" + componentData2.ResupplyDurationSeconds.ToString("0.0") + "s cost=" + amount + " ammoRatio=" + (snapshot.LowestFillRatio * 100f).ToString("0") + "% fundsAfter=" + state.MilitaryFunds + ".");
							EntityManager.SetComponentData(entity, componentData2);
						}
					}
					if (logistics.ActiveResupplies != num3)
					{
						logistics.ActiveResupplies = num3;
						flag = true;
					}
					if (flag)
					{
						DefenseLogisticsService.TrySetGlobal(EntityManager, state, logistics);
					}
				}
			}
		}

		[Preserve]
		public DefenseLogisticsSystem()
		{
		}
	}
}
