using System.Numerics;

namespace GroundInvasion
{
	public struct HitResult
	{
		public int EntityId;

		public HitPart Part;

		public HitFace Face;

		public Vector3 Point;

		public Vector3 Normal;

		public float Fraction;
	}
}
