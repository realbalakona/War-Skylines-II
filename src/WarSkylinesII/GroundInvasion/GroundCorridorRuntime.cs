using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public static class GroundCorridorRuntime
	{
		private static readonly ConditionalWeakTable<InvasionWaveController, GroundCorridorSession> Sessions = new ConditionalWeakTable<InvasionWaveController, GroundCorridorSession>();

		public static GroundCorridorSession Session(InvasionWaveController wave)
		{
			if (!Sessions.TryGetValue(wave, out var value))
			{
				value = new GroundCorridorSession();
				Sessions.Add(wave, value);
			}
			return value;
		}

		public static void SetRoads(InvasionWaveController wave, IList<Vector3> roads)
		{
			GroundCorridorSession groundCorridorSession = Session(wave);
			groundCorridorSession.Roads.Clear();
			if (roads != null)
			{
				for (int i = 0; i < roads.Count && i < 256; i++)
				{
					groundCorridorSession.Roads.Add(roads[i]);
				}
			}
		}

		public static void Initial(InvasionWaveController wave, double now)
		{
			InvasionWaveController.GroundCorridorDriver.Initial(wave, now);
		}
	}
}
