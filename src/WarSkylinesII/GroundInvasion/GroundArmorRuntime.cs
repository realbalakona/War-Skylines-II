using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using WarSkylinesII.Optimization;

namespace GroundInvasion
{
	public static class GroundArmorRuntime
	{
		private static readonly ConditionalWeakTable<GroundVehicle, GroundArmorState> States = new ConditionalWeakTable<GroundVehicle, GroundArmorState>();

		private static readonly ConditionalWeakTable<ImpactEvent, GroundArmorResult> Results = new ConditionalWeakTable<ImpactEvent, GroundArmorResult>();

		public static GroundArmorState State(GroundVehicle v)
		{
			if (v == null || !States.TryGetValue(v, out var value))
			{
				return null;
			}
			return value;
		}

		public static GroundVehicle Register(GroundVehicle v, string model)
		{
			if (v != null && State(v) == null)
			{
				States.Add(v, new GroundArmorState
				{
					Profile = GroundArmorProfile.Create(model, v.Armor)
				});
			}
			return v;
		}

		public static GroundArmorResult Result(ImpactEvent impact)
		{
			if (impact == null || !Results.TryGetValue(impact, out var value))
			{
				return null;
			}
			return value;
		}

		public static void Bind(ImpactEvent impact, GroundArmorResult result)
		{
			if (Result(impact) == null)
			{
				Results.Add(impact, result);
			}
		}

		public static float Penetration(GroundWeaponKind kind)
		{
			return kind switch
			{
				GroundWeaponKind.ArtilleryShell => 100f, 
				GroundWeaponKind.MachineGun => 7f, 
				GroundWeaponKind.Autocannon25 => 75f, 
				GroundWeaponKind.Autocannon30 => 90f, 
				GroundWeaponKind.LightShell => 160f, 
				GroundWeaponKind.GuidedMissile => 940f, 
				_ => 850f, 
			};
		}

		public static float Severity(GroundWeaponKind kind)
		{
			return kind switch
			{
				GroundWeaponKind.ArtilleryShell => 55f, 
				GroundWeaponKind.MachineGun => 7f, 
				GroundWeaponKind.Autocannon25 => 18f, 
				GroundWeaponKind.Autocannon30 => 22f, 
				GroundWeaponKind.LightShell => 38f, 
				GroundWeaponKind.GuidedMissile => 62f, 
				_ => 65f, 
			};
		}

		private static bool Finite(float x)
		{
			if (!float.IsNaN(x))
			{
				return !float.IsInfinity(x);
			}
			return false;
		}

		private static float Clamp(float x, float a, float b)
		{
			return Math.Max(a, Math.Min(b, x));
		}

		public static VehicleHitbox Hull(GroundVehicle v)
		{
			foreach (VehicleHitbox hitbox in v.Hitboxes)
			{
				if (hitbox.Part == HitPart.Hull && hitbox.Space == HitboxSpace.Hull)
				{
					return hitbox;
				}
			}
			if (v.Hitboxes.Count <= 0)
			{
				return null;
			}
			return v.Hitboxes[0];
		}

		public static Vector3 Local(GroundVehicle v, Vector3 point)
		{
			return Vector3.Transform(point - v.Mount.HullPosition, Quaternion.Conjugate(Quaternion.Normalize(v.Mount.HullRotation)));
		}

		private static float Roll(GroundVehicle v, int salt)
		{
			int num = (v.Id * 73856093) ^ (State(v).Hits * 19349663) ^ salt;
			uint num2 = ((uint)num ^ ((uint)num >> 16)) * 2146121005;
			int num3 = (int)(num2 ^ (num2 >> 15)) * -2073254261;
			return (float)(((uint)num3 ^ ((uint)num3 >> 16)) & 0xFFFFFF) / 16777216f;
		}

		public static bool HasAmmunition(GroundVehicle v)
		{
			GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(v);
			if (groundWeaponState == null)
			{
				return GroundArtilleryWeapons.HasAmmunition(original: true, v);
			}
			if (groundWeaponState.Profile.MainKind == GroundWeaponKind.GuidedMissile)
			{
				if (groundWeaponState.Rack != null)
				{
					if (groundWeaponState.Rack.Ready <= 0)
					{
						return GroundArtilleryWeapons.HasAmmunition(groundWeaponState.Rack.Reserve != 0, v);
					}
					return GroundArtilleryWeapons.HasAmmunition(original: true, v);
				}
				return GroundArtilleryWeapons.HasAmmunition(original: false, v);
			}
			return GroundArtilleryWeapons.HasAmmunition(original: true, v);
		}

		public static float EffectiveArmor(GroundVehicle v, HitResult hit, Vector3 direction)
		{
			// Fix57: zoned armor (turret cheeks, mantlet, upper/lower glacis, skirts, ...).
			if (State(v) != null)
			{
				return GroundHullSystem.EffectiveArmor(v, hit, direction, RoundClass.KineticEnergy);
			}
			GroundArmorState groundArmorState = State(v);
			if (groundArmorState == null)
			{
				return float.PositiveInfinity;
			}
			VehicleHitbox vehicleHitbox = Hull(v);
			Vector3 vector = Local(v, hit.Point);
			float localHeight = ((vehicleHitbox == null) ? 0f : ((vector.Y - vehicleHitbox.LocalCenter.Y) / Math.Max(0.1f, vehicleHitbox.HalfExtents.Y)));
			float val = 1f;
			if (direction.LengthSquared() > 1E-08f && hit.Normal.LengthSquared() > 1E-08f)
			{
				val = Math.Abs(Vector3.Dot(Vector3.Normalize(direction), Vector3.Normalize(hit.Normal)));
			}
			return groundArmorState.Profile.Plate(hit.Face, hit.Part, localHeight) / Math.Max(0.2f, val);
		}

		internal static bool SegmentBox(Vector3 start, Vector3 end, Vector3 c, Vector3 e, out float entry)
		{
			float num = 0f;
			float num2 = 1f;
			Vector3 vector = end - start;
			for (int i = 0; i < 3; i++)
			{
				float num3 = i switch
				{
					1 => start.Y, 
					0 => start.X, 
					_ => start.Z, 
				};
				float num4 = i switch
				{
					1 => vector.Y, 
					0 => vector.X, 
					_ => vector.Z, 
				};
				float num5 = i switch
				{
					1 => c.Y, 
					0 => c.X, 
					_ => c.Z, 
				};
				float num6 = i switch
				{
					1 => e.Y, 
					0 => e.X, 
					_ => e.Z, 
				};
				if (Math.Abs(num4) < 1E-07f)
				{
					if (num3 < num5 - num6 || num3 > num5 + num6)
					{
						entry = 0f;
						return false;
					}
					continue;
				}
				float num7 = (num5 - num6 - num3) / num4;
				float num8 = (num5 + num6 - num3) / num4;
				if (num7 > num8)
				{
					float num9 = num7;
					num7 = num8;
					num8 = num9;
				}
				num = Math.Max(num, num7);
				num2 = Math.Min(num2, num8);
				if (num > num2)
				{
					entry = 0f;
					return false;
				}
			}
			entry = num;
			if (num2 >= 0f)
			{
				return num <= 1f;
			}
			return false;
		}

		public static GroundDamageModule Module(GroundVehicle v, HitResult hit, Vector3 direction)
		{
			return GroundCoreOptimizationDriver.Module(v, hit, direction);
		}

		public static GroundArmorResult Apply(GroundVehicle v, HitResult hit, float strength, GroundWeaponKind kind, Vector3 velocity, float muzzleSpeed)
		{
			GroundArmorState groundArmorState = State(v);
			if (groundArmorState == null)
			{
				throw new InvalidOperationException("Register armor before resolving it.");
			}
			// Fix57: armor zones, reactive tiles, internal components, crew and fires.
			return GroundHullSystem.Resolve(v, hit, strength, kind, velocity, muzzleSpeed);
		}

		public static GroundArmorResult ApplyLegacy(GroundVehicle v, HitResult hit, float strength, GroundWeaponKind kind, Vector3 velocity, float muzzleSpeed)
		{
			GroundArmorState groundArmorState = State(v);
			GroundArmorResult groundArmorResult = new GroundArmorResult
			{
				Outcome = GroundDamageOutcome.Rejected
			};
			if (!Finite(strength) || strength <= 0f || v.Health <= 0f)
			{
				return groundArmorResult;
			}
			groundArmorState.Hits++;
			float num = ((velocity.LengthSquared() > 1E-08f && hit.Normal.LengthSquared() > 1E-08f) ? Math.Abs(Vector3.Dot(Vector3.Normalize(velocity), Vector3.Normalize(hit.Normal))) : 1f);
			float num2 = ((kind == GroundWeaponKind.GuidedMissile || muzzleSpeed <= 0f) ? 1f : Clamp(velocity.Length() / muzzleSpeed, 0.45f, 1f));
			groundArmorResult.Penetration = Penetration(kind) * num2 * num2;
			groundArmorResult.EffectiveArmor = EffectiveArmor(v, hit, velocity);
			groundArmorResult.Module = Module(v, hit, velocity);
			if (hit.Part == HitPart.Track)
			{
				float num3 = Severity(kind) * Clamp(strength, 0.1f, 2f);
				groundArmorState.RunningGear = Math.Max(0f, groundArmorState.RunningGear - num3);
				if (groundArmorState.RunningGear <= 45f)
				{
					v.RestoreCondition(v.Health, mobilityDisabled: true);
					groundArmorResult.Outcome = GroundDamageOutcome.MobilityKill;
				}
				else
				{
					groundArmorResult.Outcome = GroundDamageOutcome.Stopped;
				}
				VehicleHitbox vehicleHitbox = Hull(v);
				Vector3 value = ((velocity.LengthSquared() > 1E-08f) ? Vector3.Normalize(velocity) : Vector3.Zero);
				Vector3 vector = Local(v, hit.Point);
				Vector3 vector2 = Vector3.Transform(value, Quaternion.Conjugate(Quaternion.Normalize(v.Mount.HullRotation)));
				if (vehicleHitbox == null || groundArmorResult.Penetration < 35f || !SegmentBox(vector, vector + vector2 * 16f, vehicleHitbox.LocalCenter, vehicleHitbox.HalfExtents, out var entry))
				{
					groundArmorState.Last = groundArmorResult;
					return groundArmorResult;
				}
				hit.Part = HitPart.Hull;
				hit.Point = v.Mount.HullPosition + Vector3.Transform(vector + vector2 * (entry * 16f), v.Mount.HullRotation);
				num = HullEntryNormal(v, vector, vector2, vehicleHitbox, ref hit);
				groundArmorResult.EffectiveArmor = EffectiveArmor(v, hit, velocity) + 25f;
				groundArmorResult.Module = Module(v, hit, velocity);
			}
			if (num < ((kind == GroundWeaponKind.GuidedMissile) ? 0.1f : 0.18f))
			{
				groundArmorResult.Outcome = GroundDamageOutcome.Ricochet;
				groundArmorState.Last = groundArmorResult;
				return groundArmorResult;
			}
			if (groundArmorResult.Penetration < groundArmorResult.EffectiveArmor)
			{
				groundArmorResult.Outcome = GroundDamageOutcome.Stopped;
				groundArmorState.Last = groundArmorResult;
				return groundArmorResult;
			}
			groundArmorResult.Penetrated = true;
			groundArmorResult.Outcome = GroundDamageOutcome.Penetrated;
			float num4 = Severity(kind) * Clamp(strength, 0.1f, 2f) * Clamp(0.6f + 0.4f * (1f - groundArmorResult.EffectiveArmor / Math.Max(1f, groundArmorResult.Penetration)), 0.6f, 1f);
			bool mobilityDisabled = v.MobilityDisabled;
			if (groundArmorResult.Module == GroundDamageModule.Engine)
			{
				groundArmorState.Engine = Math.Max(0f, groundArmorState.Engine - num4 * 1.8f);
				if (groundArmorState.Engine <= 35f)
				{
					mobilityDisabled = true;
					groundArmorResult.Outcome = GroundDamageOutcome.MobilityKill;
				}
			}
			if (groundArmorResult.Module == GroundDamageModule.Fuel)
			{
				groundArmorState.Fuel = Math.Max(0f, groundArmorState.Fuel - num4 * 1.7f);
				if (Roll(v, 31) < 0.72f)
				{
					if (!groundArmorState.Burning)
					{
						groundArmorState.FireAge = 0f;
					}
					groundArmorState.FuelIgnited = true;
					groundArmorState.FireRemaining = Math.Max(groundArmorState.FireRemaining, 24f);
					groundArmorResult.Outcome = GroundDamageOutcome.FuelFire;
				}
			}
			if (groundArmorResult.Module == GroundDamageModule.Ammunition && HasAmmunition(v))
			{
				groundArmorState.Ammunition = Math.Max(0f, groundArmorState.Ammunition - num4 * 1.7f);
				if (groundArmorState.Ammunition < 65f && Roll(v, 77) < 0.58f)
				{
					groundArmorState.Exploded = true;
					groundArmorResult.Exploded = true;
					groundArmorResult.Outcome = GroundDamageOutcome.AmmunitionExplosion;
					num4 = v.Health;
				}
				else
				{
					if (!groundArmorState.Burning)
					{
						groundArmorState.FireAge = 0f;
					}
					groundArmorState.AmmoIgnited = true;
					groundArmorState.FireRemaining = Math.Max(groundArmorState.FireRemaining, 18f);
					groundArmorResult.Outcome = GroundDamageOutcome.AmmunitionFire;
				}
			}
			float health = v.Health;
			v.RestoreCondition(health - num4, mobilityDisabled);
			groundArmorResult.Damage = health - v.Health;
			if (v.Health <= 0f && !groundArmorResult.Exploded)
			{
				groundArmorResult.Outcome = GroundDamageOutcome.Destroyed;
			}
			groundArmorState.Last = groundArmorResult;
			return groundArmorResult;
		}

		public static GroundArmorResult Advance(GroundVehicle v, float dt)
		{
			// Fix57: the hull system runs fires once it has taken the vehicle over (its first hit).
			return GroundHullSystem.Tracked(v) ? GroundHullSystem.Advance(v, dt) : AdvanceLegacy(v, dt);
		}

		public static GroundArmorResult AdvanceLegacy(GroundVehicle v, float dt)
		{
			if (!Finite(dt) || dt < 0f)
			{
				throw new ArgumentOutOfRangeException("dt");
			}
			GroundArmorState groundArmorState = State(v);
			if (groundArmorState == null || !groundArmorState.Burning || dt == 0f || v.Health <= 0f)
			{
				return null;
			}
			float num = Math.Min(dt, groundArmorState.FireRemaining);
			groundArmorState.FireRemaining = Math.Max(0f, groundArmorState.FireRemaining - dt);
			groundArmorState.FireAge += num;
			float health = v.Health;
			bool flag = groundArmorState.AmmoIgnited && HasAmmunition(v) && groundArmorState.FireAge >= 10f;
			if (flag)
			{
				groundArmorState.Exploded = true;
			}
			v.RestoreCondition(flag ? 0f : (health - num * (groundArmorState.FuelIgnited ? 3.2f : 2.2f)), v.MobilityDisabled || groundArmorState.Engine <= 35f);
			return groundArmorState.Last = new GroundArmorResult
			{
				Damage = health - v.Health,
				Module = (groundArmorState.AmmoIgnited ? GroundDamageModule.Ammunition : GroundDamageModule.Fuel),
				Penetrated = true,
				Exploded = flag,
				Outcome = (flag ? GroundDamageOutcome.AmmunitionExplosion : ((v.Health <= 0f) ? GroundDamageOutcome.Destroyed : (groundArmorState.FuelIgnited ? GroundDamageOutcome.FuelFire : GroundDamageOutcome.AmmunitionFire)))
			};
		}

		internal static float HullEntryNormal(GroundVehicle v, Vector3 start, Vector3 direction, VehicleHitbox hull, ref HitResult hit)
		{
			float num = float.NegativeInfinity;
			int num2 = 0;
			float num3 = 1f;
			for (int i = 0; i < 3; i++)
			{
				float num4 = i switch
				{
					1 => start.Y, 
					0 => start.X, 
					_ => start.Z, 
				};
				float num5 = i switch
				{
					1 => direction.Y, 
					0 => direction.X, 
					_ => direction.Z, 
				};
				float num6 = i switch
				{
					1 => hull.LocalCenter.Y, 
					0 => hull.LocalCenter.X, 
					_ => hull.LocalCenter.Z, 
				};
				float num7 = i switch
				{
					1 => hull.HalfExtents.Y, 
					0 => hull.HalfExtents.X, 
					_ => hull.HalfExtents.Z, 
				};
				if (!(Math.Abs(num5) < 1E-07f))
				{
					float num8 = (((num5 > 0f) ? (num6 - num7) : (num6 + num7)) - num4) / num5;
					if (num8 > num)
					{
						num = num8;
						num2 = i;
						num3 = ((!(num5 > 0f)) ? 1 : (-1));
					}
				}
			}
			Vector3 vector = num2 switch
			{
				1 => new Vector3(0f, num3, 0f), 
				0 => new Vector3(num3, 0f, 0f), 
				_ => new Vector3(0f, 0f, num3), 
			};
			hit.Face = num2 switch
			{
				1 => (num3 > 0f) ? HitFace.Top : HitFace.Bottom, 
				0 => (num3 > 0f) ? HitFace.Right : HitFace.Left, 
				_ => (!(num3 > 0f)) ? HitFace.Rear : HitFace.Front, 
			};
			hit.Normal = Vector3.Transform(vector, v.Mount.HullRotation);
			return Math.Abs(Vector3.Dot(direction, vector));
		}
	}
}
