using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class DetailedImpactParticles
	{
		private sealed class Effect
		{
			internal GameObject Root;

			internal ParticleSystem Smoke;

			internal ParticleSystem Dust;

			internal ParticleSystem Debris;

			internal ParticleSystem Flame;

			internal float Until;
		}

		private sealed class Mark
		{
			internal GameObject Root;

			internal Renderer Renderer;

			internal float Until;
		}

		private static readonly List<Effect> Active = new List<Effect>();

		private static readonly Stack<Effect> Pool = new Stack<Effect>();

		private static Material cloudMaterial;

		private static Material debrisMaterial;

		private static Texture2D cloudTexture;

		private static Mesh debrisMesh;

		private static readonly List<Mark> Marks = new List<Mark>();

		private static readonly MaterialPropertyBlock MarkColor = new MaterialPropertyBlock();

		private static int frame = -1;

		private static int spawned;

		private static bool failed;

		internal static void Scorch(Vector3 position, float size)
		{
			if (WarRuntimeSettings.CombatEffectsQuality >= 2 && !(CombatVfxBudget.Distance(position) > 2200f) && Materials())
			{
				if (Marks.Count >= 24)
				{
					UnityEngine.Object.Destroy(Marks[0].Root);
					Marks.RemoveAt(0);
				}
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
				gameObject.name = "WSII fading scorch";
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				UnityEngine.Object.Destroy(gameObject.GetComponent("Collider"));
				gameObject.transform.position = position + Vector3.up * 0.12f;
				gameObject.transform.rotation = Quaternion.Euler(90f, UnityEngine.Random.Range(0, 360), 0f);
				gameObject.transform.localScale = Vector3.one * Mathf.Clamp(size * 0.75f, 3f, 65f);
				Renderer component = gameObject.GetComponent<Renderer>();
				component.sharedMaterial = cloudMaterial;
				component.shadowCastingMode = ShadowCastingMode.Off;
				Marks.Add(new Mark
				{
					Root = gameObject,
					Renderer = component,
					Until = Time.time + 75f
				});
				PaintMarks();
			}
		}

		private static void PaintMarks()
		{
			for (int num = Marks.Count - 1; num >= 0; num--)
			{
				Mark mark = Marks[num];
				if (Time.time >= mark.Until || WarRuntimeSettings.CombatEffectsQuality < 2)
				{
					UnityEngine.Object.Destroy(mark.Root);
					Marks.RemoveAt(num);
				}
				else
				{
					MarkColor.SetColor("_Color", new Color(0.055f, 0.045f, 0.035f, Mathf.Clamp01((mark.Until - Time.time) / 35f) * 0.75f));
					mark.Renderer.SetPropertyBlock(MarkColor);
				}
			}
		}

		private static bool Materials()
		{
			if (cloudMaterial != null)
			{
				return true;
			}
			if (failed)
			{
				return false;
			}
			Shader shader = Shader.Find("Particles/Standard Unlit");
			if (shader == null)
			{
				shader = Shader.Find("Sprites/Default");
			}
			if (shader == null)
			{
				failed = true;
				WarLog.Warn("DETAILED IMPACT: particle shader unavailable; retaining existing effects.");
				return false;
			}
			cloudTexture = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false)
			{
				name = "WSII turbulent plume",
				hideFlags = HideFlags.HideAndDontSave,
				wrapMode = TextureWrapMode.Clamp
			};
			Color[] array = new Color[16384];
			for (int i = 0; i < 128; i++)
			{
				for (int j = 0; j < 128; j++)
				{
					float num = ((float)j + 0.5f) / 128f;
					float num2 = ((float)i + 0.5f) / 128f;
					float num3 = Mathf.Sqrt((num - 0.5f) * (num - 0.5f) + (num2 - 0.5f) * (num2 - 0.5f)) * 2f;
					float num4 = 0.55f * Mathf.PerlinNoise(num * 6.1f + 3f, num2 * 6.1f + 7f) + 0.3f * Mathf.PerlinNoise(num * 14f + 11f, num2 * 14f + 2f) + 0.15f * Mathf.PerlinNoise(num * 31f, num2 * 31f);
					float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - num3) * 3f)) * Mathf.Clamp01((num4 - 0.18f) * 1.5f);
					float num5 = 0.64f + 0.36f * num4;
					array[i * 128 + j] = new Color(num5, num5, num5, a);
				}
			}
			cloudTexture.SetPixels(array);
			cloudTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			cloudMaterial = new Material(shader)
			{
				name = "WSII particle smoke",
				hideFlags = HideFlags.HideAndDontSave,
				mainTexture = cloudTexture,
				renderQueue = 3100
			};
			if (cloudMaterial.HasProperty("_Mode"))
			{
				cloudMaterial.SetFloat("_Mode", 2f);
				cloudMaterial.SetInt("_SrcBlend", 5);
				cloudMaterial.SetInt("_DstBlend", 10);
				cloudMaterial.SetInt("_ZWrite", 0);
				cloudMaterial.EnableKeyword("_ALPHABLEND_ON");
			}
			debrisMaterial = new Material(shader)
			{
				name = "WSII particle fragments",
				hideFlags = HideFlags.HideAndDontSave
			};
			debrisMesh = new Mesh
			{
				name = "WSII fragment mesh",
				hideFlags = HideFlags.HideAndDontSave
			};
			debrisMesh.vertices = new Vector3[4]
			{
				new Vector3(-0.5f, 0f, -0.3f),
				new Vector3(0.6f, 0f, -0.2f),
				new Vector3(0f, 0.7f, 0.1f),
				new Vector3(0f, -0.2f, 0.5f)
			};
			debrisMesh.triangles = new int[12]
			{
				0, 2, 1, 0, 1, 3, 1, 2, 3, 2,
				0, 3
			};
			debrisMesh.RecalculateNormals();
			debrisMesh.RecalculateBounds();
			return true;
		}

		private static ParticleSystem Create(GameObject root, string name, bool mesh)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.loop = false;
			main.playOnAwake = false;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = 192;
			main.startSpeed = 0f;
			main.duration = 1f;
			main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
			component.sharedMaterial = (mesh ? debrisMaterial : cloudMaterial);
			component.renderMode = (mesh ? ParticleSystemRenderMode.Mesh : ParticleSystemRenderMode.Billboard);
			if (mesh)
			{
				component.mesh = debrisMesh;
			}
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			component.sortMode = ParticleSystemSortMode.Distance;
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, mesh ? 1f : 0.35f, 1f, mesh ? 0.5f : 2.5f));
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = true;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[4]
			{
				new GradientAlphaKey(0f, 0f),
				new GradientAlphaKey(1f, 0.08f),
				new GradientAlphaKey(0.65f, 0.55f),
				new GradientAlphaKey(0f, 1f)
			});
			colorOverLifetime.color = gradient;
			return particleSystem;
		}

		internal static void Emit(string asset, Vector3 position, float requestedSize)
		{
			int num = CombatVfxPolicy.Tier(WarRuntimeSettings.CombatEffectsQuality);
			float num2 = CombatVfxBudget.Distance(position);
			if (num < 2 || num2 > 6000f || Active.Count >= CombatVfxPolicy.DetailedImpactCap(num))
			{
				return;
			}
			if (frame != Time.frameCount)
			{
				frame = Time.frameCount;
				spawned = 0;
			}
			if (spawned >= 2 || !Materials())
			{
				return;
			}
			spawned++;
			string text = (asset ?? "").ToLowerInvariant();
			bool flag = text.Contains("water");
			bool flag2 = text.Contains("intercept") || text.Contains("airburst");
			float num3 = Mathf.Clamp(requestedSize, 4f, 100f);
			float num4;
			if (num2 > 2200f)
			{
				num4 = 0.35f;
			}
			else
			{
				num4 = ((num2 > 800f) ? 0.65f : 1f);
			}
			Effect effect = ((Pool.Count > 0) ? Pool.Pop() : null);
			if (effect == null)
			{
				effect = new Effect
				{
					Root = new GameObject("WSII detailed impact")
				};
				effect.Root.hideFlags = HideFlags.HideAndDontSave;
				effect.Smoke = Create(effect.Root, "Turbulent rising plume", mesh: false);
				effect.Dust = Create(effect.Root, "Radial dust and spray", mesh: false);
				effect.Debris = Create(effect.Root, "Ballistic fragments", mesh: true);
				effect.Flame = Create(effect.Root, "Rolling fireball", mesh: false);
			}
			effect.Root.SetActive(value: true);
			effect.Root.transform.position = position;
			float num5 = (flag2 ? 3 : (flag ? 5 : ((num == 3) ? 28 : 20)));
			effect.Until = Time.time + num5 + 1f;
			Setup(effect.Smoke, flag ? 0.45f : 0f, num == 3 && !flag2);
			Setup(effect.Dust, flag ? 0.7f : 0.08f, turbulence: false);
			Setup(effect.Debris, 0.5f, turbulence: false);
			Setup(effect.Flame, 0f, turbulence: false);
			int num6 = Mathf.RoundToInt((float)((num == 3) ? 180 : 110) * num4 * (flag2 ? 0.4f : 1f));
			int num7 = Mathf.RoundToInt((float)((num == 3) ? 110 : 70) * num4);
			int num8 = Mathf.RoundToInt((float)((num == 3) ? 70 : 40) * num4);
			for (int i = 0; i < num6; i++)
			{
				Vector3 vector = UnityEngine.Random.insideUnitSphere * num3 * 0.12f;
				vector.y = Mathf.Abs(vector.y);
				Vector3 velocity = (flag2 ? (UnityEngine.Random.onUnitSphere * num3 * 0.12f) : new Vector3(0.045f * num3, UnityEngine.Random.Range(0.12f, 0.38f) * num3, 0.015f * num3));
				if (flag)
				{
					velocity = Vector3.up * UnityEngine.Random.Range(0.25f, 0.65f) * num3 + UnityEngine.Random.insideUnitSphere * num3 * 0.12f;
				}
				Color color;
				if (flag)
				{
					color = new Color(0.75f, 0.83f, 0.86f, 0.45f);
				}
				else
				{
					color = (flag2 ? new Color(0.48f, 0.45f, 0.4f, 0.48f) : Color.Lerp(new Color(0.16f, 0.15f, 0.14f, 0.72f), new Color(0.4f, 0.36f, 0.3f, 0.45f), UnityEngine.Random.value));
				}
				Particle(effect.Smoke, position + vector, velocity, num3 * UnityEngine.Random.Range(0.12f, 0.25f), UnityEngine.Random.Range(num5 * 0.65f, num5), color);
			}
			for (int j = 0; j < num7; j++)
			{
				float f = UnityEngine.Random.value * MathF.PI * 2f;
				Vector3 vector2 = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
				ParticleSystem dust = effect.Dust;
				Vector3 position2 = position + Vector3.up * 0.8f + vector2 * num3 * 0.1f;
				Vector3 velocity2 = vector2 * num3 * UnityEngine.Random.Range(0.25f, 0.7f) + Vector3.up * num3 * (flag ? 0.3f : 0.035f);
				float size = num3 * UnityEngine.Random.Range(0.05f, 0.12f);
				float life;
				if (flag)
				{
					life = 3f;
				}
				else
				{
					life = (flag2 ? 1.8f : 4.5f);
				}
				Particle(dust, position2, velocity2, size, life, flag ? new Color(0.8f, 0.86f, 0.9f, 0.5f) : new Color(0.48f, 0.4f, 0.29f, 0.5f));
			}
			if (!flag)
			{
				for (int k = 0; k < num8; k++)
				{
					Vector3 onUnitSphere = UnityEngine.Random.onUnitSphere;
					onUnitSphere.y = Mathf.Abs(onUnitSphere.y);
					Particle(effect.Debris, position + Vector3.up, onUnitSphere * num3 * UnityEngine.Random.Range(0.25f, 0.7f), num3 * UnityEngine.Random.Range(0.003f, 0.012f), flag2 ? 2.5f : 4.5f, new Color(0.26f, 0.22f, 0.17f, 1f));
				}
			}
			if (!flag)
			{
				for (int l = 0; l < ((num == 3) ? 52 : 32); l++)
				{
					Particle(effect.Flame, position + UnityEngine.Random.insideUnitSphere * num3 * 0.12f, UnityEngine.Random.insideUnitSphere * num3 * 0.1f + Vector3.up * num3 * 0.15f, num3 * UnityEngine.Random.Range(0.16f, 0.32f), UnityEngine.Random.Range(2f, flag2 ? 3f : 5f), new Color(1f, 0.65f, 0.15f, 0.8f));
				}
			}
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = effect.Flame.colorOverLifetime;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[3]
			{
				new GradientColorKey(new Color(2.5f, 2.1f, 1.2f), 0f),
				new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.25f),
				new GradientColorKey(new Color(0.18f, 0.13f, 0.1f), 0.7f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(0.85f, 0f),
				new GradientAlphaKey(0.65f, 0.5f),
				new GradientAlphaKey(0f, 1f)
			});
			colorOverLifetime.color = gradient;
			Active.Add(effect);
		}

		private static void Setup(ParticleSystem ps, float gravity, bool turbulence)
		{
			ps.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = ps.main;
			main.gravityModifier = gravity;
			ParticleSystem.NoiseModule noise = ps.noise;
			noise.enabled = turbulence;
			if (turbulence)
			{
				noise.strength = 0.7f;
				noise.frequency = 0.12f;
				noise.scrollSpeed = 0.3f;
				noise.quality = ParticleSystemNoiseQuality.Low;
			}
			ps.Play();
		}

		private static void Particle(ParticleSystem ps, Vector3 position, Vector3 velocity, float size, float life, Color color)
		{
			ps.Emit(new ParticleSystem.EmitParams
			{
				position = position,
				velocity = velocity,
				startSize = size,
				startLifetime = life,
				startColor = color,
				rotation = UnityEngine.Random.Range(0, 360)
			}, 1);
		}

		internal static void Tick()
		{
			PaintMarks();
			int num = CombatVfxPolicy.DetailedImpactCap(WarRuntimeSettings.CombatEffectsQuality);
			for (int num2 = Active.Count - 1; num2 >= 0; num2--)
			{
				Effect effect = Active[num2];
				if (!(Time.time < effect.Until) || num2 >= num)
				{
					effect.Smoke.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
					effect.Dust.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
					effect.Debris.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
					effect.Flame.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
					effect.Root.SetActive(value: false);
					Active.RemoveAt(num2);
					Pool.Push(effect);
				}
			}
		}

		internal static void Clear()
		{
			foreach (Mark mark in Marks)
			{
				UnityEngine.Object.Destroy(mark.Root);
			}
			Marks.Clear();
			foreach (Effect item in Active)
			{
				UnityEngine.Object.Destroy(item.Root);
			}
			Active.Clear();
			while (Pool.Count > 0)
			{
				UnityEngine.Object.Destroy(Pool.Pop().Root);
			}
			UnityEngine.Object.Destroy(cloudMaterial);
			UnityEngine.Object.Destroy(debrisMaterial);
			UnityEngine.Object.Destroy(cloudTexture);
			UnityEngine.Object.Destroy(debrisMesh);
			cloudMaterial = null;
			debrisMaterial = null;
			cloudTexture = null;
			debrisMesh = null;
			failed = false;
		}
	}
}
