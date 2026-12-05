using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public static class RouteProgressMonitor
	{
		private sealed class Entry
		{
			internal Vector3 Goal;

			internal double BestDistance;

			internal double BestHeadingError;

			internal Quaternion LastRotation;
		}

		public const double ProgressMetres = 0.05;

		private static readonly ConditionalWeakTable<GroundUnitMotion, Entry> Entries = new ConditionalWeakTable<GroundUnitMotion, Entry>();

		public static bool HasProgress(GroundUnitMotion unit, List<Vector3> route, int waypoint, Vector3 previousSamplePosition, float turnRateDegrees)
		{
			return GroundProgressDriver.HasProgress(unit, route, waypoint, previousSamplePosition, turnRateDegrees);
		}

		private static double Distance(Vector3 a, Vector3 b)
		{
			double num = (double)a.X - (double)b.X;
			double num2 = (double)a.Z - (double)b.Z;
			return Math.Sqrt(num * num + num2 * num2);
		}

		private static bool Finite(Vector3 v)
		{
			if (!float.IsNaN(v.X) && !float.IsInfinity(v.X) && !float.IsNaN(v.Y) && !float.IsInfinity(v.Y) && !float.IsNaN(v.Z))
			{
				return !float.IsInfinity(v.Z);
			}
			return false;
		}

		private static double HeadingError(Vector3 position, Quaternion rotation, Vector3 goal)
		{
			Vector3 vector = Vector3.Transform(Vector3.UnitZ, rotation);
			double num = (double)goal.X - (double)position.X;
			double num2 = (double)goal.Z - (double)position.Z;
			double num3 = Math.Sqrt(num * num + num2 * num2);
			double num4 = Math.Sqrt((double)vector.X * (double)vector.X + (double)vector.Z * (double)vector.Z);
			if (num3 < 0.001 || num4 < 0.001 || double.IsNaN(num4) || double.IsInfinity(num4))
			{
				return 180.0;
			}
			double val = (num * (double)vector.X + num2 * (double)vector.Z) / (num3 * num4);
			return Math.Acos(Math.Max(-1.0, Math.Min(1.0, val))) * (180.0 / Math.PI);
		}
	}
}
