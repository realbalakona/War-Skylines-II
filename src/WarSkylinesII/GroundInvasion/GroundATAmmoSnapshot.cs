namespace GroundInvasion
{
	public struct GroundATAmmoSnapshot
	{
		public int Kind;

		public int Ready;

		public int Reserve;

		public int Pending;

		public float X;

		public float Y;

		public float Z;

		public float RackReload;

		public float Gap;

		public float SupplyRemaining;

		public bool Paid;

		public bool Valid => GroundATModelRules.ValidAmmo(this);

		private static bool Finite(float x)
		{
			if (!float.IsNaN(x))
			{
				return !float.IsInfinity(x);
			}
			return false;
		}
	}
}
