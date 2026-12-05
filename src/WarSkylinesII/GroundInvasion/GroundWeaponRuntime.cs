using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GroundInvasion
{
	public static partial class GroundWeaponRuntime
	{

		private static readonly ConditionalWeakTable<GroundVehicle, GroundWeaponState> States = new ConditionalWeakTable<GroundVehicle, GroundWeaponState>();

		private static readonly ConditionalWeakTable<GroundSimulation, GroundWeaponSession> Sessions = new ConditionalWeakTable<GroundSimulation, GroundWeaponSession>();

		private static readonly ConditionalWeakTable<ShotRequest, GroundShotRecord> Requests = new ConditionalWeakTable<ShotRequest, GroundShotRecord>();

		private static readonly ConditionalWeakTable<ShotEvent, GroundShotRecord> Shots = new ConditionalWeakTable<ShotEvent, GroundShotRecord>();

		private static readonly ConditionalWeakTable<ImpactEvent, GroundShotRecord> Impacts = new ConditionalWeakTable<ImpactEvent, GroundShotRecord>();

		public static GroundWeaponState State(GroundVehicle v)
		{
			if (v == null || !States.TryGetValue(v, out var value))
			{
				return null;
			}
			return value;
		}

		public static GroundWeaponSession Session(GroundSimulation sim)
		{
			if (!Sessions.TryGetValue(sim, out var value))
			{
				value = new GroundWeaponSession();
				Sessions.Add(sim, value);
			}
			return value;
		}

		public static GroundShotRecord Shot(ShotEvent shot)
		{
			if (!Shots.TryGetValue(shot, out var value))
			{
				return null;
			}
			return value;
		}

		public static GroundShotRecord Impact(ImpactEvent impact)
		{
			if (!Impacts.TryGetValue(impact, out var value))
			{
				return null;
			}
			return value;
		}

		public static GroundShotRecord Request(ShotRequest shot)
		{
			if (!Requests.TryGetValue(shot, out var value))
			{
				return null;
			}
			return value;
		}

		public static void BindShot(ShotEvent shot, GroundShotRecord record)
		{
			Shots.Add(shot, record);
		}

		public static void NoteImpact(ImpactEvent impact, GroundSimulation sim)
		{
			if (Session(sim).Rounds.TryGetValue(impact.ProjectileId, out var value))
			{
				Impacts.Add(impact, value);
			}
		}

		public static void Removed(GroundSimulation sim, int id)
		{
			if (Session(sim).Rounds.TryGetValue(id, out var _))
			{
				Session(sim).Rounds.Remove(id);
			}
		}

		public static int NativeKind(ImpactEvent impact, int original)
		{
			GroundShotRecord groundShotRecord = Impact(impact);
			if (groundShotRecord != null)
			{
				return GroundWeaponProfiles.NativeKind(groundShotRecord.Kind);
			}
			return original;
		}

		public static float ImpactScale(ImpactEvent impact, float original)
		{
			GroundShotRecord groundShotRecord = Impact(impact);
			if (groundShotRecord == null)
			{
				return GroundArtilleryWeapons.ImpactScale(original, impact);
			}
			if (groundShotRecord.Kind != GroundWeaponKind.MachineGun)
			{
				if (groundShotRecord.Kind != GroundWeaponKind.GuidedMissile)
				{
					if (groundShotRecord.Kind != GroundWeaponKind.TankShell)
					{
						if (groundShotRecord.Kind != GroundWeaponKind.LightShell)
						{
							return GroundArtilleryWeapons.ImpactScale(0.065f, impact);
						}
						return GroundArtilleryWeapons.ImpactScale(0.13f, impact);
					}
					return GroundArtilleryWeapons.ImpactScale(0.18f, impact);
				}
				return GroundArtilleryWeapons.ImpactScale(0.22f, impact);
			}
			return GroundArtilleryWeapons.ImpactScale(0.025f, impact);
		}

		public static float CompatibleRange(ProjectileDefinition original, GroundVehicle v)
		{
			GroundWeaponState groundWeaponState = State(v);
			if (groundWeaponState == null)
			{
				return original.MaxRange;
			}
			float num = groundWeaponState.Profile.Main.Projectile.MaxRange;
			if (groundWeaponState.Profile.Missile != null && groundWeaponState.Rack.Ready > 0)
			{
				num = Math.Max(num, groundWeaponState.Profile.Missile.Projectile.MaxRange);
			}
			return num;
		}

		public static void Register(GroundVehicle v, string model)
		{
			if (State(v) != null)
			{
				return;
			}
			GroundWeaponProfile groundWeaponProfile = GroundWeaponProfiles.Create(model);
			if (groundWeaponProfile != null)
			{
				Copy(groundWeaponProfile.Main, v.Definition);
				groundWeaponProfile.Main = v.Definition;
				GroundWeaponState groundWeaponState = new GroundWeaponState
				{
					Profile = groundWeaponProfile,
					MainBurst = new GroundBurstCycle(groundWeaponProfile.MainBurst, groundWeaponProfile.MainBurstPause),
					AltBurst = new GroundBurstCycle(4, 1.4f),
					MGBurst = new GroundBurstCycle(6, 1.4f)
				};
				if (groundWeaponProfile.ReadyMissiles > 0)
				{
					groundWeaponState.Rack = new GroundMissileRack(groundWeaponProfile.ReadyMissiles, groundWeaponProfile.ReserveMissiles, groundWeaponProfile.RackReload, groundWeaponProfile.MissileGap);
				}
				if (groundWeaponProfile.Autocannon != null)
				{
					groundWeaponState.Alternate = new WeaponController(groundWeaponProfile.Autocannon);
				}
				if (groundWeaponProfile.Missile != null)
				{
					groundWeaponState.Guided = new WeaponController(groundWeaponProfile.Missile);
				}
				if (groundWeaponProfile.MachineGun != null)
				{
					groundWeaponState.MG = new WeaponController(groundWeaponProfile.MachineGun);
				}
				States.Add(v, groundWeaponState);
			}
		}

		private static void Copy(WeaponDefinition a, WeaponDefinition b)
		{
			b.Projectile = a.Projectile;
			b.ReloadSeconds = a.ReloadSeconds;
			b.TurretTurnSpeedDegrees = a.TurretTurnSpeedDegrees;
			b.ElevationSpeedDegrees = a.ElevationSpeedDegrees;
			b.MinElevationDegrees = a.MinElevationDegrees;
			b.MaxElevationDegrees = a.MaxElevationDegrees;
			b.AimToleranceDegrees = a.AimToleranceDegrees;
			b.RecoilDistance = a.RecoilDistance;
			b.RecoilKickSeconds = a.RecoilKickSeconds;
			b.RecoilReturnSeconds = a.RecoilReturnSeconds;
			b.FlashSeconds = a.FlashSeconds;
			b.SmokeSeconds = a.SmokeSeconds;
			b.Validate();
		}

		private static MountPose Mount(MountPose a, Vector3 muzzle, [Optional] bool turretOnly)
		{
			return new MountPose
			{
				HullPosition = a.HullPosition,
				HullVelocity = a.HullVelocity,
				HullRotation = a.HullRotation,
				TurretPivotOffset = a.TurretPivotOffset,
				GunPivotOffset = (turretOnly ? Vector3.Zero : a.GunPivotOffset),
				MuzzleOffset = muzzle
			};
		}

		private static TargetKinematics Snapshot(TargetKinematics a)
		{
			if (a != null)
			{
				return new TargetKinematics
				{
					EntityId = a.EntityId,
					Position = a.Position,
					Velocity = a.Velocity
				};
			}
			return null;
		}

		public static bool MachineGunInSector(Vector3 origin, Vector3 forward, Vector3 target)
		{
			Vector3 value = target - origin;
			if (value.LengthSquared() > 0.01f)
			{
				return Vector3.Dot(Vector3.Normalize(value), forward) > 0.9903f;
			}
			return false;
		}

		private static void Tag(ShotRequest request, GroundWeaponState state, WeaponDefinition d, GroundWeaponKind kind, TargetKinematics target, int channel, [Optional] int slot)
		{
			if (request != null)
			{
				Requests.Add(request, new GroundShotRecord
				{
					Model = state.Profile.Model,
					Weapon = d,
					Kind = kind,
					Target = Snapshot(target),
					Channel = channel,
					Slot = slot
				});
			}
		}

		public static WeaponFrame Update(WeaponController original, float dt, MountPose mount, TargetKinematics target, bool trigger, Vector3 gravity, GroundVehicle v, GroundSimulation sim)
		{
			if (GroundArtilleryWeapons.State(v) != null)
			{
				return GroundArtilleryShotDriver.Update(original, dt, mount, target, trigger, gravity, v, sim);
			}
			GroundATModelRules.SyncMuzzle(v);
			trigger = GroundATAmmoRuntime.Trigger(trigger, v);
			GroundWeaponState groundWeaponState = State(v);
			if (groundWeaponState == null)
			{
				return original.Update(dt, mount, target, trigger, gravity);
			}
			GroundWeaponProfile profile = groundWeaponState.Profile;
			// Fix57: a wounded or short-handed crew traverses, aims and reloads more slowly; a wrecked gun or
			// lost ammunition silences the main armament.
			if (v.Health > 0f)
			{
				dt *= GroundHullSystem.Efficiency(v);
			}
			bool hullMainOk = GroundHullSystem.CanFireMain(v);
			bool hullMissileOk = GroundHullSystem.CanFireMissile(v);
			groundWeaponState.MainBurst.Advance(dt);
			groundWeaponState.AltBurst.Advance(dt);
			groundWeaponState.MGBurst.Advance(dt);
			bool flag = v.Health > 0f;
			if (groundWeaponState.Rack != null)
			{
				groundWeaponState.Rack.Advance(dt, flag && groundWeaponState.ActiveGuided == 0 && (!profile.FixedLauncher || mount.HullVelocity.LengthSquared() < 0.25f));
			}
			float num = ((target == null) ? 0f : Vector3.Distance(mount.HullPosition, target.Position));
			float num2 = ((profile.Model == "T90A") ? 350 : ((profile.Model == "BMP3") ? 180 : 70));
			bool flag2 = profile.MainKind == GroundWeaponKind.GuidedMissile || (profile.Missile != null && target != null && groundWeaponState.TargetClass <= GroundTargetClass.OtherDefense && num >= num2 && groundWeaponState.Rack.Ready > 0);
			bool flag3 = !flag2 && groundWeaponState.Alternate != null && groundWeaponState.TargetClass == GroundTargetClass.Car;
			bool flag4 = groundWeaponState.Rack == null || (groundWeaponState.Rack.CanFire && groundWeaponState.ActiveGuided == 0);
			WeaponController weaponController;
			if (flag2 && groundWeaponState.Guided != null)
			{
				weaponController = groundWeaponState.Guided;
			}
			else
			{
				weaponController = (flag3 ? groundWeaponState.Alternate : original);
			}
			if (groundWeaponState.AimController != null && groundWeaponState.AimController != weaponController)
			{
				WeaponController.GroundWeaponAimSync.Copy(groundWeaponState.AimController, weaponController);
			}
			groundWeaponState.AimController = weaponController;
			bool trigger2 = (trigger & flag) && !flag3 && (!flag2 || profile.MainKind == GroundWeaponKind.GuidedMissile) && groundWeaponState.MainBurst.Ready && (!flag2 | flag4);
			trigger2 = trigger2 && (profile.MainKind == GroundWeaponKind.GuidedMissile ? hullMissileOk : hullMainOk);
			WeaponFrame weaponFrame = original.Update(dt, mount, (flag && weaponController == original) ? target : null, trigger2, gravity);
			WeaponFrame weaponFrame2 = weaponFrame;
			if (groundWeaponState.Alternate != null)
			{
				WeaponFrame weaponFrame3 = groundWeaponState.Alternate.Update(dt, Mount(mount, profile.AutocannonMuzzle, turretOnly: false), (flag & flag3) ? target : null, (trigger & flag & flag3) && groundWeaponState.AltBurst.Ready, gravity);
				if (flag3)
				{
					weaponFrame2 = weaponFrame3;
					Tag(weaponFrame3.Shot, groundWeaponState, profile.Autocannon, GroundWeaponKind.Autocannon30, target, 1, -1);
				}
			}
			if (groundWeaponState.Guided != null)
			{
				int num3 = Math.Max(0, groundWeaponState.Rack.NextSlot);
				MountPose mount2 = (profile.FixedLauncher ? Mount(mount, profile.MissileMuzzles[num3], turretOnly: true) : mount);
				bool flag5 = !profile.FixedLauncher || mount.HullVelocity.LengthSquared() < 0.25f;
				WeaponFrame weaponFrame4 = groundWeaponState.Guided.Update(dt, mount2, (flag & flag2) ? target : null, trigger & flag & flag2 & flag4 & flag5 & hullMissileOk, gravity);
				if (flag2)
				{
					weaponFrame2 = weaponFrame4;
					Tag(weaponFrame4.Shot, groundWeaponState, profile.Missile, GroundWeaponKind.GuidedMissile, target, 2, num3);
					if (profile.FixedLauncher)
					{
						WeaponController.GroundWeaponAimSync.Copy(groundWeaponState.Guided, original);
						weaponFrame = original.Update(0f, mount, null, trigger: false, gravity);
						if (weaponFrame4.Shot != null)
						{
							Quaternion rotation = Quaternion.Normalize(mount.HullRotation * weaponFrame.TurretLocalRotation);
							weaponFrame4.Shot.Position = mount.HullPosition + Vector3.Transform(mount.TurretPivotOffset, mount.HullRotation) + Vector3.Transform(profile.MissileMuzzles[num3], rotation);
							weaponFrame4.Shot.Direction = Vector3.Transform(Vector3.UnitZ, rotation);
							weaponFrame4.Shot.Velocity = mount.HullVelocity + weaponFrame4.Shot.Direction * profile.Missile.Projectile.MuzzleSpeed;
						}
						weaponFrame.Shot = weaponFrame4.Shot;
						weaponFrame.HasBallisticSolution = weaponFrame4.HasBallisticSolution;
						weaponFrame.TargetInRange = weaponFrame4.TargetInRange;
						weaponFrame.TargetWithinElevationLimits = weaponFrame4.TargetWithinElevationLimits;
						weaponFrame.AimAligned = weaponFrame4.AimAligned;
						weaponFrame.ReloadRemainingSeconds = weaponFrame4.ReloadRemainingSeconds;
						weaponFrame2 = weaponFrame;
					}
				}
			}
			if (!flag2 && !flag3)
			{
				Tag(weaponFrame.Shot, groundWeaponState, profile.Main, profile.MainKind, target, 0, -1);
			}
			else if (flag2 && profile.MainKind == GroundWeaponKind.GuidedMissile)
			{
				Tag(weaponFrame.Shot, groundWeaponState, profile.Main, profile.MainKind, target, 0, 0);
			}
			if (groundWeaponState.MG != null)
			{
				TargetKinematics machineGunTarget = groundWeaponState.MachineGunTarget;
				bool flag6 = false;
				if (machineGunTarget != null && target != null)
				{
					flag6 = MachineGunInSector(weaponFrame2.MuzzleWorldPosition, weaponFrame2.MuzzleWorldForward, machineGunTarget.Position);
				}
				WeaponFrame weaponFrame5 = groundWeaponState.MG.Update(dt, Mount(mount, profile.MachineGunMuzzle, turretOnly: false), (flag & flag6) ? machineGunTarget : null, (flag & flag6) && groundWeaponState.MGBurst.Ready, gravity);
				if (weaponFrame5.Shot != null)
				{
					Tag(weaponFrame5.Shot, groundWeaponState, profile.MachineGun, GroundWeaponKind.MachineGun, machineGunTarget, 3, -1);
					groundWeaponState.Auxiliary.Enqueue(weaponFrame5.Shot);
				}
			}
			return weaponFrame2;
		}

		public static bool Commit(GroundVehicle v, GroundShotRecord record)
		{
			GroundWeaponState groundWeaponState = State(v);
			if (groundWeaponState == null || v.Health <= 0f)
			{
				return GroundArtilleryWeapons.Consumed(accepted: false, v, record);
			}
			if (record.Kind == GroundWeaponKind.GuidedMissile)
			{
				if (groundWeaponState.ActiveGuided > 0 || !groundWeaponState.Rack.TryConsume(out var slot))
				{
					return GroundArtilleryWeapons.Consumed(accepted: false, v, record);
				}
				record.Slot = slot;
				groundWeaponState.ActiveGuided++;
			}
			if (record.Channel == 3)
			{
				groundWeaponState.MGBurst.CommittedShot();
			}
			else if (record.Channel == 1)
			{
				groundWeaponState.AltBurst.CommittedShot();
			}
			else if (record.Kind != GroundWeaponKind.GuidedMissile)
			{
				groundWeaponState.MainBurst.CommittedShot();
			}
			return GroundArtilleryWeapons.Consumed(accepted: true, v, record);
		}

		public static void Forget(GroundSimulation sim, int id)
		{
			GroundVehicle groundVehicle = sim.FindVehicle(id);
			if (groundVehicle != null)
			{
				States.Remove(groundVehicle);
			}
		}
	}
}
