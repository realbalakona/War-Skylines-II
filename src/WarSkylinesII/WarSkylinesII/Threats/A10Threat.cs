using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct A10Threat : IComponentData, IQueryTypeParameter
	{
		public float BankDegrees;

		public float VerticalResponse;

		public A10FlightPhase Phase;

		public float3 AttackPoint;

		public float3 GroundTarget;

		public float3 EgressPoint;

		public float3 DefensiveBreakPoint;

		public float3 RepositionPoint;

		public float PhaseClock;

		public byte GunBurstsFired;

		public byte RocketsFired;

		public byte ReattackAttempts;

		public byte MaxReattackAttempts;

		public byte AttackPassesCompleted;

		public byte TargetsDestroyed;
	}
}
