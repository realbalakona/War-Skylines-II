using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarA10Rocket : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public int OwnerRuntimeId;

		public Entity Owner;

		public Entity PrimaryTarget;

		public float3 Position;

		public float3 PreviousPosition;

		public float3 Velocity;

		public float3 TargetPoint;

		public float LifeRemaining;
	}
}
