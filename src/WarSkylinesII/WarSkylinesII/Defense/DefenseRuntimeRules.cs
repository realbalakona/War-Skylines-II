using System;
using WarSkylinesII.Combat;

namespace WarSkylinesII.Defense
{
	internal static class DefenseRuntimeRules
	{
		internal static float GunInterval(WeaponProfile weapon)
		{
			float val = ((weapon.BurstCooldownSeconds > 0f) ? weapon.BurstCooldownSeconds : weapon.CooldownSeconds);
			float val2 = ((weapon.FireRateRpm > 0f) ? ((float)Math.Max(1, weapon.RoundsPerPacket) * 60f / weapon.FireRateRpm) : 0f);
			return Math.Max(0.05f, Math.Max(val, val2));
		}

		internal static int GunPacket(int ammo, int requested)
		{
			return Math.Min(Math.Max(0, ammo), Math.Max(1, requested));
		}

		internal static bool LocalTrack(float distance, float range)
		{
			if (range > 0f && distance >= 0f)
			{
				return distance <= range;
			}
			return false;
		}

		internal static NativeDefensePlacementKind RecoveryKind(NativeDefensePlacementKind modelKind, string profileId)
		{
			if (modelKind == NativeDefensePlacementKind.Msam && profileId == "samp_t_ng")
			{
				return NativeDefensePlacementKind.SampTNg;
			}
			if (modelKind == NativeDefensePlacementKind.Thaad && profileId == "skysonic")
			{
				return NativeDefensePlacementKind.SkySonic;
			}
			return modelKind;
		}
	}
}
