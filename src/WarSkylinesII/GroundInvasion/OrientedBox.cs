using System.Numerics;

namespace GroundInvasion
{
	public struct OrientedBox
	{
		public int EntityId;

		public HitPart Part;

		public Vector3 Center;

		public Vector3 HalfExtents;

		public Quaternion Rotation;

		public OrientedBox(int entityId, HitPart part, Vector3 center, Vector3 halfExtents, Quaternion rotation)
		{
			EntityId = entityId;
			Part = part;
			Center = center;
			HalfExtents = halfExtents;
			Rotation = rotation;
		}
	}
}
