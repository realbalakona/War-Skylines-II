using System;

namespace WarSkylinesII.Threats
{
	public static class CruiseFlightRules
	{
		public const float ConventionalSpeed = 310f;

		public const float ConventionalSpeedKmh = 1116f;

		public const float Clearance = 50f;

		public const float SurfaceContact = 0.35f;

		public static CruiseFlightStep Advance(CruisePoint position, CruisePoint target, float speed, float seconds, bool terminal, Func<float, float, float> sampleSurface)
		{
			CruiseFlightStep result = new CruiseFlightStep
			{
				Position = position,
				Terminal = terminal
			};
			if (seconds <= 0f || float.IsNaN(seconds) || float.IsInfinity(seconds) || speed <= 0f || float.IsNaN(speed) || float.IsInfinity(speed))
			{
				return result;
			}
			int num = (int)Math.Min(256.0, Math.Max(1.0, Math.Ceiling((double)seconds / 0.05)));
			float num2 = seconds / (float)num;
			for (int i = 0; i < num; i++)
			{
				CruisePoint position2 = result.Position;
				float num3 = target.X - position2.X;
				float num4 = target.Z - position2.Z;
				float num5 = (float)Math.Sqrt(num3 * num3 + num4 * num4);
				float num6 = Math.Max(220f, Math.Max(0f, position2.Y - target.Y) * 1.5f);
				result.Terminal = result.Terminal || num5 <= num6;
				CruisePoint cruisePoint = target;
				if (!result.Terminal && num5 > 0.001f)
				{
					float num7 = Math.Min(num5, Math.Max(300f, speed * 3f));
					float num8 = float.NegativeInfinity;
					for (int j = 0; j <= 4; j++)
					{
						float num9 = num7 * (float)j / 4f;
						float num10 = Surface(sampleSurface, position2.X + num3 / num5 * num9, position2.Z + num4 / num5 * num9);
						if (Finite(num10))
						{
							num8 = Math.Max(num8, num10);
						}
					}
					float y = (Finite(num8) ? (num8 + 50f) : Math.Max(position2.Y, target.Y + 50f));
					cruisePoint = new CruisePoint(position2.X + num3 / num5 * num7, y, position2.Z + num4 / num5 * num7);
				}
				float num11 = cruisePoint.X - position2.X;
				float num12 = cruisePoint.Y - position2.Y;
				float num13 = cruisePoint.Z - position2.Z;
				float num14 = (float)Math.Sqrt(num11 * num11 + num12 * num12 + num13 * num13);
				float num15 = Math.Min(speed * num2, num14);
				CruisePoint cruisePoint2 = ((num14 > 1E-05f) ? new CruisePoint(position2.X + num11 / num14 * num15, position2.Y + num12 / num14 * num15, position2.Z + num13 / num14 * num15) : position2);
				result.Velocity = ((num14 > 1E-05f) ? new CruisePoint(num11 / num14 * speed, num12 / num14 * speed, num13 / num14 * speed) : new CruisePoint(0f, 0f, 0f));
				float num16 = Surface(sampleSurface, cruisePoint2.X, cruisePoint2.Z);
				if (Finite(num16) && cruisePoint2.Y <= num16 + 0.35f)
				{
					float num17 = 0f;
					float num18 = 1f;
					for (int k = 0; k < 12; k++)
					{
						float num19 = (num17 + num18) * 0.5f;
						CruisePoint cruisePoint3 = Lerp(position2, cruisePoint2, num19);
						float num20 = Surface(sampleSurface, cruisePoint3.X, cruisePoint3.Z);
						if (Finite(num20) && cruisePoint3.Y <= num20 + 0.35f)
						{
							num18 = num19;
						}
						else
						{
							num17 = num19;
						}
					}
					cruisePoint2 = Lerp(position2, cruisePoint2, num18);
					num15 *= num18;
					result.Impact = true;
				}
				else if (result.Terminal && num14 <= speed * num2)
				{
					result.Impact = true;
				}
				result.Position = cruisePoint2;
				result.DistanceTravelled += num15;
				if (result.Impact)
				{
					break;
				}
			}
			return result;
		}

		private static CruisePoint Lerp(CruisePoint a, CruisePoint b, float t)
		{
			return new CruisePoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
		}

		private static float Surface(Func<float, float, float> sample, float x, float z)
		{
			return sample?.Invoke(x, z) ?? float.NaN;
		}

		private static bool Finite(float value)
		{
			if (!float.IsNaN(value))
			{
				return !float.IsInfinity(value);
			}
			return false;
		}
	}
}
