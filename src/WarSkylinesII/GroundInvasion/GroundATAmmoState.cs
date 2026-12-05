namespace GroundInvasion
{
	public sealed class GroundATAmmoState
	{
		public int Kind;

		public int Capacity;

		public int Pending;

		public float SupplyRemaining;

		public float NextCheck;

		public bool Paid;

		public bool Manual;

		public bool Supplying
		{
			get
			{
				if (Paid)
				{
					return Pending > 0;
				}
				return false;
			}
		}
	}
}
