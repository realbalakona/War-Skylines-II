using WarSkylinesII.Core;

namespace WarSkylinesII.Conflict
{
	public sealed class AttackPackageProfile
	{
		public string Id;

		public string DisplayName;

		public ConflictPhase MinimumPhase;

		public float MinimumIntensity;

		public AttackPackageEntry[] Entries;

		public bool EscalationGroupsEnabled;

		public byte MaxGroups;
	}
}
