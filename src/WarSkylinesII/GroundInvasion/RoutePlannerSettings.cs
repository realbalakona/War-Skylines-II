using System;

namespace GroundInvasion
{
	public sealed class RoutePlannerSettings
	{
		public float CellSize { get; set; } = 12f;

		public float SearchPadding { get; set; } = 96f;

		public float SegmentSampleSpacing { get; set; } = 2f;

		public float MaximumSlopeDegrees { get; set; } = 25f;

		public int MaximumGridSpan { get; set; } = 256;

		public int MaximumExpandedNodes { get; set; } = 12000;

		public int MaximumCachedSamples { get; set; } = 40000;

		public int MaximumSegmentSamples { get; set; } = 4096;

		public void Validate()
		{
			PhysicsNumbers.Positive(CellSize, "CellSize");
			PhysicsNumbers.Nonnegative(SearchPadding, "SearchPadding");
			PhysicsNumbers.Positive(SegmentSampleSpacing, "SegmentSampleSpacing");
			PhysicsNumbers.Nonnegative(MaximumSlopeDegrees, "MaximumSlopeDegrees");
			if (CellSize < 1f || CellSize > 100f || SearchPadding > 1000f || SegmentSampleSpacing < 0.1f || SegmentSampleSpacing > 5f || MaximumSlopeDegrees > 60f || MaximumGridSpan < 4 || MaximumGridSpan > 512 || MaximumExpandedNodes < 1 || MaximumExpandedNodes > 100000 || MaximumCachedSamples < 16 || MaximumCachedSamples > 250000 || MaximumSegmentSamples < 2 || MaximumSegmentSamples > 16384)
			{
				throw new ArgumentOutOfRangeException("settings", "Navigation settings exceed the bounded gameplay budget.");
			}
		}
	}
}
