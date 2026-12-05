using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Economy
{
	public static class WarEconomyService
	{
		private static Entity s_stateEntity = Entity.Null;

		internal static void Initialize(Entity stateEntity)
		{
			s_stateEntity = stateEntity;
		}

		public static bool TryGet(EntityManager em, out WarState state, out WarEconomyState economy)
		{
			state = default;
			economy = default;
			if (!StateReady(em))
			{
				return false;
			}
			state = em.GetComponentData<WarState>(s_stateEntity);
			economy = em.GetComponentData<WarEconomyState>(s_stateEntity);
			return true;
		}

		public static bool TrySet(EntityManager em, WarState state, WarEconomyState economy)
		{
			if (!StateReady(em))
			{
				return false;
			}
			em.SetComponentData(s_stateEntity, state);
			em.SetComponentData(s_stateEntity, economy);
			return true;
		}

		public static bool TrySpendMilitaryFunds(EntityManager em, long amount, string reason, out long fundsAfter)
		{
			fundsAfter = 0L;
			if (!StateReady(em))
			{
				return false;
			}
			if (amount < 0)
			{
				amount = 0L;
			}
			WarState componentData = em.GetComponentData<WarState>(s_stateEntity);
			if (em.GetComponentData<WarEconomyState>(s_stateEntity).Mode == WarEconomyMode.Unlimited)
			{
				fundsAfter = componentData.MilitaryFunds;
				return true;
			}
			if (componentData.MilitaryFunds < amount)
			{
				fundsAfter = componentData.MilitaryFunds;
				return false;
			}
			componentData.MilitaryFunds -= amount;
			em.SetComponentData(s_stateEntity, componentData);
			UiTelemetryRevision.MarkLauncher();
			fundsAfter = componentData.MilitaryFunds;
			return true;
		}

		public static long CreditMilitaryFunds(EntityManager em, long amount, string source)
		{
			if (!StateReady(em) || amount <= 0)
			{
				return 0L;
			}
			WarState componentData = em.GetComponentData<WarState>(s_stateEntity);
			componentData.MilitaryFunds = SafeAdd(componentData.MilitaryFunds, amount);
			em.SetComponentData(s_stateEntity, componentData);
			UiTelemetryRevision.MarkLauncher();
			return componentData.MilitaryFunds;
		}

		public static bool IsUnlimited(EntityManager em)
		{
			if (!StateReady(em))
			{
				return false;
			}
			return em.GetComponentData<WarEconomyState>(s_stateEntity).Mode == WarEconomyMode.Unlimited;
		}

		public static bool SetMode(EntityManager em, WarEconomyMode mode)
		{
			if (!StateReady(em))
			{
				return false;
			}
			WarEconomyState componentData = em.GetComponentData<WarEconomyState>(s_stateEntity);
			componentData.Mode = mode;
			componentData.LastMilitaryTaxTransfer = 0L;
			em.SetComponentData(s_stateEntity, componentData);
			UiTelemetryRevision.MarkLauncher();
			WarEconomySystem.RequestRefresh();
			return true;
		}

		public static bool SetTaxAllocationPercent(EntityManager em, float percent)
		{
			if (!StateReady(em) || float.IsNaN(percent) || float.IsInfinity(percent))
			{
				return false;
			}
			WarEconomyState componentData = em.GetComponentData<WarEconomyState>(s_stateEntity);
			float num = math.clamp(percent, 0f, 100f);
			if (math.abs(componentData.MilitaryTaxAllocationPercent - num) < 0.001f)
			{
				return true;
			}
			componentData.MilitaryTaxAllocationPercent = num;
			em.SetComponentData(s_stateEntity, componentData);
			UiTelemetryRevision.MarkLauncher();
			WarEconomySystem.RequestRefresh();
			return true;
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

		private static bool StateReady(EntityManager em)
		{
			if (s_stateEntity != Entity.Null && em.Exists(s_stateEntity) && em.HasComponent<WarState>(s_stateEntity))
			{
				return em.HasComponent<WarEconomyState>(s_stateEntity);
			}
			return false;
		}
	}
}
