using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Conflict
{
	public struct WarAttackPackageRequest : IComponentData, IQueryTypeParameter
	{
		public FixedString64Bytes PackageId;

		public float3 Anchor;

		public float3 Direction;
	}
}
