using System;

namespace GroundInvasion
{
	public static class GroundActivityPolicy
	{
		public static bool NeedsUpdate(GroundVehicle gun, bool autoResupply)
		{
			if (gun == null || gun.Health <= 0f)
			{
				return false;
			}
			if (gun.Weapon.ReloadRemaining > 0f)
			{
				return true;
			}
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(gun);
			if (groundWeaponState != null && groundWeaponState.Rack != null && (groundWeaponState.ActiveGuided > 0 || groundWeaponState.Rack.ReloadRemaining > 0f || groundWeaponState.Rack.GapRemaining > 0f || (groundWeaponState.Rack.Ready == 0 && groundWeaponState.Rack.Reserve > 0)))
			{
				return true;
			}
			GroundATAmmoState groundATAmmoState = GroundATAmmoRuntime.State(gun);
			if (groundATAmmoState == null)
			{
				return false;
			}
			if (groundATAmmoState.Manual || groundATAmmoState.Supplying)
			{
				return true;
			}
			if (autoResupply)
			{
				return GroundATAmmoRuntime.Total(gun) <= Math.Max(1, groundATAmmoState.Capacity / 5);
			}
			return false;
		}
	}
}
