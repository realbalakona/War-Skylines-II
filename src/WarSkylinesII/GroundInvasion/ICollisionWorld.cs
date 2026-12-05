using System.Numerics;

namespace GroundInvasion
{
	public interface ICollisionWorld
	{
		bool Sweep(Vector3 start, Vector3 end, float radius, int ignoredEntityId, out HitResult hit);
	}
}
