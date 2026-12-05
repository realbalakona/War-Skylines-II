using Unity.Entities;

namespace WarSkylinesII.Threats
{
	public struct RadarContact : IComponentData, IQueryTypeParameter
	{
		public RadarContactState State;

		public int RadarRuntimeId;

		public float Distance;

		public float TrackQuality;

		public float SecondsObserved;
	}
}
