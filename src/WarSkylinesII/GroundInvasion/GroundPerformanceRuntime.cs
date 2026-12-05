using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace GroundInvasion
{
	public static class GroundPerformanceRuntime
	{
		private sealed class Counter
		{
			internal long Calls;

			internal long Ticks;

			internal long Peak;

			internal long Expanded;
		}

		private static readonly Counter[] Counters = new Counter[3]
		{
			new Counter(),
			new Counter(),
			new Counter()
		};

		public static bool Enabled = true;

		public static long Start()
		{
			if (!Enabled)
			{
				return 0L;
			}
			return Stopwatch.GetTimestamp();
		}

		public static void Record(int kind, long started, [Optional] int expanded)
		{
			if (started != 0L && kind >= 0 && kind < Counters.Length)
			{
				long num = Math.Max(0L, Stopwatch.GetTimestamp() - started);
				Counter counter = Counters[kind];
				Interlocked.Increment(ref counter.Calls);
				Interlocked.Add(ref counter.Ticks, num);
				Interlocked.Add(ref counter.Expanded, Math.Max(0, expanded));
				long num2;
				do
				{
					num2 = Interlocked.Read(ref counter.Peak);
				}
				while (num2 < num && Interlocked.CompareExchange(ref counter.Peak, num, num2) != num2);
			}
		}

		public static bool EndRoute(bool result, long started, int expanded)
		{
			Record(0, started, expanded);
			return result;
		}

		public static bool EndSweep(bool result, long started)
		{
			Record(1, started, 0);
			return result;
		}

		public static GroundPerformanceSample Sample(int kind)
		{
			if (kind < 0 || kind >= Counters.Length)
			{
				throw new ArgumentOutOfRangeException("kind");
			}
			Counter counter = Counters[kind];
			return new GroundPerformanceSample
			{
				Calls = Interlocked.Read(ref counter.Calls),
				Ticks = Interlocked.Read(ref counter.Ticks),
				PeakTicks = Interlocked.Read(ref counter.Peak),
				ExpandedNodes = Interlocked.Read(ref counter.Expanded)
			};
		}

		public static void Reset()
		{
			Counter[] counters = Counters;
			foreach (Counter obj in counters)
			{
				Interlocked.Exchange(ref obj.Calls, 0L);
				Interlocked.Exchange(ref obj.Ticks, 0L);
				Interlocked.Exchange(ref obj.Peak, 0L);
				Interlocked.Exchange(ref obj.Expanded, 0L);
			}
		}
	}
}
