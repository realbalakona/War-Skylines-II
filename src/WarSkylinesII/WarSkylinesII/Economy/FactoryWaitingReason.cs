namespace WarSkylinesII.Economy
{
	public enum FactoryWaitingReason : byte
	{
		None,
		TargetReached,
		Retooling,
		NoRoadAccess,
		NoElectricity,
		UpkeepUnpaid,
		MaterialsUnavailable,
		NoWater,
		NoSewage,
		AwaitingDelivery
	}
}
