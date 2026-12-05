using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct AircraftDefensiveState : IComponentData, IQueryTypeParameter
	{
		public float EvasionTimeRemaining;

		public float EvasionClock;

		public float FlareCooldownRemaining;

		public float ChaffCooldownRemaining;

		public float ThreatWarningCooldown;

		public float EvasionSign;

		public float3 PrimaryThreatPosition;

		public float NearestMissileDistance;

		public byte FlareSalvosRemaining;

		public byte ChaffSalvosRemaining;

		public byte IncomingMissileCount;

		public byte BreakAttackRequested;
	}
}
