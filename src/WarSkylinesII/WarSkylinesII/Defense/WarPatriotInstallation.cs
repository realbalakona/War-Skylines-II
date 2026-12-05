using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarPatriotInstallation : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public PatriotState State;

		public int Ammo;

		public int MagazineCapacity;

		public float EngagementRange;

		public float MinimumRange;

		public float MissileSpeed;

		public float CooldownRemaining;

		public float CooldownSeconds;

		public Entity Target;

		public int TargetRuntimeId;

		public int MissilesFired;

		public int ConfirmedHits;

		public int ConfirmedKills;
	}
}
