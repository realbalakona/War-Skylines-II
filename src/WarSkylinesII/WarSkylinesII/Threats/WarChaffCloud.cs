using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct WarChaffCloud : IComponentData, IQueryTypeParameter
	{
		public int OwnerRuntimeId;

		public Entity Owner;

		public float3 Position;

		public float3 Velocity;

		public float LifeRemaining;

		public float Strength;

		public float Radius;
	}
}
