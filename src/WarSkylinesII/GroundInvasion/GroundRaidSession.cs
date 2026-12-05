using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class GroundRaidSession
	{
		public GroundRaidBounds Bounds;

		public readonly List<GroundRaidUnit> Units = new List<GroundRaidUnit>();

		public bool Retreating;

		public double Hours;

		public double LastHours;

		public double ElapsedHours;

		public double NextPlan;

		public int RouteCalls;

		public int ExpandedNodes;

		public int Exited;

		internal GroundVehicle FirstVehicle;
	}
}
