using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class GroundAssignmentSession
	{
		internal sealed class Lease
		{
			internal int TargetId;

			internal double Until;
		}

		internal readonly Dictionary<GroundVehicle, Lease> Leases = new Dictionary<GroundVehicle, Lease>();

		internal readonly Dictionary<int, int> Claims = new Dictionary<int, int>();

		internal double Now;
	}
}
