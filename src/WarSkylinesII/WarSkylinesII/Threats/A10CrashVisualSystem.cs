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
	public sealed class A10CrashVisualSystem : SystemBase
	{
		private sealed class Fx
		{
			public GameObject Root;

			public GameObject FlameOuter;

			public GameObject FlameInner;

			public float NextSmoke;
		}

		private EntityQuery _aircraft;

		private readonly Dictionary<Entity, Fx> _fx = new Dictionary<Entity, Fx>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private const int MaxPuffs = 900;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_aircraft = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<A10Threat>(), ComponentType.ReadOnly<ThreatPosition>());
			WarLog.Info("A10 DAMAGE/CRASH VISUAL READY v0.0.11: non-lethal gun damage emits light smoke; terminal aircraft gets flame + dense smoke_circle trail.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			_seen.Clear();
			if (!_aircraft.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _aircraft.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
					if (!(componentData.Durability >= 4f) || componentData.State != ThreatFlightState.Ingress)
					{
						_seen.Add(entity);
						ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
						Vector3 vector = new Vector3(componentData2.Value.x, componentData2.Value.y, componentData2.Value.z);
						if (!_fx.TryGetValue(entity, out var value) || value == null || value.Root == null)
						{
							value = CreateFx(componentData.RuntimeId, vector);
							_fx[entity] = value;
							WarLog.Info("A10 DAMAGE FX LIVE: threat #" + componentData.RuntimeId + " durability=" + componentData.Durability.ToString("0.0") + ".");
						}
						value.Root.transform.position = vector;
						bool flag = componentData.State != ThreatFlightState.Ingress || EntityManager.HasComponent<A10CrashState>(entity);
						if (value.FlameOuter != null)
						{
							value.FlameOuter.SetActive(flag);
						}
						if (value.FlameInner != null)
						{
							value.FlameInner.SetActive(flag);
						}
						if (flag)
						{
							float num = 0.9f + 0.16f * Mathf.Sin(realtimeSinceStartup * 16f + (float)componentData.RuntimeId);
							value.FlameOuter.transform.localScale = Vector3.one * 3.6f * num;
							value.FlameInner.transform.localScale = Vector3.one * 1.75f * num;
						}
						value.NextSmoke -= UnityEngine.Time.deltaTime;
						float nextSmoke = (flag ? 0.045f : 0.12f);
						if (value.NextSmoke <= 0f)
						{
							value.NextSmoke = nextSmoke;
							Color tint = (flag ? new Color(0.045f, 0.045f, 0.042f, 0.91f) : new Color(0.18f, 0.18f, 0.17f, 0.62f));
							float size = (flag ? Random.Range(7.5f, 12f) : Random.Range(4f, 6.5f));
							AddSmoke(SmokeCircleVisuals.Create(vector + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-0.5f, 1.5f), Random.Range(-1.5f, 1.5f)), size, flag ? Random.Range(4.5f, 6.8f) : Random.Range(3f, 4.6f), new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(2f, 4.2f), Random.Range(-0.6f, 0.6f)), tint, flag ? 2.45f : 1.8f, Random.Range(-30f, 30f)));
						}
					}
				}
			}
			Cleanup();
			UpdateSmoke();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (Fx value in _fx.Values)
			{
				if (value != null && value.Root != null)
				{
					Object.Destroy(value.Root);
				}
			}
			_fx.Clear();
			for (int i = 0; i < _smoke.Count; i++)
			{
				SmokeCircleVisuals.Destroy(_smoke[i]);
			}
			_smoke.Clear();
			base.OnDestroy();
		}

		private static Fx CreateFx(int id, Vector3 position)
		{
			GameObject gameObject = new GameObject("WSII A-10 Damage FX #" + id);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.position = position;
			GameObject gameObject2 = CreateSphere(gameObject.transform, 3.6f, new Color(1f, 0.2f, 0.02f, 0.9f));
			GameObject gameObject3 = CreateSphere(gameObject.transform, 1.75f, new Color(1f, 0.76f, 0.1f, 1f));
			gameObject2.SetActive(value: false);
			gameObject3.SetActive(value: false);
			Fx fx = new Fx();
			fx.Root = gameObject;
			fx.FlameOuter = gameObject2;
			fx.FlameInner = gameObject3;
			fx.NextSmoke = 0f;
			return fx;
		}

		private static GameObject CreateSphere(Transform parent, float size, Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localScale = Vector3.one * size;
			Component component = gameObject.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
			}
			Renderer component2 = gameObject.GetComponent<Renderer>();
			if (component2 != null)
			{
				Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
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

		private void AddSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 900)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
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

		private void Cleanup()
		{
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, Fx> item in _fx)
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
				if (_fx.TryGetValue(list[i], out var value) && value != null && value.Root != null)
				{
					Object.Destroy(value.Root);
				}
				_fx.Remove(list[i]);
			}
		}

		[Preserve]
		public A10CrashVisualSystem()
		{
		}
	}
}
