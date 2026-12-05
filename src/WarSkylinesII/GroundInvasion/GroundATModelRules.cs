using System.Numerics;

namespace GroundInvasion
{
	public static class GroundATModelRules
	{
		public const int StrykerAcquisitionBit = 134217728;

		public static int Kind(string model)
		{
			int num = GroundPlayerArmorCatalog.Kind(model);
			if (num != 0)
			{
				return num;
			}
			return model switch
			{
				"M1134ATGM" => 3, 
				"M1167TOW" => 2, 
				"StationaryTOW" => 1, 
				_ => 0, 
			};
		}

		public static int Capacity(int kind)
		{
			return kind switch
			{
				5 => 4, 
				3 => 12, 
				2 => 8, 
				1 => 6, 
				_ => 0, 
			};
		}

		public static GroundWeaponProfile Profile(string model)
		{
			if (model != "M1134ATGM")
			{
				return null;
			}
			WeaponDefinition main = new WeaponDefinition
			{
				ReloadSeconds = 3f,
				RecoilDistance = 0f,
				TurretTurnSpeedDegrees = 45f,
				ElevationSpeedDegrees = 30f,
				MinElevationDegrees = -12f,
				MaxElevationDegrees = 35f,
				FlashSeconds = 0.04f,
				SmokeSeconds = 0.75f,
				Projectile = new ProjectileDefinition
				{
					MuzzleSpeed = 100f,
					GravityScale = 0f,
					MaxRange = 550f,
					MaxLifetime = 10f,
					Radius = 0.055f,
					Damage = 1.4f,
					GuidanceDegreesPerSecond = 40f
				}
			};
			GroundWeaponProfile groundWeaponProfile = new GroundWeaponProfile();
			groundWeaponProfile.Model = model;
			groundWeaponProfile.MainKind = GroundWeaponKind.GuidedMissile;
			groundWeaponProfile.Main = main;
			groundWeaponProfile.ReadyMissiles = 2;
			groundWeaponProfile.ReserveMissiles = 10;
			groundWeaponProfile.RackReload = 24f;
			groundWeaponProfile.MissileGap = 3f;
			groundWeaponProfile.MissileMuzzles = new Vector3[2]
			{
				new Vector3(0.23f, 0f, 0.98f),
				new Vector3(-0.23f, 0f, 0.98f)
			};
			return groundWeaponProfile;
		}

		public static bool ValidAmmo(GroundATAmmoSnapshot s)
		{
			int num = Capacity(s.Kind);
			int num2 = ((s.Kind != 3) ? 1 : 2);
			if (num > 0 && s.Ready >= 0 && s.Ready <= num2 && s.Reserve >= 0 && s.Ready + s.Reserve <= num && s.Pending >= 0 && s.Pending <= num - s.Ready - s.Reserve && Finite(s.X) && Finite(s.Y) && Finite(s.Z) && Finite(s.RackReload) && s.RackReload >= 0f && s.RackReload <= 120f && Finite(s.Gap) && s.Gap >= 0f && s.Gap <= 120f && Finite(s.SupplyRemaining) && s.SupplyRemaining >= 0f)
			{
				return s.SupplyRemaining <= 120f;
			}
			return false;
		}

		private static bool Finite(float x)
		{
			if (!float.IsNaN(x))
			{
				return !float.IsInfinity(x);
			}
			return false;
		}

		public static void SyncMuzzle(GroundVehicle v)
		{
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(v);
			if (groundWeaponState != null && groundWeaponState.Profile.MainKind == GroundWeaponKind.GuidedMissile && groundWeaponState.Profile.MissileMuzzles != null && groundWeaponState.Rack != null)
			{
				int nextSlot = groundWeaponState.Rack.NextSlot;
				if (nextSlot >= 0 && nextSlot < groundWeaponState.Profile.MissileMuzzles.Length)
				{
					v.Mount.MuzzleOffset = groundWeaponState.Profile.MissileMuzzles[nextSlot];
				}
			}
		}
	}
}
