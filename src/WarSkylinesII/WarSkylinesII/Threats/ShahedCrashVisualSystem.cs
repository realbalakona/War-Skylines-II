using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class ShahedCrashVisualSystem : SystemBase
	{
		private sealed class CrashFx
		{
			public GameObject Root;

			public GameObject FlameOuter;

			public GameObject FlameInner;

			public float LastSmokeAt;

			public byte LastImpacted;
		}

		private EntityQuery _crashes;

		private readonly Dictionary<Entity, CrashFx> _fxByThreat = new Dictionary<Entity, CrashFx>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private const int MaxTrailPuffs = 650;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_crashes = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ShahedCrashState>());
			bool ready = SmokeCircleVisuals.Ready;
			WarLog.Info("SHAHED CRASH VISUAL READY v0.0.7.1: attached burn core + high-contrast smoke_circle trail=" + (ready ? "enabled" : "geometry fallback") + ".");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			_seen.Clear();
			if (!_crashes.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _crashes.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seen.Add(entity);
					WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
					ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
					ShahedCrashState componentData3 = EntityManager.GetComponentData<ShahedCrashState>(entity);
					Vector3 vector = new Vector3(componentData2.Value.x, componentData2.Value.y, componentData2.Value.z);
					if (!_fxByThreat.TryGetValue(entity, out var value) || value == null || value.Root == null)
					{
						value = CreateCrashFx(componentData.RuntimeId, vector);
						_fxByThreat[entity] = value;
						WarLog.Info("SHAHED BURN FX LIVE: threat #" + componentData.RuntimeId + " attached flame + smoke_circle trail created.");
					}
					value.Root.transform.position = vector;
					float num = 1f + 0.18f * Mathf.Sin(realtimeSinceStartup * 18f + (float)componentData.RuntimeId);
					float num2 = ((componentData3.Impacted != 0 && componentData3.SecondsSinceImpact < 0.18f) ? 2.2f : 1f);
					if (value.FlameOuter != null)
					{
						value.FlameOuter.transform.localScale = Vector3.one * 1.8f * num * num2;
					}
					if (value.FlameInner != null)
					{
						value.FlameInner.transform.localScale = Vector3.one * 0.85f * num * num2;
					}
					if (componentData3.Impacted == 0 && realtimeSinceStartup - value.LastSmokeAt >= 0.05f)
					{
						value.LastSmokeAt = realtimeSinceStartup;
						SpawnTrailSmoke(vector, componentData3.SecondsSinceHit);
					}
					if (value.LastImpacted == 0 && componentData3.Impacted != 0)
					{
						value.LastImpacted = 1;
						for (int j = 0; j < 4; j++)
						{
							AddSmoke(SmokeCircleVisuals.Create(vector + new Vector3(Random.Range(-2f, 2f), Random.Range(0f, 3f), Random.Range(-2f, 2f)), Random.Range(5f, 9f), Random.Range(2.2f, 3.6f), new Vector3(Random.Range(-1f, 1f), Random.Range(3f, 6f), Random.Range(-1f, 1f)), new Color(0.34f, 0.34f, 0.31f, 0.68f), 2f, Random.Range(-35f, 35f)));
						}
					}
				}
			}
			CleanupCrashFx();
			UpdateSmoke();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (CrashFx value in _fxByThreat.Values)
			{
				DestroyCrashFx(value);
			}
			_fxByThreat.Clear();
			for (int i = 0; i < _smoke.Count; i++)
			{
				SmokeCircleVisuals.Destroy(_smoke[i]);
			}
			_smoke.Clear();
			base.OnDestroy();
		}

		private static CrashFx CreateCrashFx(int runtimeId, Vector3 position)
		{
			GameObject gameObject = new GameObject("WSII Shahed Burn FX #" + runtimeId);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.position = position;
			GameObject flameOuter = CreateSphere(gameObject.transform, "Flame Outer", Vector3.zero, 1.8f, new Color(1f, 0.25f, 0.03f, 0.92f));
			GameObject flameInner = CreateSphere(gameObject.transform, "Flame Inner", new Vector3(0f, 0.15f, 0f), 0.85f, new Color(1f, 0.83f, 0.18f, 1f));
			CrashFx crashFx = new CrashFx();
			crashFx.Root = gameObject;
			crashFx.FlameOuter = flameOuter;
			crashFx.FlameInner = flameInner;
			crashFx.LastSmokeAt = 0f;
			crashFx.LastImpacted = 0;
			return crashFx;
		}

		private void SpawnTrailSmoke(Vector3 position, float secondsSinceHit)
		{
			float t = Mathf.Clamp01(secondsSinceHit / 2.2f);
			float size = Random.Range(4.6f, 7.4f) * Mathf.Lerp(0.95f, 1.35f, t);
			Vector3 vector = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.5f, 1f), Random.Range(-1.2f, 1.2f));
			AddSmoke(SmokeCircleVisuals.Create(velocity: new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(1.8f, 3.3f), Random.Range(-0.45f, 0.45f)), position: position + vector, size: size, life: Random.Range(3.4f, 5.2f), tint: new Color(0.055f, 0.06f, 0.055f, 0.9f), endScaleMultiplier: Random.Range(1.9f, 2.55f), spin: Random.Range(-28f, 28f)));
		}

		private void AddSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 650)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
		}

		private static GameObject CreateSphere(Transform parent, string name, Vector3 localPosition, float size, Color color)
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

		private void UpdateSmoke()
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
			for (int num2 = _smoke.Count - 1; num2 >= 0; num2--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num2], num))
				{
					_smoke.RemoveAt(num2);
				}
			}
		}

		private void CleanupCrashFx()
		{
			if (_fxByThreat.Count == 0)
			{
				return;
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, CrashFx> item in _fxByThreat)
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
				if (_fxByThreat.TryGetValue(list[i], out var value))
				{
					DestroyCrashFx(value);
				}
				_fxByThreat.Remove(list[i]);
			}
		}

		private static void DestroyCrashFx(CrashFx fx)
		{
			if (fx != null && !(fx.Root == null))
			{
				Object.Destroy(fx.Root);
			}
		}

		[Preserve]
		public ShahedCrashVisualSystem()
		{
		}
	}
}
