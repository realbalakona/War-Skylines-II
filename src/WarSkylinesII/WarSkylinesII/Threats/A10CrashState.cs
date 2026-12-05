using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct A10CrashState : IComponentData, IQueryTypeParameter
	{
		public quaternion Rotation;

		public float3 AngularVelocityDegrees;

		public float GroundHeight;

		public float SecondsSinceHit;

		public float SecondsSinceImpact;

		public int KillerRuntimeId;

		public byte Impacted;

		public byte ImpactedOnWater;
	}
}
