using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Threats
{
	public struct WarThreat : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public int WaveNumber;

		public ThreatKind Kind;

		public ThreatClass Class;

		public FixedString64Bytes ProfileId;

		public ThreatFlightState State;

		public float RadarSignature;

		public float Durability;
	}
}
