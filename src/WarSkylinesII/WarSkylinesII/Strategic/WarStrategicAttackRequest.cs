using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Strategic
{
	public struct WarStrategicAttackRequest : IComponentData, IQueryTypeParameter
	{
		public FixedString64Bytes PackageId;

		public float3 Anchor;

		public float3 Direction;
	}
}
