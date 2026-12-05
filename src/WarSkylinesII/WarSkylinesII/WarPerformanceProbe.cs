using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace WarSkylinesII
{
	internal static class WarPerformanceProbe
	{
		internal struct Scope : IDisposable
		{
			private readonly string _category;

			private readonly double _thresholdMilliseconds;

			private readonly long _startedAt;

			internal Scope(string category, double thresholdMilliseconds)
			{
				_category = category;
				_thresholdMilliseconds = thresholdMilliseconds;
				_startedAt = Stopwatch.GetTimestamp();
			}

			public void Dispose()
			{
				long timestamp = Stopwatch.GetTimestamp();
				double num = (double)(timestamp - _startedAt) * TimestampToMilliseconds;
				if (num < _thresholdMilliseconds)
				{
					return;
				}
				lock (Sync)
				{
					if (LastReportTicks.TryGetValue(_category, out var value) && timestamp - value < ReportCooldownTicks)
					{
						return;
					}
					LastReportTicks[_category] = timestamp;
				}
				WarLog.Warn("WSII PERF SPIKE: " + _category + " " + num.ToString("0.0", CultureInfo.InvariantCulture) + " ms");
			}
		}

		private const double DefaultThresholdMilliseconds = 4.0;

		private const double ReportCooldownSeconds = 10.0;

		private static readonly object Sync = new object();

		private static readonly Dictionary<string, long> LastReportTicks = new Dictionary<string, long>();

		private static readonly double TimestampToMilliseconds = 1000.0 / (double)Stopwatch.Frequency;

		private static readonly long ReportCooldownTicks = (long)(10.0 * (double)Stopwatch.Frequency);

		internal static Scope Measure(string category, double thresholdMilliseconds = 4.0)
		{
			return new Scope(category, thresholdMilliseconds);
		}
	}
}
