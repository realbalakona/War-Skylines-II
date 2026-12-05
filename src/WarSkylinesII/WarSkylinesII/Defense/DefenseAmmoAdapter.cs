namespace WarSkylinesII.Defense
{
	public sealed class DefenseAmmoAdapter
	{
		public DefenseAmmoReadHandler Read;

		public DefenseAmmoRefillHandler Refill;

		public DefenseAmmoSupplyHandler ApplySupply;

		public DefenseEngagementReadHandler IsEngaged;

		public DefenseStandDownHandler StandDown;
	}
}
