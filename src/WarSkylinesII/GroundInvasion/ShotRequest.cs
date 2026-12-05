using System.Numerics;

namespace GroundInvasion
{
	public sealed class ShotRequest
	{
		public Vector3 Position { get; internal set; }

		public Vector3 Velocity { get; internal set; }

		public Vector3 Direction { get; internal set; }

		public int TargetId { get; internal set; }

		public float FlightTime { get; internal set; }
	}
}
