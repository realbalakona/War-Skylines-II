using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
	public interface IGroundPreferredRoutes
	{
		bool TryPreferredRoute(Vector3 start, Vector3 goal, float radius, out List<Vector3> route);
	}
}
