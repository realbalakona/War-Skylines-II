using System;

namespace GroundInvasion
{
	public static class GroundWeaponEligibility
	{
		public static float Range(GroundVehicle vehicle, GroundTargetClass targetClass)
		{
			if (vehicle == null)
			{
				return 0f;
			}
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(vehicle);
			if (groundWeaponState == null)
			{
				return vehicle.Definition.Projectile.MaxRange;
			}
			GroundWeaponProfile profile = groundWeaponState.Profile;
			if (targetClass == GroundTargetClass.Car && groundWeaponState.Alternate != null)
			{
				return profile.Autocannon.Projectile.MaxRange;
			}
			float num = profile.Main.Projectile.MaxRange;
			if (targetClass <= GroundTargetClass.OtherDefense && profile.Missile != null && groundWeaponState.Rack != null && groundWeaponState.Rack.Ready > 0)
			{
				num = Math.Max(num, profile.Missile.Projectile.MaxRange);
			}
			return num;
		}

		public static double CandidateRangeSquared(GroundVehicle vehicle, GroundAttackTarget target)
		{
			double num = (double)Range(vehicle, target.Class) * 0.85;
			return num * num;
		}

		public static float ApproachRange(float requested, GroundUnitMotion unit, GroundApproachTarget target)
		{
			return Math.Min(requested, Range(unit.Vehicle, target.Class) * 0.85f);
		}

		public static float ActiveApproachRange(float requested, GroundUnitMotion unit)
		{
			return Math.Min(requested, Range(unit.Vehicle, GroundApproachRuntime.State(unit).Class) * 0.85f);
		}
	}
}
