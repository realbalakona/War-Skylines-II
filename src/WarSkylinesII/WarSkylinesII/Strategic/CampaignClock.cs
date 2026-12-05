using System;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	internal static class CampaignClock
	{
		internal static long NativeSerial(DateTime date, int daysPerYear)
		{
			return ((long)date.Year * (long)Math.Max(1, daysPerYear) + date.DayOfYear - 1) * 1440 + date.Hour * 60 + date.Minute;
		}

		internal static long Advance(WarCampaignClock state, DateTime native)
		{
			return Math.Max(1L, Math.Min(DateTime.MaxValue.Ticks / 600000000, state.CampaignOrigin + NativeSerial(native, state.DaysPerYear) - state.NativeOrigin));
		}

		internal static long Read(EntityManager em, Entity city, DateTime native, int daysPerYear)
		{
			if (city == Entity.Null || !em.Exists(city))
			{
				return 0L;
			}
			WarCampaignClock warCampaignClock = (em.HasComponent<WarCampaignClock>(city) ? em.GetComponentData<WarCampaignClock>(city) : default(WarCampaignClock));
			if (warCampaignClock.CampaignOrigin <= 0)
			{
				warCampaignClock = new WarCampaignClock
				{
					NativeOrigin = NativeSerial(native, daysPerYear),
					CampaignOrigin = native.Ticks / 600000000,
					DaysPerYear = Math.Max(1, daysPerYear)
				};
				if (!em.HasComponent<WarCampaignClock>(city))
				{
					em.AddComponent<WarCampaignClock>(city);
				}
				em.SetComponentData(city, warCampaignClock);
			}
			return Advance(warCampaignClock, native);
		}
	}
}
