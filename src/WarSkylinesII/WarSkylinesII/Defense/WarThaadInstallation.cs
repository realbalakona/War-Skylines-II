using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarThaadInstallation : IComponentData, IQueryTypeParameter
	{
		public int RuntimeId;

		public AdvancedDefenseState State;

		public int MissileAmmo;

		public int MissileCapacity;

		public float EngagementRange;

		public float CooldownRemaining;

		public float CooldownSeconds;

		public int MissilesFired;

		public int ConfirmedHits;

		public int ConfirmedKills;

		public Entity Target;

		public int TargetRuntimeId;
	}
}
