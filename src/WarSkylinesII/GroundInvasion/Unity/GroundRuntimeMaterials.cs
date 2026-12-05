using UnityEngine;

namespace GroundInvasion.Unity
{
	internal static class GroundRuntimeMaterials
	{
		internal const int PuffFrames = 16;

		// Fix62: smoke drew as solid black squares in game: the puff quads were drawn without their alpha, and since
		// Fix59 the atlas corners are black (premultiplied), so every quad showed as a black square. The runtime-made
		// HDRP/Unlit material is the likely culprit (HDRP sets up transparency only for materials it validated itself).
		// The ground effects now use Sprites/Default, the shader the mod's air-defence smoke circles already use in
		// game; it blends by the texture's alpha on its own. The atlas is straight (not premultiplied) alpha again.
		internal static Shader EffectShader()
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (shader != null && shader.isSupported)
			{
				return shader;
			}
			shader = Shader.Find("HDRP/Unlit");
			if (shader != null && shader.isSupported)
			{
				return shader;
			}
			shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
			if (shader != null && shader.isSupported)
			{
				return shader;
			}
			shader = Shader.Find("Particles/Standard Unlit");
			if (shader != null && shader.isSupported)
			{
				return shader;
			}
			return null;
		}

		// Fix59: soft, billowy puff atlas. 16 lifetime frames of 128x128 (was 32x32 plain discs, which looked blocky
		// once a puff was 10 m across). Lumpy fractal-noise density with a feathered rim; colour is premultiplied by
		// alpha so the transparent corners of each quad add nothing to the picture; mipmaps keep distant smoke smooth.
		internal const int PuffSize = 128;

		internal static Texture2D PuffTexture()
		{
			const int size = PuffSize;
			Texture2D texture2D = new Texture2D(size * PuffFrames, size, TextureFormat.RGBA32, mipChain: true)
			{
				name = "Ground lifetime puff atlas",
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Trilinear,
				anisoLevel = 2
			};
			Color32[] array = new Color32[size * PuffFrames * size];
			float half = size * 0.5f;
			for (int i = 0; i < PuffFrames; i++)
			{
				float age = (float)i / (PuffFrames - 1);
				float fade = 1f - age;
				for (int j = 0; j < size; j++)
				{
					for (int k = 0; k < size; k++)
					{
						float u = ((float)k + 0.5f - half) / half;
						float v = ((float)j + 0.5f - half) / half;
						float r = Mathf.Sqrt(u * u + v * v);
						if (r >= 1f)
						{
							// Fully transparent, but light grey so mipmaps never pull a dark rim into the puff.
							array[j * size * PuffFrames + i * size + k] = new Color32(205, 205, 205, 0);
							continue;
						}
						// The puff spreads and its lumps soften as it ages.
						float n = Fbm(u * 1.6f + 17.3f, v * 1.6f + age * 0.9f + 5.1f);
						float body = Smooth(1f, 0.15f + 0.1f * age, r);
						float density = body * (0.3f + 1.4f * n) - age * 0.25f;
						float a = Mathf.Clamp01(density) * Smooth(1f, 0.72f, r) * fade;
						float shade = 0.78f + 0.22f * Mathf.Clamp01(n + v * -0.25f);
						byte alpha = (byte)Mathf.RoundToInt(a * 255f);
						// Fix62: straight alpha (the shader multiplies by alpha itself).
						byte rgb = (byte)Mathf.RoundToInt(shade * 255f);
						array[j * size * PuffFrames + i * size + k] = new Color32(rgb, rgb, rgb, alpha);
					}
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			return texture2D;
		}

		private static float Smooth(float edge0, float edge1, float x)
		{
			float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
			return t * t * (3f - 2f * t);
		}

		private static float Hash(int x, int y)
		{
			uint h = (uint)(x * 374761393 + y * 668265263);
			h = (h ^ (h >> 13)) * 1274126177u;
			return (float)((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
		}

		private static float Noise(float x, float y)
		{
			int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
			float xf = x - xi, yf = y - yi;
			float sx = xf * xf * (3f - 2f * xf), sy = yf * yf * (3f - 2f * yf);
			float a = Mathf.Lerp(Hash(xi, yi), Hash(xi + 1, yi), sx);
			float b = Mathf.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), sx);
			return Mathf.Lerp(a, b, sy);
		}

		private static float Fbm(float x, float y)
		{
			float sum = 0f, amplitude = 0.55f;
			for (int o = 0; o < 4; o++)
			{
				sum += Noise(x, y) * amplitude;
				x = x * 2.03f + 1.7f;
				y = y * 2.03f - 3.1f;
				amplitude *= 0.5f;
			}
			return Mathf.Clamp01(sum / 1.0f);
		}

		internal static Material Transparent(Shader shader, Texture texture, Color tint, string name)
		{
			Material material = new Material(shader)
			{
				name = name,
				hideFlags = HideFlags.DontSave,
				renderQueue = 3000
			};
			bool flag = shader.name == "HDRP/Unlit";
			SetTexture(material, "_UnlitColorMap", texture);
			SetTexture(material, "_BaseMap", texture);
			SetTexture(material, "_MainTex", texture);
			SetColor(material, "_UnlitColor", tint);
			SetColor(material, "_BaseColor", tint);
			SetColor(material, "_Color", tint);
			SetFloat(material, "_SurfaceType", 1f);
			SetFloat(material, "_Surface", 1f);
			SetFloat(material, "_BlendMode", 0f);
			SetFloat(material, "_Blend", 0f);
			SetFloat(material, "_Mode", 2f);
			// Fix62: the atlas is straight alpha, so blend by source alpha (Sprites/Default ignores these and does the same).
			SetFloat(material, "_SrcBlend", 5f);
			SetFloat(material, "_DstBlend", 10f);
			SetFloat(material, "_AlphaSrcBlend", 1f);
			SetFloat(material, "_AlphaDstBlend", 10f);
			SetFloat(material, "_ZWrite", 0f);
			SetFloat(material, "_TransparentZWrite", 0f);
			SetFloat(material, "_CullMode", 0f);
			SetFloat(material, "_Cull", 0f);
			SetFloat(material, "_TransparentCullMode", 0f);
			SetFloat(material, "_AlphaCutoffEnable", 0f);
			SetFloat(material, "_ZTestDepthEqualForOpaque", 4f);
			SetFloat(material, "_ZTestTransparent", 4f);
			material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
			material.DisableKeyword("_ALPHATEST_ON");
			if (!flag)
			{
				material.EnableKeyword("_ALPHABLEND_ON");
			}
			material.SetOverrideTag("RenderType", "Transparent");
			material.SetShaderPassEnabled("DepthOnly", enabled: false);
			material.SetShaderPassEnabled("DepthForwardOnly", enabled: false);
			material.SetShaderPassEnabled("ShadowCaster", enabled: false);
			material.SetShaderPassEnabled("MotionVectors", enabled: false);
			material.SetShaderPassEnabled("DistortionVectors", enabled: false);
			return material;
		}

		internal static void ConfigurePuff(ParticleSystem effect)
		{
			ParticleSystem.TextureSheetAnimationModule textureSheetAnimation = effect.textureSheetAnimation;
			textureSheetAnimation.enabled = true;
			textureSheetAnimation.numTilesX = 16;
			textureSheetAnimation.numTilesY = 1;
			textureSheetAnimation.animation = ParticleSystemAnimationType.WholeSheet;
			textureSheetAnimation.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.999f));
			textureSheetAnimation.cycleCount = 1;
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = effect.colorOverLifetime;
			colorOverLifetime.enabled = false;
		}

		private static void SetFloat(Material m, string property, float value)
		{
			if (m.HasProperty(property))
			{
				m.SetFloat(property, value);
			}
		}

		private static void SetColor(Material m, string property, Color value)
		{
			if (m.HasProperty(property))
			{
				m.SetColor(property, value);
			}
		}

		private static void SetTexture(Material m, string property, Texture value)
		{
			if (m.HasProperty(property))
			{
				m.SetTexture(property, value);
			}
		}
	}
}
