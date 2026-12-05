using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public sealed class EngagementWatchdog
	{
		private sealed class Entry
		{
			internal bool Armed;

			internal double WindowStarted;

			internal double Deadline;

			internal double LastHeldAt;

			internal readonly Dictionary<int, double> Rejected = new Dictionary<int, double>();
		}

		public const double RejectionSeconds = 30.0;

		public const double MinimumGraceSeconds = 12.0;

		private const double HoldGapSeconds = 2.0;

		private const int MaximumRejectedTargets = 128;

		private static readonly ConditionalWeakTable<GroundSimulation, EngagementWatchdog> Sessions = new ConditionalWeakTable<GroundSimulation, EngagementWatchdog>();

		private readonly Dictionary<int, Entry> entries = new Dictionary<int, Entry>();

		private static EngagementWatchdog Session(GroundSimulation simulation)
		{
			if (!Sessions.TryGetValue(simulation, out var value))
			{
				value = new EngagementWatchdog();
				Sessions.Add(simulation, value);
			}
			return value;
		}

		private Entry Get(int vehicleId)
		{
			if (!entries.TryGetValue(vehicleId, out var value))
			{
				entries.Add(vehicleId, value = new Entry());
			}
			return value;
		}

		public static bool IsRejected(GroundSimulation simulation, int vehicleId, int targetId)
		{
			if (simulation == null)
			{
				return false;
			}
			if (Sessions.TryGetValue(simulation, out var value) && value.entries.TryGetValue(vehicleId, out var value2) && value2.Rejected.TryGetValue(targetId, out var value3))
			{
				return value3 > simulation.SimulationTime;
			}
			return false;
		}

		public static void NoteShot(GroundSimulation simulation, GroundVehicle vehicle)
		{
			if (simulation != null && vehicle != null && vehicle.Team == GroundTeam.Invader)
			{
				Entry entry = Session(simulation).Get(vehicle.Id);
				if (entry.Armed)
				{
					entry.WindowStarted = simulation.SimulationTime;
					entry.Deadline = simulation.SimulationTime + Grace(vehicle);
				}
			}
		}

		public static void Forget(GroundSimulation simulation, int vehicleId)
		{
			if (simulation != null && Sessions.TryGetValue(simulation, out var value))
			{
				value.entries.Remove(vehicleId);
			}
		}

		public static double Grace(GroundVehicle vehicle)
		{
			WeaponDefinition definition = vehicle.Definition;
			double num = ((definition.TurretTurnSpeedDegrees > 0f) ? (180.0 / (double)definition.TurretTurnSpeedDegrees) : 6.0);
			double num2 = ((definition.ElevationSpeedDegrees > 0f) ? (Math.Max(90f, definition.MaxElevationDegrees - definition.MinElevationDegrees) / definition.ElevationSpeedDegrees) : 3f);
			double num3 = num + num2 + (double)definition.RecoilKickSeconds + (double)definition.RecoilReturnSeconds + 2.0;
			return Math.Max(12.0, (double)vehicle.Weapon.ReloadRemaining + num3);
		}

		public static string Poll(GroundSimulation simulation, InvasionWaveController waves)
		{
			if (simulation == null || waves == null)
			{
				return null;
			}
			EngagementWatchdog engagementWatchdog = Session(simulation);
			double simulationTime = simulation.SimulationTime;
			string text = null;
			foreach (GroundUnitMotion unit in waves.Units)
			{
				GroundVehicle vehicle = unit.Vehicle;
				if (unit.Outcome != GroundUnitOutcome.Moving || vehicle == null || vehicle.Team != GroundTeam.Invader || vehicle.Health <= 0f || vehicle.MobilityDisabled)
				{
					continue;
				}
				Entry entry = engagementWatchdog.Get(vehicle.Id);
				if (!unit.HoldPosition || vehicle.Target == null)
				{
					if (simulationTime - entry.LastHeldAt > 2.0)
					{
						entry.Armed = false;
					}
					continue;
				}
				int entityId = vehicle.Target.EntityId;
				if (!entry.Armed || simulationTime - entry.LastHeldAt > 2.0)
				{
					entry.Armed = true;
					entry.WindowStarted = simulationTime;
					entry.Deadline = simulationTime + Grace(vehicle);
				}
				entry.LastHeldAt = simulationTime;
				if (!(simulationTime < entry.Deadline))
				{
					Prune(entry, simulationTime);
					entry.Rejected[entityId] = simulationTime + 30.0;
					vehicle.Trigger = false;
					vehicle.Target = null;
					waves.SetHold(vehicle.Id, hold: false);
					entry.Armed = false;
					string text2 = "GROUND ENGAGEMENT RELEASE: vehicle #" + vehicle.Id + " target #" + entityId + "; no actual shot for " + (simulationTime - entry.WindowStarted).ToString("F1", CultureInfo.InvariantCulture) + " simulation seconds; target skipped for 30 seconds; route released.";
					text = ((text == null) ? text2 : (text + Environment.NewLine + text2));
				}
			}
			return text;
		}

		private static void Prune(Entry entry, double now)
		{
			List<int> list = new List<int>();
			int key = 0;
			double num = double.PositiveInfinity;
			foreach (KeyValuePair<int, double> item in entry.Rejected)
			{
				if (item.Value <= now)
				{
					list.Add(item.Key);
				}
				if (item.Value < num)
				{
					key = item.Key;
					num = item.Value;
				}
			}
			foreach (int item2 in list)
			{
				entry.Rejected.Remove(item2);
			}
			if (entry.Rejected.Count >= 128)
			{
				entry.Rejected.Remove(key);
			}
		}
	}
}
