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
	public sealed class AircraftChaffVisualSystem : SystemBase
	{
		private sealed class Fleck
		{
			public GameObject Root;

			public Vector3 Velocity;

			public Vector3 AngularVelocity;

			public float Life;

			public float MaxLife;
		}

		private EntityQuery _requests;

		private readonly List<Fleck> _flecks = new List<Fleck>();

		private readonly List<SmokeCircleVisuals.Puff> _puffs = new List<SmokeCircleVisuals.Puff>();

		private Material _material;

		private const int MaxFlecks = 180;

		private const int MaxPuffs = 120;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_requests = GetEntityQuery(ComponentType.ReadOnly<WarChaffSalvoRequest>());
			Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
			if (shader != null)
			{
				_material = new Material(shader);
				_material.color = new Color(0.82f, 0.84f, 0.8f, 0.95f);
			}
			WarLog.Info("AIRCRAFT CHAFF VISUAL READY v0.0.14: low-cost metallic flecks + faint smoke-circle burst enabled.");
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
						WarChaffSalvoRequest componentData = EntityManager.GetComponentData<WarChaffSalvoRequest>(entity);
						Spawn(componentData);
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
			for (int num2 = _flecks.Count - 1; num2 >= 0; num2--)
			{
				Fleck fleck = _flecks[num2];
				if (fleck == null || fleck.Root == null)
				{
					_flecks.RemoveAt(num2);
				}
				else
				{
					fleck.Life -= num;
					if (fleck.Life <= 0f)
					{
						Object.Destroy(fleck.Root);
						_flecks.RemoveAt(num2);
					}
					else
					{
						fleck.Velocity += Vector3.down * 5.5f * num;
						fleck.Velocity *= Mathf.Pow(0.982f, num * 60f);
						fleck.Root.transform.position += fleck.Velocity * num;
						fleck.Root.transform.Rotate(fleck.AngularVelocity * num, Space.Self);
						float num3 = Mathf.Clamp01(fleck.Life / Mathf.Max(0.01f, fleck.MaxLife));
						Renderer component = fleck.Root.GetComponent<Renderer>();
						if (component != null && component.material != null)
						{
							component.material.color = new Color(0.78f + 0.18f * num3, 0.8f + 0.16f * num3, 0.77f + 0.18f * num3, num3);
						}
					}
				}
			}
			while (_flecks.Count > 180)
			{
				Fleck fleck2 = _flecks[0];
				if (fleck2 != null && fleck2.Root != null)
				{
					Object.Destroy(fleck2.Root);
				}
				_flecks.RemoveAt(0);
			}
			while (_puffs.Count > 120)
			{
				SmokeCircleVisuals.Destroy(_puffs[0]);
				_puffs.RemoveAt(0);
			}
			for (int num4 = _puffs.Count - 1; num4 >= 0; num4--)
			{
				if (!SmokeCircleVisuals.Update(_puffs[num4], num))
				{
					_puffs.RemoveAt(num4);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			for (int i = 0; i < _flecks.Count; i++)
			{
				if (_flecks[i] != null && _flecks[i].Root != null)
				{
					Object.Destroy(_flecks[i].Root);
				}
			}
			_flecks.Clear();
			for (int j = 0; j < _puffs.Count; j++)
			{
				SmokeCircleVisuals.Destroy(_puffs[j]);
			}
			_puffs.Clear();
			if (_material != null)
			{
				Object.Destroy(_material);
			}
			base.OnDestroy();
		}

		private void Spawn(WarChaffSalvoRequest req)
		{
			Vector3 vector = new Vector3(req.AircraftVelocity.x, req.AircraftVelocity.y, req.AircraftVelocity.z);
			Vector3 vector2 = ((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.forward);
			Vector3 normalized = Vector3.Cross(Vector3.up, vector2).normalized;
			Vector3 vector3 = new Vector3(req.Position.x, req.Position.y, req.Position.z);
			int num = WarRuntimeSettings.ScaleCountermeasureCount(Mathf.Clamp(req.StrandCount, 8, 30));
			for (int i = 0; i < num; i++)
			{
				float num2 = (((i & 1) == 0) ? 1f : (-1f));
				float num3 = num2 * Random.Range(6f, 27f);
				float num4 = Random.Range(-7f, 8f);
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.name = "WSII Chaff Fleck #" + req.OwnerRuntimeId;
				gameObject.transform.position = vector3 + normalized * num2 * Random.Range(0.4f, 3.5f) + Vector3.up * Random.Range(-1.2f, 1.2f);
				gameObject.transform.localScale = new Vector3(Random.Range(0.05f, 0.11f), Random.Range(0.02f, 0.05f), Random.Range(0.42f, 0.85f));
				Component component = gameObject.GetComponent("Collider");
				if (component != null)
				{
					Object.Destroy(component);
				}
				Renderer component2 = gameObject.GetComponent<Renderer>();
				if (component2 != null && _material != null)
				{
					component2.material = new Material(_material);
				}
				Vector3 velocity = vector * 0.11f - vector2 * Random.Range(35f, 70f) + normalized * num3 + Vector3.up * num4;
				List<Fleck> list = _flecks;
				Fleck fleck = new Fleck();
				fleck.Root = gameObject;
				fleck.Velocity = velocity;
				fleck.AngularVelocity = new Vector3(Random.Range(-360f, 360f), Random.Range(-360f, 360f), Random.Range(-360f, 360f));
				fleck.Life = Random.Range(2.6f, 4f);
				fleck.MaxLife = 4f;
				list.Add(fleck);
			}
			SmokeCircleVisuals.Puff puff = SmokeCircleVisuals.Create(vector3, 7f, 3.4f, -vector2 * 3f + Vector3.up * 1f, new Color(0.6f, 0.61f, 0.57f, 0.24f), 1.5f, Random.Range(-30f, 30f));
			if (puff != null)
			{
				_puffs.Add(puff);
			}
			WarLog.Info("AIRCRAFT CHAFF VISUAL LIVE: aircraft #" + req.OwnerRuntimeId + " strands=" + num + ".");
		}

		[Preserve]
		public AircraftChaffVisualSystem()
		{
		}
	}
}
