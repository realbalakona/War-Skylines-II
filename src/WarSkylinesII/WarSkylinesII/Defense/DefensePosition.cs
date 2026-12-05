using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public struct DefensePosition : IComponentData, IQueryTypeParameter
	{
		public float3 Value;
	}
}
