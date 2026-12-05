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
	public sealed class AircraftFlareVisualSystem : SystemBase
	{
		private sealed class Flare
		{
			public GameObject Root;

			public Light Light;

			public Vector3 Velocity;

			public float Life;

			public float MaxLife;

			public float SmokeTimer;
		}

		private EntityQuery _requests;

		private readonly List<Flare> _flares = new List<Flare>();

		private readonly List<SmokeCircleVisuals.Puff> _smoke = new List<SmokeCircleVisuals.Puff>();

		private Material _flareMaterial;

		private const int MaxFlares = 160;

		private const int MaxSmoke = 500;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_requests = GetEntityQuery(ComponentType.ReadOnly<WarFlareSalvoRequest>());
			Shader shader = Shader.Find("Unlit/Color");
			if (shader == null)
			{
				shader = Shader.Find("Sprites/Default");
			}
			if (shader != null)
			{
				_flareMaterial = new Material(shader);
				_flareMaterial.color = new Color(1f, 0.58f, 0.1f, 1f);
			}
			WarLog.Info("AIRCRAFT FLARE VISUAL READY v0.0.14: bright generated flare salvos + short smoke_circle trails enabled.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (!_requests.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _requests.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity))
					{
						WarFlareSalvoRequest componentData = EntityManager.GetComponentData<WarFlareSalvoRequest>(entity);
						SpawnSalvo(componentData);
						EntityManager.DestroyEntity(entity);
					}
				}
			}
			float num = UnityEngine.Time.deltaTime;
			if (num <= 0f)
			{
				num = 0.016f;
			}
			if (num > 0.1f)
			{
				num = 0.1f;
			}
			for (int num2 = _flares.Count - 1; num2 >= 0; num2--)
			{
				Flare flare = _flares[num2];
				if (flare == null || flare.Root == null)
				{
					_flares.RemoveAt(num2);
				}
				else
				{
					flare.Life -= num;
					if (flare.Life <= 0f)
					{
						Object.Destroy(flare.Root);
						_flares.RemoveAt(num2);
					}
					else
					{
						flare.Velocity += Vector3.down * 17f * num;
						flare.Velocity *= Mathf.Pow(0.985f, num * 60f);
						flare.Root.transform.position += flare.Velocity * num;
						float num3 = Mathf.Clamp01(flare.Life / Mathf.Max(0.01f, flare.MaxLife));
						Renderer component = flare.Root.GetComponent<Renderer>();
						if (component != null && component.material != null)
						{
							component.material.color = new Color(1f, 0.34f + 0.32f * num3, 0.04f, num3);
						}
						if (flare.Light != null)
						{
							flare.Light.intensity = 10f * num3;
						}
						flare.SmokeTimer -= num;
						if (flare.SmokeTimer <= 0f)
						{
							flare.SmokeTimer = 0.12f;
							SmokeCircleVisuals.Puff puff = SmokeCircleVisuals.Create(flare.Root.transform.position, 1.5f, 1.1f, Vector3.up * 1.2f, new Color(0.52f, 0.5f, 0.46f, 0.38f), 0.8f, Random.Range(-40f, 40f));
							if (puff != null)
							{
								_smoke.Add(puff);
							}
						}
					}
				}
			}
			while (_flares.Count > 160)
			{
				if (_flares[0] != null && _flares[0].Root != null)
				{
					Object.Destroy(_flares[0].Root);
				}
				_flares.RemoveAt(0);
			}
			while (_smoke.Count > 500)
			{
				SmokeCircleVisuals.Destroy(_smoke[0]);
				_smoke.RemoveAt(0);
			}
			for (int num4 = _smoke.Count - 1; num4 >= 0; num4--)
			{
				if (!SmokeCircleVisuals.Update(_smoke[num4], num))
				{
					_smoke.RemoveAt(num4);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			for (int i = 0; i < _flares.Count; i++)
			{
				if (_flares[i] != null && _flares[i].Root != null)
				{
					Object.Destroy(_flares[i].Root);
				}
			}
			_flares.Clear();
			for (int j = 0; j < _smoke.Count; j++)
			{
				SmokeCircleVisuals.Destroy(_smoke[j]);
			}
			_smoke.Clear();
			if (_flareMaterial != null)
			{
				Object.Destroy(_flareMaterial);
			}
			base.OnDestroy();
		}

		private void SpawnSalvo(WarFlareSalvoRequest req)
		{
			Vector3 vector = new Vector3(req.AircraftVelocity.x, req.AircraftVelocity.y, req.AircraftVelocity.z);
			Vector3 vector2 = ((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.forward);
			Vector3 normalized = Vector3.Cross(Vector3.up, vector2).normalized;
			Vector3 vector3 = new Vector3(req.Position.x, req.Position.y, req.Position.z) - vector2 * 5.5f;
			int num = WarRuntimeSettings.ScaleCountermeasureCount(Mathf.Clamp(req.FlareCount, 1, 12));
			for (int i = 0; i < num; i++)
			{
				float num2 = (((i & 1) == 0) ? 1f : (-1f)) * (0.55f + 0.13f * (float)i);
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.name = "WSII A-10 Flare #" + req.OwnerRuntimeId;
				gameObject.transform.position = vector3 + normalized * num2 * 1.4f + Vector3.down * ((float)i * 0.06f);
				gameObject.transform.localScale = Vector3.one * 0.42f;
				Component component = gameObject.GetComponent("Collider");
				if (component != null)
				{
					Object.Destroy(component);
				}
				Renderer component2 = gameObject.GetComponent<Renderer>();
				if (component2 != null && _flareMaterial != null)
				{
					component2.material = new Material(_flareMaterial);
				}
				Light light = null;
				if (i < 4)
				{
					light = gameObject.AddComponent<Light>();
					light.type = LightType.Point;
					light.color = new Color(1f, 0.38f, 0.06f, 1f);
					light.range = 44f;
					light.intensity = 10f;
					light.shadows = LightShadows.None;
				}
				Vector3 velocity = vector * 0.22f - vector2 * (42f + (float)i * 2.5f) + normalized * num2 * (18f + (float)i) + Vector3.down * (9f + (float)i * 0.8f);
				List<Flare> list = _flares;
				Flare flare = new Flare();
				flare.Root = gameObject;
				flare.Light = light;
				flare.Velocity = velocity;
				flare.Life = 2.25f;
				flare.MaxLife = 2.25f;
				flare.SmokeTimer = 0f;
				list.Add(flare);
			}
			WarLog.Info("AIRCRAFT FLARE VISUAL LIVE: aircraft #" + req.OwnerRuntimeId + " count=" + num + ".");
		}

		[Preserve]
		public AircraftFlareVisualSystem()
		{
		}
	}
}
