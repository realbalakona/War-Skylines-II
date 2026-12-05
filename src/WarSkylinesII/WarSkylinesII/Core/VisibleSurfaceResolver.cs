using Unity.Mathematics;

namespace WarSkylinesII.Core
{
	internal static class VisibleSurfaceResolver
	{
		internal static bool TrySample(float3 position, out float height, out bool water)
		{
			float height2 = 0f;
			float height3 = 0f;
			bool flag = TerrainHeightResolver.TrySample(position, out height2);
			if (WaterSurfaceResolver.TrySample(position, out height3) && (!flag || height3 > height2 + 0.08f))
			{
				height = height3;
				water = true;
				return true;
			}
			if (flag)
			{
				height = height2;
				water = false;
				return true;
			}
			height = 0f;
			water = false;
			return false;
		}
	}
}
