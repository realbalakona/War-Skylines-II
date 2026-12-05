using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public static class GroundRaidRuntime
	{
		private static readonly ConditionalWeakTable<InvasionWaveController, GroundRaidSession> Sessions = new ConditionalWeakTable<InvasionWaveController, GroundRaidSession>();

		private static readonly ConditionalWeakTable<GroundUnitMotion, GroundRaidUnit> Units = new ConditionalWeakTable<GroundUnitMotion, GroundRaidUnit>();

		private static readonly ConditionalWeakTable<InvasionWaveResult, GroundRaidResult> Results = new ConditionalWeakTable<InvasionWaveResult, GroundRaidResult>();

		public static GroundRaidSession Session(InvasionWaveController wave)
		{
			if (!Sessions.TryGetValue(wave, out var value))
			{
				return null;
			}
			return value;
		}

		public static GroundRaidUnit State(GroundUnitMotion unit)
		{
			if (!Units.TryGetValue(unit, out var value))
			{
				return null;
			}
			return value;
		}

		public static void Enable(InvasionWaveController wave, GroundRaidBounds bounds, double hours)
		{
			if (wave == null || bounds == null || !bounds.Valid || double.IsNaN(hours) || double.IsInfinity(hours) || hours < 0.0)
			{
				InvasionWaveController.GroundArrivalDriver.RaidClockAfterEnable(wave);
				return;
			}
			if (!Sessions.TryGetValue(wave, out var value))
			{
				value = new GroundRaidSession
				{
					LastHours = hours
				};
				Sessions.Add(wave, value);
			}
			value.Bounds = bounds;
			value.Hours = hours;
			if (wave.State == InvasionWaveState.Active && wave.Units.Count > 0)
			{
				if (value.FirstVehicle != wave.Units[0].Vehicle)
				{
					value.FirstVehicle = wave.Units[0].Vehicle;
					value.Units.Clear();
					value.ElapsedHours = 0.0;
					value.Retreating = false;
					value.Exited = 0;
					value.NextPlan = 0.0;
					value.LastHours = hours;
					foreach (GroundUnitMotion unit2 in wave.Units)
					{
						GroundRaidUnit groundRaidUnit = new GroundRaidUnit
						{
							Unit = unit2,
							Session = value,
							Spawn = unit2.Vehicle.Mount.HullPosition
						};
						Units.Remove(unit2);
						Units.Add(unit2, groundRaidUnit);
						value.Units.Add(groundRaidUnit);
					}
				}
				double num = hours - value.LastHours;
				if (num >= 0.0)
				{
					value.ElapsedHours += num;
				}
				if (value.ElapsedHours >= 2.0 && !value.Retreating)
				{
					value.Retreating = true;
					foreach (GroundRaidUnit unit3 in value.Units)
					{
						GroundUnitMotion unit = unit3.Unit;
						unit.Vehicle.Target = null;
						unit.Vehicle.Trigger = false;
						wave.SetHold(unit.Vehicle.Id, hold: false);
						unit3.HasRoute = false;
						unit3.AttackBlocked = false;
						unit3.NextRetry = 0.0;
						unit.StallSeconds = 0f;
						unit.Repaths = 0;
						unit.RecoverySeconds = 0f;
						unit.MotionState = (unit.Vehicle.MobilityDisabled ? "Retreat: immobilized" : "Retreating");
					}
				}
			}
			value.LastHours = hours;
			InvasionWaveController.GroundArrivalDriver.RaidClockAfterEnable(wave);
		}

		public static bool Retreating(InvasionWaveController wave)
		{
			return Session(wave)?.Retreating ?? false;
		}

		public static float ArrivalRadius(float original, GroundUnitMotion unit)
		{
			if (State(unit) == null)
			{
				return original;
			}
			return -1f;
		}

		public static Vector3 Goal(Vector3 original, GroundUnitMotion unit)
		{
			return InvasionWaveController.GroundArrivalDriver.Goal(original, unit);
		}

		public static int Exited(InvasionWaveResult result)
		{
			if (result == null || !Results.TryGetValue(result, out var value))
			{
				return 0;
			}
			return value.Exited;
		}

		public static InvasionWaveResult Finish(InvasionWaveResult result, InvasionWaveController wave)
		{
			GroundRaidSession groundRaidSession = Session(wave);
			if (groundRaidSession == null)
			{
				return result;
			}
			Results.Remove(result);
			Results.Add(result, new GroundRaidResult
			{
				Exited = groundRaidSession.Exited
			});
			if (groundRaidSession.Exited > 0 && result.Outcome != InvasionWaveOutcome.Cancelled)
			{
				result.Outcome = InvasionWaveOutcome.Withdrawn;
			}
			return result;
		}
	}
}
