using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GroundInvasion
{
	public static class GroundApproachRuntime
	{
		private static readonly ConditionalWeakTable<GroundUnitMotion, GroundApproachState> States = new ConditionalWeakTable<GroundUnitMotion, GroundApproachState>();

		private static readonly ConditionalWeakTable<InvasionWaveController, GroundApproachSession> Sessions = new ConditionalWeakTable<InvasionWaveController, GroundApproachSession>();

		public static GroundApproachState State(GroundUnitMotion unit)
		{
			if (!States.TryGetValue(unit, out var value))
			{
				value = new GroundApproachState();
				States.Add(unit, value);
			}
			return value;
		}

		public static GroundApproachSession Session(InvasionWaveController waves)
		{
			if (!Sessions.TryGetValue(waves, out var value))
			{
				value = new GroundApproachSession();
				Sessions.Add(waves, value);
			}
			return value;
		}

		public static float AwarenessRange(float firingRange)
		{
			return firingRange + Math.Min(150f, Math.Max(60f, firingRange * 0.3f));
		}

		public static bool IsRejected(InvasionWaveController waves, GroundVehicle vehicle, int id, double now)
		{
			foreach (GroundUnitMotion unit in waves.Units)
			{
				GroundApproachState value;
				double value2;
				if (unit.Vehicle == vehicle)
				{
					return States.TryGetValue(unit, out value) && value.Rejected.TryGetValue(id, out value2) && value2 > now;
				}
			}
			return false;
		}

		public static bool Rejected(bool original, InvasionWaveController waves, GroundVehicle vehicle, int id, double now)
		{
			if (!original)
			{
				return IsRejected(waves, vehicle, id, now);
			}
			return true;
		}

		public static void Update(InvasionWaveController waves, GroundUnitMotion unit, IList<GroundApproachTarget> candidates, double now, float firingRange, GroundTargetClass currentClass, Func<Vector3, GroundApproachTarget, bool> clear, [Optional] IList<Vector3> roadPoints)
		{
			InvasionWaveController.GroundApproachNavigator.Update(waves, unit, candidates, now, firingRange, currentClass, clear, roadPoints);
		}

		internal static bool Eligible(GroundApproachTarget t, GroundVehicle v, float awareness)
		{
			if (t != null && t.Id > 0 && t.Id != v.Id && t.Class >= GroundTargetClass.AirDefense && t.Class < GroundTargetClass.Car && Finite(t.Position))
			{
				return Vector3.DistanceSquared(v.Mount.HullPosition, t.Position) <= awareness * awareness;
			}
			return false;
		}

		internal static bool Finite(Vector3 v)
		{
			if (!float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z) && !float.IsInfinity(v.X) && !float.IsInfinity(v.Y))
			{
				return !float.IsInfinity(v.Z);
			}
			return false;
		}

		internal static void Reject(GroundApproachState s, int id, double now)
		{
			List<int> list = new List<int>();
			int key = 0;
			double num = double.MaxValue;
			foreach (KeyValuePair<int, double> item in s.Rejected)
			{
				if (item.Value <= now)
				{
					list.Add(item.Key);
				}
				if (item.Value < num)
				{
					key = item.Key;
					num = item.Value;
				}
			}
			foreach (int item2 in list)
			{
				s.Rejected.Remove(item2);
			}
			if (s.Rejected.Count >= 64)
			{
				s.Rejected.Remove(key);
			}
			s.Rejected[id] = now + 30.0;
		}
	}
}
