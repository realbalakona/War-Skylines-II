using System.Numerics;

namespace GroundInvasion
{
	public sealed class ProjectileState
	{
		public int Id;

		public int OwnerId;

		public Vector3 Position;

		public Vector3 Velocity;

		public float Age;

		public float DistanceTravelled;

		public bool Active = true;

		public ProjectileState(int id, int ownerId, Vector3 position, Vector3 velocity)
		{
			PhysicsNumbers.Vector(position, "position");
			PhysicsNumbers.Vector(velocity, "velocity");
			Id = id;
			OwnerId = ownerId;
			Position = position;
			Velocity = velocity;
		}
	}
}
