using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using static GroundInvasion.InvasionWaveController;

namespace GroundInvasion
{

    public sealed class GroundTargetPolicy
    {
        private sealed class Clock
        {
            internal double LastStructure;

            internal double LastNow;
        }

        public const double StructureSearchSeconds = 30.0;

        public const double CarFallbackSeconds = 30.0;

        private readonly ConditionalWeakTable<GroundVehicle, Clock> clocks = new ConditionalWeakTable<GroundVehicle, Clock>();

        public GroundAttackTarget Select(GroundVehicle vehicle, IList<GroundAttackTarget> candidates, double now)
        {
            if (GroundArtilleryStaging.Contains(vehicle)) return GroundAssignmentRuntime.Commit(null,vehicle,now);
            if (vehicle == null || vehicle.Team != GroundTeam.Invader || vehicle.Health <= 0f || candidates == null || double.IsNaN(now) || double.IsInfinity(now) || now < 0.0)
            {
                return GroundAssignmentRuntime.Commit(null, vehicle, now);
            }
            if (!clocks.TryGetValue(vehicle, out var value))
            {
                value = new Clock
                {
                    LastStructure = now,
                    LastNow = now
                };
                clocks.Add(vehicle, value);
            }
            if (now < value.LastNow)
            {
                value.LastStructure = now;
            }
            value.LastNow = now;
            Vector3 a = vehicle.Mount.HullPosition + Vector3.Transform(vehicle.Mount.TurretPivotOffset + vehicle.Mount.GunPivotOffset, vehicle.Mount.HullRotation);
            double num = (double)GroundWeaponRuntime.CompatibleRange(vehicle.Definition.Projectile, vehicle) * 0.85;
            GroundAttackTarget groundAttackTarget = null;
            GroundAttackTarget groundAttackTarget2 = null;
            double num2 = double.PositiveInfinity;
            double num3 = double.PositiveInfinity;
            foreach (GroundAttackTarget candidate in candidates)
            {
                if (candidate == null || candidate.Id <= 0 || candidate.Id == vehicle.Id || !candidate.Exists || !candidate.Targetable || !candidate.PlayerAsset || !candidate.HasLineOfFire || !candidate.DamageAllowed || candidate.RejectedUntil > now || candidate.Class < GroundTargetClass.AirDefense || candidate.Class > GroundTargetClass.Car || !Finite(candidate.Position) || !Finite(candidate.Velocity))
                {
                    continue;
                }
                double num4 = DistanceSquared(a, candidate.Position);
                if (num4 > GroundWeaponEligibility.CandidateRangeSquared(vehicle, candidate))
                {
                    continue;
                }
                double num5 = -GroundTargetRouting.CombatScore(vehicle, candidate, now);
                if (candidate.Class == GroundTargetClass.Car)
                {
                    if (groundAttackTarget2 == null || num5 < num3 || (num5 == num3 && candidate.Id < groundAttackTarget2.Id))
                    {
                        groundAttackTarget2 = candidate;
                        num3 = num5;
                    }
                }
                else if (groundAttackTarget == null || num5 < num2 || (num5 == num2 && candidate.Id < groundAttackTarget.Id))
                {
                    groundAttackTarget = candidate;
                    num2 = num5;
                }
            }
            if (groundAttackTarget != null)
            {
                value.LastStructure = now;
                return GroundAssignmentRuntime.Commit(groundAttackTarget, vehicle, now);
            }
            if (!((now - value.LastStructure) % 60.0 >= 30.0))
            {
                return GroundAssignmentRuntime.Commit(null, vehicle, now);
            }
            return GroundAssignmentRuntime.Commit(groundAttackTarget2, vehicle, now);
        }

        private static double DistanceSquared(Vector3 a, Vector3 b)
        {
            double num = (double)a.X - (double)b.X;
            double num2 = (double)a.Y - (double)b.Y;
            double num3 = (double)a.Z - (double)b.Z;
            return num * num + num2 * num2 + num3 * num3;
        }

        private static bool Finite(Vector3 v)
        {
            if (!float.IsNaN(v.X) && !float.IsInfinity(v.X) && !float.IsNaN(v.Y) && !float.IsInfinity(v.Y) && !float.IsNaN(v.Z))
            {
                return !float.IsInfinity(v.Z);
            }
            return false;
        }
    }

}
