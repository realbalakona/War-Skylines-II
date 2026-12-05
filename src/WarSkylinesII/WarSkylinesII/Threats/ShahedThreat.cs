using Unity.Entities;

namespace WarSkylinesII.Threats
{
	public struct ShahedThreat : IComponentData, IQueryTypeParameter
	{
		public ShahedVariant Variant;
	}
}
