using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class GroundWeaponState
	{
		public GroundWeaponProfile Profile;

		public WeaponController Alternate;

		public WeaponController Guided;

		public WeaponController MG;

		public WeaponController AimController;

		public GroundMissileRack Rack;

		public GroundBurstCycle MainBurst;

		public GroundBurstCycle AltBurst;

		public GroundBurstCycle MGBurst;

		public GroundTargetClass TargetClass = GroundTargetClass.CivilianBuilding;

		public TargetKinematics MachineGunTarget;

		public readonly Queue<ShotRequest> Auxiliary = new Queue<ShotRequest>();

		public int ActiveGuided;
	}
}
