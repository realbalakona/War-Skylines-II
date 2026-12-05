using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.GroundIntegration;
using WarSkylinesII.Targeting;

namespace WarSkylinesII.Visuals
{
	[CompilerGenerated]
	public sealed class DestroyedDefenseVisualSystem : SystemBase
	{
		private sealed class DestroyedFx
		{
			public GameObject Root;

			public GameObject FlameOuter;

			public GameObject FlameInner;

			public float LastSmokeAt;

			public int Seed;
		}

		private EntityQuery _destroyed;

		private readonly Dictionary<Entity, DestroyedFx> _fx = new Dictionary<Entity, DestroyedFx>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private static Material s_charMaterial;

		private static Material s_flameOuterMaterial;

		private static Material s_flameInnerMaterial;

		private const int MaxSmokePuffs = 420;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_destroyed = GetEntityQuery(ComponentType.ReadOnly<WarDefenseIdentity>(), ComponentType.ReadOnly<DefensePosition>(), ComponentType.ReadOnly<WarStrategicDamage>());
			WarLog.Info("DESTROYED DEFENSE VISUAL READY v0.1.1.4: destroyed AA/radar are blackened and remain burning until repaired/removed.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			_seen.Clear();
			if (!_destroyed.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _destroyed.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity) && EntityManager.GetComponentData<WarStrategicDamage>(entity).State == StrategicDamageState.Destroyed)
					{
						WarDefenseIdentity componentData = EntityManager.GetComponentData<WarDefenseIdentity>(entity);
						DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
						Vector3 position = new Vector3(componentData2.Value.x, componentData2.Value.y, componentData2.Value.z);
						_seen.Add(entity);
						if (!_fx.TryGetValue(entity, out var value) || value == null || value.Root == null)
						{
							value = CreateDestroyedFx(componentData.ProfileId.ToString(), entity.Index, position);
							_fx[entity] = value;
							WarLog.Info("DESTROYED DEFENSE BURN FX LIVE: entity=" + entity.Index + ":" + entity.Version + " profile='" + componentData.ProfileId.ToString() + "'.");
						}
						value.Root.transform.position = position;
						float num = 1f + 0.14f * Mathf.Sin(realtimeSinceStartup * 12.5f + (float)value.Seed * 0.17f);
						if (value.FlameOuter != null)
						{
							value.FlameOuter.transform.localScale = Vector3.one * (1.9f * num);
						}
						if (value.FlameInner != null)
						{
							value.FlameInner.transform.localScale = Vector3.one * (0.95f * num);
						}
						if (realtimeSinceStartup - value.LastSmokeAt >= 0.17f)
						{
							value.LastSmokeAt = realtimeSinceStartup;
							SpawnPersistentSmoke(position, value.Seed);
						}
					}
				}
			}
			CleanupFx();
			UpdateSmoke();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (DestroyedFx value in _fx.Values)
			{
				DestroyFx(value);
			}
			_fx.Clear();
			for (int i = 0; i < _smoke.Count; i++)
			{
				SmokeCircleVisuals.Destroy(_smoke[i]);
			}
			_smoke.Clear();
			base.OnDestroy();
		}

		private static DestroyedFx CreateDestroyedFx(string profileId, int seed, Vector3 position)
		{
			EnsureMaterials();
			GameObject gameObject = new GameObject("WSII Destroyed Defense FX " + seed);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.position = position;
			GetCharGeometry(profileId, out var bodyScale, out var bodyOffset, out var upperScale, out var upperOffset);
			GroundDestroyedOverlayRepair.NoOverlay(gameObject.transform, "Charred Body", PrimitiveType.Cube, bodyOffset, bodyScale);
			GroundDestroyedOverlayRepair.NoOverlay(gameObject.transform, "Charred Upper", PrimitiveType.Sphere, upperOffset, upperScale);
			GameObject flameOuter = CreateFlame(gameObject.transform, "Persistent Flame Outer", new Vector3(0f, Mathf.Max(2.1f, upperOffset.y + 0.4f), 0f), 1.9f, s_flameOuterMaterial);
			GameObject flameInner = CreateFlame(gameObject.transform, "Persistent Flame Inner", new Vector3(0f, Mathf.Max(2.25f, upperOffset.y + 0.55f), 0f), 0.95f, s_flameInnerMaterial);
			DestroyedFx destroyedFx = new DestroyedFx();
			destroyedFx.Root = gameObject;
			destroyedFx.FlameOuter = flameOuter;
			destroyedFx.FlameInner = flameInner;
			destroyedFx.LastSmokeAt = 0f;
			destroyedFx.Seed = seed;
			return destroyedFx;
		}

		private static void GetCharGeometry(string profileId, out Vector3 bodyScale, out Vector3 bodyOffset, out Vector3 upperScale, out Vector3 upperOffset)
		{
			string text = (profileId ?? string.Empty).ToLowerInvariant();
			bodyOffset = new Vector3(0f, 1.05f, 0f);
			upperOffset = new Vector3(0f, 2.25f, 0f);
			bodyScale = new Vector3(4.2f, 1.7f, 7f);
			upperScale = new Vector3(3f, 1.7f, 3f);
			if (text.Contains("patriot") || text.Contains("thaad") || text.Contains("msam"))
			{
				bodyScale = new Vector3(5.1f, 1.9f, 10.2f);
				upperScale = new Vector3(4f, 2f, 5.4f);
				upperOffset = new Vector3(0f, 2.55f, 0.8f);
			}
			else if (text.Contains("radar"))
			{
				bodyScale = new Vector3(5.2f, 1.8f, 5.2f);
				upperScale = new Vector3(3.7f, 8.5f, 3.7f);
				upperOffset = new Vector3(0f, 6f, 0f);
			}
			else if (text.Contains("cram"))
			{
				bodyScale = new Vector3(3.8f, 1.8f, 3.8f);
				upperScale = new Vector3(2.8f, 2.8f, 2.8f);
				upperOffset = new Vector3(0f, 2.7f, 0f);
			}
		}

		private static GameObject CreateCharPrimitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale)
		{
			GameObject gameObject = GameObject.CreatePrimitive(type);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = localPosition;
			gameObject.transform.localScale = localScale;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 != null && s_charMaterial != null)
			{
				component2.sharedMaterial = s_charMaterial;
				component2.receiveShadows = false;
			}
			return gameObject;
		}

		private static GameObject CreateFlame(Transform parent, string name, Vector3 localPosition, float size, Material material)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = localPosition;
			gameObject.transform.localScale = Vector3.one * size;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 != null && material != null)
			{
				component2.sharedMaterial = material;
			}
			return gameObject;
		}

		private static void EnsureMaterials()
		{
			if (!(s_charMaterial != null))
			{
				Shader shader = Shader.Find("Sprites/Default");
				if (shader == null)
				{
					shader = Shader.Find("Unlit/Color");
				}
				if (shader == null)
				{
					shader = Shader.Find("Standard");
				}
				if (!(shader == null))
				{
					s_charMaterial = new Material(shader);
					s_charMaterial.name = "WSII Charred Defense Black";
					s_charMaterial.hideFlags = HideFlags.HideAndDontSave;
					s_charMaterial.color = new Color(0.006f, 0.006f, 0.005f, 0.78f);
					s_charMaterial.renderQueue = 3090;
					s_flameOuterMaterial = new Material(shader);
					s_flameOuterMaterial.name = "WSII Destroyed Defense Flame Outer";
					s_flameOuterMaterial.hideFlags = HideFlags.HideAndDontSave;
					s_flameOuterMaterial.color = new Color(3.8f, 0.25f, 0.025f, 0.92f);
					s_flameOuterMaterial.renderQueue = 3110;
					s_flameInnerMaterial = new Material(shader);
					s_flameInnerMaterial.name = "WSII Destroyed Defense Flame Inner";
					s_flameInnerMaterial.hideFlags = HideFlags.HideAndDontSave;
					s_flameInnerMaterial.color = new Color(5.2f, 1.45f, 0.16f, 1f);
					s_flameInnerMaterial.renderQueue = 3111;
				}
			}
		}

		private void SpawnPersistentSmoke(Vector3 position, int seed)
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			float num = Mathf.Sin(realtimeSinceStartup * 1.73f + (float)seed * 0.31f);
			float num2 = Mathf.Cos(realtimeSinceStartup * 1.29f + (float)seed * 0.47f);
			Vector3 vector = new Vector3(num * 1.5f, 2.2f + Mathf.Abs(num2) * 1.5f, num2 * 1.5f);
			AddSmoke(SmokeCircleVisuals.Create(velocity: new Vector3(num * 0.55f, 3.2f + Mathf.Abs(num) * 1.8f, num2 * 0.55f), position: position + vector, size: 7f + Mathf.Abs(num) * 3f, life: 5f + Mathf.Abs(num2) * 2.5f, tint: new Color(0.025f, 0.026f, 0.022f, 0.92f), endScaleMultiplier: 2.25f, spin: num * 28f));
		}

		private void AddSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 420)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
		}

		private void UpdateSmoke()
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
			for (int num2 = _smoke.Count - 1; num2 >= 0; num2--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num2], num))
				{
					_smoke.RemoveAt(num2);
				}
			}
		}

		private void CleanupFx()
		{
			if (_fx.Count == 0)
			{
				return;
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, DestroyedFx> item in _fx)
			{
				if (!_seen.Contains(item.Key) || !EntityManager.Exists(item.Key))
				{
					if (list == null)
					{
						list = new List<Entity>();
					}
					list.Add(item.Key);
				}
			}
			if (list == null)
			{
				return;
			}
			for (int i = 0; i < list.Count; i++)
			{
				if (_fx.TryGetValue(list[i], out var value))
				{
					DestroyFx(value);
				}
				_fx.Remove(list[i]);
			}
		}

		private static void DestroyFx(DestroyedFx fx)
		{
			if (fx != null && !(fx.Root == null))
			{
				Object.Destroy(fx.Root);
				fx.Root = null;
			}
		}

		[Preserve]
		public DestroyedDefenseVisualSystem()
		{
		}
	}
}
