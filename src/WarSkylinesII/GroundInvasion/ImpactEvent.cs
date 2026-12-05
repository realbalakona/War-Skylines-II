namespace GroundInvasion
{
	public sealed class ImpactEvent
	{
		public int ProjectileId;

		public int OwnerId;

		public HitResult Hit;

		public float AppliedDamage;

		public float RemainingHealth;

		public bool VehicleDestroyed;
	}
}
