using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarImpactVisualRequest : IComponentData, IQueryTypeParameter
	{
		public float3 Position;

		public float Scale;

		public WarImpactVisualKind Kind;

		public byte VanillaFireRequested;
	}
}
