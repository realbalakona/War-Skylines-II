using System.Collections.Generic;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Combat
{
	public static class WeaponRegistry
	{
		private static readonly Dictionary<string, WeaponProfile> Profiles = new Dictionary<string, WeaponProfile>();

		public static IEnumerable<WeaponProfile> All => Profiles.Values;

		public static bool TryGet(string id, out WeaponProfile profile)
		{
			return Profiles.TryGetValue(id, out profile);
		}

		public static void ResetToBuiltIns()
		{
			Profiles.Clear();
			WeaponProfile weaponProfile = new WeaponProfile();
			weaponProfile.Id = "zu23_23mm";
			weaponProfile.DisplayName = "ZU-23 Twin 23 mm";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Cannon;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 1650f;
			weaponProfile.ProjectileSpeed = 970f;
			weaponProfile.CooldownSeconds = 0.1f;
			weaponProfile.Magazine = 400;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.BurstCooldownSeconds = 0.18f;
			weaponProfile.FireRateRpm = 2000f;
			weaponProfile.CaliberMm = 23f;
			weaponProfile.Barrels = 2;
			weaponProfile.RoundsPerPacket = 8;
			weaponProfile.DispersionMrad = 11.5f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 45f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 8
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "shika_23mm";
			weaponProfile.DisplayName = "Shika Quad 23 mm";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Cannon;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 1950f;
			weaponProfile.ProjectileSpeed = 950f;
			weaponProfile.CooldownSeconds = 0.08f;
			weaponProfile.Magazine = 2000;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.BurstCooldownSeconds = 0.14f;
			weaponProfile.FireRateRpm = 3600f;
			weaponProfile.CaliberMm = 23f;
			weaponProfile.Barrels = 4;
			weaponProfile.RoundsPerPacket = 12;
			weaponProfile.DispersionMrad = 8.5f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 70f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 6
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 15
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "pgz09_35mm";
			weaponProfile.DisplayName = "PGZ-09 Twin 35 mm Airburst";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Airburst;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 3100f;
			weaponProfile.ProjectileSpeed = 1175f;
			weaponProfile.CooldownSeconds = 0.08f;
			weaponProfile.Magazine = 700;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.BurstCooldownSeconds = 0.17f;
			weaponProfile.FireRateRpm = 1100f;
			weaponProfile.CaliberMm = 35f;
			weaponProfile.Barrels = 2;
			weaponProfile.RoundsPerPacket = 8;
			weaponProfile.DispersionMrad = 4f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 85f;
			weaponProfile.DetonationRadius = 7f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 8
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "skyranger30_30mm";
			weaponProfile.DisplayName = "Skyranger 30 Airburst Cannon";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Airburst;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 3500f;
			weaponProfile.ProjectileSpeed = 1050f;
			weaponProfile.CooldownSeconds = 0.08f;
			weaponProfile.Magazine = 300;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.BurstCooldownSeconds = 0.16f;
			weaponProfile.FireRateRpm = 1250f;
			weaponProfile.CaliberMm = 30f;
			weaponProfile.Barrels = 1;
			weaponProfile.RoundsPerPacket = 4;
			weaponProfile.DispersionMrad = 1.8f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 100f;
			weaponProfile.DetonationRadius = 7f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 3
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 15
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "type93_sam";
			weaponProfile.DisplayName = "Type 93 Infrared SAM";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Missile;
			weaponProfile.MinimumRange = 100f;
			weaponProfile.Range = 4500f;
			weaponProfile.ProjectileSpeed = 650f;
			weaponProfile.CooldownSeconds = 4f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.Infrared;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.55f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.TurnRateDegreesPerSecond = 300f;
			weaponProfile.DetonationRadius = 7f;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0.65f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.Aircraft,
				ThreatClass.Drone
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 12
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "gepard_35mm";
			weaponProfile.DisplayName = "35 mm Twin Cannon";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Cannon;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 2250f;
			weaponProfile.ProjectileSpeed = 1440f;
			weaponProfile.CooldownSeconds = 0.08f;
			weaponProfile.Magazine = 640;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.BurstCooldownSeconds = 0.18f;
			weaponProfile.FireRateRpm = 1100f;
			weaponProfile.CaliberMm = 35f;
			weaponProfile.Barrels = 2;
			weaponProfile.RoundsPerPacket = 10;
			weaponProfile.DispersionMrad = 5.5f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 90f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 15
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 25
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "patriot_sam";
			weaponProfile.DisplayName = "Patriot Interceptor";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Missile;
			weaponProfile.MinimumRange = 250f;
			weaponProfile.Range = 12000f;
			weaponProfile.ProjectileSpeed = 900f;
			weaponProfile.CooldownSeconds = 0.35f;
			weaponProfile.Magazine = 12;
			weaponProfile.Seeker = SeekerKind.Radar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.35f;
			weaponProfile.FlightProfile = MissileFlightProfile.Lofted;
			weaponProfile.ChaffSusceptibility = 1f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.BallisticMissile,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "pantsir_30mm";
			weaponProfile.DisplayName = "Pantsir Twin 30 mm Cannons";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Cannon;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 2750f;
			weaponProfile.ProjectileSpeed = 1440f;
			weaponProfile.CooldownSeconds = 0.1f;
			weaponProfile.Magazine = 1400;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.FireRateRpm = 2500f;
			weaponProfile.CaliberMm = 30f;
			weaponProfile.Barrels = 2;
			weaponProfile.RoundsPerPacket = 10;
			weaponProfile.DispersionMrad = 4f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 70f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "pantsir_sam";
			weaponProfile.DisplayName = "Pantsir Short-Range SAM";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Missile;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 6500f;
			weaponProfile.ProjectileSpeed = 1100f;
			weaponProfile.CooldownSeconds = 3f;
			weaponProfile.Magazine = 12;
			weaponProfile.Seeker = SeekerKind.CommandGuided;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.32f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "pantsir_s2_sam";
			weaponProfile.DisplayName = "Pantsir Short-Range SAM";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Missile;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 7800f;
			weaponProfile.ProjectileSpeed = 1100f;
			weaponProfile.CooldownSeconds = 2.8f;
			weaponProfile.Magazine = 12;
			weaponProfile.Seeker = SeekerKind.CommandGuided;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.32f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "pantsir_s3_sam";
			weaponProfile.DisplayName = "Pantsir Short-Range SAM";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Missile;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 9100f;
			weaponProfile.ProjectileSpeed = 1100f;
			weaponProfile.CooldownSeconds = 2.5f;
			weaponProfile.Magazine = 12;
			weaponProfile.Seeker = SeekerKind.CommandGuided;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.32f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "thaad_abm";
			weaponProfile.DisplayName = "THAAD Interceptor";
			weaponProfile.Kind = WeaponKind.AntiBallisticMissile;
			weaponProfile.FireType = WeaponFireType.HitToKill;
			weaponProfile.MinimumRange = 180f;
			weaponProfile.Range = 18000f;
			weaponProfile.ProjectileSpeed = 1800f;
			weaponProfile.CooldownSeconds = 0.28f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.HitToKillRadar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.28f;
			weaponProfile.FlightProfile = MissileFlightProfile.ShallowLoft;
			weaponProfile.ChaffSusceptibility = 0.15f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.Hypersonic,
				ThreatClass.BallisticMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Hypersonic,
					Priority = 0
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.BallisticMissile,
					Priority = 100
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "cram_20mm";
			weaponProfile.DisplayName = "Phalanx C-RAM 20 mm";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Bullet;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 1486f;
			weaponProfile.ProjectileSpeed = 1150f;
			weaponProfile.CooldownSeconds = 0.065f;
			weaponProfile.Magazine = 1550;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.FireRateRpm = 4500f;
			weaponProfile.CaliberMm = 20f;
			weaponProfile.Barrels = 1;
			weaponProfile.RoundsPerPacket = 12;
			weaponProfile.DispersionMrad = 2.5f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 115f;
			weaponProfile.ValidTargets = new ThreatClass[4]
			{
				ThreatClass.Drone,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft,
				ThreatClass.BallisticMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[4]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 2
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.BallisticMissile,
					Priority = 4
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 8
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "msam_sam";
			weaponProfile.DisplayName = "M-SAM Interceptor";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Missile;
			weaponProfile.MinimumRange = 160f;
			weaponProfile.Range = 13000f;
			weaponProfile.ProjectileSpeed = 1400f;
			weaponProfile.CooldownSeconds = 0.34f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.Radar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.34f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.ChaffSusceptibility = 1f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.BallisticMissile,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 20
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "k30_biho_30mm";
			weaponProfile.DisplayName = "K30 Biho Twin 30 mm";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Cannon;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 3000f;
			weaponProfile.ProjectileSpeed = 1080f;
			weaponProfile.CooldownSeconds = 0.085f;
			weaponProfile.Magazine = 600;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.FireRateRpm = 1200f;
			weaponProfile.CaliberMm = 30f;
			weaponProfile.Barrels = 2;
			weaponProfile.RoundsPerPacket = 10;
			weaponProfile.BurstCooldownSeconds = 0.18f;
			weaponProfile.DispersionMrad = 4.5f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 90f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 15
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "k30_biho_sam";
			weaponProfile.DisplayName = "K30 Biho Short-Range SAM";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 180f;
			weaponProfile.Range = 6500f;
			weaponProfile.ProjectileSpeed = 850f;
			weaponProfile.CooldownSeconds = 5f;
			weaponProfile.Magazine = 4;
			weaponProfile.Seeker = SeekerKind.Infrared;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.48f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.TurnRateDegreesPerSecond = 330f;
			weaponProfile.DetonationRadius = 8f;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0.35f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Aircraft,
				ThreatClass.Drone,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 9
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 12
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "tunguska_30mm";
			weaponProfile.DisplayName = "2K22 Twin 30 mm Cannons";
			weaponProfile.Kind = WeaponKind.Gun;
			weaponProfile.FireType = WeaponFireType.Cannon;
			weaponProfile.MinimumRange = 0f;
			weaponProfile.Range = 4000f;
			weaponProfile.ProjectileSpeed = 960f;
			weaponProfile.CooldownSeconds = 0.075f;
			weaponProfile.Magazine = 1900;
			weaponProfile.Seeker = SeekerKind.None;
			weaponProfile.FireRateRpm = 4000f;
			weaponProfile.CaliberMm = 30f;
			weaponProfile.Barrels = 2;
			weaponProfile.RoundsPerPacket = 12;
			weaponProfile.BurstCooldownSeconds = 0.16f;
			weaponProfile.DispersionMrad = 4.2f;
			weaponProfile.TraverseSpeedDegreesPerSecond = 95f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Drone,
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 4
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 6
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 12
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "tunguska_sam";
			weaponProfile.DisplayName = "2K22 Short-Range SAM";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 200f;
			weaponProfile.Range = 9000f;
			weaponProfile.ProjectileSpeed = 900f;
			weaponProfile.CooldownSeconds = 4f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.CommandGuided;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.4f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.TurnRateDegreesPerSecond = 310f;
			weaponProfile.DetonationRadius = 9f;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.Aircraft,
				ThreatClass.CruiseMissile,
				ThreatClass.Drone
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 3
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 10
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "skyknight_sam";
			weaponProfile.DisplayName = "SkyKnight Inner-Defense Missile";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 120f;
			weaponProfile.Range = 10000f;
			weaponProfile.ProjectileSpeed = 1100f;
			weaponProfile.CooldownSeconds = 3f;
			weaponProfile.Magazine = 12;
			weaponProfile.Seeker = SeekerKind.Radar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.32f;
			weaponProfile.FlightProfile = MissileFlightProfile.ShallowLoft;
			weaponProfile.TurnRateDegreesPerSecond = 340f;
			weaponProfile.DetonationRadius = 11f;
			weaponProfile.ChaffSusceptibility = 0.18f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Drone,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 2
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 6
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 9
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "iron_dome_tamir";
			weaponProfile.DisplayName = "Tamir interceptor missile";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 350f;
			weaponProfile.Range = 7500f;
			weaponProfile.ProjectileSpeed = 900f;
			weaponProfile.CooldownSeconds = 3f;
			weaponProfile.Magazine = 20;
			weaponProfile.Seeker = SeekerKind.Radar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.35f;
			weaponProfile.FlightProfile = MissileFlightProfile.ShallowLoft;
			weaponProfile.ChaffSusceptibility = 0.35f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.TurnRateDegreesPerSecond = 280f;
			weaponProfile.DetonationRadius = 12f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Drone
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 1
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 10
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "avenger_stinger";
			weaponProfile.DisplayName = "FIM-92 Stinger";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Missile;
			weaponProfile.MinimumRange = 100f;
			weaponProfile.Range = 5500f;
			weaponProfile.ProjectileSpeed = 750f;
			weaponProfile.CooldownSeconds = 4f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.Infrared;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.4f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.TurnRateDegreesPerSecond = 380f;
			weaponProfile.DetonationRadius = 7f;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0.45f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.Aircraft,
				ThreatClass.Drone
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 12
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "nasams3_amraam_er";
			weaponProfile.DisplayName = "AMRAAM-ER";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 200f;
			weaponProfile.Range = 9500f;
			weaponProfile.ProjectileSpeed = 1050f;
			weaponProfile.CooldownSeconds = 5f;
			weaponProfile.Magazine = 6;
			weaponProfile.Seeker = SeekerKind.Radar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.36f;
			weaponProfile.FlightProfile = MissileFlightProfile.ShallowLoft;
			weaponProfile.TurnRateDegreesPerSecond = 260f;
			weaponProfile.DetonationRadius = 14f;
			weaponProfile.ChaffSusceptibility = 0.25f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft,
				ThreatClass.Drone
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 3
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 8
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 15
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "iris_t_slm";
			weaponProfile.DisplayName = "SLM interceptor";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 120f;
			weaponProfile.Range = 11000f;
			weaponProfile.ProjectileSpeed = 1150f;
			weaponProfile.CooldownSeconds = 4f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.Infrared;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.34f;
			weaponProfile.FlightProfile = MissileFlightProfile.Direct;
			weaponProfile.TurnRateDegreesPerSecond = 360f;
			weaponProfile.DetonationRadius = 10f;
			weaponProfile.ChaffSusceptibility = 0f;
			weaponProfile.FlareSusceptibility = 0.2f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft,
				ThreatClass.Drone
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 10
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Drone,
					Priority = 25
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "barak8_lrad";
			weaponProfile.DisplayName = "Barak-8 LRAD Interceptor";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 200f;
			weaponProfile.Range = 12500f;
			weaponProfile.ProjectileSpeed = 1250f;
			weaponProfile.CooldownSeconds = 5f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.Radar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.38f;
			weaponProfile.FlightProfile = MissileFlightProfile.Lofted;
			weaponProfile.TurnRateDegreesPerSecond = 260f;
			weaponProfile.DetonationRadius = 14f;
			weaponProfile.ChaffSusceptibility = 0.15f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.CruiseMissile,
				ThreatClass.BallisticMissile,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 2
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.BallisticMissile,
					Priority = 5
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 8
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "samp_t_ng_aster_b1nt";
			weaponProfile.DisplayName = "Aster 30 B1NT";
			weaponProfile.Kind = WeaponKind.SurfaceToAirMissile;
			weaponProfile.FireType = WeaponFireType.Proximity;
			weaponProfile.MinimumRange = 250f;
			weaponProfile.Range = 16000f;
			weaponProfile.ProjectileSpeed = 1600f;
			weaponProfile.CooldownSeconds = 6f;
			weaponProfile.Magazine = 8;
			weaponProfile.Seeker = SeekerKind.Radar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 1.2f;
			weaponProfile.FlightProfile = MissileFlightProfile.Lofted;
			weaponProfile.TurnRateDegreesPerSecond = 300f;
			weaponProfile.DetonationRadius = 18f;
			weaponProfile.ChaffSusceptibility = 0.1f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[3]
			{
				ThreatClass.BallisticMissile,
				ThreatClass.CruiseMissile,
				ThreatClass.Aircraft
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[3]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.BallisticMissile,
					Priority = 2
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.CruiseMissile,
					Priority = 4
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.Aircraft,
					Priority = 7
				}
			};
			Register(weaponProfile);
			weaponProfile = new WeaponProfile();
			weaponProfile.Id = "skysonic_interceptor";
			weaponProfile.DisplayName = "SkySonic Interceptor";
			weaponProfile.Kind = WeaponKind.AntiBallisticMissile;
			weaponProfile.FireType = WeaponFireType.HitToKill;
			weaponProfile.MinimumRange = 300f;
			weaponProfile.Range = 24000f;
			weaponProfile.ProjectileSpeed = 4200f;
			weaponProfile.CooldownSeconds = 6f;
			weaponProfile.Magazine = 6;
			weaponProfile.Seeker = SeekerKind.HitToKillRadar;
			weaponProfile.SalvoSize = 1;
			weaponProfile.RippleDelaySeconds = 0.5f;
			weaponProfile.FlightProfile = MissileFlightProfile.Lofted;
			weaponProfile.TurnRateDegreesPerSecond = 340f;
			weaponProfile.ChaffSusceptibility = 0.05f;
			weaponProfile.FlareSusceptibility = 0f;
			weaponProfile.ValidTargets = new ThreatClass[2]
			{
				ThreatClass.Hypersonic,
				ThreatClass.BallisticMissile
			};
			weaponProfile.TargetPriorities = new TargetPriorityRule[2]
			{
				new TargetPriorityRule
				{
					Class = ThreatClass.Hypersonic,
					Priority = 0
				},
				new TargetPriorityRule
				{
					Class = ThreatClass.BallisticMissile,
					Priority = 100
				}
			};
			Register(weaponProfile);
		}

		public static void Register(WeaponProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				Profiles[profile.Id] = profile;
			}
		}
	}
}
