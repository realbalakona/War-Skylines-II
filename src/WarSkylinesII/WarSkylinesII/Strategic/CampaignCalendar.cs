using System;

namespace WarSkylinesII.Strategic
{
	internal static class CampaignCalendar
	{
		internal static bool MonthlyEventDue(long previousMinute, long currentMinute)
		{
			if (previousMinute <= 0 || currentMinute <= previousMinute)
			{
				return false;
			}
			DateTime dateTime = new DateTime(previousMinute * 600000000);
			DateTime dateTime2 = new DateTime(currentMinute * 600000000);
			return dateTime2.Year * 12 + dateTime2.Month > dateTime.Year * 12 + dateTime.Month;
		}
	}
}
