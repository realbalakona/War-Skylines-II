using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct TerrainFlightNavigation : IComponentData, IQueryTypeParameter
	{
		public float DesiredAltitude;

		public float MinimumAltitude;

		public float3 AvoidanceBias;

		public float NextSampleTime;

		public byte Valid;
	}
}
