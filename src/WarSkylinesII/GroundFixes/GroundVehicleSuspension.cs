using System;
using UnityEngine;

namespace GroundInvasion.Unity
{
    // Fix53: presentation-only suspension. The simulation pose (Mount.HullPosition/HullRotation, hit boxes,
    // navigation) is never changed; only the drawn hull is tilted on a damped spring driven by the
    // vehicle's measured acceleration, turning and gun recoil impulses.
    public sealed partial class GroundVehicleVisual
    {
        // Natural frequency (Hz) and damping ratio of the hull on its suspension.
        public const float SuspensionHz = 1.5f, SuspensionDamping = .38f;
        // Radians of steady tilt per m/s^2 of longitudinal / lateral acceleration.
        public const float PitchPerAcceleration = .012f, RollPerAcceleration = .010f;
        public const float MaxTilt = .05f; // ~2.9 degrees
        public const float MaxHeave = .12f;

        float suspPitch, suspPitchRate, suspRoll, suspRollRate, suspHeave, suspHeaveRate;
        float suspLastSpeed, suspLastYaw;
        bool suspPrimed;

        // Adds an impulse in hull-relative terms from a gun fired along worldDirection.
        // impulse is the initial angular rate (rad/s) the recoil gives the hull.
        public void Kick(UnityEngine.Vector3 worldDirection, float impulse)
        {
            if (disposed || paused || !(impulse > 0) || !Finite(worldDirection) || worldDirection.sqrMagnitude < 1e-6f) return;
            var local = UnityEngine.Quaternion.Inverse(SuspensionBase) * worldDirection.normalized;
            // Recoil pushes opposite to the shot at turret height: firing forward lifts the nose
            // (negative pitch about +X), firing to the right rolls the hull to the left (positive about +Z).
            suspPitchRate -= local.z * impulse;
            suspRollRate += local.x * impulse;
            suspHeaveRate -= impulse * .35f;
        }

        UnityEngine.Quaternion SuspensionBase = UnityEngine.Quaternion.identity;

        // Returns the drawn pose for the given simulation pose.
        UnityEngine.Quaternion SuspensionPose(ref UnityEngine.Vector3 position, UnityEngine.Quaternion rotation, float signedSpeed, float dt)
        {
            SuspensionBase = rotation;
            var forward = UnityEngine.Vector3.ProjectOnPlane(rotation * UnityEngine.Vector3.forward, UnityEngine.Vector3.up);
            float yaw = forward.sqrMagnitude > 1e-4f ? Mathf.Atan2(forward.x, forward.z) : suspLastYaw;
            if (!suspPrimed || !(dt > 0) || !Finite(signedSpeed))
            {
                suspPrimed = true;
                suspLastSpeed = Finite(signedSpeed) ? signedSpeed : 0;
                suspLastYaw = yaw;
                return Tilted(ref position, rotation);
            }
            dt = Math.Min(dt, .1f);
            float longitudinal = Mathf.Clamp((signedSpeed - suspLastSpeed) / dt, -12, 12);
            float yawRate = Mathf.DeltaAngle(suspLastYaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad / dt;
            float lateral = Mathf.Clamp(signedSpeed * yawRate, -12, 12);
            suspLastSpeed = signedSpeed;
            suspLastYaw = yaw;
            // Braking (negative acceleration) dips the nose: positive rotation about +X.
            float pitchTarget = Mathf.Clamp(-longitudinal * PitchPerAcceleration, -MaxTilt, MaxTilt);
            // Turning right (positive yaw rate) rolls the body to the outside (left): positive about +Z.
            float rollTarget = Mathf.Clamp(lateral * RollPerAcceleration, -MaxTilt, MaxTilt);
            float w = 2 * Mathf.PI * SuspensionHz, damping = 2 * SuspensionDamping * w;
            int steps = Math.Max(1, (int)Math.Ceiling(dt / (1 / 120f)));
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                suspPitchRate += (w * w * (pitchTarget - suspPitch) - damping * suspPitchRate) * h;
                suspPitch += suspPitchRate * h;
                suspRollRate += (w * w * (rollTarget - suspRoll) - damping * suspRollRate) * h;
                suspRoll += suspRollRate * h;
                suspHeaveRate += (w * w * -suspHeave - damping * suspHeaveRate) * h;
                suspHeave += suspHeaveRate * h;
            }
            if (!Finite(suspPitch) || !Finite(suspRoll) || !Finite(suspHeave) || !Finite(suspPitchRate) || !Finite(suspRollRate) || !Finite(suspHeaveRate))
                suspPitch = suspRoll = suspHeave = suspPitchRate = suspRollRate = suspHeaveRate = 0;
            suspPitch = Mathf.Clamp(suspPitch, -MaxTilt, MaxTilt);
            suspRoll = Mathf.Clamp(suspRoll, -MaxTilt, MaxTilt);
            suspHeave = Mathf.Clamp(suspHeave, -MaxHeave, MaxHeave);
            return Tilted(ref position, rotation);
        }

        UnityEngine.Quaternion Tilted(ref UnityEngine.Vector3 position, UnityEngine.Quaternion rotation)
        {
            position += rotation * UnityEngine.Vector3.up * suspHeave;
            return rotation * UnityEngine.Quaternion.Euler(suspPitch * Mathf.Rad2Deg, 0, suspRoll * Mathf.Rad2Deg);
        }
    }
}
