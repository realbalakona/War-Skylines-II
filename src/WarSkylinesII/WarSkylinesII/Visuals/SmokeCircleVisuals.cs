using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class SmokeCircleVisuals
	{
		internal sealed class Puff
		{
			internal GameObject Object;

			internal Renderer Renderer;

			internal float Life;

			internal float MaxLife;

			internal Vector3 Velocity;

			internal float StartSize;

			internal float EndSize;

			internal Color Color;

			internal float Spin;

			internal bool Billboard;

			internal bool Counted;

			internal float Gravity;
		}

		private static readonly Stack<GameObject> Pool = new Stack<GameObject>();

		private static Texture2D s_texture;

		private static Material s_material;

		private static Material s_fallbackMaterial;

		private static bool s_attempted;

		private static bool s_loggedReady;

		private static bool s_loggedFallback;

		private static int s_activePuffCount;

		private static int s_cachedCameraFrame = -1;

		private static Camera s_cachedCamera;

		private static Vector3 s_cachedCameraPosition;

		private static Vector3 s_cachedCameraUp;

		private static readonly int ColorId = Shader.PropertyToID("_Color");

		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

		private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

		internal static bool Ready => EnsureMaterial();

		internal static int ActivePuffCount => s_activePuffCount;

		internal static void ClearPool()
		{
			while (Pool.Count > 0)
			{
				GameObject gameObject = Pool.Pop();
				if (gameObject != null)
				{
					UnityEngine.Object.Destroy(gameObject);
				}
			}
		}

		internal static Puff Create(Vector3 position, float size, float life, Vector3 velocity, Color tint, float endScaleMultiplier, float spin)
		{
			if (!WarRuntimeSettings.ShouldSpawnSmoke() || !CombatVfxBudget.Smoke(position, s_activePuffCount))
			{
				return null;
			}
			life *= CombatVfxPolicy.SmokeLife(CombatVfxBudget.Lod(position));
			bool flag = EnsureMaterial();
			try
			{
				GameObject gameObject;
				bool flag2;
				Renderer component;
				if (flag)
				{
					gameObject = null;
					while (Pool.Count > 0 && gameObject == null)
					{
						gameObject = Pool.Pop();
					}
					if (gameObject == null)
					{
						gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
					}
					gameObject.SetActive(value: true);
					gameObject.name = "WSII smoke_circle billboard";
					gameObject.transform.rotation = FacingRotation(position);
					flag2 = true;
					component = gameObject.GetComponent<Renderer>();
					if (component != null)
					{
						component.sharedMaterial = s_material;
						component.receiveShadows = false;
						SetColor(component, tint);
					}
				}
				else
				{
					gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
					gameObject.name = "WSII smoke fallback";
					flag2 = false;
					component = gameObject.GetComponent<Renderer>();
					if (component != null)
					{
						EnsureFallbackMaterial();
						if (s_fallbackMaterial != null)
						{
							component.sharedMaterial = s_fallbackMaterial;
						}
						component.receiveShadows = false;
						SetColor(component, tint);
					}
				}
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.transform.position = position;
				gameObject.transform.localScale = (flag2 ? new Vector3(size, size, 1f) : (Vector3.one * Mathf.Max(0.25f, size * 0.42f)));
				Component component2 = gameObject.GetComponent("Collider");
				if (component2 != null)
				{
					UnityEngine.Object.Destroy(component2);
				}
				Puff result = new Puff
				{
					Object = gameObject,
					Renderer = component,
					Life = life,
					MaxLife = life,
					Velocity = velocity,
					StartSize = size,
					EndSize = size * Mathf.Max(1f, endScaleMultiplier),
					Color = tint,
					Spin = spin,
					Billboard = flag2,
					Counted = true
				};
				s_activePuffCount++;
				return result;
			}
			catch (Exception ex)
			{
				WarLog.Warn("SMOKE CREATE FAILED: " + ex.Message);
				return null;
			}
		}

		internal static bool Update(Puff puff, float dt)
		{
			if (puff == null)
			{
				return false;
			}
			if (puff.Object == null)
			{
				ReleaseCount(puff);
				return false;
			}
			puff.Velocity += Vector3.down * puff.Gravity * dt;
			puff.Life -= dt;
			if (puff.Life <= 0f)
			{
				Destroy(puff);
				return false;
			}
			puff.Object.transform.position += puff.Velocity * dt;
			puff.Velocity += Vector3.up * 0.18f * dt;
			float num = 1f - Mathf.Clamp01(puff.Life / Mathf.Max(0.001f, puff.MaxLife));
			float num2 = Mathf.Lerp(puff.StartSize, puff.EndSize, Mathf.SmoothStep(0f, 1f, num));
			puff.Object.transform.localScale = (puff.Billboard ? new Vector3(num2, num2, 1f) : (Vector3.one * Mathf.Max(0.25f, num2 * 0.42f)));
			if (puff.Billboard)
			{
				puff.Object.transform.rotation = FacingRotation(puff.Object.transform.position) * Quaternion.Euler(0f, 0f, puff.Spin * num);
			}
			Color color = puff.Color;
			color.a *= Mathf.Clamp01(1f - Mathf.Pow(num, 2f));
			if (puff.Renderer != null)
			{
				SetColor(puff.Renderer, color);
			}
			return true;
		}

		internal static void Destroy(Puff puff)
		{
			if (puff == null || !puff.Counted)
			{
				return;
			}
			if (puff.Object != null)
			{
				if (puff.Billboard && Pool.Count < 320)
				{
					puff.Object.SetActive(value: false);
					puff.Object.transform.SetParent(null, worldPositionStays: false);
					Pool.Push(puff.Object);
				}
				else
				{
					UnityEngine.Object.Destroy(puff.Object);
				}
			}
			puff.Object = null;
			puff.Renderer = null;
			ReleaseCount(puff);
		}

		private static void ReleaseCount(Puff puff)
		{
			if (puff.Counted)
			{
				puff.Counted = false;
				if (s_activePuffCount > 0)
				{
					s_activePuffCount--;
				}
			}
		}

		private static int ActivePuffLimit()
		{
			if (WarRuntimeSettings.SmokeQuality <= 0)
			{
				return 120;
			}
			if (WarRuntimeSettings.SmokeQuality >= 3)
			{
				return 760;
			}
			if (WarRuntimeSettings.SmokeQuality >= 2)
			{
				return 480;
			}
			return 240;
		}

		private static bool EnsureMaterial()
		{
			if (s_material != null && s_texture != null)
			{
				return true;
			}
			if (s_attempted)
			{
				return false;
			}
			s_attempted = true;
			try
			{
				byte[] array = null;
				string text = null;
				string text2 = WarAudioService.FindAssetPath("VFX", "smoke_circle.png");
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
					using Stream stream = typeof(SmokeCircleVisuals).Assembly.GetManifestResourceStream("WarSkylinesII.Assets.VFX.smoke_circle.png");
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
					LogFallback("smoke_circle.png not found on disk or in embedded resources");
					return false;
				}
				Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
				texture2D.name = "WSII smoke_circle";
				texture2D.hideFlags = HideFlags.HideAndDontSave;
				if (!texture2D.LoadImage(array, markNonReadable: false))
				{
					UnityEngine.Object.Destroy(texture2D);
					LogFallback("PNG decoder rejected smoke_circle.png");
					return false;
				}
				texture2D.wrapMode = TextureWrapMode.Clamp;
				texture2D.filterMode = FilterMode.Bilinear;
				Shader shader = Shader.Find("Sprites/Default");
				if (shader == null)
				{
					shader = Shader.Find("Unlit/Transparent");
				}
				if (shader == null)
				{
					shader = Shader.Find("Unlit/Transparent Cutout");
				}
				if (shader == null)
				{
					UnityEngine.Object.Destroy(texture2D);
					LogFallback("no transparent unlit shader found");
					return false;
				}
				Material material = new Material(shader)
				{
					name = "WSII smoke_circle shared material",
					hideFlags = HideFlags.HideAndDontSave,
					mainTexture = texture2D,
					color = Color.white,
					renderQueue = 3100
				};
				s_texture = texture2D;
				s_material = material;
				if (!s_loggedReady)
				{
					s_loggedReady = true;
					WarLog.Info("SMOKE CIRCLE READY v0.0.7.1: source=" + text + " size=" + texture2D.width + "x" + texture2D.height + " shared textured billboard renderer active.");
				}
				return true;
			}
			catch (Exception ex)
			{
				LogFallback("load exception: " + ex.Message);
				return false;
			}
		}

		private static void EnsureFallbackMaterial()
		{
			if (!(s_fallbackMaterial != null))
			{
				Shader shader = Shader.Find("Sprites/Default");
				if (shader == null)
				{
					shader = Shader.Find("Unlit/Color");
				}
				if (!(shader == null))
				{
					s_fallbackMaterial = new Material(shader);
					s_fallbackMaterial.name = "WSII smoke geometry fallback";
					s_fallbackMaterial.hideFlags = HideFlags.HideAndDontSave;
					s_fallbackMaterial.color = Color.white;
				}
			}
		}

		private static void LogFallback(string reason)
		{
			if (!s_loggedFallback)
			{
				s_loggedFallback = true;
				WarLog.Warn("SMOKE CIRCLE FALLBACK ACTIVE: " + reason + ". Dark geometry smoke will remain visible instead of disappearing.");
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
			Block.Clear();
			Block.SetColor(ColorId, color);
			Block.SetColor(BaseColorId, color);
			renderer.SetPropertyBlock(Block);
		}
	}
}
