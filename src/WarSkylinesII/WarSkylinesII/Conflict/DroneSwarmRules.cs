using System;

namespace WarSkylinesII.Conflict
{
	public static class DroneSwarmRules
	{
		public static int Seed(int wave, int group, int entry)
		{
			return (int)Mix((uint)((wave * -1640531527) ^ (group * -2048144789) ^ (entry * -1028477387)));
		}

		public static DroneSwarmSlot Slot(int seed, int index)
		{
			index = Math.Max(0, index);
			int num = 0;
			int num2 = 0;
			float num3 = 0f;
			uint num4;
			int num5;
			while (true)
			{
				num4 = Mix((uint)(seed + num * -1640531527));
				num5 = (int)(3 + num4 % 3);
				if (index < num2 + num5)
				{
					break;
				}
				num3 += 1.7f + Unit(num4 >> 4) * 1.4f;
				num2 += num5;
				num++;
			}
			int num6 = index - num2;
			uint num7 = Mix(num4 + (uint)(num6 * -2048144789));
			float num8 = 110f + Unit(num4 >> 7) * 35f;
			return new DroneSwarmSlot
			{
				Cohort = num,
				Member = num6,
				Delay = num3 + (float)num6 * (0.055f + Unit(num4 >> 12) * 0.055f),
				ApproachRadians = (Unit(num4) - 0.5f) * 0.3f,
				LateralMetres = (Unit(num4 >> 3) - 0.5f) * 900f + ((float)num6 - (float)(num5 - 1) * 0.5f) * num8,
				DepthMetres = (float)(num6 % 2) * 80f + Unit(num7 >> 8) * 45f,
				AltitudeMetres = (float)(num % 3) * 20f + (float)(num6 % 2) * 12f,
				Phase = Unit(num7) * (MathF.PI * 2f)
			};
		}

		public static float SpawnDelay(bool cohorts, int seed, int index, float initialDelay, float interval)
		{
			return Math.Max(0f, initialDelay) + (cohorts ? Slot(seed, index).Delay : (Math.Max(0.05f, interval) * (float)Math.Max(0, index)));
		}

		private static float Unit(uint value)
		{
			return (float)(value & 0xFFFFFF) / 16777216f;
		}

		private static uint Mix(uint value)
		{
			value ^= value >> 16;
			value *= 2146121005;
			value ^= value >> 15;
			value *= 2221713035u;
			return value ^ (value >> 16);
		}
	}
}
