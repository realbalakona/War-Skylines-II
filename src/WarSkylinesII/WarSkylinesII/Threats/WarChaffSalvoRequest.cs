using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct WarChaffSalvoRequest : IComponentData, IQueryTypeParameter
	{
		public int OwnerRuntimeId;

		public float3 Position;

		public float3 AircraftVelocity;

		public float EvasionSign;

		public byte StrandCount;
	}
}
