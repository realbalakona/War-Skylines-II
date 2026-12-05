using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundCorridorSession
	{
		public readonly List<Vector3> Roads = new List<Vector3>();

		internal readonly HashSet<GroundVehicle> Initialized = new HashSet<GroundVehicle>();

		internal double NextInitial;

		public int PlannedCalls;

		public int AlternativeRoutes;

		public int FallbackRoutes;
	}
}
