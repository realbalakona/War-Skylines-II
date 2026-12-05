using System.Collections.Generic;
using System.Threading;
using WarSkylinesII.Core;

namespace WarSkylinesII.UI
{
	public static class UiTelemetryRevision
	{
		private static int _alerts;

		private static int _defense;

		private static int _attack;

		private static int _launcher;

		private static int _persistence;

		private static int _production;

		private static readonly object ThreatSync = new object();

		private static readonly HashSet<int> ActiveThreatIds = new HashSet<int>();

		public static int Alerts => _alerts;

		public static int Defense => _defense;

		public static int Attack => _attack;

		public static int Launcher => _launcher;

		public static int Persistence => _persistence;

		public static int Production => _production;

		public static int ActiveThreatCount
		{
			get
			{
				lock (ThreatSync)
				{
					return ActiveThreatIds.Count;
				}
			}
		}

		public static void MarkAlerts()
		{
			Interlocked.Increment(ref _alerts);
		}

		public static void MarkDefense()
		{
			Interlocked.Increment(ref _defense);
		}

		public static void MarkAttack()
		{
			Interlocked.Increment(ref _attack);
		}

		public static void MarkLauncher()
		{
			Interlocked.Increment(ref _launcher);
			Interlocked.Increment(ref _persistence);
		}

		public static void MarkPersistence()
		{
			Interlocked.Increment(ref _persistence);
		}

		public static void MarkProduction()
		{
			Interlocked.Increment(ref _production);
		}

		public static void ResetThreatActivity()
		{
			bool flag;
			lock (ThreatSync)
			{
				flag = ActiveThreatIds.Count != 0;
				ActiveThreatIds.Clear();
			}
			if (flag)
			{
				MarkAlerts();
				MarkLauncher();
			}
		}

		public static void RegisterExistingThreat(int runtimeId)
		{
			if (runtimeId <= 0)
			{
				return;
			}
			lock (ThreatSync)
			{
				ActiveThreatIds.Add(runtimeId);
			}
		}

		public static void OnWarEvent(WarEvent evt)
		{
			switch (evt.Type)
			{
			case WarEventType.ThreatSpawned:
				lock (ThreatSync)
				{
					bool flag2 = ActiveThreatIds.Count != 0;
					ActiveThreatIds.Add(evt.SubjectId);
					if (!flag2 && ActiveThreatIds.Count != 0)
					{
						MarkAlerts();
						MarkLauncher();
					}
					break;
				}
			case WarEventType.ThreatDestroyed:
			case WarEventType.ThreatEscaped:
				lock (ThreatSync)
				{
					bool flag = ActiveThreatIds.Count != 0;
					ActiveThreatIds.Remove(evt.SubjectId);
					if (flag && ActiveThreatIds.Count == 0)
					{
						MarkAlerts();
						MarkLauncher();
					}
					break;
				}
			case WarEventType.StrategicHit:
				MarkAlerts();
				break;
			case WarEventType.ResupplyCompleted:
				MarkDefense();
				break;
			case WarEventType.DefenseDestroyed:
				MarkDefense();
				MarkAlerts();
				break;
			case WarEventType.WaveStarted:
				MarkAttack();
				MarkAlerts();
				MarkLauncher();
				break;
			case WarEventType.WaveEnded:
				MarkAttack();
				MarkAlerts();
				MarkDefense();
				MarkLauncher();
				break;
			case WarEventType.ThreatDetected:
			case WarEventType.ThreatTracked:
			case WarEventType.ThreatClassified:
			case WarEventType.WeaponFired:
			case WarEventType.InterceptContact:
				break;
			}
		}
	}
}
