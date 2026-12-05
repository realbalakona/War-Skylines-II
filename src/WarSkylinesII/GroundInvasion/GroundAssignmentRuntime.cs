using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public static class GroundAssignmentRuntime
	{
		private static readonly ConditionalWeakTable<InvasionWaveController, GroundAssignmentSession> Sessions = new ConditionalWeakTable<InvasionWaveController, GroundAssignmentSession>();

		private static readonly ConditionalWeakTable<GroundVehicle, GroundAssignmentSession> Owners = new ConditionalWeakTable<GroundVehicle, GroundAssignmentSession>();

		private static void Add(GroundAssignmentSession s, int id, int amount)
		{
			if (id > 0)
			{
				s.Claims.TryGetValue(id, out var value);
				if (value + amount <= 0)
				{
					s.Claims.Remove(id);
				}
				else
				{
					s.Claims[id] = value + amount;
				}
			}
		}

		public static void Begin(InvasionWaveController waves, double now)
		{
			if (waves == null || double.IsNaN(now) || double.IsInfinity(now) || now < 0.0)
			{
				return;
			}
			if (!Sessions.TryGetValue(waves, out var value))
			{
				value = new GroundAssignmentSession();
				Sessions.Add(waves, value);
			}
			if (now < value.Now)
			{
				value.Leases.Clear();
			}
			value.Now = now;
			value.Claims.Clear();
			HashSet<GroundVehicle> hashSet = new HashSet<GroundVehicle>();
			foreach (GroundUnitMotion unit in waves.Units)
			{
				GroundVehicle vehicle = unit.Vehicle;
				if (unit.Outcome == GroundUnitOutcome.Moving && !(vehicle.Health <= 0f))
				{
					hashSet.Add(vehicle);
					if (!Owners.TryGetValue(vehicle, out var value2))
					{
						Owners.Add(vehicle, value);
					}
					else if (value2 != value)
					{
						Owners.Remove(vehicle);
						Owners.Add(vehicle, value);
					}
					if (value.Leases.TryGetValue(vehicle, out var value3) && value3.Until > now)
					{
						Add(value, value3.TargetId, 1);
					}
					else
					{
						value.Leases.Remove(vehicle);
					}
				}
			}
			List<GroundVehicle> list = new List<GroundVehicle>();
			foreach (GroundVehicle key in value.Leases.Keys)
			{
				if (!hashSet.Contains(key))
				{
					list.Add(key);
				}
			}
			foreach (GroundVehicle item in list)
			{
				value.Leases.Remove(item);
			}
		}

		public static double Score(double original, GroundVehicle v, GroundAttackTarget target, double now)
		{
			if (v == null || target == null || target.Class == GroundTargetClass.Car || !Owners.TryGetValue(v, out var value))
			{
				return original;
			}
			value.Claims.TryGetValue(target.Id, out var value2);
			bool flag = value.Leases.TryGetValue(v, out var value3) && value3.Until > now && value3.TargetId == target.Id;
			int num = Math.Max(0, value2 - (flag ? 1 : 0));
			double num2 = 1.0 + 0.9 * (double)num;
			return original * num2 * num2 * (flag ? 0.35 : 1.0);
		}

		public static GroundAttackTarget Commit(GroundAttackTarget selected, GroundVehicle v, double now)
		{
			if (v == null || !Owners.TryGetValue(v, out var value))
			{
				return selected;
			}
			if (value.Leases.TryGetValue(v, out var value2))
			{
				Add(value, value2.TargetId, -1);
				value.Leases.Remove(v);
			}
			if (selected != null && selected.Class < GroundTargetClass.Car)
			{
				value.Leases[v] = new GroundAssignmentSession.Lease
				{
					TargetId = selected.Id,
					Until = now + 8.0
				};
				Add(value, selected.Id, 1);
			}
			return selected;
		}
	}
}
