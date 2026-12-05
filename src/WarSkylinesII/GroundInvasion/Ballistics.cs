using System;
using System.Numerics;

namespace GroundInvasion
{
	public static class Ballistics
	{
		public static Vector3 PositionAtTime(Vector3 origin, Vector3 velocity, Vector3 gravity, float drag, float time)
		{
			ValidateMotion(velocity, gravity, drag, time);
			PhysicsNumbers.Vector(origin, "origin");
			Coefficients(drag, time, out var _, out var a, out var b);
			return PhysicsNumbers.Result((double)origin.X + (double)velocity.X * a + (double)gravity.X * b, (double)origin.Y + (double)velocity.Y * a + (double)gravity.Y * b, (double)origin.Z + (double)velocity.Z * a + (double)gravity.Z * b);
		}

		public static Vector3 VelocityAtTime(Vector3 velocity, Vector3 gravity, float drag, float time)
		{
			ValidateMotion(velocity, gravity, drag, time);
			Coefficients(drag, time, out var decay, out var a, out var _);
			return PhysicsNumbers.Result((double)velocity.X * decay + (double)gravity.X * a, (double)velocity.Y * decay + (double)gravity.Y * a, (double)velocity.Z * decay + (double)gravity.Z * a);
		}

		public static bool TrySolveIntercept(Vector3 origin, Vector3 targetPosition, Vector3 targetVelocity, Vector3 inheritedVelocity, float muzzleSpeed, Vector3 gravity, float linearDrag, float maxTime, out Vector3 initialVelocity, out float flightTime)
		{
			PhysicsNumbers.Vector(origin, "origin");
			PhysicsNumbers.Vector(targetPosition, "targetPosition");
			PhysicsNumbers.Vector(targetVelocity, "targetVelocity");
			PhysicsNumbers.Vector(inheritedVelocity, "inheritedVelocity");
			PhysicsNumbers.Vector(gravity, "gravity");
			PhysicsNumbers.Positive(muzzleSpeed, "muzzleSpeed");
			PhysicsNumbers.Nonnegative(linearDrag, "linearDrag");
			PhysicsNumbers.Positive(maxTime, "maxTime");
			initialVelocity = Vector3.Zero;
			flightTime = 0f;
			double num = (double)targetPosition.X - (double)origin.X;
			double num2 = (double)targetPosition.Y - (double)origin.Y;
			double num3 = (double)targetPosition.Z - (double)origin.Z;
			if (num == 0.0 && num2 == 0.0 && num3 == 0.0)
			{
				return false;
			}
			double num4 = 0.0;
			double num5 = num * num + num2 * num2 + num3 * num3;
			for (int i = 1; i <= 4096; i++)
			{
				double num6 = (double)i / 4096.0;
				double num7 = (double)maxTime * num6 * num6;
				double num8 = InterceptFunction(num, num2, num3, targetVelocity, inheritedVelocity, muzzleSpeed, gravity, linearDrag, num7);
				if (num8 == 0.0 || (num8 < 0.0 && num5 > 0.0) || (num8 > 0.0 && num5 < 0.0))
				{
					double num9 = num4;
					double num10 = num7;
					double num11 = num5;
					if (num8 != 0.0)
					{
						for (int j = 0; j < 64; j++)
						{
							double num12 = (num9 + num10) * 0.5;
							double num13 = InterceptFunction(num, num2, num3, targetVelocity, inheritedVelocity, muzzleSpeed, gravity, linearDrag, num12);
							if (num13 == 0.0)
							{
								num9 = (num10 = num12);
								break;
							}
							if (num13 > 0.0 == num11 > 0.0)
							{
								num9 = num12;
								num11 = num13;
							}
							else
							{
								num10 = num12;
							}
						}
						num7 = (num9 + num10) * 0.5;
					}
					flightTime = (float)num7;
					if (flightTime <= 0f || !PhysicsNumbers.Finite(flightTime))
					{
						flightTime = 0f;
						return false;
					}
					Coefficients(linearDrag, flightTime, out var _, out var a, out var b);
					double num14 = (num + (double)targetVelocity.X * (double)flightTime - (double)gravity.X * b) / a;
					double num15 = (num2 + (double)targetVelocity.Y * (double)flightTime - (double)gravity.Y * b) / a;
					double num16 = (num3 + (double)targetVelocity.Z * (double)flightTime - (double)gravity.Z * b) / a;
					initialVelocity = new Vector3((float)num14, (float)num15, (float)num16);
					if (!PhysicsNumbers.Finite(initialVelocity.X) || !PhysicsNumbers.Finite(initialVelocity.Y) || !PhysicsNumbers.Finite(initialVelocity.Z))
					{
						initialVelocity = Vector3.Zero;
						flightTime = 0f;
						return false;
					}
					return true;
				}
				num4 = num7;
				num5 = num8;
			}
			return false;
		}

		private static double InterceptFunction(double dx, double dy, double dz, Vector3 targetVelocity, Vector3 inherited, double speed, Vector3 gravity, double drag, double time)
		{
			Coefficients(drag, time, out var _, out var a, out var b);
			double num = dx + (double)targetVelocity.X * time - (double)gravity.X * b - (double)inherited.X * a;
			double num2 = dy + (double)targetVelocity.Y * time - (double)gravity.Y * b - (double)inherited.Y * a;
			double num3 = dz + (double)targetVelocity.Z * time - (double)gravity.Z * b - (double)inherited.Z * a;
			return num * num + num2 * num2 + num3 * num3 - speed * speed * a * a;
		}

		private static void ValidateMotion(Vector3 velocity, Vector3 gravity, float drag, float time)
		{
			PhysicsNumbers.Vector(velocity, "velocity");
			PhysicsNumbers.Vector(gravity, "gravity");
			PhysicsNumbers.Nonnegative(drag, "drag");
			PhysicsNumbers.Nonnegative(time, "time");
		}

		private static void Coefficients(double drag, double time, out double decay, out double a, out double b)
		{
			if (drag == 0.0)
			{
				decay = 1.0;
				a = time;
				b = 0.5 * time * time;
				return;
			}
			double num = drag * time;
			decay = Math.Exp(0.0 - num);
			if (num < 0.001)
			{
				a = time * (1.0 + num * (-0.5 + num * (1.0 / 6.0 + num * (-1.0 / 24.0 + num / 120.0))));
				b = time * time * (0.5 + num * (-1.0 / 6.0 + num * (1.0 / 24.0 + num * (-1.0 / 120.0 + num / 720.0))));
			}
			else
			{
				a = (1.0 - decay) / drag;
				b = (time - a) / drag;
			}
		}
	}
}
