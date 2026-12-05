using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Game.Common;
using Game.Input;
using Game.Prefabs;
using Game.Tools;
using GroundInvasion;
using GroundInvasion.Unity;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Scripting;

namespace WarSkylinesII.GroundIntegration
{
	[CompilerGenerated]
	public sealed partial class GroundDefensePlacementTool : ToolBaseSystem
	{

		private GroundInvasionSystem ground;

		private GroundVehicleVisual preview;

		private GameObject marker;

		private LineRenderer outline;

		private Material outlineMaterial;

		private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();

		private Renderer[] previewRenderers;

		private int kind = -1;

		private float yaw;

		private int armedFrame;

		public override string toolID => "WSII Ground Defense";

		internal bool Active
		{
			get
			{
				if (kind >= 0)
				{
					return m_ToolSystem.activeTool == this;
				}
				return false;
			}
		}

		internal int Kind => kind;

		internal float Yaw => yaw;

		public override PrefabBase GetPrefab()
		{
			return null;
		}

		public override bool TrySetPrefab(PrefabBase prefab)
		{
			return false;
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			ground = World.GetOrCreateSystemManaged<GroundInvasionSystem>();
			Enabled = false;
		}

		internal void Begin(int selectedKind)
		{
			Cancel();
			kind = selectedKind;
			yaw = 0f;
			armedFrame = UnityEngine.Time.frameCount + 2;
			try
			{
				if (GroundCommandToolDriver.PreviewKind(kind) > 0)
				{
					preview = GroundVehicleVisual.Load(ground.DefenseAssetDirectory(kind), null, null, preferNative: false);
					preview.Root.gameObject.SetActive(value: false);
					previewRenderers = preview.Root.GetComponentsInChildren<Renderer>(includeInactive: true);
				}
				marker = new GameObject("WSII AT placement footprint");
				outline = marker.AddComponent<LineRenderer>();
				Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
				if (shader != null)
				{
					outlineMaterial = new Material(shader);
					outline.sharedMaterial = outlineMaterial;
				}
				outline.useWorldSpace = true;
				outline.loop = true;
				outline.positionCount = 48;
				outline.widthMultiplier = 0.15f;
				marker.SetActive(value: false);
				m_ToolSystem.activeTool = this;
				ground.PlacementMessage = "Move the cursor to a clear site. Left click: place; R: rotate 45° (Shift+R: back); right click or Escape: cancel.";
			}
			catch (Exception ex)
			{
				Cancel();
				ground.PlacementMessage = "Preview unavailable: " + ex.GetBaseException().Message;
				WarLog.Error("GROUND AT TOOL: " + ex);
			}
		}

		internal void Rotate(int direction)
		{
			if (Active && kind > 0)
			{
				yaw = (yaw + (float)((direction < 0) ? (-45) : 45) + 360f) % 360f;
			}
		}

		internal void Cancel()
		{
			GroundCommandToolDriver.Exit(this);
			if (m_ToolSystem != null && m_ToolSystem.activeTool == this)
			{
				m_ToolSystem.activeTool = m_DefaultToolSystem;
			}
			Cleanup();
			kind = -1;
		}

		[Preserve]
		protected override void OnStartRunning()
		{
			base.OnStartRunning();
			applyAction.shouldBeEnabled = true;
			cancelAction.shouldBeEnabled = true;
		}

		[Preserve]
		protected override void OnStopRunning()
		{
			GroundCommandToolDriver.Exit(this);
			applyAction.shouldBeEnabled = false;
			cancelAction.shouldBeEnabled = false;
			Cleanup();
			kind = -1;
			base.OnStopRunning();
		}

		public override void InitializeRaycast()
		{
			base.InitializeRaycast();
			m_ToolRaycastSystem.typeMask = TypeMask.Terrain;
			m_ToolRaycastSystem.collisionMask = CollisionMask.OnGround;
		}

		[Preserve]
		protected override JobHandle OnUpdate(JobHandle inputDeps)
		{
			inputDeps.Complete();
			if (!ground.CityReady || kind < 0)
			{
				Cancel();
				return inputDeps;
			}
			Keyboard current = Keyboard.current;
			if (cancelAction.WasPressedThisFrame() || (current != null && current.escapeKey.wasPressedThisFrame))
			{
				Cancel();
				return inputDeps;
			}
			if (!InputManager.instance.hasInputFieldFocus && current != null && current.rKey.wasPressedThisFrame)
			{
				// Fix55c: R rotates +45 degrees, Shift+R rotates back (the toolbar buttons are gone).
				Rotate(current.shiftKey.isPressed ? (-1) : 1);
			}
			if (InputManager.instance.mouseOverUI || InputManager.instance.hasInputFieldFocus || !GetAllowApply() || !GetRaycastResult(out Entity _, out Game.Common.RaycastHit hit))
			{
				if (preview != null)
				{
					preview.Root.gameObject.SetActive(value: false);
				}
				if (marker != null)
				{
					marker.SetActive(value: false);
				}
				return inputDeps;
			}
			System.Numerics.Vector3 vector = new System.Numerics.Vector3(hit.m_HitPosition.x, hit.m_HitPosition.y, hit.m_HitPosition.z);
			if (kind == 7)
			{
				GroundCommandToolDriver.AtPoint(this, vector, applyAction.WasPressedThisFrame());
				return inputDeps;
			}
			System.Numerics.Vector3 position = vector;
			bool flag;
			string reason;
			if (kind == 0)
			{
				flag = ground.FindDefenseAt(vector) != 0;
				reason = (flag ? "Click to remove this anti-tank defense (no refund)." : "Point within 6 m of an anti-tank defense.");
			}
			else
			{
				flag = ground.ValidateDefenseSite(kind, vector, out position, out reason);
			}
			ground.PlacementMessage = reason;
			UnityEngine.Quaternion worldRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
			Color color = (flag ? new Color(0.35f, 1f, 0.35f, 1f) : new Color(1f, 0.2f, 0.15f, 1f));
			if (preview != null)
			{
				preview.Root.gameObject.SetActive(value: true);
				preview.ApplyPose(new UnityEngine.Vector3(position.X, position.Y, position.Z), worldRotation, null, 0f, 0f, engineOn: false);
				tint.SetColor("_BaseColor", color);
				tint.SetColor("_Color", color);
				Renderer[] array = previewRenderers;
				for (int i = 0; i < array.Length; i++)
				{
					array[i].SetPropertyBlock(tint);
				}
			}
			if (marker != null)
			{
				marker.SetActive(value: true);
				float num;
				if (kind == 1)
				{
					num = 1.5f;
				}
				else
				{
					num = ((kind == 2) ? 3f : GroundPlayerArmorCatalog.Radius(6f, kind));
				}
				LineRenderer lineRenderer = outline;
				Color startColor = (outline.endColor = color);
				lineRenderer.startColor = startColor;
				if (outlineMaterial != null)
				{
					outlineMaterial.SetColor("_BaseColor", color);
					outlineMaterial.SetColor("_UnlitColor", color);
					outlineMaterial.SetColor("_Color", color);
				}
				for (int j = 0; j < 48; j++)
				{
					float f = (float)j * MathF.PI * 2f / 48f;
					outline.SetPosition(j, new UnityEngine.Vector3(position.X + Mathf.Sin(f) * num, position.Y + 0.15f, position.Z + Mathf.Cos(f) * num));
				}
				GroundCommandToolDriver.Slots(this);
			}
			if (flag && UnityEngine.Time.frameCount > armedFrame && applyAction.WasPressedThisFrame() && ((kind == 0) ? ground.RemoveDefenseAt(vector) : ground.CommitDefense(kind, position, new System.Numerics.Quaternion(worldRotation.x, worldRotation.y, worldRotation.z, worldRotation.w))))
			{
				Cancel();
			}
			return inputDeps;
		}

		private void Cleanup()
		{
			GroundCommandToolDriver.Exit(this);
			if (preview != null)
			{
				preview.Dispose();
				preview = null;
			}
			previewRenderers = null;
			if (marker != null)
			{
				UnityEngine.Object.Destroy(marker);
			}
			marker = null;
			outline = null;
			if (outlineMaterial != null)
			{
				UnityEngine.Object.Destroy(outlineMaterial);
			}
			outlineMaterial = null;
		}

		[Preserve]
		protected override void OnDestroy()
		{
			Cleanup();
			base.OnDestroy();
		}

		[Preserve]
		public GroundDefensePlacementTool()
		{
		}
	}
}
