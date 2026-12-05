using System.Numerics;

namespace GroundInvasion
{
	public interface IGroundTerrain
	{
		int Revision { get; }

		bool TrySample(Vector3 position, float clearanceRadius, out GroundTerrainSample sample);
	}
}
