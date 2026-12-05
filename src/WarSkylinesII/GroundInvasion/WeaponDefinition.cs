using System;

namespace GroundInvasion
{
	public sealed class WeaponDefinition
	{
		public ProjectileDefinition Projectile { get; set; } = new ProjectileDefinition();

		public float TurretTurnSpeedDegrees { get; set; } = 80f;

		public float MinElevationDegrees { get; set; } = -5f;

		public float MaxElevationDegrees { get; set; } = 75f;

		public float ElevationSpeedDegrees { get; set; } = 45f;

		public float AimToleranceDegrees { get; set; } = 0.5f;

		public float ReloadSeconds { get; set; } = 3f;

		public float RecoilDistance { get; set; } = 0.35f;

		public float RecoilKickSeconds { get; set; } = 0.08f;

		public float RecoilReturnSeconds { get; set; } = 0.65f;

		public float FlashSeconds { get; set; } = 0.06f;

		public float SmokeSeconds { get; set; } = 0.5f;

		public void Validate()
		{
			if (Projectile == null)
			{
				throw new ArgumentException("A projectile definition is required.", "Projectile");
			}
			Projectile.Validate();
			WeaponMath.NonNegative(TurretTurnSpeedDegrees, "TurretTurnSpeedDegrees");
			WeaponMath.NonNegative(ElevationSpeedDegrees, "ElevationSpeedDegrees");
			WeaponMath.Finite(MinElevationDegrees, "MinElevationDegrees");
			WeaponMath.Finite(MaxElevationDegrees, "MaxElevationDegrees");
			if (MinElevationDegrees < -90f || MaxElevationDegrees > 90f || MinElevationDegrees > MaxElevationDegrees)
			{
				throw new ArgumentException("Elevation limits must be ordered within -90 to 90 degrees.");
			}
			WeaponMath.NonNegative(AimToleranceDegrees, "AimToleranceDegrees");
			if (AimToleranceDegrees > 180f)
			{
				throw new ArgumentOutOfRangeException("AimToleranceDegrees");
			}
			WeaponMath.NonNegative(ReloadSeconds, "ReloadSeconds");
			WeaponMath.NonNegative(RecoilDistance, "RecoilDistance");
			WeaponMath.NonNegative(RecoilKickSeconds, "RecoilKickSeconds");
			WeaponMath.NonNegative(RecoilReturnSeconds, "RecoilReturnSeconds");
			if (RecoilDistance > 0f && (RecoilKickSeconds <= 0f || RecoilReturnSeconds <= 0f))
			{
				throw new ArgumentException("Nonzero recoil needs positive kick and return durations.");
			}
			WeaponMath.NonNegative(FlashSeconds, "FlashSeconds");
			WeaponMath.NonNegative(SmokeSeconds, "SmokeSeconds");
		}
	}
}
