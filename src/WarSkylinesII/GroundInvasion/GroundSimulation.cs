using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using WarSkylinesII.Optimization;

namespace GroundInvasion
{
	public sealed partial class GroundSimulation
	{
		internal sealed class FlyingRound
		{
			internal ProjectileState State;

			internal ProjectileDefinition Definition;

			internal int TargetId;

			internal GroundTeam Team;
		}

		private sealed class CombinedWorld : ICollisionWorld
		{
			internal readonly SimpleCollisionWorld Vehicles = new SimpleCollisionWorld();

			internal ICollisionWorld Environment;

			public bool Sweep(Vector3 start, Vector3 end, float radius, int ignoredId, out HitResult hit)
			{
				long started = GroundPerformanceRuntime.Start();
				HitResult hit2 = default;
				bool flag = SimpleCollisionWorld.GroundHitIndex.Sweep(Vehicles, start, end, radius, ignoredId, out var hit3);
				bool flag2 = Environment != null && Environment.Sweep(start, end, radius, ignoredId, out hit2);
				if (Environment == null)
				{
					hit2 = default;
				}
				if (flag && (!flag2 || SimpleCollisionWorld.Before(hit3, hit2)))
				{
					hit = hit3;
					return GroundPerformanceRuntime.EndSweep(result: true, started);
				}
				if (flag2)
				{
					hit = hit2;
					return GroundPerformanceRuntime.EndSweep(result: true, started);
				}
				hit = default;
				return GroundPerformanceRuntime.EndSweep(result: false, started);
			}
		}

		internal static class GroundWeaponSimulationDriver
		{
			public static bool TrySpawn(GroundSimulation sim, GroundVehicle v, ShotRequest shot)
			{
				GroundShotRecord groundShotRecord = GroundWeaponRuntime.Request(shot);
				if (groundShotRecord == null)
				{
					return false;
				}
				if (sim.ActiveProjectileCount >= sim.MaxActiveProjectiles || !GroundWeaponRuntime.Commit(v, groundShotRecord))
				{
					return true;
				}
				// Fix57: real gun dispersion (larger on the move, with a wounded crew or a crossing target).
				GroundTactics.Disperse(v, shot, groundShotRecord);
				ProjectileDefinition projectile = groundShotRecord.Weapon.Projectile;
				ProjectileDefinition definition = new ProjectileDefinition
				{
					MuzzleSpeed = projectile.MuzzleSpeed,
					GravityScale = projectile.GravityScale,
					LinearDrag = projectile.LinearDrag,
					Radius = projectile.Radius,
					MaxLifetime = projectile.MaxLifetime,
					MaxRange = projectile.MaxRange,
					Damage = projectile.Damage,
					GuidanceDegreesPerSecond = projectile.GuidanceDegreesPerSecond
				};
				int num = sim.nextProjectileId++;
				sim.rounds.Add(new FlyingRound
				{
					Definition = definition,
					State = new ProjectileState(num, v.Id, shot.Position, shot.Velocity),
					TargetId = shot.TargetId,
					Team = v.Team
				});
				GroundWeaponRuntime.Session(sim).Rounds.Add(num, groundShotRecord);
				if (groundShotRecord.Kind != GroundWeaponKind.MachineGun)
				{
					EngagementWatchdog.NoteShot(sim, v);
				}
				if (sim.presentation != null)
				{
					ShotEvent shot2 = new ShotEvent
					{
						ProjectileId = num,
						OwnerId = v.Id,
						Position = shot.Position,
						Direction = shot.Direction,
						Velocity = shot.Velocity,
						FlashSeconds = groundShotRecord.Weapon.FlashSeconds,
						SmokeSeconds = groundShotRecord.Weapon.SmokeSeconds
					};
					GroundWeaponRuntime.BindShot(shot2, groundShotRecord);
					sim.presentation.Fired(shot2);
				}
				return true;
			}

			public static void SpawnAuxiliary(GroundSimulation sim)
			{
				foreach (GroundVehicle value in sim.vehicles.Values)
				{
					GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(value);
					if (groundWeaponState != null)
					{
						while (groundWeaponState.Auxiliary.Count > 0)
						{
							ShotRequest shot = groundWeaponState.Auxiliary.Dequeue();
							TrySpawn(sim, value, shot);
						}
					}
				}
			}

			public static bool TryGuide(GroundSimulation sim, FlyingRound round)
			{
				if (!GroundWeaponRuntime.Session(sim).Rounds.TryGetValue(round.State.Id, out var value) || value.Kind != GroundWeaponKind.GuidedMissile)
				{
					return false;
				}
				GroundVehicle groundVehicle = sim.FindVehicle(round.State.OwnerId);
				if (groundVehicle == null || groundVehicle.Health <= 0f)
				{
					return true;
				}
				GroundVehicle groundVehicle2 = sim.FindVehicle(round.TargetId);
				TargetKinematics targetKinematics = null;
				if (groundVehicle2 != null && groundVehicle2.Health > 0f)
				{
					targetKinematics = new TargetKinematics
					{
						EntityId = groundVehicle2.Id,
						Position = groundVehicle2.Mount.HullPosition + Vector3.UnitY,
						Velocity = groundVehicle2.Mount.HullVelocity
					};
				}
				else if (GroundWeaponRuntime.Session(sim).ResolveNativeTarget != null)
				{
					targetKinematics = GroundWeaponRuntime.Session(sim).ResolveNativeTarget(round.TargetId);
				}
				if (targetKinematics == null)
				{
					return true;
				}
				// Fix57: the gunner cannot steer through a smoke screen.
				if (GroundTactics.Obscured(sim, round.State.Position, targetKinematics.Position))
				{
					return true;
				}
				if (sim.world.Environment != null && sim.world.Environment.Sweep(round.State.Position, targetKinematics.Position, 0.03f, groundVehicle.Id, out var hit) && hit.EntityId != targetKinematics.EntityId)
				{
					return true;
				}
				Vector3 value2 = targetKinematics.Position - round.State.Position;
				float num = round.State.Velocity.Length();
				if (value2.LengthSquared() < 0.0001f || num < 0.01f)
				{
					return true;
				}
				Vector3 vector = round.State.Velocity / num;
				Vector3 vector2 = Vector3.Normalize(value2);
				float num2 = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, Vector3.Dot(vector, vector2))));
				float num3 = round.Definition.GuidanceDegreesPerSecond * MathF.PI / 180f * sim.FixedStepSeconds;
				if (num2 <= num3)
				{
					round.State.Velocity = vector2 * num;
				}
				else
				{
					Vector3 value3 = Vector3.Cross(vector, vector2);
					if (value3.LengthSquared() > 1E-10f)
					{
						round.State.Velocity = Vector3.Transform(vector, Quaternion.CreateFromAxisAngle(Vector3.Normalize(value3), num3)) * num;
					}
				}
				return true;
			}

			public static void Removed(GroundSimulation sim, int id)
			{
				if (GroundWeaponRuntime.Session(sim).Rounds.TryGetValue(id, out var value) && value.Kind == GroundWeaponKind.GuidedMissile)
				{
					foreach (FlyingRound round in sim.rounds)
					{
						if (round.State.Id == id)
						{
							GroundWeaponState groundWeaponState = GroundWeaponRuntime.State(sim.FindVehicle(round.State.OwnerId));
							if (groundWeaponState != null)
							{
								groundWeaponState.ActiveGuided = Math.Max(0, groundWeaponState.ActiveGuided - 1);
							}
							break;
						}
					}
				}
				GroundWeaponRuntime.Removed(sim, id);
			}
		}

		internal static class GroundArmorSimulationDriver
		{
			// Fix57: tell the hull system who fired and from how far, for penetration by round and range.
			private static GroundArmorResult GroundHullImpact(GroundVehicle target, GroundVehicle shooter, GroundShotRecord record, HitResult hit, float strength, GroundWeaponKind kind, Vector3 velocity, float muzzle)
			{
				string priorModel = GroundHullSystem.ShooterModel;
				float priorDistance = GroundHullSystem.ShotDistance;
				try
				{
					GroundHullSystem.ShooterModel = record?.Model ?? ((shooter != null && GroundWeaponRuntime.State(shooter) != null) ? GroundWeaponRuntime.State(shooter).Profile.Model : null);
					GroundHullSystem.ShotDistance = (shooter == null) ? 0f : Vector3.Distance(shooter.Mount.HullPosition, hit.Point);
					GroundHullSystem.ShooterPosition = (shooter == null) ? (hit.Point - velocity) : shooter.Mount.HullPosition;
					return GroundArmorRuntime.Apply(target, hit, strength, kind, velocity, muzzle);
				}
				finally
				{
					GroundHullSystem.ShooterModel = priorModel;
					GroundHullSystem.ShooterPosition = Vector3.Zero;
					GroundHullSystem.ShotDistance = priorDistance;
				}
			}

			public static bool TryImpact(GroundSimulation sim, int projectileId, int ownerId, HitResult hit, float strength, GroundTeam team, out ImpactEvent impact)
			{
				impact = null;
				GroundVehicle groundVehicle = sim.FindVehicle(hit.EntityId);
				if (GroundArmorRuntime.State(groundVehicle) == null)
				{
					return false;
				}
				GroundVehicle groundVehicle2 = sim.FindVehicle(ownerId);
				if (team == GroundTeam.Neutral && groundVehicle2 != null)
				{
					team = groundVehicle2.Team;
				}
				GroundWeaponRuntime.Session(sim).Rounds.TryGetValue(projectileId, out var value);
				GroundWeaponKind kind = value?.Kind ?? ((groundVehicle2 != null && GroundWeaponRuntime.State(groundVehicle2) != null) ? GroundWeaponRuntime.State(groundVehicle2).Profile.MainKind : GroundWeaponKind.TankShell);
				Vector3 vector = Vector3.Zero;
				float muzzleSpeed = 0f;
				foreach (FlyingRound round in sim.rounds)
				{
					if (round.State.Id == projectileId)
					{
						vector = round.State.Velocity;
						muzzleSpeed = round.Definition.MuzzleSpeed;
						break;
					}
				}
				if (vector.LengthSquared() < 1E-08f)
				{
					vector = ((groundVehicle2 == null) ? (-hit.Normal) : (hit.Point - (groundVehicle2.Mount.HullPosition + Vector3.UnitY)));
					if (vector.LengthSquared() < 1E-08f)
					{
						vector = -hit.Normal;
					}
					if (vector.LengthSquared() > 1E-08f)
					{
						vector = Vector3.Normalize(vector) * (value?.Weapon.Projectile.MuzzleSpeed ?? 200f);
					}
					muzzleSpeed = vector.Length();
				}
				bool flag = groundVehicle.Health > 0f;
				GroundArmorResult groundArmorResult = ((team != GroundTeam.Neutral && team == groundVehicle.Team) ? new GroundArmorResult
				{
					Outcome = GroundDamageOutcome.Rejected
				} : GroundHullImpact(groundVehicle, groundVehicle2, value, hit, strength, kind, vector, muzzleSpeed));
				impact = new ImpactEvent
				{
					ProjectileId = projectileId,
					OwnerId = ownerId,
					Hit = hit,
					AppliedDamage = groundArmorResult.Damage,
					RemainingHealth = groundVehicle.Health,
					VehicleDestroyed = (flag && groundVehicle.Health <= 0f)
				};
				if (impact.VehicleDestroyed)
				{
					sim.ClearTargetsTo(groundVehicle.Id);
				}
				GroundArmorRuntime.Bind(impact, groundArmorResult);
				GroundWeaponRuntime.NoteImpact(impact, sim);
				if (sim.presentation != null)
				{
					sim.presentation.Impacted(impact);
				}
				return true;
			}

			public static void Advance(GroundSimulation sim)
			{
				foreach (GroundVehicle value in sim.vehicles.Values)
				{
					bool flag = value.Health > 0f;
					GroundArmorResult groundArmorResult = GroundCoreOptimizationDriver.AdvanceQuiet(value, sim.FixedStepSeconds);
					if (groundArmorResult != null && flag && !(value.Health > 0f))
					{
						sim.ClearTargetsTo(value.Id);
						ImpactEvent impact = new ImpactEvent
						{
							OwnerId = 0,
							Hit = new HitResult
							{
								EntityId = value.Id,
								Part = HitPart.Hull,
								Point = value.Mount.HullPosition + Vector3.UnitY,
								Normal = Vector3.UnitY
							},
							AppliedDamage = groundArmorResult.Damage,
							RemainingHealth = 0f,
							VehicleDestroyed = true
						};
						GroundArmorRuntime.Bind(impact, groundArmorResult);
						if (sim.presentation != null)
						{
							sim.presentation.Impacted(impact);
						}
					}
				}
			}

			public static bool Resolve(GroundSimulation sim, GroundVehicle observer, out TargetKinematics target)
			{
				return GroundCoreOptimizationDriver.Resolve(sim, observer, out target);
			}

			public static bool TryImpactKnown(GroundSimulation sim, int projectileId, int ownerId, HitResult hit, float strength, GroundTeam team, out ImpactEvent impact, Vector3 velocity, float muzzle)
			{
				impact = null;
				GroundVehicle groundVehicle = sim.FindVehicle(hit.EntityId);
				if (GroundArmorRuntime.State(groundVehicle) == null)
				{
					return false;
				}
				GroundVehicle groundVehicle2 = sim.FindVehicle(ownerId);
				if (team == GroundTeam.Neutral && groundVehicle2 != null)
				{
					team = groundVehicle2.Team;
				}
				GroundWeaponRuntime.Session(sim).Rounds.TryGetValue(projectileId, out var value);
				GroundWeaponKind kind = value?.Kind ?? ((groundVehicle2 != null && GroundWeaponRuntime.State(groundVehicle2) != null) ? GroundWeaponRuntime.State(groundVehicle2).Profile.MainKind : GroundWeaponKind.TankShell);
				if (velocity.LengthSquared() < 1E-08f)
				{
					velocity = ((groundVehicle2 == null) ? (-hit.Normal) : (hit.Point - (groundVehicle2.Mount.HullPosition + Vector3.UnitY)));
					if (velocity.LengthSquared() < 1E-08f)
					{
						velocity = -hit.Normal;
					}
					if (velocity.LengthSquared() > 1E-08f)
					{
						velocity = Vector3.Normalize(velocity) * (value?.Weapon.Projectile.MuzzleSpeed ?? 200f);
					}
					muzzle = velocity.Length();
				}
				bool flag = groundVehicle.Health > 0f;
				GroundArmorResult groundArmorResult = ((team != GroundTeam.Neutral && team == groundVehicle.Team) ? new GroundArmorResult
				{
					Outcome = GroundDamageOutcome.Rejected
				} : GroundHullImpact(groundVehicle, groundVehicle2, value, hit, strength, kind, velocity, muzzle));
				impact = new ImpactEvent
				{
					ProjectileId = projectileId,
					OwnerId = ownerId,
					Hit = hit,
					AppliedDamage = groundArmorResult.Damage,
					RemainingHealth = groundVehicle.Health,
					VehicleDestroyed = (flag && groundVehicle.Health <= 0f)
				};
				if (impact.VehicleDestroyed)
				{
					sim.ClearTargetsTo(groundVehicle.Id);
				}
				GroundArmorRuntime.Bind(impact, groundArmorResult);
				GroundWeaponRuntime.NoteImpact(impact, sim);
				if (sim.presentation != null)
				{
					sim.presentation.Impacted(impact);
				}
				return true;
			}
		}

		private readonly SortedDictionary<int, GroundVehicle> vehicles = new SortedDictionary<int, GroundVehicle>();

		private readonly List<FlyingRound> rounds = new List<FlyingRound>();

		private readonly HashSet<int> removedVehicleIds = new HashSet<int>();

		private readonly CombinedWorld world;

		private readonly IGroundPresentation presentation;

		private double accumulator;

		private int nextProjectileId = 1;

		private Vector3 gravity = new Vector3(0f, -9.81f, 0f);

		private int maxProjectiles = 1024;

		public float FixedStepSeconds { get; private set; }

		public double SimulationTime { get; private set; }

		public double PendingSeconds => accumulator;

		public int ActiveProjectileCount => rounds.Count;

		// Fix57: tactics read every vehicle (contact checks, smoke warnings).
		internal IEnumerable<GroundVehicle> AllVehicles => vehicles.Values;

		private readonly List<KeyValuePair<int, Vector3>> guidedTargets = new List<KeyValuePair<int, Vector3>>();

		public Vector3 Gravity
		{
			get
			{
				return gravity;
			}
			set
			{
				CheckVector(value, "Gravity");
				gravity = value;
			}
		}

		public int MaxActiveProjectiles
		{
			get
			{
				return maxProjectiles;
			}
			set
			{
				if (value < 1 || value > 100000)
				{
					throw new ArgumentOutOfRangeException("value");
				}
				maxProjectiles = value;
			}
		}

		public GroundSimulation(ICollisionWorld environment, IGroundPresentation presentation = null, float fixedStepSeconds = 1f / 120f)
		{
			if (!Finite(fixedStepSeconds) || fixedStepSeconds < 0.001f || fixedStepSeconds > 0.1f)
			{
				throw new ArgumentOutOfRangeException("fixedStepSeconds");
			}
			FixedStepSeconds = fixedStepSeconds;
			this.presentation = presentation;
			world = new CombinedWorld
			{
				Environment = environment
			};
			world.Vehicles.GroundHeight = null;
		}

		public void AddVehicle(GroundVehicle vehicle)
		{
			if (vehicle == null)
			{
				throw new ArgumentNullException("vehicle");
			}
			if (vehicles.ContainsKey(vehicle.Id))
			{
				throw new ArgumentException("Duplicate vehicle ID.");
			}
			GroundTactics.Register(this, vehicle);
			if (vehicle.Hitboxes.Count == 0)
			{
				throw new ArgumentException("A vehicle needs at least one fitted hitbox.");
			}
			foreach (VehicleHitbox hitbox in vehicle.Hitboxes)
			{
				ValidateHitbox(hitbox);
			}
			vehicles.Add(vehicle.Id, vehicle);
			removedVehicleIds.Remove(vehicle.Id);
		}

		public bool RemoveVehicle(int id)
		{
			GroundWeaponRuntime.Forget(this, id);
			EngagementWatchdog.Forget(this, id);
			if (!vehicles.Remove(id))
			{
				return false;
			}
			removedVehicleIds.Add(id);
			ClearTargetsTo(id);
			return true;
		}

		public GroundVehicle FindVehicle(int id)
		{
			if (!vehicles.TryGetValue(id, out var value))
			{
				return null;
			}
			return value;
		}

		public ImpactEvent ApplyExternalHit(HitResult hit, float strength, int ownerId = 0)
		{
			if (!Finite(strength) || strength < 0f)
			{
				throw new ArgumentOutOfRangeException("strength");
			}
			return ApplyImpact(0, ownerId, hit, strength);
		}

		private ImpactEvent ApplyImpact(int projectileId, int ownerId, HitResult hit, float strength, GroundTeam shotTeam = GroundTeam.Neutral)
		{
			if (GroundArmorSimulationDriver.TryImpact(this, projectileId, ownerId, hit, strength, shotTeam, out var impact))
			{
				return impact;
			}
			GroundVehicle groundVehicle = FindVehicle(hit.EntityId);
			GroundVehicle groundVehicle2 = FindVehicle(ownerId);
			if (shotTeam == GroundTeam.Neutral && groundVehicle2 != null)
			{
				shotTeam = groundVehicle2.Team;
			}
			if (groundVehicle != null && shotTeam != GroundTeam.Neutral && groundVehicle.Team == shotTeam)
			{
				strength = 0f;
			}
			bool num = groundVehicle != null && groundVehicle.Health > 0f;
			float appliedDamage = groundVehicle?.ApplyHit(hit, strength) ?? 0f;
			bool flag = num && groundVehicle.Health <= 0f;
			if (flag)
			{
				ClearTargetsTo(groundVehicle.Id);
			}
			ImpactEvent impactEvent = new ImpactEvent
			{
				ProjectileId = projectileId,
				OwnerId = ownerId,
				Hit = hit,
				AppliedDamage = appliedDamage,
				RemainingHealth = (groundVehicle?.Health ?? 0f),
				VehicleDestroyed = flag
			};
			if (presentation != null)
			{
				IGroundPresentation groundPresentation = presentation;
				GroundWeaponRuntime.NoteImpact(impactEvent, this);
				groundPresentation.Impacted(impactEvent);
			}
			return impactEvent;
		}

		private void ClearTargetsTo(int id)
		{
			foreach (GroundVehicle value in vehicles.Values)
			{
				if (value.Target != null && value.Target.EntityId == id)
				{
					value.Target = null;
				}
			}
		}

		private TargetKinematics ResolveTarget(GroundVehicle observer)
		{
			if (GroundArmorSimulationDriver.Resolve(this, observer, out var target))
			{
				return target;
			}
			TargetKinematics target2 = observer.Target;
			if (target2 == null)
			{
				return null;
			}
			if (target2.EntityId == observer.Id || removedVehicleIds.Contains(target2.EntityId))
			{
				return observer.Target = null;
			}
			if (!vehicles.TryGetValue(target2.EntityId, out var value))
			{
				return target2;
			}
			if (value.Health <= 0f)
			{
				return observer.Target = null;
			}
			VehicleHitbox vehicleHitbox = null;
			foreach (VehicleHitbox hitbox in value.Hitboxes)
			{
				if (hitbox.Space == HitboxSpace.Hull && hitbox.Part == HitPart.Hull)
				{
					vehicleHitbox = hitbox;
					break;
				}
			}
			if (vehicleHitbox == null && value.Hitboxes.Count > 0)
			{
				vehicleHitbox = value.Hitboxes[0];
			}
			Quaternion quaternion = Quaternion.Normalize(value.Mount.HullRotation);
			Vector3 hullPosition = value.Mount.HullPosition;
			if (vehicleHitbox != null)
			{
				if (vehicleHitbox.Space == HitboxSpace.Turret)
				{
					hullPosition += Vector3.Transform(value.Mount.TurretPivotOffset, quaternion);
					if (value.Frame != null)
					{
						quaternion = Quaternion.Normalize(Quaternion.Concatenate(value.Frame.TurretLocalRotation, quaternion));
					}
				}
				hullPosition += Vector3.Transform(vehicleHitbox.LocalCenter, quaternion);
			}
			return observer.Target = new TargetKinematics
			{
				EntityId = value.Id,
				Position = hullPosition,
				Velocity = value.Mount.HullVelocity
			};
		}

		public int Advance(float elapsedSeconds, int maxSteps = 256)
		{
			if (!Finite(elapsedSeconds) || elapsedSeconds < 0f || elapsedSeconds > 10f)
			{
				throw new ArgumentOutOfRangeException("elapsedSeconds");
			}
			if (maxSteps < 1)
			{
				throw new ArgumentOutOfRangeException("maxSteps");
			}
			accumulator += elapsedSeconds;
			int num = 0;
			while (accumulator + 1E-09 >= (double)FixedStepSeconds && num < maxSteps)
			{
				Tick();
				accumulator -= FixedStepSeconds;
				if (accumulator < 0.0)
				{
					accumulator = 0.0;
				}
				num++;
			}
			return num;
		}

		private void Tick()
		{
			GroundArmorSimulationDriver.Advance(this);
			// Fix57: crews warned of an incoming guided missile fire smoke.
			guidedTargets.Clear();
			foreach (FlyingRound round in rounds)
			{
				if (round.TargetId > 0 && round.Definition.GuidanceDegreesPerSecond > 0f && round.State.Active)
				{
					guidedTargets.Add(new KeyValuePair<int, Vector3>(round.TargetId, round.State.Position));
				}
			}
			if (guidedTargets.Count > 0)
			{
				GroundTactics.Step(this, guidedTargets);
			}
			foreach (GroundVehicle value in vehicles.Values)
			{
				bool trigger = value.Trigger && value.Health > 0f && rounds.Count < MaxActiveProjectiles;
				WeaponFrame weaponFrame = (value.Frame = GroundWeaponRuntime.Update(value.Weapon, FixedStepSeconds, value.Mount, (value.Health > 0f) ? ResolveTarget(value) : null, trigger, Gravity, value, this));
				if (presentation != null)
				{
					presentation.VehiclePose(value.Id, weaponFrame);
				}
				if (weaponFrame.Shot != null)
				{
					Spawn(value, weaponFrame.Shot);
				}
			}
			GroundWeaponSimulationDriver.SpawnAuxiliary(this);
			RefreshVehicleHitboxes();
			for (int num = rounds.Count - 1; num >= 0; num--)
			{
				FlyingRound flyingRound = rounds[num];
				Guide(flyingRound);
				bool flag = ProjectileStepper.Step(flyingRound.State, flyingRound.Definition, Gravity * flyingRound.Definition.GravityScale, FixedStepSeconds, world, out var hit);
				if (presentation != null)
				{
					presentation.ProjectileMoved(new ProjectileSnapshot
					{
						Id = flyingRound.State.Id,
						OwnerId = flyingRound.State.OwnerId,
						Position = flyingRound.State.Position,
						Velocity = flyingRound.State.Velocity
					});
				}
				if (flag)
				{
					ApplyImpactKnownRound(flyingRound.State.Id, flyingRound.State.OwnerId, hit, flyingRound.Definition.Damage, flyingRound.Team, flyingRound.State.Velocity, flyingRound.Definition.MuzzleSpeed);
				}
				if (!flyingRound.State.Active)
				{
					if (presentation != null)
					{
						presentation.ProjectileRemoved(flyingRound.State.Id);
					}
					List<FlyingRound> list = rounds;
					int index = num;
					GroundWeaponSimulationDriver.Removed(this, flyingRound.State.Id);
					list.RemoveAt(index);
				}
			}
			SimulationTime += FixedStepSeconds;
		}

		private void Spawn(GroundVehicle vehicle, ShotRequest shot)
		{
			if (!GroundWeaponSimulationDriver.TrySpawn(this, vehicle, shot))
			{
				ProjectileDefinition projectile = vehicle.Definition.Projectile;
				ProjectileDefinition definition = new ProjectileDefinition
				{
					MuzzleSpeed = projectile.MuzzleSpeed,
					GravityScale = projectile.GravityScale,
					LinearDrag = projectile.LinearDrag,
					Radius = projectile.Radius,
					MaxLifetime = projectile.MaxLifetime,
					MaxRange = projectile.MaxRange,
					Damage = projectile.Damage,
					GuidanceDegreesPerSecond = projectile.GuidanceDegreesPerSecond
				};
				int num = nextProjectileId++;
				rounds.Add(new FlyingRound
				{
					Definition = definition,
					State = new ProjectileState(num, vehicle.Id, shot.Position, shot.Velocity),
					TargetId = shot.TargetId,
					Team = vehicle.Team
				});
				EngagementWatchdog.NoteShot(this, vehicle);
				if (presentation != null)
				{
					presentation.Fired(new ShotEvent
					{
						ProjectileId = num,
						OwnerId = vehicle.Id,
						Position = shot.Position,
						Direction = shot.Direction,
						Velocity = shot.Velocity,
						FlashSeconds = vehicle.Definition.FlashSeconds,
						SmokeSeconds = vehicle.Definition.SmokeSeconds
					});
				}
			}
		}

		private void Guide(FlyingRound round)
		{
			if (GroundWeaponSimulationDriver.TryGuide(this, round) || round.Definition.GuidanceDegreesPerSecond <= 0f)
			{
				return;
			}
			GroundVehicle groundVehicle = FindVehicle(round.State.OwnerId);
			GroundVehicle groundVehicle2 = FindVehicle(round.TargetId);
			if (groundVehicle == null || groundVehicle.Health <= 0f || groundVehicle2 == null || groundVehicle2.Health <= 0f)
			{
				return;
			}
			Vector3 vector = groundVehicle2.Mount.HullPosition + Vector3.Transform(new Vector3(0f, 1f, 0f), groundVehicle2.Mount.HullRotation);
			if (world.Environment != null && world.Environment.Sweep(groundVehicle.Mount.HullPosition + Vector3.UnitY, vector, 0.03f, groundVehicle.Id, out var hit) && hit.EntityId != groundVehicle2.Id)
			{
				return;
			}
			Vector3 value = vector - round.State.Position;
			float num = round.State.Velocity.Length();
			if (value.LengthSquared() < 0.001f || num < 0.01f)
			{
				return;
			}
			Vector3 vector2 = round.State.Velocity / num;
			Vector3 vector3 = Vector3.Normalize(value);
			float num2 = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, Vector3.Dot(vector2, vector3))));
			float num3 = round.Definition.GuidanceDegreesPerSecond * MathF.PI / 180f * FixedStepSeconds;
			if (num2 <= num3)
			{
				round.State.Velocity = vector3 * num;
				return;
			}
			Vector3 value2 = Vector3.Cross(vector2, vector3);
			if (!(value2.LengthSquared() < 1E-10f))
			{
				round.State.Velocity = Vector3.Transform(vector2, Quaternion.CreateFromAxisAngle(Vector3.Normalize(value2), num3)) * num;
			}
		}

		public bool ClearLine(Vector3 start, Vector3 end, int ownerId, int targetId, float radius = 0.1f)
		{
			if (GroundTactics.Obscured(this, start, end))
			{
				return false;
			}
			RefreshVehicleHitboxes();
			if (world.Sweep(start, end, radius, ownerId, out var hit))
			{
				return hit.EntityId == targetId;
			}
			return true;
		}

		private void RefreshVehicleHitboxes()
		{
			world.Vehicles.Boxes.Clear();
			foreach (GroundVehicle value in vehicles.Values)
			{
				Quaternion quaternion = Quaternion.Normalize(value.Mount.HullRotation);
				Vector3 hullPosition = value.Mount.HullPosition;
				foreach (VehicleHitbox hitbox in value.Hitboxes)
				{
					ValidateHitbox(hitbox);
					Quaternion rotation = quaternion;
					Vector3 vector = hullPosition;
					if (hitbox.Space == HitboxSpace.Turret)
					{
						vector += Vector3.Transform(value.Mount.TurretPivotOffset, quaternion);
						rotation = ((value.Frame == null) ? quaternion : Quaternion.Normalize(Quaternion.Concatenate(value.Frame.TurretLocalRotation, quaternion)));
					}
					world.Vehicles.Boxes.Add(new OrientedBox
					{
						EntityId = value.Id,
						Part = hitbox.Part,
						Rotation = rotation,
						Center = vector + Vector3.Transform(hitbox.LocalCenter, rotation),
						HalfExtents = hitbox.HalfExtents
					});
				}
			}
			GroundHitIndexHook.AfterRefresh(this);
		}

		private static void ValidateHitbox(VehicleHitbox box)
		{
			if (box == null)
			{
				throw new ArgumentNullException("box");
			}
			CheckVector(box.LocalCenter, "LocalCenter");
			CheckVector(box.HalfExtents, "HalfExtents");
			if (box.HalfExtents.X <= 0f || box.HalfExtents.Y <= 0f || box.HalfExtents.Z <= 0f)
			{
				throw new ArgumentOutOfRangeException("HalfExtents");
			}
		}

		private static bool Finite(float v)
		{
			if (!float.IsNaN(v))
			{
				return !float.IsInfinity(v);
			}
			return false;
		}

		private static void CheckVector(Vector3 v, string name)
		{
			if (!Finite(v.X) || !Finite(v.Y) || !Finite(v.Z))
			{
				throw new ArgumentOutOfRangeException(name);
			}
		}

		private ImpactEvent ApplyImpactKnownRound(int projectileId, int ownerId, HitResult hit, float strength, GroundTeam shotTeam, Vector3 velocity, float muzzleSpeed)
		{
			if (GroundArmorSimulationDriver.TryImpactKnown(this, projectileId, ownerId, hit, strength, shotTeam, out var impact, velocity, muzzleSpeed))
			{
				return impact;
			}
			GroundVehicle groundVehicle = FindVehicle(hit.EntityId);
			GroundVehicle groundVehicle2 = FindVehicle(ownerId);
			if (shotTeam == GroundTeam.Neutral && groundVehicle2 != null)
			{
				shotTeam = groundVehicle2.Team;
			}
			if (groundVehicle != null && shotTeam != GroundTeam.Neutral && groundVehicle.Team == shotTeam)
			{
				strength = 0f;
			}
			bool num = groundVehicle != null && groundVehicle.Health > 0f;
			float appliedDamage = groundVehicle?.ApplyHit(hit, strength) ?? 0f;
			bool flag = num && groundVehicle.Health <= 0f;
			if (flag)
			{
				ClearTargetsTo(groundVehicle.Id);
			}
			ImpactEvent impactEvent = new ImpactEvent
			{
				ProjectileId = projectileId,
				OwnerId = ownerId,
				Hit = hit,
				AppliedDamage = appliedDamage,
				RemainingHealth = (groundVehicle?.Health ?? 0f),
				VehicleDestroyed = flag
			};
			if (presentation != null)
			{
				IGroundPresentation groundPresentation = presentation;
				GroundWeaponRuntime.NoteImpact(impactEvent, this);
				groundPresentation.Impacted(impactEvent);
			}
			return impactEvent;
		}
	}
}
