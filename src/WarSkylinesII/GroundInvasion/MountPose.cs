using System.Numerics;

namespace GroundInvasion
{
	public sealed class MountPose
	{
		public Vector3 HullPosition { get; set; }

		public Quaternion HullRotation { get; set; } = Quaternion.Identity;

		public Vector3 HullVelocity { get; set; }

		public Vector3 TurretPivotOffset { get; set; }

		public Vector3 GunPivotOffset { get; set; }

		public Vector3 MuzzleOffset { get; set; }
	}
}
