using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GroundInvasion
{
	public static class GroundSpawnRuntime
	{
		private static readonly ConditionalWeakTable<InvasionWaveController, GroundSpawnSession> Sessions = new ConditionalWeakTable<InvasionWaveController, GroundSpawnSession>();

		public static GroundSpawnSession Session(InvasionWaveController wave)
		{
			if (!Sessions.TryGetValue(wave, out var value))
			{
				return null;
			}
			return value;
		}

		public static void Enable(InvasionWaveController wave, [Optional] IList<Vector3> roads)
		{
			if (!Sessions.TryGetValue(wave, out var value))
			{
				value = new GroundSpawnSession();
				Sessions.Add(wave, value);
			}
			value.Roads.Clear();
			if (roads != null)
			{
				for (int i = 0; i < roads.Count && i < 256; i++)
				{
					value.Roads.Add(roads[i]);
				}
			}
		}
	}
}
