namespace GroundInvasion
{
	public sealed class GroundArmorState
	{
		public GroundArmorProfile Profile;

		public float RunningGear = 100f;

		public float Engine = 100f;

		public float Fuel = 100f;

		public float Ammunition = 100f;

		public float FireRemaining;

		public float FireAge;

		public bool FuelIgnited;

		public bool AmmoIgnited;

		public bool Exploded;

		public int Hits;

		public GroundArmorResult Last;

		public bool Burning => FireRemaining > 0f;
	}
}
