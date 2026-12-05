using System.Collections.Generic;
using WarSkylinesII.Core;

namespace WarSkylinesII.Conflict
{
	public static class AttackPackageRegistry
	{
		private static readonly Dictionary<string, AttackPackageProfile> Profiles = new Dictionary<string, AttackPackageProfile>();

		public static IEnumerable<AttackPackageProfile> All => Profiles.Values;

		public static bool TryGet(string id, out AttackPackageProfile profile)
		{
			return Profiles.TryGetValue(id, out profile);
		}

		public static void ResetToBuiltIns()
		{
			Profiles.Clear();
			AttackPackageProfile attackPackageProfile = new AttackPackageProfile();
			attackPackageProfile.Id = "minor_incursion";
			attackPackageProfile.DisplayName = "Minor Incursion";
			attackPackageProfile.MinimumPhase = ConflictPhase.Tension;
			attackPackageProfile.MinimumIntensity = 0f;
			attackPackageProfile.EscalationGroupsEnabled = false;
			attackPackageProfile.MaxGroups = 1;
			attackPackageProfile.Entries = new AttackPackageEntry[1]
			{
				new AttackPackageEntry
				{
					ThreatProfileId = "shahed136",
					Count = 2,
					InitialDelaySeconds = 0f,
					IntervalSeconds = 1.25f,
					SwarmCohorts = true
				}
			};
			Register(attackPackageProfile);
			attackPackageProfile = new AttackPackageProfile();
			attackPackageProfile.Id = "drone_raid";
			attackPackageProfile.DisplayName = "Drone Raid";
			attackPackageProfile.MinimumPhase = ConflictPhase.Tension;
			attackPackageProfile.MinimumIntensity = 0f;
			attackPackageProfile.EscalationGroupsEnabled = true;
			attackPackageProfile.MaxGroups = 4;
			attackPackageProfile.Entries = new AttackPackageEntry[2]
			{
				new AttackPackageEntry
				{
					ThreatProfileId = "shahed238",
					Count = 6,
					InitialDelaySeconds = 0f,
					IntervalSeconds = 0.34f,
					SwarmCohorts = true
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "shahed136",
					Count = 12,
					InitialDelaySeconds = 0.1f,
					IntervalSeconds = 0.18f,
					SwarmCohorts = true
				}
			};
			Register(attackPackageProfile);
			attackPackageProfile = new AttackPackageProfile();
			attackPackageProfile.Id = "air_strike";
			attackPackageProfile.DisplayName = "Air Strike";
			attackPackageProfile.MinimumPhase = ConflictPhase.LimitedConflict;
			attackPackageProfile.MinimumIntensity = 0.2f;
			attackPackageProfile.EscalationGroupsEnabled = true;
			attackPackageProfile.MaxGroups = 4;
			attackPackageProfile.Entries = new AttackPackageEntry[4]
			{
				new AttackPackageEntry
				{
					ThreatProfileId = "a10",
					Count = 2,
					InitialDelaySeconds = 0f,
					IntervalSeconds = 2.8f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "glide_bomb",
					Count = 2,
					InitialDelaySeconds = 5f,
					IntervalSeconds = 3.5f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "shahed238",
					Count = 2,
					InitialDelaySeconds = 0.6f,
					IntervalSeconds = 0.55f,
					SwarmCohorts = true
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "shahed136",
					Count = 6,
					InitialDelaySeconds = 0.9f,
					IntervalSeconds = 0.42f,
					SwarmCohorts = true
				}
			};
			Register(attackPackageProfile);
			attackPackageProfile = new AttackPackageProfile();
			attackPackageProfile.Id = "missile_strike";
			attackPackageProfile.DisplayName = "Missile Strike";
			attackPackageProfile.MinimumPhase = ConflictPhase.Escalation;
			attackPackageProfile.MinimumIntensity = 0.4f;
			attackPackageProfile.EscalationGroupsEnabled = true;
			attackPackageProfile.MaxGroups = 4;
			attackPackageProfile.Entries = new AttackPackageEntry[3]
			{
				new AttackPackageEntry
				{
					ThreatProfileId = "cruise_missile",
					Count = 3,
					InitialDelaySeconds = 0.4f,
					IntervalSeconds = 2.1f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "ballistic_missile",
					Count = 4,
					InitialDelaySeconds = 0f,
					IntervalSeconds = 1.35f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "hypersonic_missile",
					Count = 2,
					InitialDelaySeconds = 1.1f,
					IntervalSeconds = 1.65f
				}
			};
			Register(attackPackageProfile);
			attackPackageProfile = new AttackPackageProfile();
			attackPackageProfile.Id = "combined_strike";
			attackPackageProfile.DisplayName = "Combined Strike";
			attackPackageProfile.MinimumPhase = ConflictPhase.MajorConflict;
			attackPackageProfile.MinimumIntensity = 0.65f;
			attackPackageProfile.EscalationGroupsEnabled = true;
			attackPackageProfile.MaxGroups = 4;
			attackPackageProfile.Entries = new AttackPackageEntry[7]
			{
				new AttackPackageEntry
				{
					ThreatProfileId = "shahed238",
					Count = 6,
					InitialDelaySeconds = 0f,
					IntervalSeconds = 0.36f,
					SwarmCohorts = true
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "shahed136",
					Count = 6,
					InitialDelaySeconds = 0.25f,
					IntervalSeconds = 0.28f,
					SwarmCohorts = true
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "a10",
					Count = 2,
					InitialDelaySeconds = 1.4f,
					IntervalSeconds = 3f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "glide_bomb",
					Count = 2,
					InitialDelaySeconds = 5f,
					IntervalSeconds = 3.5f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "cruise_missile",
					Count = 2,
					InitialDelaySeconds = 1.6f,
					IntervalSeconds = 2.4f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "ballistic_missile",
					Count = 2,
					InitialDelaySeconds = 2.2f,
					IntervalSeconds = 1.6f
				},
				new AttackPackageEntry
				{
					ThreatProfileId = "hypersonic_missile",
					Count = 1,
					InitialDelaySeconds = 3.2f,
					IntervalSeconds = 2f
				}
			};
			Register(attackPackageProfile);
		}

		public static void Register(AttackPackageProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				Profiles[profile.Id] = profile;
			}
		}
	}
}
