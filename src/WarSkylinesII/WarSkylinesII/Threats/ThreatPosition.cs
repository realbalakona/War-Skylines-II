using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct ThreatPosition : IComponentData, IQueryTypeParameter
	{
		public float3 Value;
	}
}
