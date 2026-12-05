using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarGunImpactFlashRequest : IComponentData, IQueryTypeParameter
	{
		public float3 Position;

		public GunOwnerKind OwnerKind;

		public float Scale;
	}
}
