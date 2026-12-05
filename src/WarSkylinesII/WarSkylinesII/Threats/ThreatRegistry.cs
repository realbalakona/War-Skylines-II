using System.Collections.Generic;

namespace WarSkylinesII.Threats
{
	public static class ThreatRegistry
	{
		private static readonly Dictionary<string, ThreatProfile> Profiles = new Dictionary<string, ThreatProfile>();

		private static int s_revision;

		public static IEnumerable<ThreatProfile> All => Profiles.Values;

		public static int Revision => s_revision;

		public static bool TryGet(string id, out ThreatProfile profile)
		{
			return Profiles.TryGetValue(id, out profile);
		}

		public static void ResetToBuiltIns()
		{
			Profiles.Clear();
			Register(new ThreatProfile
			{
				Id = "glide_bomb",
				ExternalPrefabName = "fab500umpkws2",
				DisplayName = "Glide Bomb",
				Kind = ThreatKind.GlideBomb,
				Class = ThreatClass.CruiseMissile,
				CruiseSpeed = 210f,
				StrategicCruiseSpeedKmh = 756f,
				RadarSignature = 0.18f,
				Durability = 0.8f
			});
			Register(new ThreatProfile
			{
				Id = "cruise_missile",
				ExternalPrefabName = "kh101ws2",
				DisplayName = "Cruise Missile",
				Kind = ThreatKind.CruiseMissile,
				Class = ThreatClass.CruiseMissile,
				CruiseSpeed = 310f,
				StrategicCruiseSpeedKmh = 1116f,
				RadarSignature = 0.28f,
				Durability = 1f
			});
			Register(new ThreatProfile
			{
				Id = "shahed136",
				DisplayName = "Shahed-136",
				Kind = ThreatKind.Shahed,
				Class = ThreatClass.Drone,
				CruiseSpeed = 52.8f,
				StrategicCruiseSpeedKmh = 190f,
				RadarSignature = 0.35f,
				Durability = 1f
			});
			Register(new ThreatProfile
			{
				Id = "shahed238",
				DisplayName = "Shahed-238",
				Kind = ThreatKind.Shahed,
				Class = ThreatClass.Drone,
				CruiseSpeed = 150f,
				StrategicCruiseSpeedKmh = 540f,
				RadarSignature = 0.35f,
				Durability = 1f
			});
			Register(new ThreatProfile
			{
				Id = "shahed",
				DisplayName = "Shahed-136",
				Kind = ThreatKind.Shahed,
				Class = ThreatClass.Drone,
				CruiseSpeed = 52.8f,
				StrategicCruiseSpeedKmh = 190f,
				RadarSignature = 0.35f,
				Durability = 1f
			});
			Register(new ThreatProfile
			{
				Id = "a10",
				DisplayName = "A-10",
				Kind = ThreatKind.A10,
				Class = ThreatClass.Aircraft,
				CruiseSpeed = 412.5f,
				StrategicCruiseSpeedKmh = 650f,
				RadarSignature = 1f,
				Durability = 4f,
				EvasionTopSpeed = 545f,
				EvasionBankLimitDegrees = 78f,
				EvasionLateralStrength = 0.64f,
				EvasionVerticalStrength = 0.2f,
				DefensiveBreakDistance = 3400f,
				DefensiveBreakDuration = 5.8f,
				ReattackOrbitRadius = 3100f,
				ReattackAngleDegrees = 118f,
				MaxReattackPasses = 2,
				FlareSalvos = 8,
				ChaffSalvos = 4
			});
			Register(new ThreatProfile
			{
				Id = "ballistic_missile",
				DisplayName = "Ballistic Missile",
				Kind = ThreatKind.BallisticMissile,
				Class = ThreatClass.BallisticMissile,
				CruiseSpeed = 600f,
				StrategicCruiseSpeedKmh = 4500f,
				RadarSignature = 1.15f,
				Durability = 1f,
				ExternalPrefabName = "mim104missile",
				ExternalVisualYawDegrees = 0f,
				ExternalVisualPitchDegrees = 0f,
				ExternalVisualRollDegrees = 0f
			});
			Register(new ThreatProfile
			{
				Id = "hypersonic_missile",
				DisplayName = "Hypersonic Missile",
				Kind = ThreatKind.HypersonicMissile,
				Class = ThreatClass.Hypersonic,
				CruiseSpeed = 900f,
				StrategicCruiseSpeedKmh = 9000f,
				RadarSignature = 0.82f,
				Durability = 1f,
				ExternalPrefabName = "rgm90halbardws2",
				ExternalVisualYawDegrees = 0f,
				ExternalVisualPitchDegrees = 0f,
				ExternalVisualRollDegrees = 0f
			});
		}

		public static void Register(ThreatProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				Profiles[profile.Id] = profile;
				s_revision++;
			}
		}
	}
}
