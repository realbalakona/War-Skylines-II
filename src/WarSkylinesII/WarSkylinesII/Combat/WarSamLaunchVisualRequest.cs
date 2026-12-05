using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarSamLaunchVisualRequest : IComponentData, IQueryTypeParameter
	{
		public float3 Position;

		public float3 Direction;

		public int OwnerRuntimeId;
	}
}
