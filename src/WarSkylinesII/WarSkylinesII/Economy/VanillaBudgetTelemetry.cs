using System;

namespace WarSkylinesII.Economy
{
	internal static class VanillaBudgetTelemetry
	{
		internal static long ReportedTaxes { get; private set; }

		internal static long ReportedHudTreasury { get; private set; }

		internal static int ReportedMonthKey { get; private set; }

		internal static long LastTaxesReportUtcTicks { get; private set; }

		internal static long LastTreasuryReportUtcTicks { get; private set; }

		internal static void ReportTaxes(long value)
		{
			if (value < 0)
			{
				value = 0L;
			}
			ReportedTaxes = value;
			LastTaxesReportUtcTicks = DateTime.UtcNow.Ticks;
		}

		internal static void ReportHudTreasury(long value)
		{
			if (value < 0)
			{
				value = 0L;
			}
			ReportedHudTreasury = value;
			LastTreasuryReportUtcTicks = DateTime.UtcNow.Ticks;
		}

		internal static void ReportMonthKey(int value)
		{
			if (value >= 190001 && value <= 999912)
			{
				int num = value % 100;
				if (num >= 1 && num <= 12)
				{
					ReportedMonthKey = value;
				}
			}
		}

		internal static bool TaxesFresh(double maxAgeSeconds)
		{
			if (ReportedTaxes <= 0 || LastTaxesReportUtcTicks == 0L)
			{
				return false;
			}
			return DateTime.UtcNow.Ticks - LastTaxesReportUtcTicks <= TimeSpan.FromSeconds(maxAgeSeconds).Ticks;
		}

		internal static bool TreasuryFresh(double maxAgeSeconds)
		{
			if (ReportedHudTreasury <= 0 || LastTreasuryReportUtcTicks == 0L)
			{
				return false;
			}
			return DateTime.UtcNow.Ticks - LastTreasuryReportUtcTicks <= TimeSpan.FromSeconds(maxAgeSeconds).Ticks;
		}
	}
}
