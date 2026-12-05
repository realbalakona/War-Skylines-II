using System;
using System.Collections.Generic;
using System.Numerics;
namespace GroundInvasion
{
    // Fix50: one driving model shared by enemy waves, artillery escorts and player armor.
    // Pure math with no terrain or Unity access, so offline tests cover it directly.
    public struct SteeringNeighbor
    {
        public Vector3 Position, Velocity;
        public float Radius;
        public int Id;
    }

    public struct SteeringResult
    {
        public float Lateral;      // signed sideways bias (right positive), clamped to [-2, 2]
        public float SpeedCap;     // highest speed allowed by vehicles ahead
        public int PassSide;       // +1 right, -1 left, 0 none
        public bool Following, Overtaking, Braking;
    }

    public static class GroundLocalSteering
    {
        // Convoy spacing: the gap to a leader grows with speed (seconds of travel).
        public const float HeadwaySeconds = 1.2f;
        // A leader slower than this fraction of our top speed is overtaken instead of followed.
        public const float OvertakeFraction = .6f;
        // Heading error above which a tracked vehicle pivots instead of driving.
        public const float PivotRadians = (float)(Math.PI / 3);
        public const float MinimumGap = 2f;

        public static Vector3 Right(Vector3 forward) { return new Vector3(forward.Z, 0, -forward.X); }

        public static float Wrap(float angle)
        {
            if (float.IsNaN(angle) || float.IsInfinity(angle)) return 0;
            angle = (float)Math.IEEERemainder(angle, Math.PI * 2);
            return angle;
        }

        // Turn toward a heading at a limited rate.
        public static float Turn(float yaw, float desired, float turnRateDegrees, float dt)
        {
            float limit = turnRateDegrees * (float)Math.PI / 180f * Math.Max(0, dt);
            return Wrap(yaw + Math.Max(-limit, Math.Min(limit, Wrap(desired - yaw))));
        }

        // Tracked vehicles keep driving while they turn; they only stop to pivot on sharp corners.
        public static float TurnSpeed(float maxSpeed, float headingError)
        {
            float error = Math.Abs(Wrap(headingError));
            if (error > PivotRadians) return 0;
            float c = (float)Math.Cos(error);
            return maxSpeed * c * c;
        }

        public static float StoppingSpeed(float braking, double distance)
        {
            return (float)Math.Sqrt(2.0 * Math.Max(0, braking) * Math.Max(0.0, distance));
        }

        public static float Accelerate(float speed, float target, float acceleration, float braking, float dt)
        {
            float rate = target < speed ? braking : acceleration;
            return speed + Math.Max(-rate * dt, Math.Min(rate * dt, target - speed));
        }

        // Desired following gap (surface to surface) behind a leader moving at leaderSpeed.
        public static float FollowGap(float leaderSpeed)
        {
            return MinimumGap + Math.Max(0, leaderSpeed) * HeadwaySeconds;
        }

        public static SteeringResult Evaluate(Vector3 position, Vector3 forward, float radius, float speed, float maxSpeed, int id,
            float separation, IList<SteeringNeighbor> others, Func<int, bool> sideOpen)
        {
            var result = new SteeringResult { SpeedCap = float.MaxValue };
            forward.Y = 0;
            if (forward.LengthSquared() < 1e-8f) forward = Vector3.UnitZ;
            forward = Vector3.Normalize(forward);
            var right = Right(forward);
            float lateral = 0;
            float nearestBlocking = float.MaxValue;
            int blockingIndex = -1;
            for (int i = 0; i < others.Count; i++)
            {
                var other = others[i];
                var d = other.Position - position; d.Y = 0;
                float distance = d.Length();
                if (distance <= 1e-4f) continue;
                float clearance = radius + other.Radius + separation;
                float ahead = Vector3.Dot(d, forward);
                // Vehicles behind never push a leader off its route.
                if (ahead < -clearance * .5f) continue;
                float range = clearance + 4 + Math.Max(0, speed) * HeadwaySeconds;
                if (distance >= range) continue;
                float side = Vector3.Dot(d, right);
                if (ahead > 0) lateral -= side / distance * Math.Min(1, (range - distance) / 4) * 1.5f;
                if (ahead > 0 && Math.Abs(side) < clearance * .9f && ahead < nearestBlocking)
                {
                    nearestBlocking = ahead;
                    blockingIndex = i;
                }
            }
            if (blockingIndex >= 0)
            {
                var leader = others[blockingIndex];
                var d = leader.Position - position; d.Y = 0;
                float clearance = radius + leader.Radius + separation;
                float ahead = Vector3.Dot(d, forward), side = Vector3.Dot(d, right);
                float gap = ahead - clearance;
                float leaderAlong = Vector3.Dot(leader.Velocity, forward);
                if (leaderAlong >= maxSpeed * OvertakeFraction)
                {
                    // Convoy: match the leader's speed and hold a speed-scaled gap.
                    result.Following = true;
                    result.SpeedCap = Math.Max(0, leaderAlong + (gap - FollowGap(leaderAlong)) * .5f);
                }
                else
                {
                    // Slow, stopped or oncoming: pass on the side we are already offset to.
                    int pass = side > .3f ? -1 : side < -.3f ? 1 : (id % 2 == 0 ? 1 : -1);
                    if (sideOpen != null && !sideOpen(pass)) pass = sideOpen(-pass) ? -pass : 0;
                    if (pass != 0)
                    {
                        result.Overtaking = true;
                        result.PassSide = pass;
                        float urgency = Math.Max(0, Math.Min(1, 1 - gap / Math.Max(1, 4 + Math.Max(0, speed) * HeadwaySeconds)));
                        lateral += pass * (.6f + 2f * urgency);
                        // Keep rolling while the lane change opens up, but never into contact.
                        float overlap = clearance - Math.Abs(side);
                        if (overlap > 0) result.SpeedCap = Math.Max(0, Math.Max(Math.Min(maxSpeed * .5f, 1.5f), gap * .6f));
                    }
                    else
                    {
                        result.Braking = true;
                        result.SpeedCap = Math.Max(0, gap * .7f);
                    }
                }
            }
            result.Lateral = Math.Max(-2, Math.Min(2, lateral));
            return result;
        }

        // When the next step would bring us closer than clearance to a neighbor, slide along it instead
        // of stopping dead. Returns false if no sliding step keeps every clearance.
        public static bool Slide(Vector3 position, Vector3 heading, float step, float radius, float separation,
            IList<SteeringNeighbor> others, out Vector3 next)
        {
            next = position;
            if (step <= 1e-4f) return false;
            heading.Y = 0;
            if (heading.LengthSquared() < 1e-8f) return false;
            heading = Vector3.Normalize(heading);
            int worst = -1; double worstDistance = double.MaxValue;
            var tentative = position + heading * step;
            for (int i = 0; i < others.Count; i++)
            {
                double now = Flat(position, others[i].Position), then = Flat(tentative, others[i].Position);
                float clearance = radius + others[i].Radius + separation;
                if (then < clearance && then < now && then < worstDistance) { worst = i; worstDistance = then; }
            }
            if (worst < 0) return false;
            var away = position - others[worst].Position; away.Y = 0;
            if (away.LengthSquared() < 1e-8f) return false;
            away = Vector3.Normalize(away);
            var tangent = Right(-away);
            if (Vector3.Dot(tangent, heading) < 0) tangent = -tangent;
            if (Vector3.Dot(tangent, heading) < .2f) return false;
            var candidate = position + tangent * step * .5f;
            for (int i = 0; i < others.Count; i++)
            {
                double now = Flat(position, others[i].Position), then = Flat(candidate, others[i].Position);
                float clearance = radius + others[i].Radius + separation;
                if (then < clearance && then < now - 1e-4) return false;
            }
            candidate.Y = position.Y;
            next = candidate;
            return true;
        }

        public static double Flat(Vector3 a, Vector3 b)
        {
            double x = a.X - b.X, z = a.Z - b.Z;
            return Math.Sqrt(x * x + z * z);
        }
    }
}
