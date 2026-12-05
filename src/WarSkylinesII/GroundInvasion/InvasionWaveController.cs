using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public sealed partial class InvasionWaveController
	{
		internal static class GroundApproachNavigator
		{
			public static Vector3 Goal(InvasionWaveController waves, GroundUnitMotion unit, Vector3 original)
			{
				GroundApproachState groundApproachState = GroundApproachRuntime.State(unit);
				if (!groundApproachState.Active)
				{
					return original;
				}
				return groundApproachState.Goal;
			}

			public static float ArrivalRadius(float original, GroundUnitMotion unit)
			{
				if (!GroundApproachRuntime.State(unit).Active)
				{
					return original;
				}
				return -1f;
			}

			private static double Distance(Vector3 a, Vector3 b)
			{
				return GridRoutePlanner.HorizontalDistance(a, b);
			}

			private static bool Find(InvasionWaveController waves, GroundApproachSession session, Vector3 start, Vector3 goal, float radius, out List<Vector3> route)
			{
				session.RouteCalls++;
				bool result = waves.planner.TryFindRoute(start, goal, radius, out route, 2048);
				session.ExpandedNodes += waves.planner.LastExpandedNodes;
				return result;
			}

			private static void Restore(InvasionWaveController waves, GroundUnitMotion unit, GroundApproachState s)
			{
				GroundRouteRestoreDriver.Restore(waves, unit, s);
			}

			private static int Reservations(GroundApproachSession session, GroundUnitMotion unit, int id)
			{
				int num = 0;
				foreach (GroundUnitMotion item in session.Assigned)
				{
					if (item != unit && item.Outcome == GroundUnitOutcome.Moving)
					{
						GroundApproachState groundApproachState = GroundApproachRuntime.State(item);
						if (groundApproachState.Active && groundApproachState.TargetId == id)
						{
							num++;
						}
					}
				}
				return num;
			}

			private static bool OccupiedGoal(GroundApproachSession session, GroundUnitMotion unit, Vector3 goal)
			{
				foreach (GroundUnitMotion item in session.Assigned)
				{
					if (item != unit && item.Outcome == GroundUnitOutcome.Moving)
					{
						GroundApproachState groundApproachState = GroundApproachRuntime.State(item);
						if (groundApproachState.Active && Distance(goal, groundApproachState.Goal) < (double)(unit.Movement.Radius + item.Movement.Radius + 3f))
						{
							return true;
						}
					}
				}
				return false;
			}

			public static void Update(InvasionWaveController waves, GroundUnitMotion unit, IList<GroundApproachTarget> candidates, double now, float firingRange, GroundTargetClass currentClass, Func<Vector3, GroundApproachTarget, bool> clear, IList<Vector3> roadPoints)
			{
				GroundTargetRouting.Update(waves, unit, candidates, now, firingRange, currentClass, clear, roadPoints);
			}

			public static void BeforeMove(InvasionWaveController waves, GroundUnitMotion unit, float dt)
			{
				GroundApproachState groundApproachState = GroundApproachRuntime.State(unit);
				if (!groundApproachState.Active || unit.HoldPosition || unit.Vehicle.Health <= 0f || unit.Vehicle.MobilityDisabled || unit.Route == null)
				{
					return;
				}
				unit.MotionState = "Approaching " + groundApproachState.Class;
				groundApproachState.NextCornerCheck -= dt;
				if (groundApproachState.NextCornerCheck > 0.0)
				{
					return;
				}
				groundApproachState.NextCornerCheck = 0.5;
				Vector3 hullPosition = unit.Vehicle.Mount.HullPosition;
				float num = Math.Min(2f, Math.Max(1f, unit.Movement.Radius * 0.3f));
				for (int i = 0; i < 2; i++)
				{
					if (unit.Waypoint >= unit.Route.Count - 1)
					{
						break;
					}
					if (Distance(hullPosition, unit.Route[unit.Waypoint]) > (double)num)
					{
						break;
					}
					if (!waves.planner.IsSegmentPassable(hullPosition, unit.Route[unit.Waypoint + 1], unit.Movement.Radius))
					{
						break;
					}
					unit.Waypoint++;
				}
			}
		}

		internal static class GroundCorridorDriver
		{
			private static double Distance(Vector3 a, Vector3 b)
			{
				return GridRoutePlanner.HorizontalDistance(a, b);
			}

			private static double Length(List<Vector3> route)
			{
				double num = 0.0;
				for (int i = 1; i < route.Count; i++)
				{
					num += Distance(route[i - 1], route[i]);
				}
				return num;
			}

			private static bool Leg(InvasionWaveController wave, GroundApproachSession counts, GroundCorridorSession s, Vector3 start, Vector3 goal, float radius, int budget, out List<Vector3> route)
			{
				s.PlannedCalls++;
				if (counts != null)
				{
					counts.RouteCalls++;
				}
				bool result = wave.planner.TryFindRoute(start, goal, radius, out route, budget);
				if (counts != null)
				{
					counts.ExpandedNodes += wave.planner.LastExpandedNodes;
				}
				return result;
			}

			public static bool Find(InvasionWaveController wave, GroundApproachSession counts, Vector3 start, Vector3 goal, float radius, out List<Vector3> route, GroundUnitMotion unit)
			{
				GroundCorridorSession groundCorridorSession = GroundCorridorRuntime.Session(wave);
				route = null;
				int num = unit.Vehicle.Id % 3 - 1;
				double num2 = Distance(start, goal);
				Vector3 value = goal - start;
				value.Y = 0f;
				if (num != 0 && num2 > 45.0 && groundCorridorSession.Roads.Count > 0)
				{
					value = Vector3.Normalize(value);
					Vector3 vector = new Vector3(value.Z, 0f, 0f - value.X);
					Vector3 vector2 = Vector3.Zero;
					double num3 = double.MaxValue;
					bool flag = false;
					foreach (Vector3 road in groundCorridorSession.Roads)
					{
						Vector3 vector3 = road - start;
						float num4 = Vector3.Dot(vector3, value);
						float num5 = Vector3.Dot(vector3, vector) * (float)num;
						if ((double)num4 < num2 * 0.2 || (double)num4 > num2 * 0.8 || num5 < radius * 2f + 3f || (double)num5 > Math.Min(90.0, num2 * 0.55) || !wave.planner.TrySamplePassable(road, radius, out var _))
						{
							continue;
						}
						double num6 = Distance(start, road) + Distance(road, goal);
						if (!(num6 > num2 * 1.45 + 20.0))
						{
							double num7 = num6 + Math.Abs((double)num5 - Math.Min(35.0, num2 * 0.25)) * 0.4;
							if (num7 < num3)
							{
								num3 = num7;
								vector2 = road;
								flag = true;
							}
						}
					}
					if (flag)
					{
						if (Leg(wave, counts, groundCorridorSession, start, vector2, radius, 512, out var route2) && Leg(wave, counts, groundCorridorSession, vector2, goal, radius, 512, out var route3))
						{
							List<Vector3> list = new List<Vector3>(route2);
							for (int i = 1; i < route3.Count; i++)
							{
								list.Add(route3[i]);
							}
							if (Length(list) <= num2 * 1.6 + 40.0)
							{
								route = list;
								groundCorridorSession.AlternativeRoutes++;
								return true;
							}
						}
						groundCorridorSession.FallbackRoutes++;
						return Leg(wave, counts, groundCorridorSession, start, goal, radius, 1024, out route);
					}
				}
				return Leg(wave, counts, groundCorridorSession, start, goal, radius, 2048, out route);
			}

			public static void Initial(InvasionWaveController wave, double now)
			{
				if (wave.State != InvasionWaveState.Active)
				{
					return;
				}
				GroundCorridorSession groundCorridorSession = GroundCorridorRuntime.Session(wave);
				if (now < groundCorridorSession.NextInitial || groundCorridorSession.Roads.Count == 0)
				{
					return;
				}
				HashSet<GroundVehicle> live = new HashSet<GroundVehicle>();
				foreach (GroundUnitMotion unit in wave.Units)
				{
					if (unit.Outcome == GroundUnitOutcome.Moving)
					{
						live.Add(unit.Vehicle);
					}
				}
				groundCorridorSession.Initialized.RemoveWhere((GroundVehicle v) => !live.Contains(v));
				foreach (GroundUnitMotion unit2 in wave.Units)
				{
					GroundVehicle vehicle = unit2.Vehicle;
					if (unit2.Outcome == GroundUnitOutcome.Moving && !(vehicle.Health <= 0f) && !vehicle.MobilityDisabled && !unit2.HoldPosition && !groundCorridorSession.Initialized.Contains(vehicle) && !GroundApproachRuntime.State(unit2).Active)
					{
						groundCorridorSession.Initialized.Add(vehicle);
						groundCorridorSession.NextInitial = now + 0.5;
						if (Find(wave, null, vehicle.Mount.HullPosition, wave.objective, unit2.Movement.Radius, out var route, unit2) && route.Count >= 2)
						{
							unit2.Route = route;
							unit2.Waypoint = 1;
							unit2.ShortcutWaypoint = -1;
							unit2.RecoverySeconds = 0f;
							unit2.RepathSeconds = 0f;
						}
						break;
					}
				}
			}
		}

		internal static class GroundRaidDriver
		{
			private static double Distance(Vector3 a, Vector3 b)
			{
				return GridRoutePlanner.HorizontalDistance(a, b);
			}

			public static bool SuppressRemoval(InvasionWaveController wave, GroundUnitMotion unit, GroundUnitOutcome outcome)
			{
				if (GroundArtilleryStaging.CanExpire(unit, outcome))
				{
					return false;
				}
				GroundRaidUnit groundRaidUnit = GroundRaidRuntime.State(unit);
				if (groundRaidUnit == null)
				{
					return false;
				}
				if (outcome != GroundUnitOutcome.Arrived && outcome != GroundUnitOutcome.Blocked && outcome != GroundUnitOutcome.TimedOut)
				{
					return false;
				}
				unit.Speed = 0f;
				unit.Vehicle.Mount.HullVelocity = Vector3.Zero;
				unit.StallSeconds = 0f;
				unit.RecoverySeconds = 0f;
				if (outcome == GroundUnitOutcome.Blocked)
				{
					groundRaidUnit.AttackBlocked = !groundRaidUnit.Session.Retreating;
					groundRaidUnit.HasRoute = false;
					groundRaidUnit.NextRetry = wave.simulation.SimulationTime + 5.0;
					unit.MotionState = (groundRaidUnit.Session.Retreating ? "Retreat blocked; retrying" : "Approach blocked; retrying");
				}
				return true;
			}

			private static bool AtEdge(GroundRaidUnit state)
			{
				Vector3 hullPosition = state.Unit.Vehicle.Mount.HullPosition;
				GroundRaidBounds bounds = state.Session.Bounds;
				float num = state.Unit.Movement.Radius + 6f;
				return Math.Min(Math.Min(hullPosition.X - bounds.MinX, bounds.MaxX - hullPosition.X), Math.Min(hullPosition.Z - bounds.MinZ, bounds.MaxZ - hullPosition.Z)) <= num;
			}

			private static Vector3 Exit(GroundRaidUnit state)
			{
				GroundRaidBounds bounds = state.Session.Bounds;
				float num = state.Unit.Movement.Radius + 4f;
				float x = Math.Max(bounds.MinX + num, Math.Min(bounds.MaxX - num, state.Spawn.X));
				float z = Math.Max(bounds.MinZ + num, Math.Min(bounds.MaxZ - num, state.Spawn.Z));
				List<Vector3> list = new List<Vector3>
				{
					new Vector3(bounds.MinX + num, 0f, z),
					new Vector3(bounds.MaxX - num, 0f, z),
					new Vector3(x, 0f, bounds.MinZ + num),
					new Vector3(x, 0f, bounds.MaxZ - num)
				};
				list.Sort((Vector3 a, Vector3 c) => Distance(state.Spawn, a).CompareTo(Distance(state.Spawn, c)));
				return list[state.Failures / 3 % list.Count];
			}

			private static bool Plan(InvasionWaveController wave, GroundRaidUnit state)
			{
				GroundRaidSession session = state.Session;
				GroundUnitMotion unit = state.Unit;
				Vector3 hullPosition = unit.Vehicle.Mount.HullPosition;
				state.Exit = Exit(state);
				Vector3 value = state.Exit - hullPosition;
				value.Y = 0f;
				float num = value.Length();
				if (num < 0.001f)
				{
					return false;
				}
				value /= num;
				int num2 = 2;
				float[] array = new float[5]
				{
					0f,
					(unit.Vehicle.Id % 2 == 0) ? 30 : (-30),
					(unit.Vehicle.Id % 2 == 0) ? (-45) : 45,
					70f,
					-70f
				};
				foreach (float num3 in array)
				{
					Vector3 vector = ((num <= 350f) ? state.Exit : (hullPosition + Vector3.Transform(value, Quaternion.CreateFromAxisAngle(Vector3.UnitY, num3 * MathF.PI / 180f)) * 350f));
					if (wave.planner.TrySamplePassable(vector, unit.Movement.Radius, out var _))
					{
						if (num2-- <= 0)
						{
							break;
						}
						session.RouteCalls++;
						bool flag = wave.planner.TryFindRoute(hullPosition, vector, unit.Movement.Radius, out var route, 2048);
						session.ExpandedNodes += wave.planner.LastExpandedNodes;
						if (flag && route != null && route.Count >= 2)
						{
							unit.Route = route;
							unit.Waypoint = 1;
							unit.ShortcutWaypoint = -1;
							unit.StallSeconds = 0f;
							unit.Repaths = 0;
							unit.RecoverySeconds = 0f;
							unit.RepathSeconds = 0f;
							state.Leg = route[route.Count - 1];
							state.HasRoute = true;
							state.AttackBlocked = false;
							return true;
						}
						if (num <= 350f)
						{
							break;
						}
					}
				}
				state.Failures++;
				return false;
			}

			internal static void Retreat(InvasionWaveController wave, GroundRaidUnit state, float dt)
			{
				GroundUnitMotion unit = state.Unit;
				GroundVehicle vehicle = unit.Vehicle;
				GroundRaidSession session = state.Session;
				double simulationTime = wave.simulation.SimulationTime;
				vehicle.Target = null;
				vehicle.Trigger = false;
				unit.HoldPosition = false;
				if (vehicle.MobilityDisabled)
				{
					vehicle.Mount.HullVelocity = Vector3.Zero;
					unit.Speed = 0f;
					unit.MotionState = "Retreat: immobilized";
					return;
				}
				if (AtEdge(state) && wave.planner.TrySamplePassable(vehicle.Mount.HullPosition, unit.Movement.Radius, out var _))
				{
					session.Exited++;
					wave.Remove(unit, GroundUnitOutcome.Exited);
					return;
				}
				float num = ((Distance(state.Leg, state.Exit) < 1.0) ? 1f : Math.Max(2f, unit.Movement.Radius * 0.5f));
				if (state.HasRoute && Distance(vehicle.Mount.HullPosition, state.Leg) < (double)num)
				{
					state.HasRoute = false;
				}
				if (!state.HasRoute)
				{
					vehicle.Mount.HullVelocity = Vector3.Zero;
					unit.Speed = 0f;
					unit.MotionState = "Retreat route pending";
					if (simulationTime < state.NextRetry || simulationTime < session.NextPlan)
					{
						return;
					}
					session.NextPlan = simulationTime + 0.5;
					state.NextRetry = simulationTime + 5.0;
					if (!Plan(wave, state))
					{
						unit.MotionState = "Retreat blocked; retrying";
						return;
					}
				}
				wave.Move(unit, dt);
				if (unit.Outcome == GroundUnitOutcome.Moving)
				{
					unit.MotionState = (state.HasRoute ? "Retreating" : "Retreat blocked; retrying");
				}
			}

			public static bool Advance(InvasionWaveController wave, float dt, bool paused)
			{
				return GroundArrivalDriver.Advance(wave, dt, paused);
			}
		}

		internal static class GroundSpawnEventBridge
		{
			public static void Raise(InvasionWaveController wave, GroundVehicle vehicle)
			{
				wave.VehicleSpawned?.Invoke(vehicle);
			}
		}

		internal static class GroundSpawnDriver
		{
			private sealed class Slot
			{
				internal ArmorClass Armor;

				internal GroundMovementSettings Movement;

				internal List<Vector3> Route;
			}

			private static double Distance(Vector3 a, Vector3 b)
			{
				return GridRoutePlanner.HorizontalDistance(a, b);
			}

			private static List<Vector3> Candidates(GroundSpawnSession session, Vector3 center, Vector3 objective, float step, InvasionWaveSettings settings)
			{
				List<Vector3> list = new List<Vector3> { center };
				Vector3 value = objective - center;
				value.Y = 0f;
				value = ((!(value.LengthSquared() < 0.01f)) ? Vector3.Normalize(value) : Vector3.UnitZ);
				List<Vector3> list2 = new List<Vector3>();
				foreach (Vector3 road in session.Roads)
				{
					if (Distance(center, road) <= (double)settings.SpawnSearchRadius)
					{
						list2.Add(road);
					}
				}
				list2.Sort((Vector3 a, Vector3 b) => Distance(center, a).CompareTo(Distance(center, b)));
				for (int num = 0; num < Math.Min(8, list2.Count); num++)
				{
					list.Add(list2[num]);
				}
				Vector3 vector = value;
				if (list2.Count > 1)
				{
					Vector3 value2 = list2[1] - list2[0];
					value2.Y = 0f;
					if (value2.LengthSquared() > 1f)
					{
						vector = Vector3.Normalize(value2);
					}
				}
				for (int num2 = 1; num2 <= 8; num2++)
				{
					float num3 = (float)((num2 + 1) / 2 * ((num2 % 2 == 1) ? 1 : (-1))) * step;
					list.Add(center + vector * num3);
					if (Vector3.Dot(vector, value) < 0.98f)
					{
						list.Add(center + value * num3);
					}
				}
				int num4 = 0;
				while (list.Count < settings.MaximumSpawnCandidates)
				{
					double num5 = (double)num4 * 2.399963229728653;
					float num6 = step * 0.6f * (float)Math.Sqrt(++num4);
					list.Add(center + new Vector3((float)Math.Cos(num5) * num6, 0f, (float)Math.Sin(num5) * num6));
				}
				if (list.Count > settings.MaximumSpawnCandidates)
				{
					list.RemoveRange(settings.MaximumSpawnCandidates, list.Count - settings.MaximumSpawnCandidates);
				}
				return list;
			}

			private static bool Attach(InvasionWaveController wave, Vector3 point, float radius, IList<Slot> slots, out List<Vector3> route)
			{
				route = null;
				foreach (Slot slot in slots)
				{
					if (radius > slot.Movement.Radius || Distance(point, slot.Route[0]) > 80.0)
					{
						continue;
					}
					for (int i = 1; i < Math.Min(slot.Route.Count, 5); i++)
					{
						if (wave.planner.IsSegmentPassable(point, slot.Route[i], radius))
						{
							route = new List<Vector3> { point };
							for (int j = i; j < slot.Route.Count; j++)
							{
								route.Add(slot.Route[j]);
							}
							return true;
						}
					}
				}
				return false;
			}

			public static bool TryStart(InvasionWaveController wave, Vector3 center, Vector3 objective, out bool success)
			{
				success = false;
				GroundSpawnSession groundSpawnSession = GroundSpawnRuntime.Session(wave);
				if (groundSpawnSession == null)
				{
					return false;
				}
				if (!GroundApproachRuntime.Finite(center) || !GroundApproachRuntime.Finite(objective))
				{
					throw new ArgumentOutOfRangeException("spawn/objective");
				}
				wave.settings.Validate();
				wave.LastStartFailure = "";
				if (wave.State != InvasionWaveState.Ready)
				{
					wave.LastStartFailure = "A wave or its cooldown is already active.";
					return true;
				}
				InvasionWaveSettings settings = wave.settings;
				int num = settings.HeavyCount + settings.LightCount;
				GroundSpawnReport groundSpawnReport = (groundSpawnSession.Last = new GroundSpawnReport
				{
					Requested = num
				});
				List<Slot> list = new List<Slot>();
				int num2 = Math.Max(1, settings.MaximumRouteAttempts / num);
				int num3 = Math.Max(1, settings.MaximumPlanningNodesPerWave / num);
				for (int i = 0; i < num; i++)
				{
					ArmorClass armorClass = ((i >= settings.HeavyCount) ? ArmorClass.Light : ArmorClass.Heavy);
					GroundMovementSettings groundMovementSettings = ((armorClass == ArmorClass.Heavy) ? settings.HeavyMovement : settings.LightMovement);
					float step = 2f * Math.Max(settings.HeavyMovement.Radius, settings.LightMovement.Radius) + settings.SpawnSeparation;
					Slot slot = null;
					int num4 = 0;
					int num5 = 0;
					foreach (Vector3 item in Candidates(groundSpawnSession, center, objective, step, settings))
					{
						if (Distance(item, center) > (double)settings.SpawnSearchRadius || Distance(item, objective) <= (double)(settings.ArrivalRadius + groundMovementSettings.Radius))
						{
							continue;
						}
						bool flag = true;
						foreach (Slot item2 in list)
						{
							if (Distance(item, item2.Route[0]) < (double)(groundMovementSettings.Radius + item2.Movement.Radius + settings.SpawnSeparation))
							{
								flag = false;
								break;
							}
						}
						if (!flag)
						{
							groundSpawnReport.Separated++;
							continue;
						}
						if (!wave.planner.TrySamplePassable(item, groundMovementSettings.Radius, out var sample))
						{
							if (sample.IsWater)
							{
								groundSpawnReport.Water++;
							}
							else if (sample.IsBuilding)
							{
								groundSpawnReport.Buildings++;
							}
							else if (sample.SlopeDegrees > settings.Navigation.MaximumSlopeDegrees)
							{
								groundSpawnReport.Slopes++;
							}
							else
							{
								groundSpawnReport.Terrain++;
							}
							continue;
						}
						Vector3 vector = new Vector3(item.X, sample.Height, item.Z);
						if (Attach(wave, vector, groundMovementSettings.Radius, list, out var route))
						{
							slot = new Slot
							{
								Armor = armorClass,
								Movement = groundMovementSettings,
								Route = route
							};
							break;
						}
						if (num4 < num2 && groundSpawnReport.Routes < settings.MaximumRouteAttempts && num5 < num3 && groundSpawnReport.ExpandedNodes < settings.MaximumPlanningNodesPerWave)
						{
							int expansionBudget = Math.Min(num3 - num5, settings.MaximumPlanningNodesPerWave - groundSpawnReport.ExpandedNodes);
							num4++;
							groundSpawnReport.Routes++;
							bool flag2 = wave.planner.TryFindRoute(vector, objective, groundMovementSettings.Radius, out route, expansionBudget);
							int lastExpandedNodes = wave.planner.LastExpandedNodes;
							num5 += lastExpandedNodes;
							groundSpawnReport.ExpandedNodes += lastExpandedNodes;
							if (flag2)
							{
								slot = new Slot
								{
									Armor = armorClass,
									Movement = groundMovementSettings,
									Route = route
								};
								break;
							}
						}
					}
					if (slot == null)
					{
						groundSpawnReport.Skipped++;
					}
					else
					{
						list.Add(slot);
					}
				}
				if (list.Count == 0)
				{
					wave.LastStartFailure = "No safe units deployed. " + groundSpawnReport.Summary;
					return true;
				}
				wave.units.Clear();
				try
				{
					foreach (Slot item3 in list)
					{
						while (wave.nextId > 0 && wave.simulation.FindVehicle(wave.nextId) != null)
						{
							wave.nextId = ((wave.nextId != int.MaxValue) ? (wave.nextId + 1) : 0);
						}
						if (wave.nextId <= 0)
						{
							throw new InvalidOperationException("Ground vehicle ID space exhausted.");
						}
						int nextId = wave.nextId;
						wave.nextId = ((nextId != int.MaxValue) ? (nextId + 1) : 0);
						GroundVehicle groundVehicle = wave.factory(nextId, item3.Armor);
						if (groundVehicle == null || groundVehicle.Id != nextId || groundVehicle.Armor != item3.Armor)
						{
							throw new InvalidOperationException("Vehicle factory returned incompatible vehicle.");
						}
						GroundUnitMotion groundUnitMotion = new GroundUnitMotion
						{
							Vehicle = groundVehicle,
							Movement = item3.Movement,
							Route = item3.Route,
							Waypoint = 1,
							Outcome = GroundUnitOutcome.Moving
						};
						groundVehicle.Mount.HullPosition = item3.Route[0] + Vector3.UnitY * item3.Movement.RideHeight;
						groundVehicle.Mount.HullVelocity = Vector3.Zero;
						Vector3 vector2 = item3.Route[1] - item3.Route[0];
						groundUnitMotion.Yaw = (float)Math.Atan2(vector2.X, vector2.Z);
						groundVehicle.Mount.HullRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, groundUnitMotion.Yaw);
						groundUnitMotion.ProgressPosition = groundVehicle.Mount.HullPosition;
						wave.simulation.AddVehicle(groundVehicle);
						wave.units.Add(groundUnitMotion);
						if (item3.Armor == ArmorClass.Heavy)
						{
							groundSpawnReport.Heavy++;
						}
						else
						{
							groundSpawnReport.Light++;
						}
					}
				}
				catch
				{
					foreach (GroundUnitMotion unit in wave.units)
					{
						wave.simulation.RemoveVehicle(unit.Vehicle.Id);
					}
					wave.units.Clear();
					groundSpawnReport.Heavy = (groundSpawnReport.Light = 0);
					throw;
				}
				wave.objective = objective;
				wave.waveAge = 0f;
				wave.State = InvasionWaveState.Active;
				if (groundSpawnReport.Skipped > 0)
				{
					wave.LastStartFailure = groundSpawnReport.Summary;
				}
				try
				{
					foreach (GroundUnitMotion unit2 in wave.units)
					{
						GroundSpawnEventBridge.Raise(wave, unit2.Vehicle);
					}
				}
				catch
				{
					foreach (GroundUnitMotion unit3 in wave.units)
					{
						wave.simulation.RemoveVehicle(unit3.Vehicle.Id);
					}
					wave.units.Clear();
					wave.State = InvasionWaveState.Ready;
					groundSpawnReport.Heavy = (groundSpawnReport.Light = 0);
					throw;
				}
				success = true;
				return true;
			}
		}

		internal static class GroundBattleIdentity
		{
			public static InvasionWaveSettings Continue(InvasionWaveSettings settings, InvasionWaveController previous)
			{
				if (settings == null)
				{
					throw new ArgumentNullException("settings");
				}
				if (previous == null)
				{
					return settings;
				}
				if (previous.nextId <= 0)
				{
					throw new InvalidOperationException("Ground vehicle IDs exhausted. Reload the city before starting another battle.");
				}
				settings.FirstVehicleId = previous.nextId;
				return settings;
			}
		}

		private readonly GroundSimulation simulation;

		private readonly Func<int, ArmorClass, GroundVehicle> factory;

		private readonly InvasionWaveSettings settings;

		private readonly GridRoutePlanner planner;

		private readonly IGroundTerrain terrainForRoutes;

		private readonly List<GroundUnitMotion> units = new List<GroundUnitMotion>();

		private readonly IReadOnlyList<GroundUnitMotion> readOnlyUnits;

		private Vector3 objective;

		private float waveAge;

		private int nextId;

		public IReadOnlyList<GroundUnitMotion> Units => readOnlyUnits;

		// Fix57: tactics need the simulation the wave fights in.
		internal GroundSimulation Simulation => simulation;

		public InvasionWaveState State { get; private set; }

		public InvasionWaveResult LastResult { get; private set; }

		public string LastStartFailure { get; private set; }

		public float CooldownRemaining { get; private set; }

		public int ActiveUnitCount
		{
			get
			{
				int num = 0;
				foreach (GroundUnitMotion unit in units)
				{
					if (unit.Outcome == GroundUnitOutcome.Moving)
					{
						num++;
					}
				}
				return num;
			}
		}

		public event Action<GroundVehicle> VehicleSpawned;

		public event Action<GroundVehicle, GroundUnitOutcome> VehicleRemoved;

		public event Action<InvasionWaveResult> WaveFinished;

		public InvasionWaveController(GroundSimulation simulation, IGroundTerrain terrain, Func<int, ArmorClass, GroundVehicle> factory, InvasionWaveSettings settings = null)
		{
			if (simulation == null)
			{
				throw new ArgumentNullException("simulation");
			}
			if (factory == null)
			{
				throw new ArgumentNullException("factory");
			}
			this.settings = settings ?? new InvasionWaveSettings();
			this.settings.Validate();
			this.simulation = simulation;
			this.factory = factory;
			nextId = this.settings.FirstVehicleId;
			planner = new GridRoutePlanner(terrain, this.settings.Navigation);
			terrainForRoutes = terrain;
			readOnlyUnits = units.AsReadOnly();
			State = InvasionWaveState.Ready;
			LastStartFailure = string.Empty;
		}

		public bool TryStartWave(Vector3 spawnCenter, Vector3 targetObjective)
		{
			if (GroundSpawnDriver.TryStart(this, spawnCenter, targetObjective, out var success))
			{
				return success;
			}
			PhysicsNumbers.Vector(spawnCenter, "spawnCenter");
			PhysicsNumbers.Vector(targetObjective, "targetObjective");
			settings.Validate();
			LastStartFailure = string.Empty;
			if (State != InvasionWaveState.Ready)
			{
				return Failed("A wave or its cooldown is still active.");
			}
			List<GroundUnitMotion> list = new List<GroundUnitMotion>();
			int num = 0;
			int num2 = 0;
			int num3 = settings.HeavyCount + settings.LightCount;
			float num4 = 2f * Math.Max(settings.HeavyMovement.Radius, settings.LightMovement.Radius) + settings.SpawnSeparation;
			for (int i = 0; i < num3; i++)
			{
				GroundMovementSettings groundMovementSettings = ((i < settings.HeavyCount || 1 == 0) ? settings.HeavyMovement : settings.LightMovement);
				GroundUnitMotion groundUnitMotion = null;
				for (int j = 0; j < settings.MaximumSpawnCandidates; j++)
				{
					Vector3 vector = spawnCenter + Spiral(j) * num4;
					if (GridRoutePlanner.HorizontalDistance(vector, spawnCenter) > (double)settings.SpawnSearchRadius || GridRoutePlanner.HorizontalDistance(vector, targetObjective) <= (double)(settings.ArrivalRadius + groundMovementSettings.Radius))
					{
						continue;
					}
					bool flag = true;
					foreach (GroundUnitMotion item in list)
					{
						if (GridRoutePlanner.HorizontalDistance(vector, item.Route[0]) < (double)(groundMovementSettings.Radius + item.Movement.Radius + settings.SpawnSeparation))
						{
							flag = false;
							break;
						}
					}
					if (flag && planner.TrySamplePassable(vector, groundMovementSettings.Radius, out var _))
					{
						if (num >= settings.MaximumRouteAttempts || num2 >= settings.MaximumPlanningNodesPerWave)
						{
							return Failed("The bounded wave route-planning budget was exhausted; choose another approach.");
						}
						num++;
						bool flag2 = planner.TryFindRoute(vector, targetObjective, groundMovementSettings.Radius, out var route, settings.MaximumPlanningNodesPerWave - num2);
						num2 += planner.LastExpandedNodes;
						if (flag2)
						{
							groundUnitMotion = new GroundUnitMotion
							{
								Movement = groundMovementSettings,
								Route = route,
								Waypoint = 1,
								Outcome = GroundUnitOutcome.Moving
							};
							break;
						}
					}
				}
				if (groundUnitMotion == null)
				{
					return Failed("No separated dry, passable spawn with a bounded route to the objective.");
				}
				list.Add(groundUnitMotion);
			}
			units.Clear();
			try
			{
				for (int k = 0; k < list.Count; k++)
				{
					GroundUnitMotion groundUnitMotion2 = list[k];
					while (nextId > 0 && simulation.FindVehicle(nextId) != null)
					{
						nextId = ((nextId != int.MaxValue) ? (nextId + 1) : 0);
					}
					if (nextId <= 0)
					{
						throw new InvalidOperationException("Ground invasion vehicle ID space exhausted.");
					}
					int num5 = nextId;
					nextId = ((nextId != int.MaxValue) ? (nextId + 1) : 0);
					ArmorClass armorClass = ((k >= settings.HeavyCount) ? ArmorClass.Light : ArmorClass.Heavy);
					GroundVehicle groundVehicle = factory(num5, armorClass);
					if (groundVehicle == null || groundVehicle.Id != num5 || groundVehicle.Armor != armorClass)
					{
						throw new InvalidOperationException("Vehicle factory must return the requested ID and armor class.");
					}
					groundVehicle.Mount.HullPosition = groundUnitMotion2.Route[0] + Vector3.UnitY * groundUnitMotion2.Movement.RideHeight;
					groundVehicle.Mount.HullVelocity = Vector3.Zero;
					groundVehicle.Mount.HullRotation = PhysicsNumbers.UnitQuaternion(groundVehicle.Mount.HullRotation);
					Vector3 vector2 = groundUnitMotion2.Route[Math.Min(1, groundUnitMotion2.Route.Count - 1)] - groundUnitMotion2.Route[0];
					groundUnitMotion2.Yaw = (float)Math.Atan2(vector2.X, vector2.Z);
					groundUnitMotion2.Vehicle = groundVehicle;
					groundVehicle.Mount.HullRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, groundUnitMotion2.Yaw);
					groundUnitMotion2.ProgressPosition = groundVehicle.Mount.HullPosition;
					simulation.AddVehicle(groundVehicle);
					units.Add(groundUnitMotion2);
				}
			}
			catch
			{
				foreach (GroundUnitMotion unit in units)
				{
					simulation.RemoveVehicle(unit.Vehicle.Id);
				}
				units.Clear();
				throw;
			}
			objective = targetObjective;
			waveAge = 0f;
			State = InvasionWaveState.Active;
			foreach (GroundUnitMotion unit2 in units)
			{
				VehicleSpawned?.Invoke(unit2.Vehicle);
			}
			return true;
		}

		public bool SetHold(int vehicleId, bool hold)
		{
			foreach (GroundUnitMotion unit in units)
			{
				if (unit.Vehicle.Id == vehicleId && unit.Outcome == GroundUnitOutcome.Moving)
				{
					if (unit.HoldPosition != hold)
					{
						unit.HoldPosition = hold;
						unit.StallSeconds = 0f;
					}
					return true;
				}
			}
			return false;
		}

		public void Advance(float dt, bool paused = false)
		{
			if (GroundRaidDriver.Advance(this, dt, paused))
			{
				return;
			}
			PhysicsNumbers.Nonnegative(dt, "dt");
			if (dt > 10f)
			{
				throw new ArgumentOutOfRangeException("dt");
			}
			settings.Validate();
			if (paused || dt == 0f)
			{
				return;
			}
			double num = dt;
			while (num > 1E-09)
			{
				float num2 = (float)Math.Min(1.0 / 30.0, num);
				num -= (double)num2;
				if (State == InvasionWaveState.Cooldown)
				{
					CooldownRemaining = Math.Max(0f, CooldownRemaining - num2);
					if (CooldownRemaining <= 0f)
					{
						State = InvasionWaveState.Ready;
					}
				}
				else
				{
					if (State != InvasionWaveState.Active)
					{
						continue;
					}
					float num3 = Math.Min(num2, Math.Max(0f, settings.WaveTimeoutSeconds - waveAge));
					waveAge += num3;
					foreach (GroundUnitMotion unit in units)
					{
						if (unit.Outcome == GroundUnitOutcome.Moving)
						{
							Move(unit, num3);
						}
					}
					if (waveAge >= settings.WaveTimeoutSeconds)
					{
						foreach (GroundUnitMotion unit2 in units)
						{
							if (unit2.Outcome == GroundUnitOutcome.Moving)
							{
								Remove(unit2, GroundUnitOutcome.TimedOut);
							}
						}
					}
					if (ActiveUnitCount == 0)
					{
						Finish(cancelled: false);
					}
				}
			}
		}

		public void CancelWave()
		{
			GroundArtilleryCombat.Stop(this);
			if (State == InvasionWaveState.Active)
			{
				foreach (GroundUnitMotion unit in units)
				{
					if (unit.Outcome == GroundUnitOutcome.Moving)
					{
						Remove(unit, GroundUnitOutcome.Cancelled);
					}
				}
				Finish(cancelled: true);
			}
			units.Clear();
			planner.ClearCache();
			CooldownRemaining = 0f;
			State = InvasionWaveState.Ready;
		}

		private void Move(GroundUnitMotion unit, float dt)
		{
			GroundMotionDriver.Move(this, unit, dt);
		}

		private void Remove(GroundUnitMotion unit, GroundUnitOutcome outcome)
		{
			if (!GroundRaidDriver.SuppressRemoval(this, unit, outcome) && unit.Outcome == GroundUnitOutcome.Moving)
			{
				unit.Outcome = outcome;
				unit.Speed = 0f;
				unit.Vehicle.Mount.HullVelocity = Vector3.Zero;
				unit.Vehicle.Trigger = false;
				unit.Vehicle.Target = null;
				simulation.RemoveVehicle(unit.Vehicle.Id);
				VehicleRemoved?.Invoke(unit.Vehicle, outcome);
			}
		}

		private void Finish(bool cancelled)
		{
			GroundArtilleryCombat.Stop(this);
			GroundWaveSave.WaveFinished(this);
			InvasionWaveResult invasionWaveResult = new InvasionWaveResult
			{
				Spawned = units.Count,
				DurationSeconds = waveAge
			};
			foreach (GroundUnitMotion unit in units)
			{
				if (unit.Outcome == GroundUnitOutcome.Arrived)
				{
					invasionWaveResult.Arrived++;
				}
				else if (unit.Outcome == GroundUnitOutcome.Destroyed)
				{
					invasionWaveResult.Destroyed++;
				}
				else if (unit.Outcome == GroundUnitOutcome.Blocked)
				{
					invasionWaveResult.Blocked++;
				}
				else if (unit.Outcome == GroundUnitOutcome.TimedOut)
				{
					invasionWaveResult.TimedOut++;
				}
				else if (unit.Outcome == GroundUnitOutcome.Cancelled)
				{
					invasionWaveResult.Cancelled++;
				}
			}
			invasionWaveResult.Outcome = (cancelled ? InvasionWaveOutcome.Cancelled : ((invasionWaveResult.Arrived > 0) ? InvasionWaveOutcome.Breached : ((invasionWaveResult.TimedOut > 0) ? InvasionWaveOutcome.TimedOut : ((invasionWaveResult.Blocked > 0) ? InvasionWaveOutcome.Blocked : InvasionWaveOutcome.Repelled))));
			LastResult = GroundRaidRuntime.Finish(invasionWaveResult, this);
			CooldownRemaining = settings.CooldownSeconds;
			State = ((CooldownRemaining > 0f) ? InvasionWaveState.Cooldown : InvasionWaveState.Ready);
			WaveFinished?.Invoke(invasionWaveResult);
		}

		private bool Failed(string reason)
		{
			LastStartFailure = reason;
			return false;
		}

		private static float Wrap(float angle)
		{
			while ((double)angle > Math.PI)
			{
				angle -= MathF.PI * 2f;
			}
			while ((double)angle < -Math.PI)
			{
				angle += MathF.PI * 2f;
			}
			return angle;
		}

		private static Vector3 Spiral(int index)
		{
			if (index == 0)
			{
				return Vector3.Zero;
			}
			int num = (int)Math.Ceiling((Math.Sqrt((double)index + 1.0) - 1.0) / 2.0);
			int num2 = num * 2;
			int num3 = index - (2 * num - 1) * (2 * num - 1);
			if (num3 < num2)
			{
				return new Vector3(num, 0f, -num + 1 + num3);
			}
			num3 -= num2;
			if (num3 < num2)
			{
				return new Vector3(num - 1 - num3, 0f, num);
			}
			num3 -= num2;
			if (num3 < num2)
			{
				return new Vector3(-num, 0f, num - 1 - num3);
			}
			num3 -= num2;
			return new Vector3(-num + 1 + num3, 0f, -num);
		}
	}
}
