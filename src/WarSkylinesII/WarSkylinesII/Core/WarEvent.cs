using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Core
{
	public struct WarEvent : IComponentData, IQueryTypeParameter
	{
		public WarEventType Type;

		public int SubjectId;

		public int RelatedId;

		public float3 Position;

		public float Value;

		public int Wave;
	}
}
