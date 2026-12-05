namespace WarSkylinesII.Economy
{
	internal static class TreasuryTransferRules
	{
		internal static bool CanApply(long balance, long delta)
		{
			if (delta >= 0)
			{
				return balance <= long.MaxValue - delta;
			}
			if (balance >= 0)
			{
				return delta >= -balance;
			}
			return false;
		}
	}
}
