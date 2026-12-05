namespace WarSkylinesII.Threats
{
	public enum ThreatKind : byte
	{
		Shahed = 1,
		A10 = 2,
		CruiseMissile = 3,
		BallisticMissile = 4,
		HypersonicMissile = 5,
		Hypersonic = HypersonicMissile,
		GroundUnit = 6,
		GlideBomb = 7,
		Custom = 250
	}
}
