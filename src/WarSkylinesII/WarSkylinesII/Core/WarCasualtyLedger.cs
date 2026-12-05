using WarSkylinesII.UI;

namespace WarSkylinesII.Core
{
	public static class WarCasualtyLedger
	{
		public static long CivilianCasualties { get; private set; }

		public static long MilitaryCasualties { get; private set; }

		public static void Restore(long civilian, long military)
		{
			CivilianCasualties = ((civilian < 0) ? 0 : civilian);
			MilitaryCasualties = ((military < 0) ? 0 : military);
		}

		public static void AddCivilian(long count)
		{
			if (count > 0)
			{
				CivilianCasualties = SafeAdd(CivilianCasualties, count);
				UiTelemetryRevision.MarkPersistence();
			}
		}

		public static void AddMilitary(long count)
		{
			if (count > 0)
			{
				MilitaryCasualties = SafeAdd(MilitaryCasualties, count);
				UiTelemetryRevision.MarkPersistence();
			}
		}

		private static long SafeAdd(long a, long b)
		{
			if (b > 0 && a > long.MaxValue - b)
			{
				return long.MaxValue;
			}
			return a + b;
		}
	}
}
