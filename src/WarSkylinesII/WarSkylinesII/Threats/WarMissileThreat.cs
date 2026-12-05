using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Threats
{
	public struct WarMissileThreat : IComponentData, IQueryTypeParameter
	{
		public MissileThreatVariant Variant;

		public float3 Start;

		public float3 Control;

		public float3 ImpactPoint;

		public float Progress;

		public float Duration;

		public float ApproximatePathLength;

		public float CruiseSpeed;

		public float DistanceTravelled;

		public byte TerminalApproach;
	}
}
