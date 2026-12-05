using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundRaidUnit
	{
		public GroundUnitMotion Unit;

		public GroundRaidSession Session;

		public Vector3 Spawn;

		public Vector3 Exit;

		public Vector3 Leg;

		public bool HasRoute;

		public bool AttackBlocked;

		public double NextRetry;

		public int Failures;
	}
}
