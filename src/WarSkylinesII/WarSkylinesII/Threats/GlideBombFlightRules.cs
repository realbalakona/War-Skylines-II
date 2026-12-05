using System;

namespace WarSkylinesII.Threats
{
	public static class GlideBombFlightRules
	{
		public const float ReleaseSpeed = 210f;

		public const float ReleaseHeight = 1800f;

		public const float MaximumSpeed = 320f;

		public const int MaxSubsteps = 16;

		public static CruiseFlightStep Advance(CruisePoint position, CruisePoint target, float speed, float deltaTime, Func<float, float, float> surface)
		{
			CruiseFlightStep result = new CruiseFlightStep
			{
				Position = position,
				Terminal = true
			};
			if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
			{
				return result;
			}
			speed = Math.Max(80f, Math.Min(320f, speed));
			int num = Math.Max(1, Math.Min(16, (int)Math.Ceiling(Math.Min(deltaTime, 100f) / 0.04f)));
			float num2 = deltaTime / (float)num;
			for (int i = 0; i < num; i++)
			{
				CruisePoint position2 = result.Position;
				float num3 = target.X - position2.X;
				float num4 = target.Z - position2.Z;
				float num5 = (float)Math.Sqrt(num3 * num3 + num4 * num4);
				float num6 = Math.Max(0f, position2.Y - target.Y);
				float num7 = (float)Math.Sqrt(num5 * num5 + num6 * num6);
				if (num7 < 0.4f)
				{
					result.Impact = true;
					result.Position = target;
					break;
				}
				float num8 = num6 / Math.Max(0.001f, num7);
				speed = Math.Max(80f, Math.Min(320f, speed + (9.81f * num8 - 0.0025f * speed) * num2));
				float num9 = Math.Min(num7, speed * num2);
				float num10 = num9 / num7;
				CruisePoint position3 = new CruisePoint(position2.X + num3 * num10, position2.Y - num6 * num10, position2.Z + num4 * num10);
				result.Velocity = new CruisePoint(num3 / num7 * speed, (0f - num8) * speed, num4 / num7 * speed);
				result.DistanceTravelled += num9;
				result.Position = position3;
				float num11 = surface?.Invoke(position3.X, position3.Z) ?? target.Y;
				if (!float.IsNaN(num11) && position3.Y <= num11 + 0.38f)
				{
					result.Position = new CruisePoint(position3.X, num11 + 0.38f, position3.Z);
					result.Impact = true;
					break;
				}
				if (num9 >= num7)
				{
					result.Impact = true;
					break;
				}
			}
			return result;
		}
	}
}
