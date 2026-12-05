using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class GunTracerVisualSystem : SystemBase
	{
		private sealed class TracerVisual
		{
			public GameObject Root;

			public LineRenderer[] Lines;

			public GunOwnerKind OwnerKind;

			public float BarrelSpacing;
		}

		private EntityQuery _projectiles;

		private readonly Dictionary<Entity, TracerVisual> _visuals = new Dictionary<Entity, TracerVisual>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		private int _loggedVisualCount;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_projectiles = GetEntityQuery(ComponentType.ReadOnly<WarGunProjectile>());
			WarLog.Info("GUN TRACER VISUAL READY v0.1.1.4: physical-direction red HDR tracers enabled; C-RAM=single stream, Gepard/Pantsir=twin streams. Packet cadence represents tracer cadence, not every fired round.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			_seen.Clear();
			Camera main = Camera.main;
			if (!_projectiles.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _projectiles.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					_seen.Add(entity);
					WarGunProjectile componentData = EntityManager.GetComponentData<WarGunProjectile>(entity);
					if (!_visuals.TryGetValue(entity, out var value) || value == null || value.Root == null)
					{
						value = CreateTracer(componentData);
						_visuals[entity] = value;
						if (_loggedVisualCount < 8)
						{
							_loggedVisualCount++;
							WarLog.Info("GUN TRACER VISUAL LIVE: burst #" + componentData.RuntimeId + " owner=" + componentData.OwnerKind.ToString() + " streams=" + value.Lines.Length + ".");
						}
					}
					UpdateTracer(value, componentData, main);
				}
			}
			Cleanup();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (TracerVisual value in _visuals.Values)
			{
				DestroyVisual(value);
			}
			_visuals.Clear();
			base.OnDestroy();
		}

		private TracerVisual CreateTracer(WarGunProjectile projectile)
		{
			int num = ((projectile.OwnerKind == GunOwnerKind.Cram) ? 1 : 2);
			float barrelSpacing;
			if (projectile.OwnerKind == GunOwnerKind.Gepard)
			{
				barrelSpacing = 1.05f;
			}
			else
			{
				barrelSpacing = ((projectile.OwnerKind == GunOwnerKind.Pantsir) ? 0.72f : 0f);
			}
			if (projectile.OwnerKind == GunOwnerKind.Gepard && projectile.Owner != Entity.Null && EntityManager.Exists(projectile.Owner) && EntityManager.HasComponent<WarDefenseIdentity>(projectile.Owner) && DefenseRegistry.TryGet(EntityManager.GetComponentData<WarDefenseIdentity>(projectile.Owner).ProfileId.ToString(), out var profile) && profile != null && profile.WeaponIds != null && profile.WeaponIds.Length != 0 && WeaponRegistry.TryGet(profile.WeaponIds[0], out var profile2) && profile2 != null)
			{
				num = math.clamp((profile2.Barrels <= 0) ? 1 : profile2.Barrels, 1, 4);
				if (num <= 1)
				{
					barrelSpacing = 0f;
				}
				else
				{
					barrelSpacing = ((num >= 4) ? 0.46f : 0.9f);
				}
			}
			GameObject gameObject = new GameObject("WSII " + projectile.OwnerKind.ToString() + " Tracer #" + projectile.RuntimeId)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			LineRenderer[] array = new LineRenderer[num];
			Color color = new Color(3.85f, 0.18f, 0.055f, 1f);
			for (int i = 0; i < num; i++)
			{
				array[i] = CreateLine(gameObject.transform, (num == 1) ? "Tracer" : ("Tracer Barrel " + (i + 1)), color);
			}
			TracerVisual tracerVisual = new TracerVisual();
			tracerVisual.Root = gameObject;
			tracerVisual.Lines = array;
			tracerVisual.OwnerKind = projectile.OwnerKind;
			tracerVisual.BarrelSpacing = barrelSpacing;
			return tracerVisual;
		}

		private static LineRenderer CreateLine(Transform parent, string name, Color color)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.useWorldSpace = true;
			lineRenderer.positionCount = 2;
			lineRenderer.startWidth = 0.92f;
			lineRenderer.endWidth = 0.3f;
			lineRenderer.numCapVertices = 4;
			lineRenderer.numCornerVertices = 2;
			lineRenderer.startColor = color;
			lineRenderer.endColor = new Color(color.r, color.g, color.b, 0.16f);
			Shader shader = Shader.Find("Sprites/Default");
			if (shader == null)
			{
				shader = Shader.Find("Unlit/Color");
			}
			if (shader == null)
			{
				shader = Shader.Find("Standard");
			}
			if (shader != null)
			{
				lineRenderer.material = new Material(shader)
				{
					color = color
				};
			}
			return lineRenderer;
		}

		private static void UpdateTracer(TracerVisual visual, WarGunProjectile projectile, Camera activeCamera)
		{
			Vector3 vector = new Vector3(projectile.Position.x, projectile.Position.y, projectile.Position.z);
			float3 float5 = math.normalizesafe(projectile.Velocity, new float3(0f, 0f, 1f));
			Vector3 vector2 = new Vector3(float5.x, float5.y, float5.z);
			Vector3 vector3 = Vector3.Cross(vector2, Vector3.up);
			if (vector3.sqrMagnitude < 0.001f)
			{
				vector3 = Vector3.right;
			}
			vector3.Normalize();
			float num = ((activeCamera != null) ? Vector3.Distance(activeCamera.transform.position, vector) : 0f);
			float num2 = Mathf.Clamp(42f + num * 0.012f, 42f, 140f);
			float num3 = Mathf.Clamp(1.08f + num / 1750f, 1.08f, 4.65f);
			if (WarRuntimeSettings.CombatEffectsQuality >= 3)
			{
				num3 *= 1.24f;
			}
			Vector3 vector4 = vector - vector2 * num2;
			for (int i = 0; i < visual.Lines.Length; i++)
			{
				LineRenderer lineRenderer = visual.Lines[i];
				if (!(lineRenderer == null))
				{
					float num4;
					if (visual.Lines.Length == 1)
					{
						num4 = 0f;
					}
					else
					{
						num4 = ((i == 0) ? (-0.5f) : 0.5f);
					}
					Vector3 vector5 = vector3 * visual.BarrelSpacing * num4;
					lineRenderer.startWidth = 1.02f * num3;
					lineRenderer.endWidth = 0.32f * num3;
					lineRenderer.SetPosition(0, vector4 + vector5);
					lineRenderer.SetPosition(1, vector + vector5);
				}
			}
		}

		private void Cleanup()
		{
			if (_visuals.Count == 0)
			{
				return;
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, TracerVisual> item in _visuals)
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
				if (_visuals.TryGetValue(list[i], out var value))
				{
					DestroyVisual(value);
				}
				_visuals.Remove(list[i]);
			}
		}

		private static void DestroyVisual(TracerVisual visual)
		{
			if (visual == null)
			{
				return;
			}
			try
			{
				if (visual.Lines != null)
				{
					for (int i = 0; i < visual.Lines.Length; i++)
					{
						LineRenderer lineRenderer = visual.Lines[i];
						if (lineRenderer != null && lineRenderer.material != null)
						{
							Object.Destroy(lineRenderer.material);
						}
					}
				}
				if (visual.Root != null)
				{
					Object.Destroy(visual.Root);
				}
			}
			catch
			{
			}
		}

		[Preserve]
		public GunTracerVisualSystem()
		{
		}
	}
}
