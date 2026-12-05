using System.Numerics;

namespace GroundInvasion
{
	public sealed class WeaponFrame
	{
		public float YawDegrees { get; internal set; }

		public float ElevationDegrees { get; internal set; }

		public Quaternion TurretLocalRotation { get; internal set; }

		public Quaternion GunLocalRotation { get; internal set; }

		public Vector3 BarrelLocalOffset { get; internal set; }

		public Vector3 MuzzleWorldPosition { get; internal set; }

		public Vector3 MuzzleWorldForward { get; internal set; }

		public bool AimAligned { get; internal set; }

		public ShotRequest Shot { get; internal set; }

		public float ReloadRemainingSeconds { get; internal set; }

		public float RecoilProgress { get; internal set; }

		public bool MuzzleFlashActive { get; internal set; }

		public bool MuzzleSmokeActive { get; internal set; }

		public bool HasBallisticSolution { get; internal set; }

		public bool TargetWithinElevationLimits { get; internal set; }

		public bool TargetInRange { get; internal set; }
	}
}
