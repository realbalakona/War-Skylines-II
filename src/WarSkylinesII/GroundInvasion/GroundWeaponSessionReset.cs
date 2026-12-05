namespace GroundInvasion
{
	public static class GroundWeaponSessionReset
	{
		public static GroundVehicle Rebind(GroundVehicle gun)
		{
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(gun);
			if (groundWeaponState != null)
			{
				groundWeaponState.ActiveGuided = 0;
				groundWeaponState.Auxiliary.Clear();
				groundWeaponState.MachineGunTarget = null;
			}
			return gun;
		}
	}
}
