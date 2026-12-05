using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarAirInterceptionVisualRequest : IComponentData, IQueryTypeParameter
	{
		public float3 Position;

		public float Scale;

		public int MissileRuntimeId;

		public int ThreatRuntimeId;
	}
}
