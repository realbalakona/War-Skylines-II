using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;

namespace WarSkylinesII.Optimization
{
	public static class GroundCoreOptimizationDriver
	{
		private static readonly ConditionalWeakTable<GroundVehicle, TargetKinematics> Targets = new ConditionalWeakTable<GroundVehicle, TargetKinematics>();

		private static readonly ConditionalWeakTable<GroundVehicle, GroundArmorResult> Fires = new ConditionalWeakTable<GroundVehicle, GroundArmorResult>();

		public static TargetKinematics TargetFor(GroundVehicle observer, GroundVehicle candidate, Vector3 point)
		{
			TargetKinematics orCreateValue = Targets.GetOrCreateValue(observer);
			orCreateValue.EntityId = candidate.Id;
			orCreateValue.Position = point;
			orCreateValue.Velocity = candidate.Mount.HullVelocity;
			return orCreateValue;
		}

		public static GroundArmorResult FireStatus(GroundVehicle v)
		{
			if (!(v.Health <= 0f))
			{
				return Fires.GetOrCreateValue(v);
			}
			return new GroundArmorResult();
		}

		public static bool Resolve(GroundSimulation sim, GroundVehicle observer, out TargetKinematics target)
		{
			target = null;
			if (observer.Target == null)
			{
				return false;
			}
			GroundVehicle groundVehicle = sim.FindVehicle(observer.Target.EntityId);
			if (GroundArmorRuntime.State(groundVehicle) == null)
			{
				return false;
			}
			if (groundVehicle.Health <= 0f || groundVehicle.Id == observer.Id || (groundVehicle.Team != GroundTeam.Neutral && groundVehicle.Team == observer.Team))
			{
				observer.Target = null;
				return true;
			}
			// Fix59: a howitzer fires indirectly at the point it was laid on (lead included). Replacing that with a
			// line-of-sight aim point and the target's live velocity left player batteries with no solution, ever.
			if (GroundArtilleryWeapons.State(observer) != null)
			{
				target = observer.Target;
				return true;
			}
			if (!GroundArmorTargeting.Aim(sim, observer, groundVehicle, out var point))
			{
				observer.Target = null;
				return true;
			}
			TargetKinematics targetKinematics = (observer.Target = TargetFor(observer, groundVehicle, point));
			target = targetKinematics;
			return true;
		}

		public static bool Aim(GroundSimulation sim, GroundVehicle shooter, GroundVehicle target, out Vector3 point)
		{
			if (!GroundArmorTargeting.Aims.TryGetValue(shooter, out var value))
			{
				value = new Dictionary<int, GroundArmorTargeting.AimCache>();
				GroundArmorTargeting.Aims.Add(shooter, value);
			}
			if (value.TryGetValue(target.Id, out var value2) && sim.SimulationTime < value2.Until)
			{
				point = target.Mount.HullPosition + Vector3.Transform(value2.LocalPoint, target.Mount.HullRotation);
				return true;
			}
			if (value.Count > 32)
			{
				value.Clear();
			}
			VehicleHitbox vehicleHitbox = GroundArmorRuntime.Hull(target);
			Vector3 vector = GroundArmorTargeting.Muzzle(shooter);
			Vector3 vector2 = vehicleHitbox?.LocalCenter ?? Vector3.UnitY;
			Vector3 vector3 = vehicleHitbox?.HalfExtents ?? new Vector3(1f);
			point = Vector3.Zero;
			float num = float.MaxValue;
			bool flag = false;
			GroundWeaponKind kind = GroundWeaponRuntime.State(shooter)?.Profile.MainKind ?? GroundWeaponKind.GuidedMissile;
			for (int i = 0; i < 3; i++)
			{
				Vector3 vector4 = target.Mount.HullPosition + Vector3.Transform(i switch
				{
					1 => vector2 + new Vector3(0f, (0f - vector3.Y) * 0.42f, 0f), 
					0 => vector2, 
					_ => vector2 + new Vector3(0f, vector3.Y * 0.35f, 0f), 
				}, target.Mount.HullRotation);
				Vector3 vector5 = Vector3.Transform(vector4 - vector, Quaternion.Conjugate(Quaternion.Normalize(shooter.Mount.HullRotation)));
				float num2 = (float)(Math.Atan2(vector5.Y, Math.Sqrt(vector5.X * vector5.X + vector5.Z * vector5.Z)) * 180.0 / Math.PI);
				if (!(num2 < shooter.Definition.MinElevationDegrees) && !(num2 > shooter.Definition.MaxElevationDegrees) && sim.ClearLine(vector, vector4, shooter.Id, target.Id))
				{
					Vector3 vector6 = GroundArmorRuntime.Local(target, vector) - vector2;
					HitFace hitFace;
					if (Math.Abs(vector6.Z / vector3.Z) > Math.Abs(vector6.X / vector3.X))
					{
						hitFace = ((!(vector6.Z > 0f)) ? HitFace.Rear : HitFace.Front);
					}
					else
					{
						hitFace = ((vector6.X > 0f) ? HitFace.Right : HitFace.Left);
					}
					Vector3 normal = Vector3.Transform(hitFace switch
					{
						HitFace.Right => Vector3.UnitX, 
						HitFace.Rear => -Vector3.UnitZ, 
						HitFace.Front => Vector3.UnitZ, 
						_ => -Vector3.UnitX, 
					}, target.Mount.HullRotation);
					HitResult hit = new HitResult
					{
						Face = hitFace,
						Part = HitPart.Hull,
						Point = vector4,
						Normal = normal
					};
					float num3 = ((GroundArmorRuntime.State(target) == null) ? 0f : GroundArmorRuntime.EffectiveArmor(target, hit, vector4 - vector));
					float num4 = (float)((num3 > GroundArmorRuntime.Penetration(kind)) ? 10000 : 0) + num3 * 0.001f + (float)i * 0.08f;
					if (num4 < num)
					{
						num = num4;
						point = vector4;
						flag = true;
					}
				}
			}
			if (flag)
			{
				if (!value.TryGetValue(target.Id, out value2))
				{
					value2 = new GroundArmorTargeting.AimCache();
					value[target.Id] = value2;
				}
				value2.Until = sim.SimulationTime + 0.25;
				value2.LocalPoint = GroundArmorRuntime.Local(target, point);
			}
			return flag;
		}

		private static bool SegmentBox(Vector3 start, Vector3 end, Vector3 c, Vector3 e, out float entry)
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
			if (hit.Part == HitPart.Track)
			{
				return GroundDamageModule.RunningGear;
			}
			if (GroundArmorRuntime.State(v) != null && GroundArmorRuntime.State(v).Profile.Model == "StationaryTOW")
			{
				return GroundDamageModule.Structure;
			}
			VehicleHitbox vehicleHitbox = GroundArmorRuntime.Hull(v);
			if (vehicleHitbox == null || direction.LengthSquared() < 1E-08f)
			{
				return GroundDamageModule.Structure;
			}
			Vector3 vector = GroundArmorRuntime.Local(v, hit.Point);
			Vector3 vector2 = Vector3.Transform(Vector3.Normalize(direction), Quaternion.Conjugate(Quaternion.Normalize(v.Mount.HullRotation)));
			Vector3 localCenter = vehicleHitbox.LocalCenter;
			Vector3 halfExtents = vehicleHitbox.HalfExtents;
			if (!SegmentBox(vector, vector + vector2 * 16f, localCenter, halfExtents + new Vector3(0.06f), out var _))
			{
				return GroundDamageModule.Structure;
			}
			float num = ((GroundArmorRuntime.State(v) != null && GroundArmorRuntime.State(v).Profile.EngineForward) ? 1 : (-1));
			float num2 = float.MaxValue;
			GroundDamageModule result = GroundDamageModule.Structure;
			for (int i = 0; i < 3; i++)
			{
				Vector3 c = i switch
				{
					1 => localCenter + new Vector3(halfExtents.X * 0.64f, (0f - halfExtents.Y) * 0.05f, (0f - halfExtents.Z) * 0.25f), 
					0 => localCenter + new Vector3(0f, 0f, num * halfExtents.Z * 0.58f), 
					_ => localCenter + new Vector3((0f - halfExtents.X) * 0.6f, halfExtents.Y * 0.1f, (0f - halfExtents.Z) * 0.06f), 
				};
				Vector3 e = i switch
				{
					1 => new Vector3(halfExtents.X * 0.24f, halfExtents.Y * 0.62f, halfExtents.Z * 0.29f), 
					0 => new Vector3(halfExtents.X * 0.43f, halfExtents.Y * 0.72f, halfExtents.Z * 0.25f), 
					_ => new Vector3(halfExtents.X * 0.27f, halfExtents.Y * 0.65f, halfExtents.Z * 0.29f), 
				};
				if (SegmentBox(vector, vector + vector2 * 16f, c, e, out var entry2) && entry2 < num2)
				{
					num2 = entry2;
					result = (GroundDamageModule)(i + 2);
				}
			}
			return result;
		}

		public static GroundArmorResult AdvanceQuiet(GroundVehicle v, float dt)
		{
			// Fix57: fires, cook-offs and crew are advanced by the hull system once it has taken the vehicle over.
			return GroundHullSystem.Tracked(v) ? GroundHullSystem.Advance(v, dt, reuse: true) : AdvanceQuietLegacy(v, dt);
		}

		public static GroundArmorResult AdvanceQuietLegacy(GroundVehicle v, float dt)
		{
			if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f)
			{
				throw new ArgumentOutOfRangeException("dt");
			}
			GroundArmorState groundArmorState = GroundArmorRuntime.State(v);
			if (groundArmorState == null || !groundArmorState.Burning || dt == 0f || v.Health <= 0f)
			{
				return null;
			}
			float num = Math.Min(dt, groundArmorState.FireRemaining);
			groundArmorState.FireRemaining = Math.Max(0f, groundArmorState.FireRemaining - dt);
			groundArmorState.FireAge += num;
			float health = v.Health;
			bool flag = groundArmorState.AmmoIgnited && GroundArmorRuntime.HasAmmunition(v) && groundArmorState.FireAge >= 10f;
			if (flag)
			{
				groundArmorState.Exploded = true;
			}
			v.RestoreCondition(flag ? 0f : (health - num * (groundArmorState.FuelIgnited ? 3.2f : 2.2f)), v.MobilityDisabled || groundArmorState.Engine <= 35f);
			GroundArmorResult groundArmorResult = FireStatus(v);
			groundArmorResult.Damage = health - v.Health;
			groundArmorResult.Module = (groundArmorState.AmmoIgnited ? GroundDamageModule.Ammunition : GroundDamageModule.Fuel);
			groundArmorResult.Penetrated = true;
			groundArmorResult.Exploded = flag;
			ref GroundDamageOutcome outcome = ref groundArmorResult.Outcome;
			GroundDamageOutcome groundDamageOutcome;
			if (flag)
			{
				groundDamageOutcome = GroundDamageOutcome.AmmunitionExplosion;
			}
			else if (v.Health <= 0f)
			{
				groundDamageOutcome = GroundDamageOutcome.Destroyed;
			}
			else
			{
				groundDamageOutcome = (groundArmorState.FuelIgnited ? GroundDamageOutcome.FuelFire : GroundDamageOutcome.AmmunitionFire);
			}
			outcome = groundDamageOutcome;
			groundArmorState.Last = groundArmorResult;
			return groundArmorResult;
		}
	}
}
