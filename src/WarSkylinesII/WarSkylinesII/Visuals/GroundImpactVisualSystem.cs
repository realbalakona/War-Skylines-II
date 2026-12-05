using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;

namespace WarSkylinesII.Visuals
{
	[CompilerGenerated]
	public sealed class GroundImpactVisualSystem : SystemBase
	{
		private sealed class GroundFire
		{
			public GameObject Root;

			public GameObject Outer;

			public GameObject Inner;

			public float Life;

			public float MaxLife;

			public float NextSmoke;

			public Vector3 Position;

			public float Seed;

			public Light Light;
		}

		private sealed class ImpactFlash
		{
			public GameObject Root;

			public GameObject Outer;

			public GameObject Core;

			public ExplosionSpriteVisuals.Effect Explosion;

			public Light Light;

			public float Life;

			public float MaxLife;

			public float Size;

			public float BaseLightIntensity;

			public bool UsesSprite;
		}

		private EntityQuery _requests;

		private readonly List<SmokeCircleVisuals.Puff> _puffs = new List<SmokeCircleVisuals.Puff>();

		private readonly List<GroundFire> _fires = new List<GroundFire>();

		private readonly List<ImpactFlash> _impactFlashes = new List<ImpactFlash>();

		private const int MaxPuffs = 480;

		private const int MaxSpawnsPerFrame = 2;

		internal static int ActiveFireCount { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			ActiveFireCount = 0;
			_requests = GetEntityQuery(ComponentType.ReadOnly<WarImpactVisualRequest>());
			bool ready = SmokeCircleVisuals.Ready;
			bool ready2 = ExplosionSpriteVisuals.Ready;
			WarLog.Info("GROUND IMPACT VISUAL READY v0.1.1.35: terrain-snapped origin + animated explosion=" + (ready2 ? "ready" : "fallback") + " + smoke_circle=" + (ready ? "ready" : "fallback") + " impact cloud + temporary ground-burn layer enabled.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("GroundImpactRendering"))
			{
				CombatVfxBudget.Tick();
				ExplosionSpriteVisuals.PrewarmNext();
				ConsumeRequests();
				if (_fires.Count != 0 || _puffs.Count != 0 || _impactFlashes.Count != 0)
				{
					float num = UnityEngine.Time.deltaTime;
					if (num <= 0f)
					{
						num = 0.016f;
					}
					if (num > 0.1f)
					{
						num = 0.1f;
					}
					UpdateFires(num);
					UpdateImpactFlashes(num);
					UpdatePuffs(num);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			for (int i = 0; i < _puffs.Count; i++)
			{
				SmokeCircleVisuals.Destroy(_puffs[i]);
			}
			_puffs.Clear();
			for (int j = 0; j < _fires.Count; j++)
			{
				DestroyFire(_fires[j]);
			}
			_fires.Clear();
			for (int k = 0; k < _impactFlashes.Count; k++)
			{
				ImpactFlash impactFlash = _impactFlashes[k];
				if (impactFlash != null)
				{
					if (impactFlash.Explosion != null)
					{
						ExplosionSpriteVisuals.Destroy(impactFlash.Explosion);
					}
					else if (impactFlash.Root != null)
					{
						Object.Destroy(impactFlash.Root);
					}
				}
			}
			_impactFlashes.Clear();
			ActiveFireCount = 0;
			CombatVfxBudget.Reset();
			base.OnDestroy();
		}

		private void ConsumeRequests()
		{
			if (_requests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _requests.ToEntityArray(Allocator.Temp);
			// Fix58: a howitzer salvo lands several shells in one frame and each explosion builds sprites, layers and a
			// light; spawning them all at once stalled a frame for ~90 ms. The rest wait for the next frames.
			int spawned = 0;
			for (int i = 0; i < nativeArray.Length; i++)
			{
				if (spawned >= MaxSpawnsPerFrame)
				{
					break;
				}
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					spawned++;
					WarImpactVisualRequest componentData = EntityManager.GetComponentData<WarImpactVisualRequest>(entity);
					Vector3 position = new Vector3(componentData.Position.x, componentData.Position.y, componentData.Position.z);
					if (componentData.Kind == WarImpactVisualKind.HypersonicGround || componentData.Kind == WarImpactVisualKind.DroneGround)
					{
						DetailedImpactParticles.Scorch(position, 24f * componentData.Scale);
					}
					if (componentData.Kind == WarImpactVisualKind.DroneGround)
					{
						SpawnDroneImpact(position, componentData.Scale, componentData.VanillaFireRequested != 0);
					}
					else if (componentData.Kind == WarImpactVisualKind.AircraftGround)
					{
						SpawnAircraftImpact(position, componentData.Scale, componentData.VanillaFireRequested != 0);
					}
					else if (componentData.Kind == WarImpactVisualKind.HypersonicGround)
					{
						SpawnImpactFlash(position, 30f * componentData.Scale * WarRuntimeSettings.CombatEffectSizeMultiplier, 0.65f, 48f * componentData.Scale, 320f * componentData.Scale, "missileimpact_2.png");
					}
					else if (componentData.Kind == WarImpactVisualKind.Water)
					{
						SpawnWaterImpact(position, componentData.Scale);
					}
					else if (componentData.Kind == WarImpactVisualKind.Airburst)
					{
						SpawnAirburst(position, componentData.Scale);
					}
					else if (componentData.Kind == WarImpactVisualKind.MissileLaunch)
					{
						SpawnMissileLaunch(position, componentData.Scale);
					}
					else
					{
						SpawnMissileImpact(position, componentData.Scale, componentData.VanillaFireRequested != 0);
					}
					EntityManager.DestroyEntity(entity);
				}
			}
		}

		private void SpawnDroneImpact(Vector3 position, float scale, bool vanillaFire)
		{
			float num = Mathf.Clamp(scale, 0.15f, 4f) * WarRuntimeSettings.CombatEffectSizeMultiplier;
			SpawnImpactFlash(position, 14f * num, 0.6f, 30f * num, 190f * num, "droneimpact_1.png");
		}

		private void SpawnAircraftImpact(Vector3 position, float scale, bool vanillaFire)
		{
			DetailedImpactParticles.Scorch(position, 27f * scale);
			float num = Mathf.Clamp(scale, 0.15f, 4f) * WarRuntimeSettings.CombatEffectSizeMultiplier;
			SpawnImpactFlash(position, 27f * num, 0.8f, 44f * num, 310f * num, "missileimpact_2.png");
		}

		private void SpawnMissileImpact(Vector3 position, float scale, bool vanillaFire)
		{
			DetailedImpactParticles.Scorch(position, 26f * scale);
			float num = Mathf.Clamp(scale, 0.15f, 4f) * WarRuntimeSettings.CombatEffectSizeMultiplier;
			SpawnImpactFlash(position, 26f * num, 0.7f, 38f * num, 275f * num, "missileimpact_1.png");
		}

		private void SpawnWaterImpact(Vector3 position, float scale)
		{
			float num = Mathf.Clamp(scale, 0.15f, 4f) * WarRuntimeSettings.CombatEffectSizeMultiplier;
			SpawnImpactFlash(position, 24f * num, 0.8f, 12f * num, 160f * num, "waterimpact_1.png");
		}

		private void SpawnAirburst(Vector3 position, float scale)
		{
			float num = Mathf.Max(0.4f, scale) * WarRuntimeSettings.CombatEffectSizeMultiplier;
			SpawnImpactFlash(position, 10f * num, 0.3f, 13f, 120f, "airburst_1.png");
		}

		private void SpawnMissileLaunch(Vector3 position, float scale)
		{
			float num = Mathf.Max(0.45f, scale) * WarRuntimeSettings.CombatEffectSizeMultiplier;
			SpawnImpactFlash(position, 11f * num, 0.28f, 12f, 110f, "missilelaunch_1.png");
		}

		private void SpawnGroundFire(Vector3 position, float life, bool vanillaFire)
		{
			if (vanillaFire)
			{
				return;
			}
			for (int i = 0; i < _fires.Count; i++)
			{
				GroundFire groundFire = _fires[i];
				if (groundFire != null && !(groundFire.Root == null) && !((groundFire.Position - position).sqrMagnitude > 144f))
				{
					float b = AdjustedFireLife(life);
					groundFire.Life = Mathf.Max(groundFire.Life, b);
					groundFire.MaxLife = Mathf.Max(groundFire.MaxLife, b);
					return;
				}
			}
			int num;
			if (WarRuntimeSettings.CombatEffectsQuality <= 0)
			{
				num = 2;
			}
			else if (WarRuntimeSettings.CombatEffectsQuality == 1)
			{
				num = 4;
			}
			else
			{
				num = ((WarRuntimeSettings.CombatEffectsQuality == 2) ? 6 : 9);
			}
			if (_fires.Count < num)
			{
				life = AdjustedFireLife(life);
				GameObject gameObject = new GameObject("WSII Ground Fire Enhancement");
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.transform.position = position + Vector3.up * 0.12f;
				GameObject outer = CreateGlow(gameObject.transform, "Fire Outer", new Vector3(0f, 0.72f, 0f), 3.3f, new Color(1f, 0.2f, 0.02f, 0.78f));
				GameObject inner = CreateGlow(gameObject.transform, "Fire Inner", new Vector3(0f, 0.94f, 0f), 1.7f, new Color(1f, 0.72f, 0.1f, 0.94f));
				Light light = null;
				if (WarRuntimeSettings.CombatEffectsQuality >= 2)
				{
					light = CombatVfxBudget.AttachLight(gameObject);
					light.type = LightType.Point;
					light.color = new Color(1f, 0.3f, 0.06f, 1f);
					light.intensity = 5.5f * WarRuntimeSettings.CombatEffectLightMultiplier;
					light.range = 68f * (WarRuntimeSettings.UltraCombatEffects ? 1.3f : 1f);
					light.shadows = LightShadows.None;
				}
				List<GroundFire> list = _fires;
				GroundFire groundFire2 = new GroundFire();
				groundFire2.Root = gameObject;
				groundFire2.Outer = outer;
				groundFire2.Inner = inner;
				groundFire2.Life = life;
				groundFire2.MaxLife = life;
				groundFire2.NextSmoke = 0f;
				groundFire2.Position = position;
				groundFire2.Seed = Random.Range(0f, 10f);
				groundFire2.Light = light;
				list.Add(groundFire2);
				ActiveFireCount = _fires.Count;
			}
		}

		private static float AdjustedFireLife(float requested)
		{
			float num;
			if (WarRuntimeSettings.CombatEffectsQuality <= 0)
			{
				num = 0.4f;
			}
			else if (WarRuntimeSettings.CombatEffectsQuality == 1)
			{
				num = 0.6f;
			}
			else
			{
				num = ((WarRuntimeSettings.CombatEffectsQuality == 2) ? 1f : 1.25f);
			}
			return Mathf.Max(5f, requested * num);
		}

		private void SpawnImpactFlash(Vector3 position, float size, float life, float intensity, float range, string assetName)
		{
			int num;
			if (WarRuntimeSettings.CombatEffectsQuality <= 0)
			{
				num = 12;
			}
			else if (WarRuntimeSettings.CombatEffectsQuality == 1)
			{
				num = 24;
			}
			else
			{
				num = ((WarRuntimeSettings.CombatEffectsQuality == 2) ? 48 : 72);
			}
			if (_impactFlashes.Count >= num)
			{
				return;
			}
			Vector3 position2 = position + Vector3.up * Mathf.Max(1f, size * 0.07f);
			bool flag = true;
			GameObject gameObject = null;
			GameObject outer = null;
			GameObject core = null;
			ExplosionSpriteVisuals.Effect effect = null;
			if (flag)
			{
				effect = ExplosionSpriteVisuals.Create(position2, size * 1.28f, Mathf.Max(0.35f, life * 2.35f), new Color(1f, 1f, 1f, 1f), 1.18f, Random.Range(-12f, 12f), assetName);
				gameObject = effect?.Object;
				flag = effect != null && gameObject != null;
			}
			if (flag)
			{
				Light light = null;
				if (gameObject != null && WarRuntimeSettings.CombatEffectsQuality >= 1 && !assetName.ToLowerInvariant().Contains("water"))
				{
					light = CombatVfxBudget.AttachLight(gameObject);
					light.type = LightType.Point;
					light.color = ((assetName == "waterimpact_1.png") ? new Color(0.65f, 0.8f, 1f, 1f) : new Color(1f, 0.48f, 0.12f, 1f));
					light.intensity = intensity * WarRuntimeSettings.CombatEffectLightMultiplier;
					light.range = range * (WarRuntimeSettings.UltraCombatEffects ? 1.2f : 1f);
					light.shadows = LightShadows.None;
				}
				List<ImpactFlash> list = _impactFlashes;
				ImpactFlash impactFlash = new ImpactFlash();
				impactFlash.Root = gameObject;
				impactFlash.Outer = outer;
				impactFlash.Core = core;
				impactFlash.Explosion = effect;
				impactFlash.Light = light;
				impactFlash.Life = (flag ? Mathf.Max(life, life * 2.35f) : life);
				impactFlash.MaxLife = (flag ? Mathf.Max(life, life * 2.35f) : life);
				impactFlash.Size = size;
				impactFlash.BaseLightIntensity = ((light != null) ? light.intensity : 0f);
				impactFlash.UsesSprite = flag;
				list.Add(impactFlash);
			}
		}

		private static GameObject CreateFlashSphere(Transform parent, string name, float size, Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localScale = Vector3.one * size;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 != null)
			{
				Shader shader = Shader.Find("Sprites/Default");
				if (shader == null)
				{
					shader = Shader.Find("Unlit/Color");
				}
				if (shader != null)
				{
					component2.material = new Material(shader);
				}
				if (component2.material != null)
				{
					component2.material.color = color;
				}
			}
			return gameObject;
		}

		private void UpdateImpactFlashes(float dt)
		{
			for (int num = _impactFlashes.Count - 1; num >= 0; num--)
			{
				ImpactFlash impactFlash = _impactFlashes[num];
				if (impactFlash == null)
				{
					_impactFlashes.RemoveAt(num);
				}
				else if (impactFlash.UsesSprite)
				{
					bool num2 = impactFlash.Explosion != null && ExplosionSpriteVisuals.Update(impactFlash.Explosion, dt);
					impactFlash.Life -= dt;
					Mathf.Clamp01(impactFlash.Life / Mathf.Max(0.001f, impactFlash.MaxLife));
					if (!num2 || impactFlash.Life <= 0f)
					{
						if (impactFlash.Explosion != null)
						{
							ExplosionSpriteVisuals.Destroy(impactFlash.Explosion);
						}
						_impactFlashes.RemoveAt(num);
					}
				}
				else if (impactFlash.Root == null)
				{
					_impactFlashes.RemoveAt(num);
				}
				else
				{
					impactFlash.Life -= dt;
					if (impactFlash.Life <= 0f)
					{
						Object.Destroy(impactFlash.Root);
						_impactFlashes.RemoveAt(num);
					}
					else
					{
						float num3 = Mathf.Clamp01(impactFlash.Life / Mathf.Max(0.001f, impactFlash.MaxLife));
						float t = 1f - num3;
						if (impactFlash.Outer != null)
						{
							impactFlash.Outer.transform.localScale = Vector3.one * impactFlash.Size * Mathf.Lerp(0.34f, 1.75f, t);
						}
						if (impactFlash.Core != null)
						{
							impactFlash.Core.transform.localScale = Vector3.one * impactFlash.Size * 0.52f * Mathf.Lerp(0.52f, 1.08f, t);
						}
						Renderer renderer = ((impactFlash.Outer != null) ? impactFlash.Outer.GetComponent<Renderer>() : null);
						if (renderer != null && renderer.material != null)
						{
							renderer.material.color = new Color(1f, Mathf.Lerp(0.44f, 0.12f, t), 0.02f, 0.62f * num3 * num3);
						}
						Renderer renderer2 = ((impactFlash.Core != null) ? impactFlash.Core.GetComponent<Renderer>() : null);
						if (renderer2 != null && renderer2.material != null)
						{
							renderer2.material.color = new Color(1f, 0.91f, 0.58f, 0.98f * Mathf.Clamp01(num3 * 1.6f));
						}
						if (impactFlash.Light != null)
						{
							impactFlash.Light.intensity = impactFlash.BaseLightIntensity * num3 * num3;
						}
					}
				}
			}
		}

		private void UpdateFires(float dt)
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			for (int num = _fires.Count - 1; num >= 0; num--)
			{
				GroundFire groundFire = _fires[num];
				if (groundFire == null || groundFire.Root == null)
				{
					_fires.RemoveAt(num);
					ActiveFireCount = _fires.Count;
				}
				else
				{
					groundFire.Life -= dt;
					if (groundFire.Life <= 0f)
					{
						DestroyFire(groundFire);
						_fires.RemoveAt(num);
						ActiveFireCount = _fires.Count;
					}
					else
					{
						float t = Mathf.Clamp01(groundFire.Life / Mathf.Max(0.001f, groundFire.MaxLife));
						float num2 = 0.88f + 0.18f * Mathf.Sin(realtimeSinceStartup * 17f + groundFire.Seed);
						if (groundFire.Outer != null)
						{
							groundFire.Outer.transform.localScale = Vector3.one * (3.3f * num2 * Mathf.Lerp(0.55f, 1f, t));
						}
						if (groundFire.Inner != null)
						{
							groundFire.Inner.transform.localScale = Vector3.one * (1.7f * (1.05f + 0.12f * Mathf.Sin(realtimeSinceStartup * 23f + groundFire.Seed)) * Mathf.Lerp(0.55f, 1f, t));
						}
						if (groundFire.Light != null)
						{
							groundFire.Light.intensity = (4.2f + 2.2f * Mathf.Sin(realtimeSinceStartup * 19f + groundFire.Seed)) * Mathf.Lerp(0.35f, 1f, t) * WarRuntimeSettings.CombatEffectLightMultiplier;
						}
						groundFire.NextSmoke -= dt;
						if (groundFire.NextSmoke <= 0f)
						{
							if (WarRuntimeSettings.SmokeQuality <= 0)
							{
								groundFire.NextSmoke = Random.Range(0.48f, 0.72f);
							}
							else if (WarRuntimeSettings.SmokeQuality >= 2)
							{
								groundFire.NextSmoke = Random.Range(0.22f, 0.36f);
							}
							else
							{
								groundFire.NextSmoke = Random.Range(0.34f, 0.52f);
							}
							Vector3 position = groundFire.Position + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(2f, 4f), Random.Range(-1.5f, 1.5f));
							AddPuff(SmokeCircleVisuals.Create(position, Random.Range(4.5f, 7.5f), Random.Range(3.2f, 5f), new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(3f, 5.2f), Random.Range(-0.6f, 0.6f)), new Color(0.18f, 0.18f, 0.16f, 0.68f), 2.2f, Random.Range(-35f, 35f)));
						}
					}
				}
			}
		}

		private void UpdatePuffs(float dt)
		{
			for (int num = _puffs.Count - 1; num >= 0; num--)
			{
				if (!SmokeCircleVisuals.Update(_puffs[num], dt))
				{
					_puffs.RemoveAt(num);
				}
			}
		}

		private void AddPuff(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_puffs.Add(puff);
				int num = (WarRuntimeSettings.UltraCombatEffects ? 720 : 480);
				while (_puffs.Count > num)
				{
					SmokeCircleVisuals.Destroy(_puffs[0]);
					_puffs.RemoveAt(0);
				}
			}
		}

		private static GameObject CreateGlow(Transform parent, string name, Vector3 localPosition, float size, Color color)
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
			if (component2 != null)
			{
				Shader shader = Shader.Find("Sprites/Default");
				if (shader == null)
				{
					shader = Shader.Find("Unlit/Color");
				}
				if (shader != null)
				{
					component2.material = new Material(shader);
				}
				if (component2.material != null)
				{
					component2.material.color = color;
				}
			}
			return gameObject;
		}

		private static void DestroyFire(GroundFire fire)
		{
			if (fire != null && fire.Root != null)
			{
				Object.Destroy(fire.Root);
			}
		}

		private static string Format(Vector3 p)
		{
			return "(" + p.x.ToString("0.0") + "," + p.y.ToString("0.0") + "," + p.z.ToString("0.0") + ")";
		}

		[Preserve]
		public GroundImpactVisualSystem()
		{
		}
	}
}
