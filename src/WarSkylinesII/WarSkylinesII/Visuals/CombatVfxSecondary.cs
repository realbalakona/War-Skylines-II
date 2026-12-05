using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	internal static class CombatVfxSecondary
	{
		private sealed class Ring
		{
			internal GameObject Object;

			internal float Life;

			internal float MaxLife;

			internal float Size;

			internal Color Color;
		}

		private static readonly List<SmokeCircleVisuals.Puff> Puffs = new List<SmokeCircleVisuals.Puff>();

		private static readonly List<Ring> Rings = new List<Ring>();

		private static readonly Stack<GameObject> RingPool = new Stack<GameObject>();

		private static Mesh RingMesh;

		private static Material RingMaterial;

		private static readonly MaterialPropertyBlock RingColor = new MaterialPropertyBlock();

		private static void Shockwave(Vector3 position, float size, bool air, bool water, int quality)
		{
			if (Rings.Count >= 8 + quality * 4)
			{
				return;
			}
			if (RingMesh == null)
			{
				Vector3[] array = new Vector3[96];
				int[] array2 = new int[288];
				for (int i = 0; i < 48; i++)
				{
					float f = (float)i * MathF.PI * 2f / 48f;
					array[i * 2 + 1] = (array[i * 2] = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f))) * 0.93f;
					int num = (i + 1) % 48;
					int num2 = i * 6;
					array2[num2] = i * 2;
					array2[num2 + 1] = num * 2;
					array2[num2 + 2] = i * 2 + 1;
					array2[num2 + 3] = i * 2 + 1;
					array2[num2 + 4] = num * 2;
					array2[num2 + 5] = num * 2 + 1;
				}
				RingMesh = new Mesh
				{
					name = "WSII shockwave ring",
					hideFlags = HideFlags.HideAndDontSave
				};
				RingMesh.vertices = array;
				RingMesh.triangles = array2;
				RingMesh.RecalculateBounds();
			}
			if (RingMaterial == null)
			{
				Shader shader = Shader.Find("Sprites/Default");
				if (shader == null)
				{
					return;
				}
				RingMaterial = new Material(shader)
				{
					hideFlags = HideFlags.HideAndDontSave
				};
			}
			GameObject gameObject = null;
			while (RingPool.Count > 0 && gameObject == null)
			{
				gameObject = RingPool.Pop();
			}
			if (gameObject == null)
			{
				gameObject = new GameObject("WSII pressure wave");
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.AddComponent<MeshFilter>().sharedMesh = RingMesh;
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterial = RingMaterial;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer.receiveShadows = false;
			}
			gameObject.SetActive(value: true);
			gameObject.transform.position = position + Vector3.up * 0.4f;
			gameObject.transform.rotation = Quaternion.identity;
			Camera main = Camera.main;
			if (air && main != null)
			{
				gameObject.transform.rotation = Quaternion.FromToRotation(Vector3.up, (main.transform.position - position).normalized);
			}
			Ring ring = new Ring
			{
				Object = gameObject,
				Life = (water ? 1.6f : 0.65f),
				MaxLife = (water ? 1.6f : 0.65f),
				Size = size,
				Color = (water ? new Color(0.7f, 0.85f, 0.95f, 0.55f) : new Color(0.85f, 0.77f, 0.6f, 0.32f))
			};
			Rings.Add(ring);
			Paint(ring, 0f);
		}

		private static void Paint(Ring r, float t)
		{
			r.Object.transform.localScale = Vector3.one * Mathf.Lerp(r.Size * 0.15f, r.Size * 1.9f, t);
			Color color = r.Color;
			color.a *= 1f - t;
			RingColor.SetColor("_Color", color);
			r.Object.GetComponent<Renderer>().SetPropertyBlock(RingColor);
		}

		internal static void Emit(string asset, Vector3 position, float size)
		{
			int num = CombatVfxPolicy.Tier(WarRuntimeSettings.CombatEffectsQuality);
			if (num >= 2)
			{
				DetailedImpactParticles.Emit(asset, position, size);
			}
			if (num == 0 || CombatVfxBudget.Lod(position) > 1 || Puffs.Count >= 48)
			{
				return;
			}
			string text = (asset ?? "").ToLowerInvariant();
			bool flag = text.Contains("water");
			bool flag2 = text.Contains("intercept") || text.Contains("airburst");
			Shockwave(position, size, flag2, flag, num);
			int num2;
			if (flag)
			{
				num2 = 4 + num * 2;
			}
			else
			{
				num2 = (flag2 ? (3 + num) : (4 + num * 2));
			}
			for (int i = 0; i < num2; i++)
			{
				if (Puffs.Count >= 48)
				{
					break;
				}
				float num3 = ((float)i + 0.25f) * MathF.PI * 2f / (float)num2;
				Vector3 vector = new Vector3(Mathf.Cos(num3), 0f, Mathf.Sin(num3));
				Vector3 vector2 = position + vector * size * 0.08f;
				float num4 = Mathf.Max(0.5f, size * (flag ? 0.08f : (flag2 ? 0.025f : 0.09f)));
				float num5 = (flag ? 1.2f : 1.8f);
				Vector3 vector3 = vector * size * (flag2 ? 0.65f : 0.35f);
				Vector3 vector4 = Vector3.up * size;
				float num6;
				if (flag)
				{
					num6 = 0.35f;
				}
				else
				{
					num6 = (flag2 ? 0.2f : 0.07f);
				}
				Vector3 position2 = vector2;
				float size2 = num4;
				float life = num5;
				Vector3 velocity = vector3 + vector4 * num6;
				Color tint;
				if (flag)
				{
					tint = new Color(0.68f, 0.76f, 0.8f, 0.32f);
				}
				else
				{
					tint = (flag2 ? new Color(0.95f, 0.64f, 0.25f, 0.6f) : new Color(0.38f, 0.33f, 0.25f, 0.38f));
				}
				SmokeCircleVisuals.Puff puff = SmokeCircleVisuals.Create(position2, size2, life, velocity, tint, flag ? 2f : 3f, num3 * 20f);
				if (puff != null)
				{
					puff.Gravity = ((flag | flag2) ? (size * 0.3f) : 0f);
					Puffs.Add(puff);
				}
			}
		}

		internal static void Tick(float dt)
		{
			for (int num = Rings.Count - 1; num >= 0; num--)
			{
				Ring ring = Rings[num];
				ring.Life -= dt;
				if (ring.Object == null || ring.Life <= 0f)
				{
					if (ring.Object != null)
					{
						ring.Object.SetActive(value: false);
						RingPool.Push(ring.Object);
					}
					Rings.RemoveAt(num);
				}
				else
				{
					Paint(ring, 1f - ring.Life / ring.MaxLife);
				}
			}
			for (int num2 = Puffs.Count - 1; num2 >= 0; num2--)
			{
				if (!SmokeCircleVisuals.Update(Puffs[num2], dt))
				{
					SmokeCircleVisuals.Destroy(Puffs[num2]);
					Puffs.RemoveAt(num2);
				}
			}
		}

		internal static void Clear()
		{
			foreach (Ring ring in Rings)
			{
				if (ring.Object != null)
				{
					UnityEngine.Object.Destroy(ring.Object);
				}
			}
			Rings.Clear();
			while (RingPool.Count > 0)
			{
				UnityEngine.Object.Destroy(RingPool.Pop());
			}
			if (RingMesh != null)
			{
				UnityEngine.Object.Destroy(RingMesh);
			}
			if (RingMaterial != null)
			{
				UnityEngine.Object.Destroy(RingMaterial);
			}
			RingMesh = null;
			RingMaterial = null;
			foreach (SmokeCircleVisuals.Puff puff in Puffs)
			{
				SmokeCircleVisuals.Destroy(puff);
			}
			Puffs.Clear();
		}
	}
}
