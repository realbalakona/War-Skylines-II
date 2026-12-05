namespace GroundInvasion
{
	public interface IGroundPresentation
	{
		void VehiclePose(int vehicleId, WeaponFrame frame);

		void Fired(ShotEvent shot);

		void ProjectileMoved(ProjectileSnapshot projectile);

		void Impacted(ImpactEvent impact);

		void ProjectileRemoved(int projectileId);
	}
}
