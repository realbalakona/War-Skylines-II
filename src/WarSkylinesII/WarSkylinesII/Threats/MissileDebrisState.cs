using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct MissileDebrisState : IComponentData, IQueryTypeParameter
	{
		public quaternion Rotation;

		public float3 AngularVelocityDegrees;

		public float SecondsSinceHit;

		public float SecondsSinceImpact;

		public int KillerRuntimeId;

		public byte Impacted;
	}
}
