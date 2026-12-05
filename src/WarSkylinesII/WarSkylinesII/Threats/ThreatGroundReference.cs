using Unity.Entities;

namespace WarSkylinesII.Threats
{
	public struct ThreatGroundReference : IComponentData, IQueryTypeParameter
	{
		public float Height;
	}
}
