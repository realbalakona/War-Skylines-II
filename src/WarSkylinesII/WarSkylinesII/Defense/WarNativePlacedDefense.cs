using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarNativePlacedDefense : IComponentData, IQueryTypeParameter
	{
		public NativeDefensePlacementKind Kind;
	}
}
