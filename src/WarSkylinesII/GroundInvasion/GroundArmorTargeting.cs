using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using WarSkylinesII.Optimization;

namespace GroundInvasion
{
	public static class GroundArmorTargeting
	{
		internal sealed class AimCache
		{
			internal double Until;

			internal Vector3 LocalPoint;
		}

		private sealed class Lock
		{
			internal int Id;

			internal float Age;
		}

		internal static readonly ConditionalWeakTable<GroundVehicle, Dictionary<int, AimCache>> Aims = new ConditionalWeakTable<GroundVehicle, Dictionary<int, AimCache>>();

		private static readonly ConditionalWeakTable<AntiTankDirector, ConditionalWeakTable<GroundVehicle, Lock>> Locks = new ConditionalWeakTable<AntiTankDirector, ConditionalWeakTable<GroundVehicle, Lock>>();

		public static void Clear(AntiTankDirector director)
		{
			Locks.Remove(director);
		}

		public static Vector3 Muzzle(GroundVehicle v)
		{
			if (v.Frame == null)
			{
				return v.Mount.HullPosition + Vector3.Transform(v.Mount.TurretPivotOffset + v.Mount.GunPivotOffset + v.Mount.MuzzleOffset, v.Mount.HullRotation);
			}
			return v.Frame.MuzzleWorldPosition;
		}

		public static bool Aim(GroundSimulation sim, GroundVehicle shooter, GroundVehicle target, out Vector3 point)
		{
			return GroundCoreOptimizationDriver.Aim(sim, shooter, target, out point);
		}

		public static void Update(AntiTankDirector unused, GroundSimulation sim, IList<GroundVehicle> defenses, IReadOnlyList<GroundUnitMotion> attackers, float dt)
		{
			if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f)
			{
				throw new ArgumentOutOfRangeException("dt");
			}
			if (!Locks.TryGetValue(unused, out var value))
			{
				value = new ConditionalWeakTable<GroundVehicle, Lock>();
				Locks.Add(unused, value);
			}
			foreach (GroundVehicle defense in defenses)
			{
				if (!value.TryGetValue(defense, out var value2))
				{
					value2 = new Lock();
					value.Add(defense, value2);
				}
				int num = ((defense.Target != null) ? defense.Target.EntityId : 0);
				defense.Trigger = false;
				defense.Target = null;
				if (defense.Health <= 0f)
				{
					continue;
				}
				Vector3 value3 = Muzzle(defense);
				float num2 = float.MaxValue;
				GroundVehicle groundVehicle = null;
				Vector3 position = Vector3.Zero;
				foreach (GroundUnitMotion attacker in attackers)
				{
					GroundVehicle vehicle = attacker.Vehicle;
					if (attacker.Outcome != GroundUnitOutcome.Moving || vehicle.Health <= 0f || vehicle.Team == defense.Team || !MayReach(defense, vehicle) || !Aim(sim, defense, vehicle, out var point))
					{
						continue;
					}
					float num3 = Vector3.Distance(value3, point);
					if (!(num3 < 6f) && !(num3 > defense.Definition.Projectile.MaxRange * 0.95f))
					{
						float num4 = num3 * ((num == vehicle.Id) ? 0.72f : 1f) * ((vehicle.Armor == ArmorClass.Heavy) ? 0.85f : 1f) * GroundTactics.TargetWeight(defense, vehicle, sim.SimulationTime);
						GroundArmorState groundArmorState = GroundArmorRuntime.State(vehicle);
						if (groundArmorState != null && groundArmorState.Burning)
						{
							num4 *= 1.3f;
						}
						if (num4 < num2)
						{
							num2 = num4;
							groundVehicle = vehicle;
							position = point;
						}
					}
				}
				if (groundVehicle == null)
				{
					value2.Id = 0;
					value2.Age = 0f;
					continue;
				}
				if (value2.Id != groundVehicle.Id)
				{
					value2.Id = groundVehicle.Id;
					value2.Age = 0f;
				}
				value2.Age += dt;
				defense.Target = new TargetKinematics
				{
					EntityId = groundVehicle.Id,
					Position = position,
					Velocity = groundVehicle.Mount.HullVelocity
				};
				defense.Trigger = value2.Age >= 0.75f;
			}
			// Fix57: stationary tanks angle their front toward the enemy.
			GroundTactics.FaceDefenders(defenses, dt);
		}

		public static bool MayReach(GroundVehicle shooter, GroundVehicle target)
		{
			VehicleHitbox vehicleHitbox = GroundArmorRuntime.Hull(target);
			Vector3 value = vehicleHitbox?.LocalCenter ?? Vector3.UnitY;
			Vector3 vector = vehicleHitbox?.HalfExtents ?? Vector3.One;
			Vector3 value2 = target.Mount.HullPosition + Vector3.Transform(value, target.Mount.HullRotation);
			float num = Vector3.DistanceSquared(Muzzle(shooter), value2);
			float num2 = shooter.Definition.Projectile.MaxRange * 0.95f;
			float num3 = vector.Length() + 0.01f;
			if (float.IsNaN(num) || float.IsInfinity(num) || float.IsNaN(num2) || float.IsInfinity(num2) || num2 < 0f || float.IsNaN(num3) || float.IsInfinity(num3))
			{
				return true;
			}
			float num4 = num2 + num3;
			if (num > num4 * num4)
			{
				return false;
			}
			float num5 = 6f - num3;
			if (!(num5 <= 0f))
			{
				return num >= num5 * num5;
			}
			return true;
		}
	}
}
