namespace WarSkylinesII.Visuals
{
	internal static class CombatVfxPolicy
	{
		internal static int Tier(int quality)
		{
			if (quality >= 0)
			{
				if (quality <= 3)
				{
					return quality;
				}
				return 3;
			}
			return 0;
		}

		internal static int DetailedImpactCap(int quality)
		{
			if (Tier(quality) >= 2)
			{
				if (Tier(quality) != 2)
				{
					return 12;
				}
				return 8;
			}
			return 0;
		}

		internal static int SmokeCap(int quality)
		{
			return Tier(quality) switch
			{
				0 => 96, 
				1 => 160, 
				2 => 240, 
				_ => 320, 
			};
		}

		internal static int SpriteCap(int quality)
		{
			return Tier(quality) switch
			{
				0 => 24, 
				1 => 40, 
				2 => 64, 
				_ => 88, 
			};
		}

		internal static int LightCap(int quality)
		{
			return Tier(quality) switch
			{
				0 => 0, 
				1 => 3, 
				2 => 5, 
				_ => 8, 
			};
		}

		internal static int Lod(float distance)
		{
			if (!(distance < 800f))
			{
				if (!(distance < 2200f))
				{
					if (!(distance < 6000f))
					{
						return 3;
					}
					return 2;
				}
				return 1;
			}
			return 0;
		}

		internal static int Layers(int quality, int lod, int active)
		{
			int num = Tier(quality);
			if (lod <= 1 && active < SpriteCap(num) / 2)
			{
				if (lod != 1)
				{
					if (num < 3)
					{
						if (num < 1)
						{
							return 1;
						}
						return 2;
					}
					return 3;
				}
				return 1;
			}
			return 1;
		}

		internal static float SmokeLife(int lod)
		{
			return lod switch
			{
				2 => 0.4f, 
				1 => 0.7f, 
				0 => 1f, 
				_ => 0.2f, 
			};
		}

		internal static int FrameSmokeCap(int quality)
		{
			return 6 + Tier(quality) * 4;
		}

		internal static int FrameSpriteCap(int quality)
		{
			return 8 + Tier(quality) * 4;
		}
	}
}
