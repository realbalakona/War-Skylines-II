using System;
using Game.Simulation;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Core
{
	internal static class WaterSurfaceResolver
	{
		private static World s_world;

		private static WaterSystem s_water;

		private static bool s_logged;

		internal static string Mode
		{
			get
			{
				if (s_water == null)
				{
					return "unavailable";
				}
				return "water-depth-live";
			}
		}

		internal static bool TrySample(float3 position, out float height)
		{
			height = 0f;
			World defaultGameObjectInjectionWorld = World.DefaultGameObjectInjectionWorld;
			if (defaultGameObjectInjectionWorld == null || !defaultGameObjectInjectionWorld.IsCreated)
			{
				return false;
			}
			if (defaultGameObjectInjectionWorld != s_world)
			{
				s_world = defaultGameObjectInjectionWorld;
				s_water = null;
				s_logged = false;
			}
			if (s_water == null)
			{
				s_water = defaultGameObjectInjectionWorld.GetExistingSystemManaged<WaterSystem>();
			}
			if (s_water == null)
			{
				return false;
			}
			try
			{
				WaterSurfaceData<SurfaceWater> data = s_water.GetSurfaceData(out var deps);
				deps.Complete();
				if (!data.depths.IsCreated || !data.hasDepths)
				{
					return false;
				}
				float num = WaterUtils.SampleDepth(ref data, position);
				if (!math.isfinite(num) || num <= 0.08f || !TerrainHeightResolver.TrySample(position, out var height2))
				{
					return false;
				}
				height = height2 + num;
				if (!s_logged)
				{
					s_logged = true;
					WarLog.Info("WATER SURFACE RESOLVER READY: live depth sampling with completed water dependency.");
				}
				return math.isfinite(height);
			}
			catch (Exception ex)
			{
				if (!s_logged)
				{
					s_logged = true;
					WarLog.Warn("WATER SURFACE SAMPLE WARNING: " + ex.GetBaseException().Message);
				}
				return false;
			}
		}
	}
}
