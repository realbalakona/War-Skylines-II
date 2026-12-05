using Unity.Entities;

namespace WarSkylinesII.Conflict
{
	public struct WarThreatWaveGroup : IComponentData, IQueryTypeParameter
	{
		public int Wave;

		public int GroupIndex;
	}
}
