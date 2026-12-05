using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarLogisticsState : IComponentData, IQueryTypeParameter
	{
		public byte AutoResupplyEnabled;

		public int ActiveResupplies;

		public int CompletedResupplies;

		public int CompletedPurchases;

		public int FailedPurchases;

		public long LastWaveReward;
	}
}
