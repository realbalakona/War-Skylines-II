using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundApproachState
	{
		public int TargetId;

		public int Plans;

		public int FailedPlans;

		public GroundTargetClass Class;

		public Vector3 TargetPosition;

		public Vector3 Goal;

		public bool Active;

		public double NextAttempt;

		public double Started;

		public double LastProgress;

		public double NextCornerCheck;

		public float BestDistance;

		public float FiringRange;

		internal readonly Dictionary<int, double> Rejected = new Dictionary<int, double>();

		internal List<Vector3> PreviousRoute;

		internal int PreviousWaypoint;
	}
}
