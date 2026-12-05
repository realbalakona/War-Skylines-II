using System.Numerics;

namespace GroundInvasion
{
	public sealed class ShotEvent
	{
		public int ProjectileId;

		public int OwnerId;

		public Vector3 Position;

		public Vector3 Velocity;

		public Vector3 Direction;

		public float FlashSeconds;

		public float SmokeSeconds;
	}
}
