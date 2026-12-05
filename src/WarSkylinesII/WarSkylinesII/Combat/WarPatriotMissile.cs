using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarPatriotMissile : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public int OwnerRuntimeId;

		public int TargetRuntimeId;

		public Entity Owner;

		public Entity Target;

		public float3 Position;

		public float3 PreviousPosition;

		public float3 Velocity;

		public float3 LaunchPosition;

		public float Speed;

		public float MaxTurnRateDegrees;

		public float HitRadius;

		public float3 AccuracyAimOffset;

		public float LifeRemaining;

		public float EngagementAge;

		public float SmokeTimer;

		public float PhaseTime;

		public float BoostDuration;

		public float PitchOverDuration;

		public float LoftHeight;

		public PatriotMissileFlightPhase FlightPhase;

		public byte GuidanceLost;

		public float GuidanceLostSeconds;

		public byte ChaffDistracted;

		public float ChaffHoldRemaining;

		public float3 ChaffAimPoint;
	}
}
