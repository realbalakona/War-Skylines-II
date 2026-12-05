using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace GroundInvasion.Unity
{
	public sealed class GroundSpawnMarker : IDisposable
	{
		private static readonly Color MarkerRed = new Color(1f, 0.025f, 0.015f, 1f);

		private const float FlareHeight = 12f;

		private GameObject root;

		private LineRenderer outline;

		private LineRenderer flareTrail;

		private Transform flare;

		private Renderer flareRenderer;

		private Light flareLight;

		private Material material;

		private Vector3 flareBase;

		private float elapsed;

		private bool disposed;

		public bool Finished
		{
			get
			{
				if (!disposed)
				{
					return !GroundSpawnMarkerTiming.IsActive(elapsed);
				}
				return true;
			}
		}

		public static GroundSpawnMarker Create(Transform vehicleRoot, Vector3 boundsMin, Vector3 boundsMax)
		{
			if (vehicleRoot == null)
			{
				throw new ArgumentNullException("vehicleRoot");
			}
			GroundSpawnMarker groundSpawnMarker = new GroundSpawnMarker();
			try
			{
				groundSpawnMarker.Build(vehicleRoot, boundsMin, boundsMax);
				return groundSpawnMarker;
			}
			catch
			{
				groundSpawnMarker.Dispose();
				throw;
			}
		}

		private void Build(Transform vehicleRoot, Vector3 boundsMin, Vector3 boundsMax)
		{
			if (!Finite(boundsMin) || !Finite(boundsMax))
			{
				boundsMin = new Vector3(-2f, 0f, -4f);
				boundsMax = new Vector3(2f, 3f, 4f);
			}
			Vector3 vector = Vector3.Min(boundsMin, boundsMax);
			Vector3 vector2 = Vector3.Max(boundsMin, boundsMax);
			Vector3 vector3 = vector2 - vector;
			if (vector3.x < 0.5f || vector3.y < 0.5f || vector3.z < 0.5f)
			{
				vector = new Vector3(-2f, 0f, -4f);
				vector2 = new Vector3(2f, 3f, 4f);
			}
			vector -= new Vector3(0.28f, 0.1f, 0.28f);
			vector2 += new Vector3(0.28f, 0.32f, 0.28f);
			Shader shader = GroundRuntimeMaterials.EffectShader();
			if (shader == null)
			{
				throw new InvalidOperationException("No compatible shader is available for the ground spawn marker.");
			}
			material = GroundRuntimeMaterials.Transparent(shader, Texture2D.whiteTexture, MarkerRed, "Ground spawn marker red");
			if (material.HasProperty("_ZTestTransparent"))
			{
				material.SetFloat("_ZTestTransparent", 8f);
			}
			if (material.HasProperty("_ZTest"))
			{
				material.SetFloat("_ZTest", 8f);
			}
			if (material.HasProperty("_EmissiveColor"))
			{
				material.SetColor("_EmissiveColor", MarkerRed * 12f);
			}
			if (material.HasProperty("_EmissionColor"))
			{
				material.SetColor("_EmissionColor", MarkerRed * 12f);
			}
			material.EnableKeyword("_EMISSION");
			root = new GameObject("GroundSpawnMarker_15s");
			root.hideFlags = HideFlags.HideAndDontSave;
			root.transform.SetParent(vehicleRoot, worldPositionStays: false);
			root.transform.localPosition = Vector3.zero;
			root.transform.localRotation = Quaternion.identity;
			root.transform.localScale = Vector3.one;
			outline = CreateLine("Blinking red vehicle outline", root.transform, 0.14f, 0.14f);
			Vector3 vector4 = new Vector3(vector.x, vector.y, vector.z);
			Vector3 vector5 = new Vector3(vector2.x, vector.y, vector.z);
			Vector3 vector6 = new Vector3(vector2.x, vector.y, vector2.z);
			Vector3 vector7 = new Vector3(vector.x, vector.y, vector2.z);
			Vector3 vector8 = new Vector3(vector.x, vector2.y, vector.z);
			Vector3 vector9 = new Vector3(vector2.x, vector2.y, vector.z);
			Vector3 vector10 = new Vector3(vector2.x, vector2.y, vector2.z);
			Vector3 vector11 = new Vector3(vector.x, vector2.y, vector2.z);
			outline.positionCount = 16;
			outline.SetPositions(new Vector3[16]
			{
				vector4, vector5, vector6, vector7, vector4, vector8, vector9, vector10, vector11, vector8,
				vector11, vector7, vector6, vector10, vector9, vector5
			});
			flareBase = new Vector3((vector.x + vector2.x) * 0.5f, vector2.y + 0.35f, (vector.z + vector2.z) * 0.5f);
			flareTrail = CreateLine("Red identification flare trail", root.transform, 0.32f, 0.08f);
			flareTrail.positionCount = 2;
			flareTrail.SetPosition(0, flareBase);
			flareTrail.SetPosition(1, flareBase);
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject.name = "Red identification flare";
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			gameObject.transform.localPosition = flareBase;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one * 0.78f;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			flareRenderer = gameObject.GetComponent<Renderer>();
			if (flareRenderer != null)
			{
				flareRenderer.sharedMaterial = material;
				flareRenderer.shadowCastingMode = ShadowCastingMode.Off;
				flareRenderer.receiveShadows = false;
			}
			flareLight = gameObject.AddComponent<Light>();
			flareLight.type = LightType.Point;
			flareLight.color = MarkerRed;
			flareLight.range = 75f;
			flareLight.intensity = 14f;
			flareLight.shadows = LightShadows.None;
			flare = gameObject.transform;
			Advance(0f);
		}

		private LineRenderer CreateLine(string name, Transform parent, float startWidth, float endWidth)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.useWorldSpace = false;
			lineRenderer.sharedMaterial = material;
			lineRenderer.startColor = MarkerRed;
			lineRenderer.endColor = MarkerRed;
			lineRenderer.startWidth = startWidth;
			lineRenderer.endWidth = endWidth;
			lineRenderer.numCornerVertices = 2;
			lineRenderer.numCapVertices = 2;
			lineRenderer.textureMode = LineTextureMode.Stretch;
			lineRenderer.alignment = LineAlignment.View;
			lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
			lineRenderer.receiveShadows = false;
			return lineRenderer;
		}

		public void Advance(float unscaledDeltaTime)
		{
			if (disposed)
			{
				return;
			}
			if (float.IsNaN(unscaledDeltaTime) || float.IsInfinity(unscaledDeltaTime) || unscaledDeltaTime < 0f)
			{
				throw new ArgumentOutOfRangeException("unscaledDeltaTime");
			}
			elapsed += Mathf.Min(unscaledDeltaTime, 0.25f);
			if (!GroundSpawnMarkerTiming.IsActive(elapsed))
			{
				Dispose();
				return;
			}
			if (outline != null)
			{
				outline.enabled = GroundSpawnMarkerTiming.IsOutlineVisible(elapsed);
			}
			float num = GroundSpawnMarkerTiming.FlareRise01(elapsed);
			num = 1f - (1f - num) * (1f - num);
			float num2 = ((num >= 1f) ? (Mathf.Sin(elapsed * 4.5f) * 0.28f) : 0f);
			Vector3 vector = flareBase + Vector3.up * (12f * num + num2);
			if (flare != null)
			{
				flare.localPosition = vector;
				float num3 = 1f + 0.22f * Mathf.Sin(elapsed * 10f);
				flare.localScale = Vector3.one * (0.78f * num3);
			}
			if (flareTrail != null)
			{
				flareTrail.SetPosition(0, Vector3.Lerp(flareBase, vector, 0.7f));
				flareTrail.SetPosition(1, vector);
			}
			if (flareRenderer != null)
			{
				flareRenderer.enabled = true;
			}
			if (flareLight != null)
			{
				flareLight.intensity = 14f + 6f * (0.5f + 0.5f * Mathf.Sin(elapsed * 10f));
			}
		}

		public void Dispose()
		{
			if (!disposed)
			{
				disposed = true;
				if (root != null)
				{
					UnityEngine.Object.Destroy(root);
				}
				root = null;
				outline = null;
				flareTrail = null;
				flare = null;
				flareRenderer = null;
				flareLight = null;
				if (material != null)
				{
					UnityEngine.Object.Destroy(material);
				}
				material = null;
			}
		}

		private static bool Finite(Vector3 value)
		{
			if (Finite(value.x) && Finite(value.y))
			{
				return Finite(value.z);
			}
			return false;
		}

		private static bool Finite(float value)
		{
			if (!float.IsNaN(value))
			{
				return !float.IsInfinity(value);
			}
			return false;
		}
	}
}
