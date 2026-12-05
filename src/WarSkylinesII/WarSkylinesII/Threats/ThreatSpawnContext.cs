using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct ThreatSpawnContext
	{
		public float3 Anchor;

		public float3 Direction;

		public int WaveNumber;

		public int SequenceIndex;

		public bool SwarmCohorts;

		public int SwarmSeed;

		public int SwarmSlot;
	}
}
