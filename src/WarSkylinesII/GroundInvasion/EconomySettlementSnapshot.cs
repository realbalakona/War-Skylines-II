namespace GroundInvasion
{
	public struct EconomySettlementSnapshot
	{
		public long Pending;

		public int Applications;

		public bool Valid
		{
			get
			{
				if (Pending >= 0 && Applications >= 0)
				{
					return Applications < 16;
				}
				return false;
			}
		}
	}
}
