using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundAttackTarget
	{
		public int Id;

		public GroundTargetClass Class;

		public Vector3 Position;

		public Vector3 Velocity;

		public bool Exists;

		public bool Targetable;

		public bool PlayerAsset;

		public bool HasLineOfFire;

		public bool DamageAllowed;

		public double RejectedUntil;
	}
}
