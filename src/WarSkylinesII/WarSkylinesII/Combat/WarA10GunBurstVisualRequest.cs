using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarA10GunBurstVisualRequest : IComponentData, IQueryTypeParameter
	{
		public int OwnerRuntimeId;

		public float3 Origin;

		public float3 TargetPoint;

		public float Scale;
	}
}
