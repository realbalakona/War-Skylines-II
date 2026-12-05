using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarRadarInstallation : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public RadarState State;

		public float DetectionRange;

		public float TrackRange;

		public float ClassificationRange;
	}
}
