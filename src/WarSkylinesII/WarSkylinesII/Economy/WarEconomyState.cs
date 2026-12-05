using Unity.Entities;

namespace WarSkylinesII.Economy
{
	public struct WarEconomyState : IComponentData, IQueryTypeParameter
	{
		public WarEconomyMode Mode;

		public float MilitaryTaxAllocationPercent;

		public byte CityTreasuryBridgeReady;

		public byte TaxTelemetryReady;

		public byte MonthBaselineReady;

		public byte HourBaselineReady;

		public long LastObservedCityTreasury;

		public long LastObservedTaxRevenue;

		public long CurrentMonthlyMilitaryTaxAllocation;

		public long LastMilitaryTaxTransfer;

		public long TotalMilitaryTaxAllocated;

		public long NationalDefenseSupportLastAward;

		public int LastObservedMonthKey;

		public long LastObservedMilitaryTaxHourKey;

		public double MilitaryTaxHourlyRemainder;

		public float SampleAccumulatorSeconds;

		public byte NativeUpkeepBridgeReady;

		public int NativeMilitaryUpkeepMonthly;

		public int NativeSettlementSlices;

		public long NativeDebitPending;
	}
}
