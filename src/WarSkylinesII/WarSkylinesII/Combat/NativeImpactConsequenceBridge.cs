using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace WarSkylinesII.Combat
{
	internal static class NativeImpactConsequenceBridge
	{
		private static readonly object Sync = new object();

		private static readonly Queue<NativeImpactRequest> Pending = new Queue<NativeImpactRequest>();

		private static float3 s_lastPosition;

		private static float s_lastQueuedAt = -100f;

		private static NativeImpactKind s_lastKind;

		internal static void Enqueue(float3 position, NativeImpactKind kind, Entity source, Entity primaryTarget)
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			lock (Sync)
			{
				float3 x = position - s_lastPosition;
				if (kind == NativeImpactKind.GroundShell || kind == NativeImpactKind.GroundAutocannon || kind == NativeImpactKind.GroundMachineGun || kind == NativeImpactKind.GroundGuidedMissile || kind == NativeImpactKind.GroundLightShell || kind == NativeImpactKind.Ground25mm || kind != s_lastKind || !(realtimeSinceStartup - s_lastQueuedAt < 0.2f) || !(math.lengthsq(x) < 2.25f))
				{
					s_lastPosition = position;
					s_lastQueuedAt = realtimeSinceStartup;
					s_lastKind = kind;
					while (Pending.Count >= 64)
					{
						Pending.Dequeue();
					}
					Pending.Enqueue(new NativeImpactRequest
					{
						Position = position,
						Kind = kind,
						Source = source,
						PrimaryTarget = primaryTarget,
						QueuedAt = realtimeSinceStartup
					});
				}
			}
		}

		internal static int Drain(List<NativeImpactRequest> target, int max)
		{
			lock (Sync)
			{
				int num = Math.Min(max, Pending.Count);
				for (int i = 0; i < num; i++)
				{
					target.Add(Pending.Dequeue());
				}
				return num;
			}
		}

		internal static void Reset()
		{
			lock (Sync)
			{
				Pending.Clear();
				s_lastPosition = float3.zero;
				s_lastQueuedAt = -100f;
				s_lastKind = (NativeImpactKind)0;
			}
		}
	}
}
