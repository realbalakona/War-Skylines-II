namespace GroundInvasion
{
	public static class GroundImpactRouting
	{
		public static GroundImpactRoute ForHit(bool invaderShot, GroundAttackTarget actualHit)
		{
			if (!invaderShot || actualHit == null || !actualHit.Exists || !actualHit.Targetable || !actualHit.PlayerAsset || !actualHit.DamageAllowed)
			{
				return GroundImpactRoute.None;
			}
			switch (actualHit.Class)
			{
			case GroundTargetClass.AirDefense:
			case GroundTargetClass.OtherDefense:
				return GroundImpactRoute.DirectDefenseDamage;
			case GroundTargetClass.PowerOrWater:
			case GroundTargetClass.CivilianBuilding:
				return GroundImpactRoute.NativeBuildingConsequence;
			case GroundTargetClass.Car:
				return GroundImpactRoute.NativeCarConsequence;
			default:
				return GroundImpactRoute.None;
			}
		}
	}
}
