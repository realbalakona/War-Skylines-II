using Unity.Entities;

namespace WarSkylinesII.Threats
{
	public struct ShahedSwarmMember : IComponentData, IQueryTypeParameter
	{
		public int WaveNumber;

		public int SlotIndex;

		public float Phase;

		public float WeaveStrength;

		public float WeaveFrequency;

		public float AltitudeStrength;
	}
}
