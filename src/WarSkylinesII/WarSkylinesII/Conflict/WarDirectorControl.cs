using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Conflict
{
	public struct WarDirectorControl : IComponentData, IQueryTypeParameter
	{
		public byte Enabled;

		public float3 Anchor;

		public float3 Direction;

		public float NextAttackSeconds;

		public long NextAttackHourKey;

		public long LastObservedHourKey;

		public int AutomaticWavesQueued;
	}
}
