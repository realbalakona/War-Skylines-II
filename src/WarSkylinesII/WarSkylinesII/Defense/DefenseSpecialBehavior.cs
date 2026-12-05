using System;

namespace WarSkylinesII.Defense
{
	[Flags]
	public enum DefenseSpecialBehavior : ushort
	{
		None = 0,
		LongRangeEarlyWarning = 1,
		RadarDirectedGun = 2,
		TerminalDefense = 4,
		HybridWeaponSelection = 8,
		AmmoConservation = 0x10,
		SharedTargetReservation = 0x20,
		BallisticInterceptor = 0x40,
		HypersonicInterceptor = 0x80,
		ThreatReservation = 0x100,
		FutureWaveAwareness = 0x200,
		AirburstOptimization = 0x400,
		SmallDroneOptimization = 0x800,
		TrajectoryFiltering = 0x1000,
		PassiveSensor = 0x2000,
		NetworkDependent = 0x4000
	}
}
