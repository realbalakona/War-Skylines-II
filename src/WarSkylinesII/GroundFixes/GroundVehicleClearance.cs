using System;
using System.Numerics;

namespace GroundInvasion
{
    public static class GroundVehicleClearance
    {
        public struct VerticalExtent
        {
            public readonly float Bottom;
            public readonly float Top;

            public VerticalExtent(float bottom, float top)
            {
                Bottom = bottom;
                Top = top;
            }
        }

        // Unclassified terrain probes carry a radius but no model. Keep headroom for
        // large ground units and uneven ground rather than treating the probe as a point.
        public static readonly VerticalExtent DefaultFootprint = new VerticalExtent(-.25f, 5f);

        public static bool DeckAboveGroundAndWater(float deck,float ground,float waterDepth)
        {
            return deck>=ground-1&&deck>=ground+waterDepth-.1f;
        }

        public static VerticalExtent Extent(GroundVehicle vehicle)
        {
            if (vehicle == null || vehicle.Hitboxes.Count == 0)
                return DefaultFootprint;

            float bottom = 0, top = 0;
            var hull = Quaternion.Normalize(vehicle.Mount.HullRotation);
            foreach (var box in vehicle.Hitboxes)
            {
                if (box == null)
                    return DefaultFootprint;

                var rotation = hull;
                float pivotY = 0;
                if (box.Space == HitboxSpace.Turret)
                {
                    pivotY = Vector3.Transform(vehicle.Mount.TurretPivotOffset, hull).Y;
                    if (vehicle.Frame != null)
                        rotation = Quaternion.Normalize(Quaternion.Concatenate(vehicle.Frame.TurretLocalRotation, hull));
                }

                // Project the fitted oriented box onto world Y, as used by the
                // combat collision geometry, but relative to the vehicle origin.
                var up = Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(rotation));
                float centerY = pivotY + Vector3.Dot(box.LocalCenter, up);
                float reach = Vector3.Dot(box.HalfExtents, Vector3.Abs(up));
                if (!PhysicsNumbers.Finite(centerY) || !PhysicsNumbers.Finite(reach) || reach <= 0)
                    return DefaultFootprint;
                bottom = Math.Min(bottom, centerY - reach);
                top = Math.Max(top, centerY + reach);
            }

            return new VerticalExtent(bottom, top);
        }

        public static bool LevelsOverlap(float aHeight, VerticalExtent a, float bHeight, VerticalExtent b)
        {
            return aHeight + a.Bottom <= bHeight + b.Top + HeightMargin &&
                   bHeight + b.Bottom <= aHeight + a.Top + HeightMargin;
        }

        const float HeightMargin = .25f;

        public static bool Conflicts(Vector3 start, Vector3 end, VerticalExtent mover,
            GroundVehicle obstacle, float radius, bool allowSeparation)
        {
            var origin = obstacle.Mount.HullPosition;
            var delta = end - start;
            var offset = start - origin;
            float horizontalLength = delta.X * delta.X + delta.Z * delta.Z;
            float along = offset.X * delta.X + offset.Z * delta.Z;
            float radiusSquared = radius * radius;
            float closest = horizontalLength > 0 ? Clamp(-along / horizontalLength, 0, 1) : 0;
            if (HorizontalDistanceSquared(offset, delta, closest) >= radiusSquared)
                return false;

            var bounds = Extent(obstacle);
            float low = origin.Y + bounds.Bottom - mover.Top - HeightMargin;
            float high = origin.Y + bounds.Top - mover.Bottom + HeightMargin;
            if (delta.Y == 0)
            {
                if (start.Y < low || start.Y > high)
                    return false;
            }
            else
            {
                // Restrict the candidate collision to times when the two vertical
                // envelopes overlap. A ramp can enter or leave that interval.
                float first = (low - start.Y) / delta.Y;
                float last = (high - start.Y) / delta.Y;
                float begin = Math.Max(0, Math.Min(first, last));
                float finish = Math.Min(1, Math.Max(first, last));
                if (begin > finish)
                    return false;
                closest = Clamp(closest, begin, finish);
            }

            if (HorizontalDistanceSquared(offset, delta, closest) >= radiusSquared)
                return false;

            // A vehicle already inside another unit's clearance radius may move
            // directly away. A segment that starts clear must never cut through it.
            bool startsOverlapping = start.Y >= low && start.Y <= high &&
                HorizontalDistanceSquared(offset, delta, 0) < radiusSquared;
            return !(allowSeparation && startsOverlapping && along >= 0 && horizontalLength > 0);
        }

        static float HorizontalDistanceSquared(Vector3 offset, Vector3 delta, float at)
        {
            float x = offset.X + at * delta.X;
            float z = offset.Z + at * delta.Z;
            return x * x + z * z;
        }

        static float Clamp(float value, float min, float max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        // Both native samplers supply the resolved road/terrain height.
        public static bool DefenseOccupies(Vector3 position, float surfaceHeight, float radius, GroundVehicle defense)
        {
            if (defense.Health <= 0 || defense.Hitboxes.Count == 0 || GroundPlayerNavigationScope.Ignore(defense))
                return false;

            position.Y = surfaceHeight;
            float separation = radius + defense.Hitboxes[0].HalfExtents.Length();
            var offset = position - defense.Mount.HullPosition;
            if (offset.X * offset.X + offset.Z * offset.Z >= separation * separation)
                return false;

            var mover = GroundPlayerNavigationScope.MovingVehicle;
            if (mover == null)
                return Conflicts(position, position, DefaultFootprint, defense, separation, false);
            return Conflicts(position, position, Extent(mover), defense, separation, false);
        }
    }
}
