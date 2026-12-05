using System.Numerics;

namespace GroundInvasion
{
	public sealed class GroundRaidBounds
	{
		public float MinX;

		public float MaxX;

		public float MinZ;

		public float MaxZ;

		public bool Valid
		{
			get
			{
				if (GroundApproachRuntime.Finite(new Vector3(MinX, MaxX, MinZ)) && !float.IsNaN(MaxZ) && !float.IsInfinity(MaxZ) && MaxX - MinX > 40f)
				{
					return MaxZ - MinZ > 40f;
				}
				return false;
			}
		}
	}
}
