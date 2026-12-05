using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class GunImpactFlashVisualSystem : SystemBase
	{
		private sealed class TimedFlash
		{
			public GameObject Root;

			public float Life;
		}

		private EntityQuery _requests;

		private readonly List<TimedFlash> _active = new List<TimedFlash>();

		private Material _material;

		private Texture2D _texture;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_requests = GetEntityQuery(ComponentType.ReadOnly<WarGunImpactFlashRequest>());
			BuildSpriteMaterial();
			WarLog.Info("GUN IMPACT FLASH READY v0.1.1.1: small crossed sprite flashes enabled for Gepard/Pantsir/C-RAM contacts.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float num = World.Time.DeltaTime;
			if (num <= 0f)
			{
				num = 0.016f;
			}
			if (num > 0.1f)
			{
				num = 0.1f;
			}
			for (int num2 = _active.Count - 1; num2 >= 0; num2--)
			{
				TimedFlash timedFlash = _active[num2];
				if (timedFlash == null || timedFlash.Root == null)
				{
					_active.RemoveAt(num2);
				}
				else
				{
					timedFlash.Life -= num;
					float num3 = Mathf.Clamp01(timedFlash.Life / 0.085f);
					timedFlash.Root.transform.localScale *= 0.82f + 0.18f * num3;
					if (timedFlash.Life <= 0f)
					{
						Object.Destroy(timedFlash.Root);
						_active.RemoveAt(num2);
					}
				}
			}
			if (_requests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _requests.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					WarGunImpactFlashRequest componentData = EntityManager.GetComponentData<WarGunImpactFlashRequest>(entity);
					SpawnFlash(componentData);
					EntityManager.DestroyEntity(entity);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			for (int i = 0; i < _active.Count; i++)
			{
				if (_active[i] != null && _active[i].Root != null)
				{
					Object.Destroy(_active[i].Root);
				}
			}
			_active.Clear();
			if (_material != null)
			{
				Object.Destroy(_material);
			}
			if (_texture != null)
			{
				Object.Destroy(_texture);
			}
			base.OnDestroy();
		}

		private void BuildSpriteMaterial()
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (shader == null)
			{
				shader = Shader.Find("Unlit/Transparent");
			}
			if (shader == null)
			{
				shader = Shader.Find("Unlit/Color");
			}
			try
			{
				using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("WarSkylinesII.Assets.VFX.flaming_debris_streak_01.png");
				if (stream != null)
				{
					byte[] array = new byte[stream.Length];
					int i;
					int num;
					for (i = 0; i < array.Length; i += num)
					{
						num = stream.Read(array, i, array.Length - i);
						if (num <= 0)
						{
							break;
						}
					}
					if (i == array.Length)
					{
						Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear: false)
						{
							name = "WSII Small Gun Impact Flash Sprite",
							hideFlags = HideFlags.HideAndDontSave,
							wrapMode = TextureWrapMode.Clamp,
							filterMode = FilterMode.Bilinear
						};
						if (texture2D.LoadImage(array, markNonReadable: true))
						{
							_texture = texture2D;
						}
						else
						{
							Object.Destroy(texture2D);
						}
					}
				}
			}
			catch
			{
			}
			if (_texture == null)
			{
				_texture = new Texture2D(24, 24, TextureFormat.RGBA32, mipChain: false);
				_texture.name = "WSII Small Impact Flash Fallback";
				_texture.wrapMode = TextureWrapMode.Clamp;
				_texture.filterMode = FilterMode.Bilinear;
				for (int j = 0; j < 24; j++)
				{
					for (int k = 0; k < 24; k++)
					{
						float num2 = ((float)k + 0.5f - 12f) / 12f;
						float num3 = ((float)j + 0.5f - 12f) / 12f;
						float num4 = Mathf.Sqrt(num2 * num2 + num3 * num3);
						float num5 = Mathf.Clamp01(1f - num4);
						num5 *= num5;
						_texture.SetPixel(k, j, new Color(1f, 0.64f + 0.3f * num5, 0.18f, num5));
					}
				}
				_texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
			}
			if (shader != null)
			{
				_material = new Material(shader);
				_material.name = "WSII Small Impact Flash Material";
				_material.hideFlags = HideFlags.HideAndDontSave;
				_material.mainTexture = _texture;
				_material.color = Color.white;
			}
		}

		private void SpawnFlash(WarGunImpactFlashRequest request)
		{
			Vector3 position = new Vector3(request.Position.x, request.Position.y, request.Position.z);
			GameObject gameObject = new GameObject("WSII Gun Impact Flash");
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.position = position;
			float num = 1.15f * Mathf.Max(0.45f, request.Scale) * (WarRuntimeSettings.UltraCombatEffects ? 1.25f : 1f);
			gameObject.transform.localScale = Vector3.one * num;
			CreateQuad(gameObject.transform, Quaternion.identity);
			CreateQuad(gameObject.transform, Quaternion.Euler(0f, 90f, 0f));
			Light light = CombatVfxBudget.AttachLight(gameObject);
			light.type = LightType.Point;
			light.color = new Color(1f, 0.5f, 0.08f, 1f);
			light.intensity = 2f * Mathf.Max(0.5f, request.Scale) * WarRuntimeSettings.CombatEffectLightMultiplier;
			light.range = 12f * Mathf.Max(0.5f, request.Scale) * (WarRuntimeSettings.UltraCombatEffects ? 1.3f : 1f);
			light.shadows = LightShadows.None;
			List<TimedFlash> list = _active;
			TimedFlash timedFlash = new TimedFlash();
			timedFlash.Root = gameObject;
			timedFlash.Life = (WarRuntimeSettings.UltraCombatEffects ? 0.11f : 0.085f);
			list.Add(timedFlash);
		}

		private void CreateQuad(Transform parent, Quaternion rotation)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.name = "Flash Sprite";
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localRotation = rotation;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 != null && _material != null)
			{
				component2.sharedMaterial = _material;
			}
		}

		[Preserve]
		public GunImpactFlashVisualSystem()
		{
		}
	}
}
