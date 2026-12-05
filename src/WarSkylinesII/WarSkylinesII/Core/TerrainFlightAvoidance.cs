using Unity.Mathematics;

namespace WarSkylinesII.Core
{
	internal static class TerrainFlightAvoidance
	{
		internal static bool Sample(float3 position, float3 velocity, float3 destination, float clearance, float lookAhead, float lateralProbe, float terminalBlendDistance, out float desiredAltitude, out float minimumAltitude, out float3 avoidanceBias)
		{
			desiredAltitude = position.y;
			minimumAltitude = position.y;
			avoidanceBias = float3.zero;
			float3 x = destination - position;
			x.y = 0f;
			float num = math.length(x);
			float3 float5 = math.normalizesafe(x, math.normalizesafe(new float3(velocity.x, 0f, velocity.z), new float3(0f, 0f, 1f)));
			float3 float6 = math.normalizesafe(math.cross(new float3(0f, 1f, 0f), float5), new float3(1f, 0f, 0f));
			float t = ((terminalBlendDistance > 1f) ? math.saturate(num / terminalBlendDistance) : 1f);
			float num2 = math.lerp(math.min(28f, clearance), clearance, t);
			if (!TerrainHeightResolver.TrySample(position, out var height))
			{
				return false;
			}
			float num3 = height;
			float3 worldPosition = position + float5 * (lookAhead * 0.42f);
			float3 float7 = position + float5 * lookAhead;
			if (TerrainHeightResolver.TrySample(worldPosition, out var height2))
			{
				num3 = math.max(num3, height2);
			}
			else
			{
				height2 = height;
			}
			if (TerrainHeightResolver.TrySample(float7, out var height3))
			{
				num3 = math.max(num3, height3);
			}
			else
			{
				height3 = height2;
			}
			desiredAltitude = num3 + num2;
			minimumAltitude = height + math.max(35f, num2 * 0.34f);
			float3 worldPosition2 = float7 - float6 * lateralProbe;
			float3 worldPosition3 = float7 + float6 * lateralProbe;
			bool flag = TerrainHeightResolver.TrySample(worldPosition2, out var height4);
			bool flag2 = TerrainHeightResolver.TrySample(worldPosition3, out var height5);
			if (!flag)
			{
				height4 = height3;
			}
			if (!flag2)
			{
				height5 = height3;
			}
			if (height3 + num2 * 0.72f > position.y || height3 > math.min(height4, height5) + math.max(45f, num2 * 0.22f))
			{
				float num4 = ((height5 <= height4) ? 1f : (-1f));
				float num5 = math.abs(height4 - height5);
				float num6 = math.clamp(0.28f + num5 / math.max(260f, clearance * 2f), 0.28f, 0.62f);
				avoidanceBias = float6 * (num4 * num6);
			}
			return true;
		}

		internal static float3 Apply(float3 baseDirection, float3 position, float desiredAltitude, float3 avoidanceBias, float verticalStrength)
		{
			float y = math.clamp((desiredAltitude - position.y) / 420f, -0.12f, math.max(0.12f, verticalStrength));
			return math.normalizesafe(baseDirection + avoidanceBias + new float3(0f, y, 0f), baseDirection);
		}
	}
}
