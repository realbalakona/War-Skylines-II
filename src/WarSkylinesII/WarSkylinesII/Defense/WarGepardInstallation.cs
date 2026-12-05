using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarGepardInstallation : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public DefenseCombatState State;

		public int Ammo;

		public int MagazineCapacity;

		public float EngagementRange;

		public float ProjectileSpeed;

		public float BurstCooldown;

		public float CooldownRemaining;

		public Entity Target;

		public int TargetRuntimeId;

		public int BurstsFired;

		public int ConfirmedHits;

		public int ConfirmedKills;
	}
}
