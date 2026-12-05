using System;
using System.Numerics;

namespace GroundInvasion
{
	internal static class WeaponMath
	{
		internal const float RadiansPerDegree = MathF.PI / 180f;

		internal const float DegreesPerRadian = 57.29578f;

		internal static bool IsFinite(float v)
		{
			if (!float.IsNaN(v))
			{
				return !float.IsInfinity(v);
			}
			return false;
		}

		internal static void Finite(float v, string name)
		{
			if (!IsFinite(v))
			{
				throw new ArgumentOutOfRangeException(name, "Value must be finite.");
			}
		}

		internal static void Finite(Vector3 v, string name)
		{
			if (!IsFinite(v.X) || !IsFinite(v.Y) || !IsFinite(v.Z))
			{
				throw new ArgumentOutOfRangeException(name, "Vector components must be finite.");
			}
		}

		internal static void NonNegative(float v, string name)
		{
			Finite(v, name);
			if (v < 0f)
			{
				throw new ArgumentOutOfRangeException(name, "Value cannot be negative.");
			}
		}

		internal static float Clamp(float v, float lo, float hi)
		{
			return Math.Max(lo, Math.Min(hi, v));
		}

		internal static float WrapDegrees(float v)
		{
			v %= 360f;
			if (v > 180f)
			{
				v -= 360f;
			}
			if (v < -180f)
			{
				v += 360f;
			}
			return v;
		}

		internal static float Step(float from, float to, float speed, float dt, bool wrap)
		{
			float value = (wrap ? WrapDegrees(to - from) : (to - from));
			double num = (double)speed * (double)dt;
			float num2 = (((double)Math.Abs(value) <= num) ? to : (from + (float)((double)Math.Sign(value) * num)));
			if (!wrap)
			{
				return num2;
			}
			return WrapDegrees(num2);
		}

		internal static double Length(Vector3 v)
		{
			return Math.Sqrt((double)v.X * (double)v.X + (double)v.Y * (double)v.Y + (double)v.Z * (double)v.Z);
		}

		internal static Quaternion Rotation(Quaternion q)
		{
			if (!IsFinite(q.X) || !IsFinite(q.Y) || !IsFinite(q.Z) || !IsFinite(q.W))
			{
				throw new ArgumentOutOfRangeException("HullRotation", "Rotation must be finite.");
			}
			double num = Math.Sqrt((double)q.X * (double)q.X + (double)q.Y * (double)q.Y + (double)q.Z * (double)q.Z + (double)q.W * (double)q.W);
			if (num < 1E-12)
			{
				throw new ArgumentException("Hull rotation cannot be a zero quaternion.");
			}
			return new Quaternion((float)((double)q.X / num), (float)((double)q.Y / num), (float)((double)q.Z / num), (float)((double)q.W / num));
		}
	}
}
