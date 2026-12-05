using System.Collections.Generic;
using WarSkylinesII.GroundIntegration;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Defense
{
	public static class DefenseRegistry
	{
		private static readonly Dictionary<string, DefenseProfile> Profiles = new Dictionary<string, DefenseProfile>();

		private static int s_revision;

		public static IEnumerable<DefenseProfile> All => Profiles.Values;

		public static int Revision => s_revision;

		public static bool TryGet(string id, out DefenseProfile profile)
		{
			return Profiles.TryGetValue(id, out profile);
		}

		public static void ResetToBuiltIns()
		{
			Profiles.Clear();
			GroundInvasionSystem.GroundArmoredModelDriver.RegisterDefense();
			Register(new DefenseProfile
			{
				Id = "stationary_tow",
				DisplayName = "Stationary TOW",
				ClassName = "Anti-tank emplacement",
				Tag = "GROUND_AT",
				Type = DefenseProfileType.Missile,
				Tier = 1,
				SourceModId = "WarSkylinesII",
				WeaponIds = new string[0],
				PurchaseCost = 35000L,
				AcquisitionCostHard = 105000L,
				AcquisitionPrerequisites = new string[0],
				Description = "Fixed-position guided anti-tank launcher. Requires line of sight. Saved with this city."
			});
			DefenseProfile defenseProfile = new DefenseProfile();
			defenseProfile.Id = "m1167_tow";
			defenseProfile.DisplayName = "M1167 TOW";
			defenseProfile.ClassName = "Vehicle-mounted anti-tank emplacement";
			defenseProfile.Tag = "GROUND_AT";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 2;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.WeaponIds = new string[0];
			defenseProfile.PurchaseCost = 95000L;
			defenseProfile.AcquisitionCostHard = 285000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "stationary_tow" };
			defenseProfile.Description = "Vehicle-mounted TOW defending its placed position. Driving orders are not available.";
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "early_warning_radar";
			defenseProfile.DisplayName = "Giraffe AMB";
			defenseProfile.ClassName = "Early Warning Radar";
			defenseProfile.Tag = "RADAR";
			defenseProfile.Type = DefenseProfileType.Radar;
			defenseProfile.Tier = 1;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "giraffeambws2",
				CokFile = "giraffeambws2_61732dff31ae04a61b178fce21c53641.cok",
				CidFile = "giraffeambws2_61732dff31ae04a61b178fce21c53641.cok.cid"
			};
			defenseProfile.WeaponIds = new string[0];
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.Hypersonic
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.LongRangeEarlyWarning | DefenseSpecialBehavior.FutureWaveAwareness;
			defenseProfile.CrewRequired = 6;
			defenseProfile.PurchaseCost = 175000L;
			defenseProfile.AcquisitionCostHard = 525000L;
			defenseProfile.AcquisitionPrerequisites = new string[0];
			defenseProfile.RadarRange = 30000f;
			defenseProfile.TrackRange = 26000f;
			defenseProfile.ClassificationRange = 21000f;
			defenseProfile.ResupplyCost = 0L;
			defenseProfile.ResupplySeconds = 0f;
			defenseProfile.AutoResupplyThreshold = 0f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "trml4d";
			defenseProfile.DisplayName = "TRML-4D";
			defenseProfile.ClassName = "Early Warning Radar";
			defenseProfile.Tag = "RADAR";
			defenseProfile.Type = DefenseProfileType.Radar;
			defenseProfile.Tier = 2;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "trml4dws2",
				CokFile = "trml4dws2_1290505e06c72acbe4408dd8fa302aa5.cok",
				CidFile = "trml4dws2_1290505e06c72acbe4408dd8fa302aa5.cok.cid"
			};
			defenseProfile.WeaponIds = new string[0];
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.Hypersonic
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.LongRangeEarlyWarning | DefenseSpecialBehavior.FutureWaveAwareness;
			defenseProfile.CrewRequired = 8;
			defenseProfile.PurchaseCost = 275000L;
			defenseProfile.AcquisitionCostHard = 825000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "early_warning_radar" };
			defenseProfile.RadarRange = 42000f;
			defenseProfile.TrackRange = 36000f;
			defenseProfile.ClassificationRange = 30000f;
			defenseProfile.ResupplyCost = 0L;
			defenseProfile.ResupplySeconds = 0f;
			defenseProfile.AutoResupplyThreshold = 0f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "zu23";
			defenseProfile.DisplayName = "ZU-23-2";
			defenseProfile.ClassName = "Towed Anti-Aircraft Gun";
			defenseProfile.Tag = "AA_GUN";
			defenseProfile.Type = DefenseProfileType.Gun;
			defenseProfile.Tier = 1;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "zu23ws2",
				CokFile = "zu23ws2_9720d22f07852908188abea46852c413.cok",
				CidFile = "zu23ws2_9720d22f07852908188abea46852c413.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "zu23_23mm" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.None;
			defenseProfile.CrewRequired = 4;
			defenseProfile.PurchaseCost = 30000L;
			defenseProfile.AcquisitionCostHard = 90000L;
			defenseProfile.AcquisitionPrerequisites = new string[0];
			defenseProfile.RadarRange = 0f;
			defenseProfile.TrackRange = 1650f;
			defenseProfile.ClassificationRange = 900f;
			defenseProfile.ResupplyCost = 1200L;
			defenseProfile.ResupplySeconds = 5f;
			defenseProfile.AutoResupplyThreshold = 0.25f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "shika";
			defenseProfile.DisplayName = "Shika";
			defenseProfile.ClassName = "Self-Propelled Anti-Aircraft Gun";
			defenseProfile.Tag = "AA_GUN";
			defenseProfile.Type = DefenseProfileType.Gun;
			defenseProfile.Tier = 2;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "shikaws2",
				CokFile = "shikaws2_d7673455784771df5d60936a5a800d4a.cok",
				CidFile = "shikaws2_d7673455784771df5d60936a5a800d4a.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "shika_23mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun;
			defenseProfile.CrewRequired = 4;
			defenseProfile.PurchaseCost = 65000L;
			defenseProfile.AcquisitionCostHard = 195000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "zu23" };
			defenseProfile.RadarRange = 2500f;
			defenseProfile.TrackRange = 2200f;
			defenseProfile.ClassificationRange = 1500f;
			defenseProfile.ResupplyCost = 2200L;
			defenseProfile.ResupplySeconds = 7f;
			defenseProfile.AutoResupplyThreshold = 0.28f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "gepard";
			defenseProfile.DisplayName = "Gepard";
			defenseProfile.ClassName = "Self-Propelled Anti-Aircraft Gun";
			defenseProfile.Tag = "AA_GUN";
			defenseProfile.Type = DefenseProfileType.Gun;
			defenseProfile.Tier = 3;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "gepardnewws2",
				CokFile = "gepardnewws2_ad662ce11c3af28e43009ed2d170c6ff.cok",
				CidFile = "gepardnewws2_ad662ce11c3af28e43009ed2d170c6ff.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "gepard_35mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun;
			defenseProfile.CrewRequired = 4;
			defenseProfile.PurchaseCost = 100000L;
			defenseProfile.AcquisitionCostHard = 300000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "shika" };
			defenseProfile.RadarRange = 2800f;
			defenseProfile.TrackRange = 2500f;
			defenseProfile.ClassificationRange = 1600f;
			defenseProfile.ResupplyCost = 3000L;
			defenseProfile.ResupplySeconds = 8f;
			defenseProfile.AutoResupplyThreshold = 0.3f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "pgz09";
			defenseProfile.DisplayName = "PGZ-09";
			defenseProfile.ClassName = "Self-Propelled Anti-Aircraft Gun";
			defenseProfile.Tag = "AA_GUN";
			defenseProfile.Type = DefenseProfileType.Gun;
			defenseProfile.Tier = 4;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "pgz90ws2",
				CokFile = "pgz90ws2_9fcad283dc2d41005c00d7a573ed92ab.cok",
				CidFile = "pgz90ws2_9fcad283dc2d41005c00d7a573ed92ab.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "pgz09_35mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun;
			defenseProfile.CrewRequired = 3;
			defenseProfile.PurchaseCost = 130000L;
			defenseProfile.AcquisitionCostHard = 390000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "gepard" };
			defenseProfile.RadarRange = 4200f;
			defenseProfile.TrackRange = 3800f;
			defenseProfile.ClassificationRange = 2600f;
			defenseProfile.ResupplyCost = 4200L;
			defenseProfile.ResupplySeconds = 9f;
			defenseProfile.AutoResupplyThreshold = 0.3f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "skyranger30";
			defenseProfile.DisplayName = "Skyranger 30";
			defenseProfile.ClassName = "Airburst Anti-Aircraft Gun";
			defenseProfile.Tag = "AA_GUN";
			defenseProfile.Type = DefenseProfileType.Gun;
			defenseProfile.Tier = 6;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "skyranger30ws2",
				CokFile = "skyranger30ws2_1e9386f1065f9248a289c6c807a1cc84.cok",
				CidFile = "skyranger30ws2_1e9386f1065f9248a289c6c807a1cc84.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "skyranger30_30mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun | DefenseSpecialBehavior.AmmoConservation | DefenseSpecialBehavior.AirburstOptimization | DefenseSpecialBehavior.SmallDroneOptimization;
			defenseProfile.CrewRequired = 3;
			defenseProfile.PurchaseCost = 190000L;
			defenseProfile.AcquisitionCostHard = 570000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "pgz09" };
			defenseProfile.RadarRange = 7000f;
			defenseProfile.TrackRange = 6000f;
			defenseProfile.ClassificationRange = 4500f;
			defenseProfile.ResupplyCost = 6500L;
			defenseProfile.ResupplySeconds = 11f;
			defenseProfile.AutoResupplyThreshold = 0.32f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "type93";
			defenseProfile.DisplayName = "Type 93";
			defenseProfile.ClassName = "Short-Range Infrared Surface-to-Air Missile";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 1;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "type93ws2",
				CokFile = "type93ws2_55a67944ce67c88dee39dc02aafbbb2b.cok",
				CidFile = "type93ws2_55a67944ce67c88dee39dc02aafbbb2b.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "type93_sam" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.Aircraft,
				ThreatClass.Drone
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.PassiveSensor;
			defenseProfile.CrewRequired = 2;
			defenseProfile.PurchaseCost = 60000L;
			defenseProfile.AcquisitionCostHard = 180000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "avenger" };
			defenseProfile.RadarRange = 0f;
			defenseProfile.TrackRange = 5000f;
			defenseProfile.ClassificationRange = 3500f;
			defenseProfile.ResupplyCost = 7000L;
			defenseProfile.ResupplySeconds = 10f;
			defenseProfile.AutoResupplyThreshold = 0.35f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "patriot";
			defenseProfile.DisplayName = "Patriot Battery";
			defenseProfile.ClassName = "Long-Range Surface-to-Air Missile";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 5;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "patriotm901ws2",
				CokFile = "patriotm901ws2_3797237010ba5174e02d451ae2bae3e0.cok",
				CidFile = "patriotm901ws2_3797237010ba5174e02d451ae2bae3e0.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "patriot_sam" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.WaitForThreats = new ThreatClass[1] { ThreatClass.BallisticMissile };
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.BallisticMissile };
			defenseProfile.ReserveAmmoPercent = 0.25f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.ThreatReservation;
			defenseProfile.CrewRequired = 18;
			defenseProfile.PurchaseCost = 350000L;
			defenseProfile.AcquisitionCostHard = 1050000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "avenger" };
			defenseProfile.RadarRange = 30000f;
			defenseProfile.TrackRange = 26000f;
			defenseProfile.ClassificationRange = 21000f;
			defenseProfile.ResupplyCost = 22500L;
			defenseProfile.ResupplySeconds = 18f;
			defenseProfile.AutoResupplyThreshold = 0.34f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "pantsir";
			defenseProfile.DisplayName = "96K6 Pantsir";
			defenseProfile.ClassName = "Hybrid Gun/Missile Air Defense";
			defenseProfile.Tag = "AA_HYBRID";
			defenseProfile.Type = DefenseProfileType.Hybrid;
			defenseProfile.Tier = 4;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "96K6Pantsir",
				CokFile = "96K6Pantsir_7bce7cfc2d25483996a61440054ab0aa.cok",
				CidFile = "96K6Pantsir_7bce7cfc2d25483996a61440054ab0aa.cok.cid"
			};
			defenseProfile.WeaponIds = new string[2] { "pantsir_sam", "pantsir_30mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Drone,
				ThreatClass.Aircraft
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun | DefenseSpecialBehavior.HybridWeaponSelection | DefenseSpecialBehavior.AmmoConservation | DefenseSpecialBehavior.SharedTargetReservation;
			defenseProfile.CrewRequired = 4;
			defenseProfile.PurchaseCost = 240000L;
			defenseProfile.AcquisitionCostHard = 720000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "gepard" };
			defenseProfile.RadarRange = 12000f;
			defenseProfile.TrackRange = 10000f;
			defenseProfile.ClassificationRange = 8000f;
			defenseProfile.ResupplyCost = 13750L;
			defenseProfile.ResupplySeconds = 14f;
			defenseProfile.AutoResupplyThreshold = 0.32f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "k30_biho";
			defenseProfile.DisplayName = "K30 Biho";
			defenseProfile.ClassName = "Hybrid Gun/Missile Air Defense";
			defenseProfile.Tag = "AA_HYBRID";
			defenseProfile.Type = DefenseProfileType.Hybrid;
			defenseProfile.Tier = 4;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "k30bihows2",
				CokFile = "k30bihows2_2bff93698bd73422c4b7593d2eb7e436.cok",
				CidFile = "k30bihows2_2bff93698bd73422c4b7593d2eb7e436.cok.cid"
			};
			defenseProfile.WeaponIds = new string[2] { "k30_biho_sam", "k30_biho_30mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun | DefenseSpecialBehavior.HybridWeaponSelection | DefenseSpecialBehavior.SharedTargetReservation;
			defenseProfile.CrewRequired = 4;
			defenseProfile.PurchaseCost = 185000L;
			defenseProfile.AcquisitionCostHard = 555000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "gepard" };
			defenseProfile.RadarRange = 9000f;
			defenseProfile.TrackRange = 7200f;
			defenseProfile.ClassificationRange = 5600f;
			defenseProfile.ResupplyCost = 10500L;
			defenseProfile.ResupplySeconds = 12f;
			defenseProfile.AutoResupplyThreshold = 0.32f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "tunguska";
			defenseProfile.DisplayName = "2K22 Tunguska";
			defenseProfile.ClassName = "Hybrid Gun/Missile Air Defense";
			defenseProfile.Tag = "AA_HYBRID";
			defenseProfile.Type = DefenseProfileType.Hybrid;
			defenseProfile.Tier = 5;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "2k22tunguskaws2",
				CokFile = "2k22tunguskaws2_469751138e722688cf8546b26468a4f5.cok",
				CidFile = "2k22tunguskaws2_469751138e722688cf8546b26468a4f5.cok.cid"
			};
			defenseProfile.WeaponIds = new string[2] { "tunguska_sam", "tunguska_30mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun | DefenseSpecialBehavior.HybridWeaponSelection | DefenseSpecialBehavior.AmmoConservation | DefenseSpecialBehavior.SharedTargetReservation;
			defenseProfile.CrewRequired = 4;
			defenseProfile.PurchaseCost = 225000L;
			defenseProfile.AcquisitionCostHard = 675000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "k30_biho" };
			defenseProfile.RadarRange = 10500f;
			defenseProfile.TrackRange = 8500f;
			defenseProfile.ClassificationRange = 6500f;
			defenseProfile.ResupplyCost = 12500L;
			defenseProfile.ResupplySeconds = 13f;
			defenseProfile.AutoResupplyThreshold = 0.32f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "skyknight";
			defenseProfile.DisplayName = "HALCON SkyKnight";
			defenseProfile.ClassName = "Inner-Layer Surface-to-Air Missile";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 3;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "skyknightws2",
				CokFile = "skyknightws2_4d32977f9a76c85a5d696c21bde6fee2.cok",
				CidFile = "skyknightws2_4d32977f9a76c85a5d696c21bde6fee2.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "skyknight_sam" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.TerminalDefense | DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.NetworkDependent;
			defenseProfile.CrewRequired = 4;
			defenseProfile.PurchaseCost = 195000L;
			defenseProfile.AcquisitionCostHard = 585000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "iron_dome" };
			defenseProfile.RadarRange = 12500f;
			defenseProfile.TrackRange = 10000f;
			defenseProfile.ClassificationRange = 8200f;
			defenseProfile.ResupplyCost = 15000L;
			defenseProfile.ResupplySeconds = 14f;
			defenseProfile.AutoResupplyThreshold = 0.33f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "thaad";
			defenseProfile.DisplayName = "THAAD";
			defenseProfile.ClassName = "Anti-Ballistic / Hypersonic Missile Defense";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 9;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "thaadws2",
				CokFile = "thaadws2_97b23ca1f08bf32cddde2ea95ee92f87.cok",
				CidFile = "thaadws2_97b23ca1f08bf32cddde2ea95ee92f87.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "thaad_abm" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.Hypersonic,
				ThreatClass.BallisticMissile
			};
			defenseProfile.WaitForThreats = new ThreatClass[1] { ThreatClass.Hypersonic };
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.Hypersonic };
			defenseProfile.ReserveAmmoPercent = 0.5f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.BallisticInterceptor | DefenseSpecialBehavior.HypersonicInterceptor | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.FutureWaveAwareness;
			defenseProfile.CrewRequired = 26;
			defenseProfile.PurchaseCost = 650000L;
			defenseProfile.AcquisitionCostHard = 1950000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "msam" };
			defenseProfile.RadarRange = 30000f;
			defenseProfile.TrackRange = 26000f;
			defenseProfile.ClassificationRange = 21000f;
			defenseProfile.ResupplyCost = 35000L;
			defenseProfile.ResupplySeconds = 24f;
			defenseProfile.AutoResupplyThreshold = 0.4f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "cram";
			defenseProfile.DisplayName = "Phalanx C-RAM";
			defenseProfile.ClassName = "Close-In Weapon System";
			defenseProfile.Tag = "AA_GUN";
			defenseProfile.Type = DefenseProfileType.Gun;
			defenseProfile.Tier = 5;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "cramws2",
				CokFile = "cramws2_17649742415752852c3501fd4a3b976f.cok",
				CidFile = "cramws2_17649742415752852c3501fd4a3b976f.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "cram_20mm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.BallisticMissile,
				ThreatClass.Drone
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.RadarDirectedGun | DefenseSpecialBehavior.TerminalDefense;
			defenseProfile.CrewRequired = 3;
			defenseProfile.PurchaseCost = 160000L;
			defenseProfile.AcquisitionCostHard = 480000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "pgz09" };
			defenseProfile.RadarRange = 7500f;
			defenseProfile.TrackRange = 6500f;
			defenseProfile.ClassificationRange = 5200f;
			defenseProfile.ResupplyCost = 4500L;
			defenseProfile.ResupplySeconds = 9f;
			defenseProfile.AutoResupplyThreshold = 0.3f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "msam";
			defenseProfile.DisplayName = "M-SAM";
			defenseProfile.ClassName = "Medium-Range Surface-to-Air Missile";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 6;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "msamws2",
				CokFile = "msamws2_773186fa10ecb05e2095db46b54152e1.cok",
				CidFile = "msamws2_773186fa10ecb05e2095db46b54152e1.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "msam_sam" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.WaitForThreats = new ThreatClass[1] { ThreatClass.BallisticMissile };
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.BallisticMissile };
			defenseProfile.ReserveAmmoPercent = 0.2f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.ThreatReservation;
			defenseProfile.CrewRequired = 8;
			defenseProfile.PurchaseCost = 400000L;
			defenseProfile.AcquisitionCostHard = 1200000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "patriot" };
			defenseProfile.RadarRange = 18000f;
			defenseProfile.TrackRange = 15000f;
			defenseProfile.ClassificationRange = 12000f;
			defenseProfile.ResupplyCost = 18000L;
			defenseProfile.ResupplySeconds = 16f;
			defenseProfile.AutoResupplyThreshold = 0.35f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "iron_dome";
			defenseProfile.DisplayName = "Iron Dome";
			defenseProfile.ClassName = "Short-Range Missile Defense";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Description = "Radar-guided defense against drones and cruise missiles.";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 2;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "irondomews2",
				CokFile = "irondomews2_4e99d34804d78c01b9c8c90ab7eb8725.cok",
				CidFile = "irondomews2_4e99d34804d78c01b9c8c90ab7eb8725.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "iron_dome_tamir" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Drone
			};
			defenseProfile.WaitForThreats = new ThreatClass[1] { ThreatClass.CruiseMissile };
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.CruiseMissile };
			defenseProfile.ReserveAmmoPercent = 0.25f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.TerminalDefense | DefenseSpecialBehavior.AmmoConservation | DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.TrajectoryFiltering;
			defenseProfile.CrewRequired = 6;
			defenseProfile.PurchaseCost = 170000L;
			defenseProfile.AcquisitionCostHard = 510000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "type93" };
			defenseProfile.RadarRange = 9000f;
			defenseProfile.TrackRange = 8000f;
			defenseProfile.ClassificationRange = 7000f;
			defenseProfile.ResupplyCost = 12000L;
			defenseProfile.ResupplySeconds = 15f;
			defenseProfile.AutoResupplyThreshold = 0.3f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "avenger";
			defenseProfile.DisplayName = "AN/TWQ-1 Avenger";
			defenseProfile.ClassName = "Short-Range Infrared Surface-to-Air Missile";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 1;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "avengerws2",
				CokFile = "avengerws2_4576f10104a1a5b67145807c923d82de.cok",
				CidFile = "avengerws2_4576f10104a1a5b67145807c923d82de.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "avenger_stinger" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.Aircraft,
				ThreatClass.Drone
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.PassiveSensor;
			defenseProfile.CrewRequired = 2;
			defenseProfile.PurchaseCost = 90000L;
			defenseProfile.AcquisitionCostHard = 270000L;
			defenseProfile.AcquisitionPrerequisites = new string[0];
			defenseProfile.RadarRange = 0f;
			defenseProfile.TrackRange = 6200f;
			defenseProfile.ClassificationRange = 4500f;
			defenseProfile.ResupplyCost = 9000L;
			defenseProfile.ResupplySeconds = 9f;
			defenseProfile.AutoResupplyThreshold = 0.35f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "nasams3";
			defenseProfile.DisplayName = "NASAMS 3";
			defenseProfile.ClassName = "Networked Medium-Range Air Defense";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 3;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "nasams3ws2",
				CokFile = "nasams3ws2_00d6ff001de9a53a5d9e0d556a0725cf.cok",
				CidFile = "nasams3ws2_00d6ff001de9a53a5d9e0d556a0725cf.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "nasams3_amraam_er" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft,
				ThreatClass.Drone
			};
			defenseProfile.WaitForThreats = new ThreatClass[2]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.CruiseMissile };
			defenseProfile.ReserveAmmoPercent = 0.2f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.NetworkDependent;
			defenseProfile.CrewRequired = 5;
			defenseProfile.PurchaseCost = 220000L;
			defenseProfile.AcquisitionCostHard = 660000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "iron_dome" };
			defenseProfile.ResupplyCost = 18000L;
			defenseProfile.ResupplySeconds = 18f;
			defenseProfile.AutoResupplyThreshold = 0.34f;
			defenseProfile.RadarRange = 15000f;
			defenseProfile.TrackRange = 12000f;
			defenseProfile.ClassificationRange = 10000f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "iris_t_slm";
			defenseProfile.DisplayName = "IRIS-T SLM";
			defenseProfile.ClassName = "Medium-Range Aircraft Defense";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 4;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "iristslmws2",
				CokFile = "iristslmws2_a2b13dc8b5c49328d9ccdcc8123f9742.cok",
				CidFile = "iristslmws2_a2b13dc8b5c49328d9ccdcc8123f9742.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "iris_t_slm" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile,
				ThreatClass.Drone
			};
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.NetworkDependent;
			defenseProfile.CrewRequired = 5;
			defenseProfile.PurchaseCost = 260000L;
			defenseProfile.AcquisitionCostHard = 780000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "nasams3" };
			defenseProfile.RadarRange = 17000f;
			defenseProfile.TrackRange = 13500f;
			defenseProfile.ClassificationRange = 11000f;
			defenseProfile.ResupplyCost = 20000L;
			defenseProfile.ResupplySeconds = 16f;
			defenseProfile.AutoResupplyThreshold = 0.34f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "barak8";
			defenseProfile.DisplayName = "Barak-8";
			defenseProfile.ClassName = "Long-Range Air and Missile Defense";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 7;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "barak8ws2",
				CokFile = "barak8ws2_f46b602eb5bdf885121405006b497587.cok",
				CidFile = "barak8ws2_f46b602eb5bdf885121405006b497587.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "barak8_lrad" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.BallisticMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.WaitForThreats = new ThreatClass[2]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.BallisticMissile
			};
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.BallisticMissile };
			defenseProfile.ReserveAmmoPercent = 0.2f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.BallisticInterceptor | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.NetworkDependent;
			defenseProfile.CrewRequired = 10;
			defenseProfile.PurchaseCost = 280000L;
			defenseProfile.AcquisitionCostHard = 840000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "iris_t_slm" };
			defenseProfile.RadarRange = 19000f;
			defenseProfile.TrackRange = 15000f;
			defenseProfile.ClassificationRange = 12500f;
			defenseProfile.ResupplyCost = 26000L;
			defenseProfile.ResupplySeconds = 20f;
			defenseProfile.AutoResupplyThreshold = 0.35f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "samp_t_ng";
			defenseProfile.DisplayName = "SAMP/T NG";
			defenseProfile.ClassName = "Long-Range Integrated Air and Missile Defense";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 8;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "msamws2"
			};
			defenseProfile.WeaponIds = new string[1] { "samp_t_ng_aster_b1nt" };
			defenseProfile.BestAgainst = new ThreatClass[3]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			defenseProfile.WaitForThreats = new ThreatClass[1] { ThreatClass.BallisticMissile };
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.BallisticMissile };
			defenseProfile.ReserveAmmoPercent = 0.3f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.BallisticInterceptor | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.NetworkDependent;
			defenseProfile.CrewRequired = 14;
			defenseProfile.PurchaseCost = 500000L;
			defenseProfile.AcquisitionCostHard = 1500000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "barak8" };
			defenseProfile.RadarRange = 24000f;
			defenseProfile.TrackRange = 19000f;
			defenseProfile.ClassificationRange = 16000f;
			defenseProfile.ResupplyCost = 40000L;
			defenseProfile.ResupplySeconds = 24f;
			defenseProfile.AutoResupplyThreshold = 0.38f;
			Register(defenseProfile);
			defenseProfile = new DefenseProfile();
			defenseProfile.Id = "skysonic";
			defenseProfile.DisplayName = "SkySonic";
			defenseProfile.ClassName = "Hypersonic Missile Defense";
			defenseProfile.Tag = "AA_MISSILE";
			defenseProfile.Type = DefenseProfileType.Missile;
			defenseProfile.Tier = 10;
			defenseProfile.SourceModId = "WarSkylinesII";
			defenseProfile.Model = new DefenseModelReference
			{
				PrefabName = "skysonicws2",
				CokFile = "skysonicws2_b669d210297644a1c79dcd6624020298.cok",
				CidFile = "skysonicws2_b669d210297644a1c79dcd6624020298.cok.cid"
			};
			defenseProfile.WeaponIds = new string[1] { "skysonic_interceptor" };
			defenseProfile.BestAgainst = new ThreatClass[2]
			{
				ThreatClass.Hypersonic,
				ThreatClass.BallisticMissile
			};
			defenseProfile.WaitForThreats = new ThreatClass[1] { ThreatClass.Hypersonic };
			defenseProfile.ReserveAmmoFor = new ThreatClass[1] { ThreatClass.Hypersonic };
			defenseProfile.ReserveAmmoPercent = 0.6f;
			defenseProfile.SpecialBehavior = DefenseSpecialBehavior.SharedTargetReservation | DefenseSpecialBehavior.BallisticInterceptor | DefenseSpecialBehavior.HypersonicInterceptor | DefenseSpecialBehavior.ThreatReservation | DefenseSpecialBehavior.FutureWaveAwareness | DefenseSpecialBehavior.NetworkDependent;
			defenseProfile.CrewRequired = 24;
			defenseProfile.PurchaseCost = 800000L;
			defenseProfile.AcquisitionCostHard = 2400000L;
			defenseProfile.AcquisitionPrerequisites = new string[1] { "thaad" };
			defenseProfile.RadarRange = 34000f;
			defenseProfile.TrackRange = 28000f;
			defenseProfile.ClassificationRange = 24000f;
			defenseProfile.ResupplyCost = 50000L;
			defenseProfile.ResupplySeconds = 28f;
			defenseProfile.AutoResupplyThreshold = 0.45f;
			Register(defenseProfile);
			GroundInvasionSystem.GroundPlayerArmorNative.Profiles();
		}

		public static void Register(DefenseProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				Profiles[profile.Id] = profile;
				s_revision++;
			}
		}
	}
}
