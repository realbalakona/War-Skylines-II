using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Core;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Visuals
{
	[CompilerGenerated]
	public sealed class ThreatEngineAudioSystem : SystemBase
	{
		private sealed class EngineLoop
		{
			public GameObject Root;

			public AudioSource Source;

			public WarAudioCue Cue;
		}

		private EntityQuery _threats;

		private readonly Dictionary<Entity, EngineLoop> _loops = new Dictionary<Entity, EngineLoop>();

		private readonly HashSet<Entity> _seen = new HashSet<Entity>();

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			RequireForUpdate<WarState>();
			_threats = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>());
			WarLog.Info("THREAT ENGINE AUDIO READY v0.1.1.6: supplied drone loop follows live Shaheds in 3D space; A-10/aircraft engine audio is disabled pending replacement audio.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			_seen.Clear();
			if (!_threats.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _threats.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
					if (!TryGetEngineCue(componentData, out var cue) || componentData.State == ThreatFlightState.Destroyed || componentData.State == ThreatFlightState.Escaped)
					{
						continue;
					}
					ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
					Vector3 position = new Vector3(componentData2.Value.x, componentData2.Value.y, componentData2.Value.z);
					_seen.Add(entity);
					if (!_loops.TryGetValue(entity, out var value) || value == null || value.Root == null || value.Source == null || value.Cue != cue)
					{
						if (value != null)
						{
							DestroyLoop(value);
						}
						value = CreateLoop(componentData, cue, position);
						if (value == null)
						{
							continue;
						}
						_loops[entity] = value;
					}
					value.Root.transform.position = position;
					value.Source.volume = ((cue == WarAudioCue.DroneEngine) ? 0.34f : 0.58f) * WarRuntimeSettings.AudioMaster * WarRuntimeSettings.AudioEngines;
				}
			}
			CleanupStale();
		}

		[Preserve]
		protected override void OnDestroy()
		{
			foreach (EngineLoop value in _loops.Values)
			{
				DestroyLoop(value);
			}
			_loops.Clear();
			base.OnDestroy();
		}

		private static bool TryGetEngineCue(WarThreat threat, out WarAudioCue cue)
		{
			if (threat.Kind == ThreatKind.Shahed || threat.Class == ThreatClass.Drone)
			{
				cue = WarAudioCue.DroneEngine;
				return true;
			}
			cue = (WarAudioCue)0;
			return false;
		}

		private static EngineLoop CreateLoop(WarThreat threat, WarAudioCue cue, Vector3 position)
		{
			AudioClip loopClip = WarAudioService.GetLoopClip(cue);
			if (loopClip == null)
			{
				return null;
			}
			try
			{
				GameObject gameObject = new GameObject("WSII Engine Audio " + cue.ToString() + " #" + threat.RuntimeId);
				gameObject.hideFlags = HideFlags.HideAndDontSave;
				gameObject.transform.position = position;
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				audioSource.clip = loopClip;
				audioSource.loop = true;
				audioSource.playOnAwake = false;
				audioSource.spatialBlend = 1f;
				audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
				audioSource.spread = ((cue == WarAudioCue.DroneEngine) ? 75f : 35f);
				audioSource.dopplerLevel = ((cue == WarAudioCue.DroneEngine) ? 0.1f : 0.035f);
				if (cue == WarAudioCue.DroneEngine)
				{
					audioSource.volume = 0.34f * WarRuntimeSettings.AudioMaster * WarRuntimeSettings.AudioEngines;
					audioSource.minDistance = 55f;
					audioSource.maxDistance = 6500f;
					audioSource.pitch = 0.96f + (float)(Mathf.Abs(threat.RuntimeId * 37) % 11) * 0.008f;
				}
				else
				{
					audioSource.volume = 0.58f * WarRuntimeSettings.AudioMaster * WarRuntimeSettings.AudioEngines;
					audioSource.minDistance = 150f;
					audioSource.maxDistance = 15000f;
					audioSource.pitch = 0.95f + (float)(Mathf.Abs(threat.RuntimeId * 29) % 9) * 0.011f;
				}
				if (loopClip.length > 0.05f)
				{
					float num = (float)(Mathf.Abs(threat.RuntimeId * 73) % 997) / 997f;
					audioSource.time = num * Mathf.Max(0f, loopClip.length - 0.01f);
				}
				audioSource.Play();
				EngineLoop engineLoop = new EngineLoop();
				engineLoop.Root = gameObject;
				engineLoop.Source = audioSource;
				engineLoop.Cue = cue;
				return engineLoop;
			}
			catch (Exception ex)
			{
				WarLog.Warn("THREAT ENGINE AUDIO CREATE FAILED: cue=" + cue.ToString() + " threat=" + threat.RuntimeId + " error=" + ex.Message);
				return null;
			}
		}

		private void CleanupStale()
		{
			if (_loops.Count == 0)
			{
				return;
			}
			List<Entity> list = null;
			foreach (KeyValuePair<Entity, EngineLoop> item in _loops)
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
				if (_loops.TryGetValue(list[i], out var value))
				{
					DestroyLoop(value);
				}
				_loops.Remove(list[i]);
			}
		}

		private static void DestroyLoop(EngineLoop loop)
		{
			if (loop == null || loop.Root == null)
			{
				return;
			}
			try
			{
				if (loop.Source != null)
				{
					loop.Source.Stop();
				}
				UnityEngine.Object.Destroy(loop.Root);
			}
			catch
			{
			}
			loop.Root = null;
			loop.Source = null;
		}

		[Preserve]
		public ThreatEngineAudioSystem()
		{
		}
	}
}
