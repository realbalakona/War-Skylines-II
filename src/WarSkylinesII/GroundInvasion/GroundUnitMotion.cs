using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundUnitMotion
	{
		internal GroundMovementSettings Movement;

		internal List<Vector3> Route;

		internal int Waypoint;

		internal float Yaw;

		internal float StallSeconds;

		internal float RepathSeconds;

		internal float ShortcutSeconds;

		internal int Repaths;

		internal int ShortcutWaypoint = -1;

		internal float ProgressSeconds;

		internal float RecoverySeconds;

		internal Vector3 ProgressPosition;

		public GroundVehicle Vehicle { get; internal set; }

		public GroundUnitOutcome Outcome { get; internal set; }

		public float Speed { get; internal set; }

		public float DistanceTravelled { get; internal set; }

		public bool HoldPosition { get; set; }

		public string MotionState { get; internal set; } = "Advancing";
	}
}
