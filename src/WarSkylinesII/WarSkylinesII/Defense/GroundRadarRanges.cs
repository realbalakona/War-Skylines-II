namespace WarSkylinesII.Defense
{
	public struct GroundRadarRanges
	{
		public float Detection;

		public float Track;

		public float Classification;

		public GroundRadarRanges(float detection, float track, float classification)
		{
			Detection = detection;
			Track = track;
			Classification = classification;
		}
	}
}
