using System;
using System.Numerics;

namespace GroundInvasion
{
	public sealed class WeaponController
	{
		private struct Pose
		{
			internal Quaternion TurretRotation;

			internal Quaternion GunRotation;

			internal Vector3 BarrelOffset;

			internal Vector3 Muzzle;

			internal Vector3 Forward;
		}

		private struct AimSolution
		{
			internal Vector3 Direction;

			internal float Yaw;

			internal float Elevation;

			internal float FlightTime;

			internal bool WithinElevationLimits;

			internal bool InRange;
		}

		internal static class GroundWeaponAimSync
		{
			public static void Copy(WeaponController from, WeaponController to)
			{
				to.yaw = from.yaw;
				to.elevation = from.elevation;
			}
		}

		private readonly WeaponDefinition definition;

		private float yaw;

		private float elevation;

		private double reloadRemaining;

		private double recoilAge = -1.0;

		private float activeRecoilDistance;

		private float activeKickSeconds;

		private float activeReturnSeconds;

		private double effectAge = double.PositiveInfinity;

		public WeaponDefinition Definition => definition;

		public float ReloadRemaining => (float)reloadRemaining;

		public void RestoreReload(float seconds)
		{
			if (float.IsNaN(seconds) || float.IsInfinity(seconds))
			{
				throw new ArgumentOutOfRangeException("seconds");
			}
			reloadRemaining = Math.Max(0f, Math.Min(definition.ReloadSeconds, seconds));
		}

		public WeaponController(WeaponDefinition definition)
		{
			if (definition == null)
			{
				throw new ArgumentNullException("definition");
			}
			definition.Validate();
			this.definition = definition;
			elevation = WeaponMath.Clamp(0f, definition.MinElevationDegrees, definition.MaxElevationDegrees);
		}

		public WeaponFrame Update(float dt, MountPose mount, TargetKinematics target, bool trigger, Vector3 gravity)
		{
			WeaponMath.NonNegative(dt, "dt");
			if (mount == null)
			{
				throw new ArgumentNullException("mount");
			}
			definition.Validate();
			ValidateMount(mount);
			Quaternion hullRotation = WeaponMath.Rotation(mount.HullRotation);
			WeaponMath.Finite(gravity, "gravity");
			Vector3 vector = gravity * definition.Projectile.GravityScale;
			WeaponMath.Finite(vector, "gravity");
			if (target != null)
			{
				WeaponMath.Finite(target.Position, "Position");
				WeaponMath.Finite(target.Velocity, "Velocity");
			}
			reloadRemaining = Math.Max(0.0, reloadRemaining - (double)dt);
			if (recoilAge >= 0.0)
			{
				recoilAge += dt;
				if (recoilAge >= (double)activeKickSeconds + (double)activeReturnSeconds)
				{
					recoilAge = -1.0;
				}
			}
			effectAge += dt;
			elevation = WeaponMath.Clamp(elevation, definition.MinElevationDegrees, definition.MaxElevationDegrees);
			Pose pose = GetPose(mount, hullRotation);
			AimSolution result = default;
			if (target != null && TryAim(pose, mount, hullRotation, target, vector, checkPathRange: false, out result))
			{
				yaw = WeaponMath.Step(yaw, result.Yaw, definition.TurretTurnSpeedDegrees, dt, wrap: true);
				float to = WeaponMath.Clamp(result.Elevation, definition.MinElevationDegrees, definition.MaxElevationDegrees);
				elevation = WeaponMath.Step(elevation, to, definition.ElevationSpeedDegrees, dt, wrap: false);
			}
			pose = GetPose(mount, hullRotation);
			bool flag = target != null && TryAim(pose, mount, hullRotation, target, vector, checkPathRange: true, out result);
			if (!flag)
			{
				result = default;
			}
			bool flag2 = flag && result.WithinElevationLimits;
			bool flag3 = flag && result.InRange;
			float num = (flag ? AngleDegrees(pose.Forward, result.Direction) : 180f);
			bool flag4 = (flag & flag2 & flag3) && num <= definition.AimToleranceDegrees + 1E-05f;
			ShotRequest shot = null;
			bool flag5 = recoilAge < 0.0 || activeRecoilDistance <= 0f;
			if (((trigger & flag4) && reloadRemaining <= 0.0) & flag5)
			{
				Vector3 velocity = mount.HullVelocity + pose.Forward * definition.Projectile.MuzzleSpeed;
				shot = new ShotRequest
				{
					Position = pose.Muzzle,
					Velocity = velocity,
					Direction = pose.Forward,
					TargetId = target.EntityId,
					FlightTime = result.FlightTime
				};
				reloadRemaining = definition.ReloadSeconds;
				activeRecoilDistance = definition.RecoilDistance;
				activeKickSeconds = definition.RecoilKickSeconds;
				activeReturnSeconds = definition.RecoilReturnSeconds;
				recoilAge = ((activeRecoilDistance > 0f) ? 0.0 : (-1.0));
				effectAge = 0.0;
			}
			return new WeaponFrame
			{
				YawDegrees = yaw,
				ElevationDegrees = elevation,
				TurretLocalRotation = pose.TurretRotation,
				GunLocalRotation = pose.GunRotation,
				BarrelLocalOffset = pose.BarrelOffset,
				MuzzleWorldPosition = pose.Muzzle,
				MuzzleWorldForward = pose.Forward,
				AimAligned = flag4,
				Shot = shot,
				ReloadRemainingSeconds = (float)reloadRemaining,
				RecoilProgress = GetRecoilFraction(),
				MuzzleFlashActive = (effectAge < (double)definition.FlashSeconds),
				MuzzleSmokeActive = (effectAge < (double)definition.SmokeSeconds),
				HasBallisticSolution = flag,
				TargetWithinElevationLimits = flag2,
				TargetInRange = flag3
			};
		}

		private bool TryAim(Pose pose, MountPose mount, Quaternion hullRotation, TargetKinematics target, Vector3 gravity, bool checkPathRange, out AimSolution result)
		{
			result = default;
			ProjectileDefinition projectile = definition.Projectile;
			if (!GroundArtilleryWeapons.Solve(pose.Muzzle, target.Position, target.Velocity, mount.HullVelocity, projectile.MuzzleSpeed, gravity, projectile.LinearDrag, projectile.MaxLifetime, out var initial, out var time, Definition))
			{
				return false;
			}
			if (!WeaponMath.IsFinite(time) || time <= 0f || time > projectile.MaxLifetime)
			{
				return false;
			}
			Vector3 v = initial - mount.HullVelocity;
			double num = WeaponMath.Length(v);
			if (num <= 1E-08 || double.IsNaN(num) || double.IsInfinity(num))
			{
				return false;
			}
			Vector3 vector = new Vector3((float)((double)v.X / num), (float)((double)v.Y / num), (float)((double)v.Z / num));
			Vector3 vector2 = Vector3.Transform(vector, Quaternion.Conjugate(hullRotation));
			float num2 = (float)Math.Sqrt((double)vector2.X * (double)vector2.X + (double)vector2.Z * (double)vector2.Z);
			float num3 = ((num2 < 1E-07f) ? yaw : ((float)Math.Atan2(vector2.X, vector2.Z) * 57.29578f));
			float num4 = (float)Math.Atan2(vector2.Y, num2) * 57.29578f;
			bool withinElevationLimits = num4 >= definition.MinElevationDegrees - 0.0001f && num4 <= definition.MaxElevationDegrees + 0.0001f;
			Vector3 vector3 = target.Position + target.Velocity * time;
			bool flag = WeaponMath.Length(target.Position - pose.Muzzle) <= (double)projectile.MaxRange && WeaponMath.Length(vector3 - pose.Muzzle) <= (double)projectile.MaxRange;
			if (flag & checkPathRange)
			{
				flag = WithinPathRange(initial, gravity, projectile.LinearDrag, time, projectile.MaxRange);
			}
			result = new AimSolution
			{
				Direction = vector,
				Yaw = num3,
				Elevation = num4,
				FlightTime = time,
				WithinElevationLimits = withinElevationLimits,
				InRange = flag
			};
			return true;
		}

		private static bool WithinPathRange(Vector3 velocity, Vector3 gravity, float drag, float time, float maxRange)
		{
			double num = (double)time / 128.0;
			double num2 = 0.0;
			double val = WeaponMath.Length(velocity);
			for (int i = 1; i <= 128; i++)
			{
				double num3 = WeaponMath.Length(Ballistics.VelocityAtTime(velocity, gravity, drag, (float)(num * (double)i)));
				if (double.IsNaN(num3) || double.IsInfinity(num3))
				{
					return false;
				}
				num2 += num * Math.Max(val, num3);
				if (num2 > (double)maxRange)
				{
					return false;
				}
				val = num3;
			}
			return true;
		}

		private Pose GetPose(MountPose mount, Quaternion hullRotation)
		{
			Quaternion quaternion = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw * (MathF.PI / 180f));
			Quaternion quaternion2 = Quaternion.CreateFromAxisAngle(Vector3.UnitX, (0f - elevation) * (MathF.PI / 180f));
			Quaternion quaternion3 = Quaternion.Normalize(hullRotation * quaternion);
			Quaternion rotation = Quaternion.Normalize(quaternion3 * quaternion2);
			Vector3 vector = new Vector3(0f, 0f, (0f - activeRecoilDistance) * GetRecoilFraction());
			Vector3 vector2 = mount.HullPosition + Vector3.Transform(mount.TurretPivotOffset, hullRotation) + Vector3.Transform(mount.GunPivotOffset, quaternion3) + Vector3.Transform(mount.MuzzleOffset + vector, rotation);
			WeaponMath.Finite(vector2, "ComputedMuzzlePosition");
			return new Pose
			{
				TurretRotation = quaternion,
				GunRotation = quaternion2,
				BarrelOffset = vector,
				Muzzle = vector2,
				Forward = Vector3.Normalize(Vector3.Transform(Vector3.UnitZ, rotation))
			};
		}

		private float GetRecoilFraction()
		{
			if (recoilAge < 0.0 || activeRecoilDistance <= 0f)
			{
				return 0f;
			}
			if (recoilAge < (double)activeKickSeconds)
			{
				return Smooth((float)(recoilAge / (double)activeKickSeconds));
			}
			return 1f - Smooth((float)((recoilAge - (double)activeKickSeconds) / (double)activeReturnSeconds));
		}

		private static float Smooth(float t)
		{
			t = WeaponMath.Clamp(t, 0f, 1f);
			return t * t * (3f - 2f * t);
		}

		private static float AngleDegrees(Vector3 a, Vector3 b)
		{
			return (float)(Math.Atan2(WeaponMath.Length(Vector3.Cross(a, b)), WeaponMath.Clamp(Vector3.Dot(a, b), -1f, 1f)) * 180.0 / Math.PI);
		}

		private static void ValidateMount(MountPose mount)
		{
			WeaponMath.Finite(mount.HullPosition, "HullPosition");
			WeaponMath.Finite(mount.HullVelocity, "HullVelocity");
			WeaponMath.Finite(mount.TurretPivotOffset, "TurretPivotOffset");
			WeaponMath.Finite(mount.GunPivotOffset, "GunPivotOffset");
			WeaponMath.Finite(mount.MuzzleOffset, "MuzzleOffset");
		}
	}
}
