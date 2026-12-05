using System.Collections.Generic;
using UnityEngine;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class CombatVfxBudget
	{
		private sealed class Flash
		{
			internal Light Light;

			internal float Until;

			internal float Duration = 0.16f;

			internal float Intensity = -1f;

			internal bool Explosion;
		}

		private static readonly List<Flash> Lights = new List<Flash>();

		private static int frame = -1;

		private static int smoke;

		private static int sprites;

		private static int tickFrame = -1;

		private static Vector3 cameraPosition;

		private static bool cameraKnown;

		internal static int PeakSmoke;

		internal static int PeakSprites;

		internal static int PeakLights;

		private static void Frame()
		{
			if (frame != Time.frameCount)
			{
				frame = Time.frameCount;
				smoke = (sprites = 0);
				Camera main = Camera.main;
				cameraKnown = main != null;
				if (cameraKnown)
				{
					cameraPosition = main.transform.position;
				}
			}
		}

		internal static float Distance(Vector3 position)
		{
			Frame();
			if (!cameraKnown)
			{
				return 0f;
			}
			return Vector3.Distance(cameraPosition, position);
		}

		internal static int Lod(Vector3 position)
		{
			return CombatVfxPolicy.Lod(Distance(position));
		}

		internal static bool Smoke(Vector3 position, int active)
		{
			Frame();
			int smokeQuality = WarRuntimeSettings.SmokeQuality;
			int num = Lod(position);
			if (num >= 3 || active >= CombatVfxPolicy.SmokeCap(smokeQuality) || smoke >= CombatVfxPolicy.FrameSmokeCap(smokeQuality))
			{
				return false;
			}
			if (num == 2 && (frame + smoke) % 3 != 0)
			{
				return false;
			}
			smoke++;
			PeakSmoke = Mathf.Max(PeakSmoke, active + 1);
			return true;
		}

		internal static bool Sprite(Vector3 position, int active, bool secondary)
		{
			Frame();
			int num = CombatVfxPolicy.SpriteCap(WarRuntimeSettings.CombatEffectsQuality);
			if (Distance(position) > 14000f || active >= num || sprites >= CombatVfxPolicy.FrameSpriteCap(WarRuntimeSettings.CombatEffectsQuality) || (secondary && active >= num * 3 / 4))
			{
				return false;
			}
			sprites++;
			PeakSprites = Mathf.Max(PeakSprites, active + 1);
			return true;
		}

		internal static Light AttachLight(GameObject root)
		{
			Light light = root.GetComponent<Light>();
			if (light == null)
			{
				light = root.AddComponent<Light>();
			}
			foreach (Flash light2 in Lights)
			{
				if (light2.Light == light && light2.Explosion)
				{
					return light;
				}
			}
			for (int num = Lights.Count - 1; num >= 0; num--)
			{
				if (Lights[num].Light == null || Lights[num].Light == light)
				{
					Lights.RemoveAt(num);
				}
			}
			int num2 = CombatVfxPolicy.LightCap(WarRuntimeSettings.CombatEffectsQuality);
			light.enabled = num2 > 0 && Lights.Count < num2;
			light.shadows = LightShadows.None;
			if (light.enabled)
			{
				Lights.Add(new Flash
				{
					Light = light,
					Until = Time.realtimeSinceStartup + 0.16f
				});
				PeakLights = Mathf.Max(PeakLights, Lights.Count);
			}
			return light;
		}

		internal static void ExplosionLight(GameObject root, float size, bool water)
		{
			if (root == null)
			{
				return;
			}
			int num = Mathf.Max(1, CombatVfxPolicy.LightCap(WarRuntimeSettings.CombatEffectsQuality));
			if (Lights.Count >= num)
			{
				if (Lights[0].Light != null)
				{
					Lights[0].Light.enabled = false;
				}
				Lights.RemoveAt(0);
			}
			Light light = AttachLight(root);
			light.enabled = true;
			light.type = LightType.Point;
			light.color = (water ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.78f, 0.4f));
			light.range = Mathf.Clamp(size * 5f, 45f, 240f);
			light.intensity = 65f;
			Flash flash = null;
			foreach (Flash light2 in Lights)
			{
				if (light2.Light == light)
				{
					flash = light2;
				}
			}
			if (flash == null)
			{
				flash = new Flash
				{
					Light = light
				};
				Lights.Add(flash);
			}
			flash.Explosion = true;
			flash.Duration = ((WarRuntimeSettings.CombatEffectsQuality >= 2) ? 0.85f : 0.24f);
			flash.Intensity = ((WarRuntimeSettings.CombatEffectsQuality >= 2) ? 110f : 65f);
			light.intensity = flash.Intensity;
			flash.Until = Time.realtimeSinceStartup + flash.Duration;
		}

		internal static void ReleaseLight(GameObject root)
		{
			if (root == null)
			{
				return;
			}
			Light component = root.GetComponent<Light>();
			if (component != null)
			{
				component.enabled = false;
			}
			for (int num = Lights.Count - 1; num >= 0; num--)
			{
				if (Lights[num].Light == null || Lights[num].Light == component)
				{
					Lights.RemoveAt(num);
				}
			}
		}

		internal static void Tick()
		{
			if (tickFrame == Time.frameCount)
			{
				return;
			}
			tickFrame = Time.frameCount;
			Frame();
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			int num = Mathf.Max(1, CombatVfxPolicy.LightCap(WarRuntimeSettings.CombatEffectsQuality));
			for (int num2 = Lights.Count - 1; num2 >= 0; num2--)
			{
				Flash flash = Lights[num2];
				if (flash.Light == null)
				{
					Lights.RemoveAt(num2);
				}
				else if (realtimeSinceStartup >= flash.Until || num2 >= num || Distance(flash.Light.transform.position) > (float)(flash.Explosion ? 8000 : 1200))
				{
					flash.Light.enabled = false;
					Lights.RemoveAt(num2);
				}
				else
				{
					if (flash.Intensity < 0f)
					{
						flash.Intensity = flash.Light.intensity;
					}
					flash.Light.intensity = flash.Intensity * Mathf.Clamp01((flash.Until - realtimeSinceStartup) / flash.Duration);
					flash.Light.range = Mathf.Min(flash.Light.range, flash.Explosion ? 240f : 100f);
				}
			}
			DetailedImpactParticles.Tick();
			CombatVfxSecondary.Tick(Mathf.Min(Time.deltaTime, 0.1f));
		}

		internal static void Reset()
		{
			foreach (Flash light in Lights)
			{
				if (light.Light != null)
				{
					light.Light.enabled = false;
				}
			}
			Lights.Clear();
			DetailedImpactParticles.Clear();
			CombatVfxSecondary.Clear();
			ExplosionSpriteVisuals.ClearPool();
			SmokeCircleVisuals.ClearPool();
			frame = (tickFrame = -1);
			PeakSmoke = (PeakSprites = (PeakLights = 0));
		}
	}
}
