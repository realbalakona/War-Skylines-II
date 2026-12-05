using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundWeaponProfile
	{
		public string Model;

		public GroundWeaponKind MainKind;

		public WeaponDefinition Main;

		public WeaponDefinition Autocannon;

		public WeaponDefinition Missile;

		public WeaponDefinition MachineGun;

		public Vector3 MachineGunMuzzle;

		public Vector3 AutocannonMuzzle;

		public Vector3[] MissileMuzzles;

		public bool FixedLauncher;

		public int ReadyMissiles;

		public int ReserveMissiles;

		public int MainBurst = 1;

		public float RackReload;

		public float MissileGap = 4f;

		public float MainBurstPause;
	}
}
