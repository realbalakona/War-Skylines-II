using Unity.Entities;

namespace WarSkylinesII.Core
{
	public struct WarState : IComponentData, IQueryTypeParameter
	{
		public int SchemaVersion;

		public ConflictPhase Phase;

		public float Intensity;

		public int WaveNumber;

		public double WarElapsedSeconds;

		public long MilitaryFunds;

		public int TotalManpower;

		public int AssignedManpower;

		public int DefenseRating;

		public byte ActiveAttack;
	}
}
