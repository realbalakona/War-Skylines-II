using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class ExplosionSpriteVisuals
	{
		internal sealed class Effect
		{
			internal GameObject Object;

			internal Renderer Renderer;

			internal Material Material;

			internal Mesh Mesh;

			internal Vector2[] BaseUV;

			internal Vector2[] FrameUV;

			internal Texture2D[] Frames;

			internal float Life;

			internal float MaxLife;

			internal float StartSize;

			internal float EndSize;

			internal Color Tint;

			internal float Spin;

			internal int Frame = -1;

			internal bool Counted;

			internal Effect[] Layers;

			internal Vector3 Offset;
		}

		private const int SheetColumns = 4;

		private const int SheetRows = 4;

		private const int TotalFrames = 16;

		internal const string DefaultAsset = "missileimpact_1.png";

		private static readonly Dictionary<string, Texture2D[]> FrameCache = new Dictionary<string, Texture2D[]>(StringComparer.OrdinalIgnoreCase);

		private static readonly HashSet<string> FailedAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		private static readonly HashSet<string> LoggedAssets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		private static Material s_material;

		private static int s_activeCount;

		private static readonly Stack<Effect> Pool = new Stack<Effect>();

		private static int s_cachedCameraFrame = -1;

		private static Camera s_cachedCamera;

		private static Vector3 s_cachedCameraPosition;

		private static Vector3 s_cachedCameraUp;

		private static readonly int ColorId = Shader.PropertyToID("_Color");

		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

		private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

		private static readonly string[] WarmAssets = new string[7] { "missilelaunch_1.png", "droneimpact_1.png", "missileimpact_1.png", "missileimpact_2.png", "missileinterception_1.png", "waterimpact_1.png", "airburst_1.png" };

		private static int s_warmIndex;

		internal static bool Ready => EnsureAsset("missileimpact_1.png") != null;

		internal static int ActiveCount => s_activeCount;

		internal static void ClearPool()
		{
			while (Pool.Count > 0)
			{
				Effect effect = Pool.Pop();
				if (effect.Mesh != null)
				{
					UnityEngine.Object.Destroy(effect.Mesh);
				}
				if (effect.Material != null)
				{
					UnityEngine.Object.Destroy(effect.Material);
				}
				if (effect.Object != null)
				{
					UnityEngine.Object.Destroy(effect.Object);
				}
			}
		}

		internal static void PrewarmNext()
		{
			if (s_warmIndex < WarmAssets.Length)
			{
				EnsureAsset(WarmAssets[s_warmIndex++]);
			}
		}

		internal static Effect Create(Vector3 position, float size, float life, Color tint, float endScaleMultiplier, float spin)
		{
			return Create(position, size, life, tint, endScaleMultiplier, spin, "missileimpact_1.png");
		}

		internal static Effect Create(Vector3 position, float size, float life, Color tint, float endScaleMultiplier, float spin, string assetName)
		{
			if (WarRuntimeSettings.CombatEffectsQuality >= 2 && assetName.IndexOf("launch", StringComparison.OrdinalIgnoreCase) < 0)
			{
				life *= 2.2f;
			}
			Effect effect = CreateSingle(position, size, life, tint, endScaleMultiplier, spin, assetName, secondary: false);
			if (effect == null)
			{
				return null;
			}
			bool flag = assetName.IndexOf("launch", StringComparison.OrdinalIgnoreCase) >= 0;
			int num = (flag ? 1 : CombatVfxPolicy.Layers(WarRuntimeSettings.CombatEffectsQuality, CombatVfxBudget.Lod(position), s_activeCount));
			if (num > 1)
			{
				effect.Layers = new Effect[num - 1];
				for (int i = 0; i < num - 1; i++)
				{
					Vector3 vector = new Vector3(((i == 0) ? (-0.07f) : 0.07f) * size, 0.04f * size, ((i == 0) ? 0.03f : (-0.03f)) * size);
					Effect effect2 = CreateSingle(position + vector, size * 0.74f, life * ((i == 0) ? 0.93f : 1.06f), new Color(tint.r, tint.g, tint.b, tint.a * 0.56f), endScaleMultiplier, spin + (float)((i == 0) ? (-17) : 19), assetName, secondary: true);
					if (effect2 != null)
					{
						effect2.Offset = vector;
					}
					effect.Layers[i] = effect2;
				}
			}
			if (!flag)
			{
				CombatVfxSecondary.Emit(assetName, position, size);
				CombatVfxBudget.ExplosionLight(effect.Object, size, (assetName ?? "").ToLowerInvariant().Contains("water"));
			}
			return effect;
		}

		private static Effect CreateSingle(Vector3 position, float size, float life, Color tint, float endScaleMultiplier, float spin, string assetName, bool secondary)
		{
			if (!CombatVfxBudget.Sprite(position, s_activeCount, secondary))
			{
				return null;
			}
			Texture2D[] array = EnsureAsset(assetName);
			if (array == null || !EnsureMaterial())
			{
				return null;
			}
			try
			{
				Effect effect = null;
				while (Pool.Count > 0 && effect == null)
				{
					Effect effect2 = Pool.Pop();
					if (effect2.Object != null)
					{
						effect = effect2;
						continue;
					}
					if (effect2.Mesh != null)
					{
						UnityEngine.Object.Destroy(effect2.Mesh);
					}
					if (effect2.Material != null)
					{
						UnityEngine.Object.Destroy(effect2.Material);
					}
				}
				GameObject gameObject = ((effect != null) ? effect.Object : GameObject.CreatePrimitive(PrimitiveType.Quad));
				gameObject.name = "WSII pooled sprite " + assetName;
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.SetActive(value: true);
				gameObject.transform.position = position;
				gameObject.transform.rotation = FacingRotation(position);
				gameObject.transform.localScale = new Vector3(size, size, 1f);
				if (effect == null)
				{
					Component component = gameObject.GetComponent("Collider");
					if (component != null)
					{
						UnityEngine.Object.Destroy(component);
					}
				}
				Mesh mesh = ((effect != null) ? effect.Mesh : gameObject.GetComponent<MeshFilter>().mesh);
				Vector2[] array2 = ((effect != null) ? effect.BaseUV : mesh.uv);
				Vector2[] frameUV = ((effect != null) ? effect.FrameUV : new Vector2[array2.Length]);
				Renderer renderer = ((effect != null) ? effect.Renderer : gameObject.GetComponent<Renderer>());
				Material material = ((effect != null) ? effect.Material : new Material(s_material));
				material.hideFlags = HideFlags.HideAndDontSave;
				renderer.sharedMaterial = material;
				renderer.receiveShadows = false;
				ApplyFrame(material, array, 0, mesh, array2, frameUV);
				SetColor(renderer, tint);
				Effect result = new Effect
				{
					Object = gameObject,
					Renderer = renderer,
					Material = material,
					Mesh = mesh,
					BaseUV = array2,
					FrameUV = frameUV,
					Frames = array,
					Life = life,
					MaxLife = life,
					StartSize = size,
					EndSize = size * Mathf.Max(1f, endScaleMultiplier),
					Tint = tint,
					Spin = spin,
					Frame = 0,
					Counted = true
				};
				s_activeCount++;
				return result;
			}
			catch (Exception ex)
			{
				WarLog.Warn("SPRITE EFFECT CREATE FAILED v0.1.1.40: asset=" + assetName + " error=" + ex.Message);
				return null;
			}
		}

		internal static bool Update(Effect effect, float dt)
		{
			if (effect == null)
			{
				return false;
			}
			if (effect.Object == null)
			{
				Destroy(effect);
				return false;
			}
			if (effect.Layers != null)
			{
				Effect[] layers = effect.Layers;
				foreach (Effect effect2 in layers)
				{
					if (effect2 != null && effect2.Counted)
					{
						if (effect2.Object != null)
						{
							effect2.Object.transform.position = effect.Object.transform.position + effect2.Offset;
						}
						Update(effect2, dt);
					}
				}
			}
			effect.Life -= dt;
			if (effect.Life <= 0f)
			{
				Destroy(effect);
				return false;
			}
			float num = 1f - Mathf.Clamp01(effect.Life / Mathf.Max(0.001f, effect.MaxLife));
			effect.Object.transform.rotation = FacingRotation(effect.Object.transform.position) * Quaternion.Euler(0f, 0f, effect.Spin * num);
			float num2 = Mathf.Lerp(effect.StartSize, effect.EndSize, Mathf.SmoothStep(0f, 1f, num));
			effect.Object.transform.localScale = new Vector3(num2, num2, 1f);
			int num3 = Mathf.Clamp(Mathf.FloorToInt(num * 16f), 0, 15);
			if (effect.Material != null && num3 != effect.Frame)
			{
				effect.Frame = num3;
				ApplyFrame(effect.Material, effect.Frames, num3, effect.Mesh, effect.BaseUV, effect.FrameUV);
			}
			if (effect.Renderer != null)
			{
				Color tint = effect.Tint;
				float num4 = ((num < 0.84f) ? 1f : Mathf.Clamp01(1f - (num - 0.84f) / 0.16f));
				tint.a *= num4;
				SetColor(effect.Renderer, tint);
			}
			return true;
		}

		internal static void Destroy(Effect effect)
		{
			if (effect == null || !effect.Counted)
			{
				return;
			}
			if (effect.Layers != null)
			{
				Effect[] layers = effect.Layers;
				for (int i = 0; i < layers.Length; i++)
				{
					Destroy(layers[i]);
				}
				effect.Layers = null;
			}
			CombatVfxBudget.ReleaseLight(effect.Object);
			if (effect.Object != null && Pool.Count < 88)
			{
				effect.Object.SetActive(value: false);
				effect.Object.transform.SetParent(null, worldPositionStays: false);
				Pool.Push(new Effect
				{
					Object = effect.Object,
					Renderer = effect.Renderer,
					Material = effect.Material,
					Mesh = effect.Mesh,
					BaseUV = effect.BaseUV,
					FrameUV = effect.FrameUV
				});
			}
			else
			{
				if (effect.Mesh != null)
				{
					UnityEngine.Object.Destroy(effect.Mesh);
				}
				if (effect.Material != null)
				{
					UnityEngine.Object.Destroy(effect.Material);
				}
				if (effect.Object != null)
				{
					UnityEngine.Object.Destroy(effect.Object);
				}
			}
			effect.Mesh = null;
			effect.Material = null;
			effect.Object = null;
			effect.Renderer = null;
			effect.Frames = null;
			ReleaseCount(effect);
		}

		private static void ReleaseCount(Effect effect)
		{
			if (effect.Counted)
			{
				effect.Counted = false;
				if (s_activeCount > 0)
				{
					s_activeCount--;
				}
			}
		}

		private static bool EnsureMaterial()
		{
			if (s_material != null)
			{
				return true;
			}
			Shader shader = Shader.Find("Sprites/Default");
			if (shader == null)
			{
				shader = Shader.Find("Unlit/Transparent");
			}
			if (shader == null)
			{
				return false;
			}
			s_material = new Material(shader);
			s_material.name = "WSII sprite shared material";
			s_material.hideFlags = HideFlags.HideAndDontSave;
			s_material.mainTextureScale = Vector2.one;
			s_material.mainTextureOffset = Vector2.zero;
			s_material.color = Color.white;
			s_material.renderQueue = 3095;
			return true;
		}

		private static Texture2D[] EnsureAsset(string assetName)
		{
			if (string.IsNullOrWhiteSpace(assetName))
			{
				assetName = "missileimpact_1.png";
			}
			if (FrameCache.TryGetValue(assetName, out var value) && value != null && value.Length == 16 && value[0] != null)
			{
				return value;
			}
			if (FailedAssets.Contains(assetName))
			{
				return null;
			}
			Texture2D texture2D = null;
			try
			{
				byte[] array = null;
				string text = null;
				string text2 = WarAudioService.FindAssetPath("VFX", assetName);
				if (!string.IsNullOrEmpty(text2) && File.Exists(text2))
				{
					try
					{
						array = File.ReadAllBytes(text2);
						text = "disk";
					}
					catch
					{
						array = null;
					}
				}
				if (array == null || array.Length == 0)
				{
					using Stream stream = typeof(ExplosionSpriteVisuals).Assembly.GetManifestResourceStream("WarSkylinesII.Assets.VFX." + assetName);
					if (stream != null)
					{
						using MemoryStream memoryStream = new MemoryStream();
						stream.CopyTo(memoryStream);
						array = memoryStream.ToArray();
						text = "embedded";
					}
				}
				if (array == null || array.Length == 0)
				{
					LogFallback(assetName, "asset not found on disk or in embedded resources");
					return null;
				}
				texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
				texture2D.name = "WSII source sheet " + assetName;
				texture2D.hideFlags = HideFlags.HideAndDontSave;
				if (!texture2D.LoadImage(array, markNonReadable: false))
				{
					UnityEngine.Object.Destroy(texture2D);
					LogFallback(assetName, "PNG decoder rejected sheet");
					return null;
				}
				texture2D.wrapMode = TextureWrapMode.Clamp;
				texture2D.filterMode = FilterMode.Bilinear;
				Texture2D[] array2 = SliceSheet(texture2D, assetName);
				if (array2 == null || array2.Length != 16)
				{
					DestroyFrames(array2);
					UnityEngine.Object.Destroy(texture2D);
					LogFallback(assetName, "4x4 frame extraction failed");
					return null;
				}
				int width = texture2D.width;
				int height = texture2D.height;
				FrameCache[assetName] = array2;
				if (LoggedAssets.Add(assetName))
				{
					WarLog.Info("SPRITE EFFECT READY v0.1.1.40: asset=" + assetName + " source=" + text + " size=" + width + "x" + height + " layout=4x4 frames=16.");
				}
				return array2;
			}
			catch (Exception ex)
			{
				if (texture2D != null)
				{
					UnityEngine.Object.Destroy(texture2D);
				}
				LogFallback(assetName, "load/slice exception: " + ex.Message);
				return null;
			}
		}

		private static Texture2D[] SliceSheet(Texture2D sheet, string assetName)
		{
			Texture2D[] array = new Texture2D[16];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = sheet;
			}
			sheet.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return array;
		}

		private static void DestroyFrames(Texture2D[] frames)
		{
			if (frames == null)
			{
				return;
			}
			for (int i = 0; i < frames.Length; i++)
			{
				if (frames[i] != null && (i == 0 || frames[i] != frames[0]))
				{
					UnityEngine.Object.Destroy(frames[i]);
				}
			}
		}

		private static void ApplyFrame(Material material, Texture2D[] frames, int frame, Mesh mesh, Vector2[] baseUV, Vector2[] frameUV)
		{
			if (material == null || frames == null || frames.Length == 0)
			{
				return;
			}
			int num = Mathf.Clamp(frame, 0, frames.Length - 1);
			Texture2D texture2D = frames[num];
			if (!(texture2D == null))
			{
				material.mainTexture = texture2D;
				int num2 = num % 4;
				int num3 = num / 4;
				float num4 = Mathf.Round((float)(num2 * texture2D.width) / 4f);
				float num5 = Mathf.Round((float)((num2 + 1) * texture2D.width) / 4f);
				float num6 = (float)texture2D.height - Mathf.Round((float)((num3 + 1) * texture2D.height) / 4f);
				float num7 = (float)texture2D.height - Mathf.Round((float)(num3 * texture2D.height) / 4f);
				Vector2 b = new Vector2((num5 - num4 - 1f) / (float)texture2D.width, (num7 - num6 - 1f) / (float)texture2D.height);
				Vector2 vector = new Vector2((num4 + 0.5f) / (float)texture2D.width, (num6 + 0.5f) / (float)texture2D.height);
				for (int i = 0; i < baseUV.Length; i++)
				{
					frameUV[i] = vector + Vector2.Scale(baseUV[i], b);
				}
				mesh.uv = frameUV;
				material.mainTextureScale = Vector2.one;
				material.mainTextureOffset = Vector2.zero;
			}
		}

		private static Quaternion FacingRotation(Vector3 position)
		{
			int frameCount = Time.frameCount;
			if (frameCount != s_cachedCameraFrame)
			{
				s_cachedCameraFrame = frameCount;
				s_cachedCamera = Camera.main;
				if (s_cachedCamera != null)
				{
					s_cachedCameraPosition = s_cachedCamera.transform.position;
					s_cachedCameraUp = s_cachedCamera.transform.up;
				}
			}
			Camera camera = s_cachedCamera;
			if (camera == null)
			{
				return Quaternion.identity;
			}
			Vector3 vector = s_cachedCameraPosition - position;
			if (vector.sqrMagnitude < 0.001f)
			{
				return camera.transform.rotation;
			}
			return Quaternion.LookRotation(vector.normalized, s_cachedCameraUp);
		}

		private static void SetColor(Renderer renderer, Color color)
		{
			if (!(renderer == null))
			{
				Block.Clear();
				Block.SetColor(ColorId, color);
				Block.SetColor(BaseColorId, color);
				renderer.SetPropertyBlock(Block);
			}
		}

		private static void LogFallback(string assetName, string reason)
		{
			FailedAssets.Add(assetName);
			WarLog.Warn("SPRITE EFFECT FALLBACK v0.1.1.40: asset=" + assetName + " reason=" + reason + ". Procedural fallback remains available where supported.");
		}
	}
}
