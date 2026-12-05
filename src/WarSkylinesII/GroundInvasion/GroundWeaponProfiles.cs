using System.Numerics;
using System.Runtime.InteropServices;

namespace GroundInvasion
{
	public static class GroundWeaponProfiles
	{
		private static WeaponDefinition Gun(float reload, float speed, float range, float strength, float recoil, [Optional] float gravity)
		{
			return new WeaponDefinition
			{
				ReloadSeconds = reload,
				TurretTurnSpeedDegrees = 65f,
				ElevationSpeedDegrees = 35f,
				MinElevationDegrees = -10f,
				MaxElevationDegrees = 45f,
				RecoilDistance = recoil,
				RecoilKickSeconds = 0.05f,
				RecoilReturnSeconds = 0.16f,
				FlashSeconds = 0.035f,
				SmokeSeconds = 0.25f,
				Projectile = new ProjectileDefinition
				{
					MuzzleSpeed = speed,
					MaxRange = range,
					MaxLifetime = 9f,
					Damage = strength,
					Radius = 0.025f,
					GravityScale = gravity,
					LinearDrag = 0f
				}
			};
		}

		// Fix62: guided missiles keep their old speed (100). A 2x test (200) made carriers skip their reload pull-back
		// behind the tanks (Fix59 DirectDrive tests), so only tank guns and APC cannons were sped up.
		private static WeaponDefinition Guided(float reload, float range, float strength, float speed = 100f)
		{
			WeaponDefinition weaponDefinition = Gun(reload, speed, range, strength, 0f, 0f);
			weaponDefinition.Projectile.GuidanceDegreesPerSecond = 40f * (speed / 100f);
			weaponDefinition.Projectile.Radius = 0.055f;
			weaponDefinition.Projectile.MaxLifetime = 10f;
			weaponDefinition.FlashSeconds = 0.04f;
			weaponDefinition.SmokeSeconds = 0.75f;
			return weaponDefinition;
		}

		public static GroundWeaponProfile Create(string model)
		{
			GroundWeaponProfile groundWeaponProfile = GroundArtilleryWeapons.Profile(model);
			if (groundWeaponProfile != null)
			{
				return groundWeaponProfile;
			}
			GroundWeaponProfile groundWeaponProfile2 = GroundATModelRules.Profile(model);
			if (groundWeaponProfile2 != null)
			{
				return groundWeaponProfile2;
			}
			GroundWeaponProfile groundWeaponProfile3 = new GroundWeaponProfile
			{
				Model = model,
				MainKind = GroundWeaponKind.TankShell
			};
			switch (model)
			{
			case "M1A2Abrams":
				groundWeaponProfile3.Main = Gun(6f, 780f, 500f, 1.2f, 0.28f, 1f) /* Fix62: tank shell 260 -> 780 (x3) */;
				groundWeaponProfile3.Main.TurretTurnSpeedDegrees = 32f;
				groundWeaponProfile3.MachineGunMuzzle = new Vector3(0.43f, -0.015f, 0.23f);
				break;
			case "T90A":
				groundWeaponProfile3.Main = Gun(7.5f, 750f, 500f, 1.15f, 0.28f, 1f) /* Fix62: tank shell 250 -> 750 (x3) */;
				groundWeaponProfile3.Main.TurretTurnSpeedDegrees = 32f;
				groundWeaponProfile3.Missile = Guided(8f, 550f, 1.45f);
				groundWeaponProfile3.ReadyMissiles = 1;
				groundWeaponProfile3.ReserveMissiles = 3;
				groundWeaponProfile3.RackReload = 8f;
				groundWeaponProfile3.MachineGunMuzzle = new Vector3(0.34f, 0f, 0.13f);
				break;
			case "BMP3":
				groundWeaponProfile3.MainKind = GroundWeaponKind.LightShell;
				groundWeaponProfile3.Main = Gun(5.5f, 320f, 360f, 0.65f, 0.12f, 1f) /* Fix62: 100 mm gun 160 -> 320 (x2) */;
				groundWeaponProfile3.Autocannon = Gun(0.2f, 460f, 300f, 0.08f, 0.025f, 1f) /* Fix62: 30 mm 230 -> 460 (x2) */;
				groundWeaponProfile3.AutocannonMuzzle = new Vector3(0.26f, 0f, 2.238f);
				groundWeaponProfile3.Missile = Guided(10f, 500f, 1.35f);
				groundWeaponProfile3.ReadyMissiles = 1;
				groundWeaponProfile3.ReserveMissiles = 3;
				groundWeaponProfile3.RackReload = 10f;
				groundWeaponProfile3.MachineGunMuzzle = new Vector3(-0.3f, -0.02f, 0.44f);
				break;
			case "M2A3Bradley":
				groundWeaponProfile3.MainKind = GroundWeaponKind.Autocannon25;
				groundWeaponProfile3.Main = Gun(0.3f, 480f, 340f, 0.07f, 0.025f, 1f) /* Fix62: 25 mm 240 -> 480 (x2) */;
				groundWeaponProfile3.MainBurst = 3;
				groundWeaponProfile3.MainBurstPause = 1.4f;
				groundWeaponProfile3.Missile = Guided(4f, 550f, 1.5f);
				groundWeaponProfile3.ReadyMissiles = 2;
				groundWeaponProfile3.ReserveMissiles = 5;
				groundWeaponProfile3.RackReload = 24f;
				groundWeaponProfile3.FixedLauncher = true;
				groundWeaponProfile3.MissileMuzzles = new Vector3[2]
				{
					new Vector3(-0.996f, 0.848f, 0.665f),
					new Vector3(-1.284f, 0.848f, 0.665f)
				};
				groundWeaponProfile3.MachineGunMuzzle = new Vector3(0.22f, 0f, 0.36f);
				break;
			case "BTR82A":
				groundWeaponProfile3.MainKind = GroundWeaponKind.Autocannon30;
				groundWeaponProfile3.Main = Gun(0.25f, 460f, 300f, 0.085f, 0.025f, 1f) /* Fix62: 30 mm 230 -> 460 (x2) */;
				groundWeaponProfile3.MainBurst = 4;
				groundWeaponProfile3.MainBurstPause = 1.25f;
				groundWeaponProfile3.MachineGunMuzzle = new Vector3(0.18f, 0.03f, 0.67f);
				break;
			case "StationaryTOW":
			case "M1167TOW":
				groundWeaponProfile3.MainKind = GroundWeaponKind.GuidedMissile;
				groundWeaponProfile3.Main = Guided((model == "StationaryTOW") ? 10 : 12, 450f, 1.4f);
				groundWeaponProfile3.ReadyMissiles = 1;
				groundWeaponProfile3.ReserveMissiles = -1;
				groundWeaponProfile3.RackReload = groundWeaponProfile3.Main.ReloadSeconds;
				groundWeaponProfile3.MissileGap = groundWeaponProfile3.Main.ReloadSeconds;
				return groundWeaponProfile3;
			default:
				return null;
			}
			groundWeaponProfile3.MachineGun = Gun(0.1f, 280f, 150f, 0.012f, 0f, 0.15f);
			groundWeaponProfile3.MachineGun.Projectile.Radius = 0.008f;
			groundWeaponProfile3.MachineGun.FlashSeconds = 0.018f;
			groundWeaponProfile3.MachineGun.SmokeSeconds = 0f;
			groundWeaponProfile3.Main.Validate();
			return groundWeaponProfile3;
		}

		public static int NativeKind(GroundWeaponKind k)
		{
			return k switch
			{
				GroundWeaponKind.ArtilleryShell => 11, 
				GroundWeaponKind.TankShell => 11, 
				GroundWeaponKind.LightShell => 15, 
				GroundWeaponKind.Autocannon30 => 12, 
				GroundWeaponKind.Autocannon25 => 16, 
				GroundWeaponKind.MachineGun => 13, 
				_ => 14, 
			};
		}

		public static float NativeDamage(int kind, float original)
		{
			return kind switch
			{
				11 => 30f, 
				12 => 6f, 
				13 => 0.65f, 
				14 => 45f, 
				15 => 20f, 
				16 => 4f, 
				_ => original, 
			};
		}
	}
}
