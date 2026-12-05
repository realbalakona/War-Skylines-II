using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct ThreatMotion : IComponentData, IQueryTypeParameter
	{
		public float3 Velocity;

		public float3 Destination;

		public float Speed;

		public float DistanceRemaining;
	}
}
