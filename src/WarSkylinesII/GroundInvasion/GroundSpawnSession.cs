using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundSpawnSession
	{
		public readonly List<Vector3> Roads = new List<Vector3>();

		public GroundSpawnReport Last;
	}
}
