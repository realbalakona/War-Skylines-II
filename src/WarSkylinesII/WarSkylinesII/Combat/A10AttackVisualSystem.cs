using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class A10AttackVisualSystem : SystemBase
	{
		private sealed class RocketVisual
		{
			public GameObject Root;

			public float NextSmoke;
		}

		private sealed class TimedFx
		{
			public GameObject Root;

			public float Life;
		}

		private EntityQuery _rockets;

		private EntityQuery _gunRequests;

		private readonly Dictionary<Entity, RocketVisual> _rocketVisuals = new Dictionary<Entity, RocketVisual>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private readonly List<TimedFx> _timed = new List<TimedFx>();

		private const int MaxSmoke = 520;

		private Material _rocketBody;

		private Material _tracer;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_rockets = GetEntityQuery(ComponentType.ReadOnly<WarA10Rocket>());
			_gunRequests = GetEntityQuery(ComponentType.ReadOnly<WarA10GunBurstVisualRequest>());
			_rocketBody = MakeMaterial(new Color(0.88f, 0.89f, 0.87f, 1f));
			_tracer = MakeMaterial(new Color(1f, 0.76f, 0.18f, 1f));
			WarAudioService.Initialize();
			WarLog.Info("A10 ATTACK VISUAL READY v0.1.1.40: generated grey-white rockets, smoke_circle exhaust, GAU-8 tracer streams and lit muzzle flashes enabled.");
		}

		[Preserve]
		protected override void OnUpdate()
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
			ConsumeGunRequests();
			SyncRockets(num);
			UpdateSmoke(num);
			UpdateTimed(num);
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (RocketVisual value in _rocketVisuals.Values)
			{
				if (value != null && value.Root != null)
				{
					Object.Destroy(value.Root);
				}
			}
			_rocketVisuals.Clear();
			for (int i = 0; i < _smoke.Count; i++)
			{
				SmokeCircleVisuals.Destroy(_smoke[i]);
			}
			_smoke.Clear();
			for (int j = 0; j < _timed.Count; j++)
			{
				if (_timed[j] != null && _timed[j].Root != null)
				{
					Object.Destroy(_timed[j].Root);
				}
			}
			_timed.Clear();
			if (_rocketBody != null)
			{
				Object.Destroy(_rocketBody);
			}
			if (_tracer != null)
			{
				Object.Destroy(_tracer);
			}
			base.OnDestroy();
		}

		private void ConsumeGunRequests()
		{
			if (_gunRequests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _gunRequests.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarA10GunBurstVisualRequest componentData = EntityManager.GetComponentData<WarA10GunBurstVisualRequest>(entity);
				Vector3 vector = V(componentData.Origin);
				Vector3 vector2 = V(componentData.TargetPoint);
				WarAudioService.Play3D(WarAudioCue.JetCannon, vector, 0.96f, 80f, 10500f);
				Vector3 vector3 = vector2 - vector;
				float magnitude = vector3.magnitude;
				if (magnitude > 1f)
				{
					Vector3 vector4 = vector3 / magnitude;
					for (int j = 0; j < 11; j++)
					{
						float num = (float)(j - 5) * 0.22f;
						Vector3 vector5 = Vector3.Cross(vector4, Vector3.up).normalized * num;
						GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
						gameObject.name = "WSII A-10 GAU-8 Tracer";
						gameObject.hideFlags = HideFlags.HideAndDontSave;
						gameObject.transform.position = vector + vector4 * Mathf.Min(magnitude * 0.48f + (float)j * 7f, magnitude - 10f) + vector5;
						gameObject.transform.rotation = Quaternion.LookRotation(vector4, Vector3.up);
						gameObject.transform.localScale = new Vector3(0.18f, 0.18f, Mathf.Min(46f, magnitude * 0.08f));
						Component component = gameObject.GetComponent("Collider");
						if (component != null)
						{
							Object.Destroy(component);
						}
						Renderer component2 = gameObject.GetComponent<Renderer>();
						if (component2 != null)
						{
							component2.sharedMaterial = _tracer;
						}
						List<TimedFx> list = _timed;
						TimedFx timedFx = new TimedFx();
						timedFx.Root = gameObject;
						timedFx.Life = 0.16f + (float)j * 0.004f;
						list.Add(timedFx);
					}
					GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
					gameObject2.name = "WSII A-10 GAU-8 Muzzle Flash";
					gameObject2.hideFlags = HideFlags.HideAndDontSave;
					gameObject2.transform.position = vector + vector4 * 8f;
					gameObject2.transform.localScale = Vector3.one * 5.5f;
					Component component3 = gameObject2.GetComponent("Collider");
					if (component3 != null)
					{
						Object.Destroy(component3);
					}
					Renderer component4 = gameObject2.GetComponent<Renderer>();
					if (component4 != null)
					{
						component4.sharedMaterial = _tracer;
					}
					Light light = CombatVfxBudget.AttachLight(gameObject2);
					light.type = LightType.Point;
					light.color = new Color(1f, 0.55f, 0.12f, 1f);
					light.intensity = 10f;
					light.range = 115f;
					light.shadows = LightShadows.None;
					List<TimedFx> list2 = _timed;
					TimedFx timedFx2 = new TimedFx();
					timedFx2.Root = gameObject2;
					timedFx2.Life = 0.13f;
					list2.Add(timedFx2);
					for (int k = 0; k < 6; k++)
					{
						Vector3 position = vector2 + new Vector3(UnityEngine.Random.Range(-9f, 9f), UnityEngine.Random.Range(0.6f, 3.2f), UnityEngine.Random.Range(-9f, 9f));
						AddSmoke(SmokeCircleVisuals.Create(position, UnityEngine.Random.Range(3.5f, 6.5f), UnityEngine.Random.Range(1.2f, 2f), new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(2f, 4f), UnityEngine.Random.Range(-1f, 1f)), new Color(0.55f, 0.52f, 0.45f, 0.62f), 1.8f, UnityEngine.Random.Range(-45f, 45f)));
					}
				}
				EntityManager.DestroyEntity(entity);
			}
		}

		private void SyncRockets(float dt)
		{
			_seen.Clear();
			if (!_rockets.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _rockets.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity))
					{
						_seen.Add(entity);
						WarA10Rocket componentData = EntityManager.GetComponentData<WarA10Rocket>(entity);
						if (!_rocketVisuals.TryGetValue(entity, out var value) || value == null || value.Root == null)
						{
							RocketVisual rocketVisual = new RocketVisual();
							rocketVisual.Root = CreateRocket(componentData.RuntimeId);
							rocketVisual.NextSmoke = 0f;
							value = rocketVisual;
							_rocketVisuals[entity] = value;
							Vector3 position = V(componentData.Position);
							WarAudioService.Play3D(WarAudioCue.JetMissileLaunch, position, 0.88f, 75f, 10000f);
							Entity entity2 = EntityManager.CreateEntity();
							EntityManager.AddComponent<WarImpactVisualRequest>(entity2);
							EntityManager.SetComponentData(entity2, new WarImpactVisualRequest
							{
								Position = componentData.Position,
								Scale = 0.68f,
								Kind = WarImpactVisualKind.MissileLaunch,
								VanillaFireRequested = 0
							});
							WarLog.Info("A10 ROCKET VISUAL LIVE: rocket #" + componentData.RuntimeId + " supplied launch effect/audio + generated body/smoke trail created.");
						}
						Vector3 vector = V(componentData.Position);
						Vector3 vector2 = V(componentData.Velocity);
						value.Root.transform.position = vector;
						if (vector2.sqrMagnitude > 0.01f)
						{
							value.Root.transform.rotation = Quaternion.LookRotation(vector2.normalized, Vector3.up);
						}
						value.NextSmoke -= dt;
						if (value.NextSmoke <= 0f)
						{
							value.NextSmoke = 0.045f;
							Vector3 vector3 = ((vector2.sqrMagnitude > 0.01f) ? (-vector2.normalized * 2.2f) : Vector3.back);
							AddSmoke(SmokeCircleVisuals.Create(vector + vector3, UnityEngine.Random.Range(2.6f, 4.2f), UnityEngine.Random.Range(1.5f, 2.4f), vector3 * 4f + Vector3.up * 0.7f, new Color(0.78f, 0.78f, 0.74f, 0.6f), 1.8f, UnityEngine.Random.Range(-30f, 30f)));
						}
					}
				}
			}
			if (_rocketVisuals.Count <= 0)
			{
				return;
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, RocketVisual> item in _rocketVisuals)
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
			for (int j = 0; j < list.Count; j++)
			{
				if (_rocketVisuals.TryGetValue(list[j], out var value2) && value2 != null && value2.Root != null)
				{
					Object.Destroy(value2.Root);
				}
				_rocketVisuals.Remove(list[j]);
			}
		}

		private GameObject CreateRocket(int id)
		{
			GameObject gameObject = new GameObject("WSII A-10 Light Rocket Visual #" + id)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			gameObject2.hideFlags = HideFlags.HideAndDontSave;
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			gameObject2.transform.localScale = new Vector3(0.24f, 1.65f, 0.24f);
			Component component = gameObject2.GetComponent("Collider");
			if (component != null)
			{
				Object.Destroy(component);
			}
			Renderer component2 = gameObject2.GetComponent<Renderer>();
			if (component2 != null)
			{
				component2.sharedMaterial = _rocketBody;
			}
			return gameObject;
		}

		private void UpdateSmoke(float dt)
		{
			for (int num = _smoke.Count - 1; num >= 0; num--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num], dt))
				{
					_smoke.RemoveAt(num);
				}
			}
		}

		private void UpdateTimed(float dt)
		{
			for (int num = _timed.Count - 1; num >= 0; num--)
			{
				TimedFx timedFx = _timed[num];
				if (timedFx == null || timedFx.Root == null)
				{
					_timed.RemoveAt(num);
				}
				else
				{
					timedFx.Life -= dt;
					if (timedFx.Life <= 0f)
					{
						Object.Destroy(timedFx.Root);
						_timed.RemoveAt(num);
					}
				}
			}
		}

		private void AddSmoke(SmokeCircleVisuals.Puff puff)
		{
			if (puff != null)
			{
				_smoke.Add(puff);
				while (_smoke.Count > 520)
				{
					SmokeCircleVisuals.Destroy(_smoke[0]);
					_smoke.RemoveAt(0);
				}
			}
		}

		private static Material MakeMaterial(Color color)
		{
			return new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default"))
			{
				color = color
			};
		}

		private static Vector3 V(float3 value)
		{
			return new Vector3(value.x, value.y, value.z);
		}

		[Preserve]
		public A10AttackVisualSystem()
		{
		}
	}
}
