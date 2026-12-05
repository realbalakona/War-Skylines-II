using System;
using System.Numerics;

namespace GroundInvasion
{
	internal static class PhysicsNumbers
	{
		internal static bool Finite(float value)
		{
			if (!float.IsNaN(value))
			{
				return !float.IsInfinity(value);
			}
			return false;
		}

		internal static void Nonnegative(float value, string name)
		{
			if (!Finite(value) || value < 0f)
			{
				throw new ArgumentOutOfRangeException(name, "Must be finite and nonnegative.");
			}
		}

		internal static void Positive(float value, string name)
		{
			if (!Finite(value) || value <= 0f)
			{
				throw new ArgumentOutOfRangeException(name, "Must be finite and positive.");
			}
		}

		internal static void Vector(Vector3 value, string name)
		{
			if (!Finite(value.X) || !Finite(value.Y) || !Finite(value.Z))
			{
				throw new ArgumentException("Vector components must be finite.", name);
			}
		}

		internal static Quaternion UnitQuaternion(Quaternion value)
		{
			if (!Finite(value.X) || !Finite(value.Y) || !Finite(value.Z) || !Finite(value.W))
			{
				throw new ArgumentException("Rotation must be finite.", "Rotation");
			}
			double num = Math.Sqrt((double)value.X * (double)value.X + (double)value.Y * (double)value.Y + (double)value.Z * (double)value.Z + (double)value.W * (double)value.W);
			if (num <= 0.0)
			{
				throw new ArgumentException("Rotation must be a nonzero quaternion.", "Rotation");
			}
			return new Quaternion((float)((double)value.X / num), (float)((double)value.Y / num), (float)((double)value.Z / num), (float)((double)value.W / num));
		}

		internal static Vector3 Result(double x, double y, double z)
		{
			Vector3 vector = new Vector3((float)x, (float)y, (float)z);
			Vector(vector, "result");
			return vector;
		}

		internal static double Length(Vector3 vector)
		{
			return Math.Sqrt((double)vector.X * (double)vector.X + (double)vector.Y * (double)vector.Y + (double)vector.Z * (double)vector.Z);
		}
	}
}
