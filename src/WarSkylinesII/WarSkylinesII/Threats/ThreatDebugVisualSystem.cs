using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Scripting;

namespace WarSkylinesII.Threats
{
	[CompilerGenerated]
	public sealed class ThreatDebugVisualSystem : SystemBase
	{
		private EntityQuery _threats;

		private readonly Dictionary<int, GameObject> _visuals = new Dictionary<int, GameObject>();

		private readonly HashSet<int> _seenThisFrame = new HashSet<int>();

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_threats = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>());
		}

		[Preserve]
		protected override void OnUpdate()
		{
			_seenThisFrame.Clear();
			if (!_threats.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _threats.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity))
					{
						WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
						ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
						ThreatMotion componentData3 = EntityManager.GetComponentData<ThreatMotion>(entity);
						int index = entity.Index;
						_seenThisFrame.Add(index);
						if (!_visuals.TryGetValue(index, out var value) || value == null)
						{
							value = CreateShahedPlaceholder(componentData.RuntimeId);
							_visuals[index] = value;
						}
						value.transform.position = new Vector3(componentData2.Value.x, componentData2.Value.y, componentData2.Value.z);
						Vector3 vector = new Vector3(componentData3.Velocity.x, componentData3.Velocity.y, componentData3.Velocity.z);
						if (vector.sqrMagnitude > 0.001f)
						{
							value.transform.rotation = Quaternion.LookRotation(vector.normalized, Vector3.up);
						}
					}
				}
			}
			if (_visuals.Count <= _seenThisFrame.Count)
			{
				return;
			}
			List<int> list = null;
			foreach (KeyValuePair<int, GameObject> item in _visuals)
			{
				if (!_seenThisFrame.Contains(item.Key))
				{
					if (list == null)
					{
						list = new List<int>();
					}
					list.Add(item.Key);
					DestroyVisual(item.Value);
				}
			}
			if (list != null)
			{
				for (int j = 0; j < list.Count; j++)
				{
					_visuals.Remove(list[j]);
				}
			}
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (GameObject value in _visuals.Values)
			{
				DestroyVisual(value);
			}
			_visuals.Clear();
			base.OnDestroy();
		}

		private static GameObject CreateShahedPlaceholder(int runtimeId)
		{
			GameObject gameObject = new GameObject("WSII Shahed Debug Visual #" + runtimeId)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			CreatePart(gameObject.transform, "Body", new Vector3(0f, 0f, 0f), new Vector3(0.7f, 0.28f, 4.2f), Quaternion.identity, new Color(0.18f, 0.2f, 0.15f));
			CreatePart(gameObject.transform, "Left Wing", new Vector3(-1.55f, 0f, -0.25f), new Vector3(3.2f, 0.16f, 1.25f), Quaternion.Euler(0f, -18f, 0f), new Color(0.16f, 0.18f, 0.14f));
			CreatePart(gameObject.transform, "Right Wing", new Vector3(1.55f, 0f, -0.25f), new Vector3(3.2f, 0.16f, 1.25f), Quaternion.Euler(0f, 18f, 0f), new Color(0.16f, 0.18f, 0.14f));
			CreatePart(gameObject.transform, "Tail", new Vector3(0f, 0.28f, -1.8f), new Vector3(0.18f, 0.7f, 0.9f), Quaternion.identity, new Color(0.14f, 0.16f, 0.12f));
			return gameObject;
		}

		private static void CreatePart(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Quaternion localRotation, Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject.name = name;
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = localPosition;
			gameObject.transform.localScale = localScale;
			gameObject.transform.localRotation = localRotation;
			Renderer component = gameObject.GetComponent<Renderer>();
			if (component != null && component.material != null)
			{
				component.material.color = color;
			}
		}

		private static void DestroyVisual(GameObject root)
		{
			if (root != null)
			{
				Object.Destroy(root);
			}
		}

		[Preserve]
		public ThreatDebugVisualSystem()
		{
		}
	}
}
