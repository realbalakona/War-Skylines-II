using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Targeting
{
	public struct WarStrategicTargetAssignment : IComponentData, IQueryTypeParameter
	{
		public Entity Target;

		public float3 Position;

		public StrategicTargetKind Kind;

		public FixedString64Bytes Name;
	}
}
