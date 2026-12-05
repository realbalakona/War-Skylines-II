using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarPantsirInstallation : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public AdvancedDefenseState State;

		public int MissileAmmo;

		public int MissileCapacity;

		public int GunAmmo;

		public int GunCapacity;

		public float MissileRange;

		public float GunRange;

		public float MissileCooldownRemaining;

		public float GunCooldownRemaining;

		public float MissileCooldownSeconds;

		public float GunCooldownSeconds;

		public int MissilesFired;

		public int GunBurstsFired;

		public int ConfirmedHits;

		public int ConfirmedKills;

		public Entity Target;

		public int TargetRuntimeId;
	}
}
