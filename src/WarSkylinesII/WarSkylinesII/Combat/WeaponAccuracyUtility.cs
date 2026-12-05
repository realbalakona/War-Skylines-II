using System;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	internal static class WeaponAccuracyUtility
	{
		internal const float BaselineMissileGeometricHitProbability = 0.8f;

		internal const float MissileErrorSigmaPerHitRadius = 0.5573755f;

		internal static float3 CreateMissileAimErrorOffset(float3 missilePosition, float3 intendedAimPoint, float hitRadius, int runtimeId)
		{
			if (hitRadius <= 0f)
			{
				return float3.zero;
			}
			float3 float5 = math.normalizesafe(intendedAimPoint - missilePosition, new float3(0f, 0f, 1f));
			float3 float6 = math.normalizesafe(math.cross((math.abs(float5.y) > 0.92f) ? new float3(1f, 0f, 0f) : new float3(0f, 1f, 0f), float5), new float3(1f, 0f, 0f));
			float3 float7 = math.normalizesafe(math.cross(float5, float6), new float3(0f, 1f, 0f));
			float2 float8 = DeterministicGaussianPair(runtimeId, 2781027879u, 1675113877u);
			float num = math.max(0.01f, hitRadius) * 0.5573755f;
			return float6 * (float8.x * num) + float7 * (float8.y * num);
		}

		internal static float3 ApplyGroundImpactTrajectoryError(float3 intendedImpact, float hitRadius, int runtimeId)
		{
			if (hitRadius <= 0f)
			{
				return intendedImpact;
			}
			float2 float5 = DeterministicGaussianPair(runtimeId, 3518319157u, 2496678331u);
			float num = math.max(0.01f, hitRadius) * 0.5573755f;
			intendedImpact.x += float5.x * num;
			intendedImpact.z += float5.y * num;
			return intendedImpact;
		}

		internal static float3 ApplyGunSpread(float3 direction, float spreadMrad, int shotId)
		{
			float3 float5 = math.normalizesafe(direction, new float3(0f, 0f, 1f));
			if (spreadMrad <= 0f)
			{
				return float5;
			}
			uint num = Hash((uint)(math.max(1, shotId) ^ -1640531527));
			uint num2 = Hash(num ^ 0x85EBCA6Bu);
			float x = ((float)(num & 0xFFFFFF) + 1f) / 16777216f;
			float num3 = ((float)(num2 & 0xFFFFFF) + 1f) / 16777216f;
			float x2 = spreadMrad * 0.001f * math.sqrt(x);
			float x3 = num3 * MathF.PI * 2f;
			float3 float6 = math.normalizesafe(math.cross((math.abs(float5.y) > 0.92f) ? new float3(1f, 0f, 0f) : new float3(0f, 1f, 0f), float5), new float3(1f, 0f, 0f));
			float3 float7 = math.normalizesafe(math.cross(float5, float6), new float3(0f, 1f, 0f));
			float num4 = math.tan(x2);
			float3 float8 = float6 * (math.cos(x3) * num4) + float7 * (math.sin(x3) * num4);
			return math.normalizesafe(float5 + float8, float5);
		}

		internal static float3 RotateToward(float3 currentDirection, float3 desiredDirection, float degreesPerSecond, float dt)
		{
			float3 float5 = math.normalizesafe(currentDirection, new float3(0f, 0f, 1f));
			float3 float6 = math.normalizesafe(desiredDirection, float5);
			float num = math.acos(math.clamp(math.dot(float5, float6), -1f, 1f));
			if (num <= 0.0001f)
			{
				return float6;
			}
			float num2 = math.radians(math.max(1f, degreesPerSecond)) * math.max(0f, dt);
			if (num2 >= num)
			{
				return float6;
			}
			float t = math.saturate(num2 / num);
			return math.normalizesafe(math.lerp(float5, float6, t), float6);
		}

		internal static float AngleDegrees(float3 a, float3 b)
		{
			float3 float5 = math.normalizesafe(a, new float3(0f, 0f, 1f));
			float3 y = math.normalizesafe(b, float5);
			return math.degrees(math.acos(math.clamp(math.dot(float5, y), -1f, 1f)));
		}

		private static float2 DeterministicGaussianPair(int runtimeId, uint salt1, uint salt2)
		{
			uint num = Hash((uint)math.max(1, runtimeId) ^ salt1);
			uint num2 = Hash(num ^ salt2);
			float x = ((float)(num & 0xFFFFFF) + 1f) / 16777216f;
			float num3 = ((float)(num2 & 0xFFFFFF) + 1f) / 16777216f;
			float num4 = math.sqrt(-2f * math.log(x));
			float x2 = num3 * MathF.PI * 2f;
			return new float2(num4 * math.cos(x2), num4 * math.sin(x2));
		}

		private static uint Hash(uint x)
		{
			x ^= x >> 16;
			x *= 2146121005;
			x ^= x >> 15;
			x *= 2221713035u;
			x ^= x >> 16;
			return x;
		}
	}
}
