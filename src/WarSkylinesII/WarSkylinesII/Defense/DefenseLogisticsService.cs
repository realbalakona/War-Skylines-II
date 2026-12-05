using Game.Common;
using Game.Objects;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Core;
using WarSkylinesII.Economy;

namespace WarSkylinesII.Defense
{
	public static class DefenseLogisticsService
	{
		private static Entity s_stateEntity = Entity.Null;

		internal static void Initialize(Entity stateEntity)
		{
			s_stateEntity = stateEntity;
		}

		public static bool CanPurchase(EntityManager em, string profileId, out string reason)
		{
			reason = string.Empty;
			if (!StateReady(em))
			{
				reason = "military logistics state is not ready";
				return false;
			}
			if (!DefenseRegistry.TryGet(profileId, out var profile) || profile == null)
			{
				reason = "defense profile is unavailable";
				return false;
			}
			WarState componentData = em.GetComponentData<WarState>(s_stateEntity);
			int num = componentData.TotalManpower + WarRuntimeSettings.CommandManpowerBonus - componentData.AssignedManpower;
			if (num < profile.CrewRequired)
			{
				reason = "insufficient military personnel (need " + profile.CrewRequired + ", available " + num + ")";
				return false;
			}
			if (WarEconomyService.TryGet(em, out var state, out var economy) && economy.Mode != WarEconomyMode.Unlimited && state.MilitaryFunds < profile.PurchaseCost)
			{
				reason = "insufficient military funds (need " + profile.PurchaseCost + ", available " + state.MilitaryFunds + ")";
				return false;
			}
			return true;
		}

		public static bool TryAttachPurchasedDefense(EntityManager em, Entity entity, string profileId)
		{
			if (!em.Exists(entity) || !StateReady(em))
			{
				return false;
			}
			if (!DefenseRegistry.TryGet(profileId, out var profile) || profile == null)
			{
				WarLog.Error("DEFENSE PURCHASE FAILED: profile='" + profileId + "' not registered.");
				return false;
			}
			WarState componentData = em.GetComponentData<WarState>(s_stateEntity);
			WarLogisticsState componentData2 = em.GetComponentData<WarLogisticsState>(s_stateEntity);
			int num = componentData.TotalManpower + WarRuntimeSettings.CommandManpowerBonus - componentData.AssignedManpower;
			if (num < profile.CrewRequired)
			{
				componentData2.FailedPurchases++;
				em.SetComponentData(s_stateEntity, componentData2);
				WarLog.Warn("DEFENSE PURCHASE REFUSED: profile='" + profileId + "' crew=" + profile.CrewRequired + " availableCrew=" + num + ".");
				return false;
			}
			if (!WarEconomyService.TrySpendMilitaryFunds(em, profile.PurchaseCost, "purchase:" + profileId, out var _))
			{
				componentData2.FailedPurchases++;
				em.SetComponentData(s_stateEntity, componentData2);
				componentData = em.GetComponentData<WarState>(s_stateEntity);
				WarLog.Warn("DEFENSE PURCHASE REFUSED: profile='" + profileId + "' cost=" + profile.PurchaseCost + " funds=" + componentData.MilitaryFunds + " crew=" + profile.CrewRequired + " availableCrew=" + num + ".");
				return false;
			}
			componentData = em.GetComponentData<WarState>(s_stateEntity);
			componentData.AssignedManpower += profile.CrewRequired;
			componentData2.CompletedPurchases++;
			em.SetComponentData(s_stateEntity, componentData);
			em.SetComponentData(s_stateEntity, componentData2);
			if (!em.HasComponent<WarDefenseIdentity>(entity))
			{
				em.AddComponent<WarDefenseIdentity>(entity);
			}
			if (!em.HasComponent<WarDefenseLogistics>(entity))
			{
				em.AddComponent<WarDefenseLogistics>(entity);
			}
			em.SetComponentData(entity, new WarDefenseIdentity
			{
				ProfileId = new FixedString64Bytes(profileId)
			});
			em.SetComponentData(entity, new WarDefenseLogistics
			{
				Status = DefenseLogisticsStatus.Operational,
				CrewRequired = profile.CrewRequired,
				CrewAssigned = profile.CrewRequired,
				PurchaseCost = profile.PurchaseCost,
				ResupplyCost = profile.ResupplyCost,
				ResupplyDurationSeconds = profile.ResupplySeconds,
				ResupplyRemainingSeconds = 0f,
				ManualResupplyRequested = 0,
				Purchased = 1
			});
			EnsureDefensePositionFromTransform(em, entity);
			DefenseTopologyRevision.MarkChanged();
			WarLog.Info("DEFENSE PURCHASED v0.1.1.11: profile='" + profileId + "' cost=" + profile.PurchaseCost + " crew=" + profile.CrewRequired + " fundsAfter=" + componentData.MilitaryFunds + " manpower=" + componentData.AssignedManpower + "/" + componentData.TotalManpower + ".");
			return true;
		}

		public static bool TryAttachRecoveredDefense(EntityManager em, Entity entity, string profileId)
		{
			if (!em.Exists(entity) || !StateReady(em))
			{
				return false;
			}
			if (!DefenseRegistry.TryGet(profileId, out var profile) || profile == null)
			{
				return false;
			}
			FixedString64Bytes customName = default;
			if (em.HasComponent<WarDefenseIdentity>(entity))
			{
				customName = em.GetComponentData<WarDefenseIdentity>(entity).CustomName;
			}
			else
			{
				em.AddComponent<WarDefenseIdentity>(entity);
			}
			if (!em.HasComponent<WarDefenseLogistics>(entity))
			{
				em.AddComponent<WarDefenseLogistics>(entity);
			}
			em.SetComponentData(entity, new WarDefenseIdentity
			{
				ProfileId = new FixedString64Bytes(profileId),
				CustomName = customName
			});
			em.SetComponentData(entity, new WarDefenseLogistics
			{
				Status = DefenseLogisticsStatus.Operational,
				CrewRequired = profile.CrewRequired,
				CrewAssigned = profile.CrewRequired,
				PurchaseCost = profile.PurchaseCost,
				ResupplyCost = profile.ResupplyCost,
				ResupplyDurationSeconds = profile.ResupplySeconds,
				ResupplyRemainingSeconds = 0f,
				ManualResupplyRequested = 0,
				Purchased = 1
			});
			EnsureDefensePositionFromTransform(em, entity);
			DefenseTopologyRevision.MarkChanged();
			return true;
		}

		public static void SetDefensePosition(EntityManager em, Entity entity, float3 position)
		{
			if (!(entity == Entity.Null) && em.Exists(entity))
			{
				bool flag = true;
				if (em.HasComponent<DefensePosition>(entity))
				{
					flag = math.lengthsq(em.GetComponentData<DefensePosition>(entity).Value - position) >= 16f;
					em.SetComponentData(entity, new DefensePosition
					{
						Value = position
					});
				}
				else
				{
					em.AddComponentData(entity, new DefensePosition
					{
						Value = position
					});
				}
				if (flag)
				{
					DefenseTopologyRevision.MarkChanged();
				}
			}
		}

		private static void EnsureDefensePositionFromTransform(EntityManager em, Entity entity)
		{
			if (!(entity == Entity.Null) && em.Exists(entity) && !em.HasComponent<DefensePosition>(entity) && em.HasComponent<Transform>(entity))
			{
				SetDefensePosition(em, entity, em.GetComponentData<Transform>(entity).m_Position);
			}
		}

		public static int ReconcileAssignedManpower(EntityManager em)
		{
			if (!StateReady(em))
			{
				return 0;
			}
			int num = 0;
			EntityQuery entityQuery = em.CreateEntityQuery(ComponentType.ReadOnly<WarDefenseLogistics>());
			using (NativeArray<Entity> nativeArray = entityQuery.ToEntityArray(Allocator.Temp))
			{
				using NativeArray<WarDefenseLogistics> nativeArray2 = entityQuery.ToComponentDataArray<WarDefenseLogistics>(Allocator.Temp);
				int num2 = math.min(nativeArray.Length, nativeArray2.Length);
				for (int i = 0; i < num2; i++)
				{
					Entity entity = nativeArray[i];
					if (em.Exists(entity) && !em.HasComponent<Deleted>(entity))
					{
						WarDefenseLogistics warDefenseLogistics = nativeArray2[i];
						if (warDefenseLogistics.Purchased != 0 && warDefenseLogistics.CrewAssigned > 0)
						{
							num += warDefenseLogistics.CrewAssigned;
						}
					}
				}
			}
			entityQuery.Dispose();
			WarState componentData = em.GetComponentData<WarState>(s_stateEntity);
			componentData.AssignedManpower = math.max(0, num);
			em.SetComponentData(s_stateEntity, componentData);
			return componentData.AssignedManpower;
		}

		public static void ReleaseCrew(EntityManager em, Entity entity)
		{
			if (em.Exists(entity) && em.HasComponent<WarDefenseLogistics>(entity) && StateReady(em))
			{
				WarDefenseLogistics componentData = em.GetComponentData<WarDefenseLogistics>(entity);
				if (componentData.Purchased != 0 && componentData.CrewAssigned > 0)
				{
					WarState componentData2 = em.GetComponentData<WarState>(s_stateEntity);
					componentData2.AssignedManpower = math.max(0, componentData2.AssignedManpower - componentData.CrewAssigned);
					em.SetComponentData(s_stateEntity, componentData2);
					componentData.CrewAssigned = 0;
					em.SetComponentData(entity, componentData);
					WarLog.Info("DEFENSE CREW RELEASED: crew=" + componentData.CrewRequired + " manpower=" + componentData2.AssignedManpower + "/" + componentData2.TotalManpower + ".");
				}
			}
		}

		public static long RefundRemovedDefense(EntityManager em, Entity entity)
		{
			if (!em.Exists(entity) || !em.HasComponent<WarDefenseLogistics>(entity) || !StateReady(em))
			{
				return 0L;
			}
			if (em.GetComponentData<WarDefenseLogistics>(entity).Purchased == 0)
			{
				return 0L;
			}
			ReleaseCrew(em, entity);
			WarDefenseLogistics componentData = em.GetComponentData<WarDefenseLogistics>(entity);
			componentData.Purchased = 0;
			componentData.CrewAssigned = 0;
			em.SetComponentData(entity, componentData);
			long num = (WarEconomyService.IsUnlimited(em) ? 0 : math.max(0L, componentData.PurchaseCost));
			long num2 = ((num > 0) ? WarEconomyService.CreditMilitaryFunds(em, num, "removed-defense-refund") : 0);
			WarLog.Info("DEFENSE REMOVAL REFUND v0.0.27.6: purchaseCost=" + componentData.PurchaseCost + " refunded=" + num + " fundsAfter=" + num2 + ".");
			return num;
		}

		public static bool IsOperational(EntityManager em, Entity entity)
		{
			if (!em.Exists(entity) || !em.HasComponent<WarDefenseLogistics>(entity))
			{
				return true;
			}
			return em.GetComponentData<WarDefenseLogistics>(entity).Status == DefenseLogisticsStatus.Operational;
		}

		public static bool RequestResupply(EntityManager em, Entity entity)
		{
			if (!em.Exists(entity) || !em.HasComponent<WarDefenseLogistics>(entity) || !em.HasComponent<WarDefenseIdentity>(entity))
			{
				return false;
			}
			if (!DefenseAmmoAdapterRegistry.TryGet(em.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString(), out var adapter) || adapter == null)
			{
				return false;
			}
			WarDefenseLogistics componentData = em.GetComponentData<WarDefenseLogistics>(entity);
			componentData.ManualResupplyRequested = 1;
			em.SetComponentData(entity, componentData);
			return true;
		}

		public static bool TryGetGlobal(EntityManager em, out WarState state, out WarLogisticsState logistics)
		{
			state = default;
			logistics = default;
			if (!StateReady(em))
			{
				return false;
			}
			state = em.GetComponentData<WarState>(s_stateEntity);
			logistics = em.GetComponentData<WarLogisticsState>(s_stateEntity);
			return true;
		}

		public static bool TrySetGlobal(EntityManager em, WarState state, WarLogisticsState logistics)
		{
			if (!StateReady(em))
			{
				return false;
			}
			em.SetComponentData(s_stateEntity, state);
			em.SetComponentData(s_stateEntity, logistics);
			return true;
		}

		private static bool StateReady(EntityManager em)
		{
			if (s_stateEntity != Entity.Null && em.Exists(s_stateEntity) && em.HasComponent<WarState>(s_stateEntity))
			{
				return em.HasComponent<WarLogisticsState>(s_stateEntity);
			}
			return false;
		}
	}
}
