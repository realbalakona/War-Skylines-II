namespace GroundInvasion
{
	public sealed class GroundShotRecord
	{
		public GroundWeaponKind Kind;

		public string Model;

		public WeaponDefinition Weapon;

		public TargetKinematics Target;

		public int Slot = -1;

		public int Channel;
	}
}
