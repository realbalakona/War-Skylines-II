using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class GroundApproachSession
	{
		internal double NextPlan;

		internal double LastNow;

		public int RouteCalls;

		public int ExpandedNodes;

		internal readonly List<GroundUnitMotion> Assigned = new List<GroundUnitMotion>();
	}
}
