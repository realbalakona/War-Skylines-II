using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	public struct WarGunProjectile : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public int OwnerRuntimeId;

		public int TargetRuntimeId;

		public GunOwnerKind OwnerKind;

		public Entity Owner;

		public Entity Target;

		public float3 Position;

		public float3 PreviousPosition;

		public float3 Velocity;

		public float Damage;

		public float HitRadius;

		public float LifeRemaining;

		public float DistanceTravelled;

		public float MaxTravelDistance;

		public byte AirburstMode;
	}
}
