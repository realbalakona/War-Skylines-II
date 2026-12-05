using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarCramInstallation : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public AdvancedDefenseState State;

		public int GunAmmo;

		public int GunCapacity;

		public float GunRange;

		public float GunCooldownRemaining;

		public float GunCooldownSeconds;

		public float AudioCooldownRemaining;

		public int GunBurstsFired;

		public int ConfirmedHits;

		public int ConfirmedKills;

		public Entity Target;

		public int TargetRuntimeId;
	}
}
