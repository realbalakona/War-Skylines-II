using System;
using System.Collections.Generic;
using System.Numerics;
namespace GroundInvasion
{
    public static class GroundTravelRoute
    {
        public sealed class Result
        {
            public bool Success;
            public List<Vector3> Route;
            public double Seconds;
            public int Expanded;
            public string Mode, Failure;
        }

        public static IEnumerator<int> Measure(IncrementalNavigation nav, List<Vector3> route, float radius, float speed, Result result)
        {
            double seconds = 0;
            Vector3 previous = Vector3.Zero;
            for (int i = 1; i < route.Count; i++)
            {
                var a = route[i - 1];
                var b = route[i];
                double length = IncrementalNavigation.Distance(a, b);
                int steps = Math.Max(1, (int)Math.Ceiling(length / 4));
                for (int j = 0; j < steps; j++)
                {
                    var sample = new NavigationSample();
                    using (var work = nav.Sample(Vector3.Lerp(a, b, (j + .5f) / steps), radius, sample))
                        while (work.MoveNext()) yield return 0;
                    if (!nav.Passable(sample)) { result.Success = false; yield break; }
                    seconds += length / steps / Math.Max(.1f, speed) * (sample.OnRoad ? 1 : IncrementalNavigation.OffRoadCost);
                }
                var direction = b - a;
                direction.Y = 0;
                if (direction.LengthSquared() > .01f)
                {
                    direction = Vector3.Normalize(direction);
                    if (previous.LengthSquared() > .01f)
                        seconds += Math.Acos(Math.Max(-1, Math.Min(1, Vector3.Dot(previous, direction)))) * .8;
                    previous = direction;
                }
                yield return 0;
            }
            result.Seconds = seconds;
            result.Success = true;
        }

        static bool AtLowerBound(Result result, double lowerBound)
        {
            // Only nonnegative distance/speed and turn costs exist in this ETA model.
            // Empty caller road snapshots are never treated as proof of uniform terrain.
            return result.Success && result.Seconds <= lowerBound + 1e-6 * Math.Max(1, lowerBound);
        }

        static IEnumerator<int> Consider(IncrementalNavigation nav, List<Vector3> route, float radius, float speed, string mode, Result output)
        {
            var cost = new Result();
            using (var work = Measure(nav, route, radius, speed, cost))
                while (work.MoveNext()) yield return 0;
            if (cost.Success && (!output.Success || cost.Seconds < output.Seconds))
            {
                output.Success = true;
                output.Route = route;
                output.Seconds = cost.Seconds;
                output.Mode = mode;
            }
        }

        static void CheckRevision(IncrementalNavigation nav, int revision, Result output)
        {
            if (revision != nav.Revision) { output.Success = false; output.Failure = "WorldChanged"; }
        }

        public static IEnumerator<int> Find(IncrementalNavigation nav, RoadSnapshot roads, Vector3 start, Vector3 goal, float radius, float speed, Result output, int maxExpanded = 2048)
        {
            output.Success = false;
            output.Route = null;
            output.Seconds = double.PositiveInfinity;
            output.Expanded = 0;
            output.Mode = output.Failure = null;
            int revision = nav.Revision;
            var first = new NavigationSample();
            var last = new NavigationSample();
            using (var work = nav.Sample(start, radius, first)) while (work.MoveNext()) yield return 0;
            using (var work = nav.Sample(goal, radius, last)) while (work.MoveNext()) yield return 0;
            if (!nav.Passable(first) || !nav.Passable(last))
            {
                output.Failure = "EndpointBlocked";
                CheckRevision(nav, revision, output);
                yield break;
            }
            if (Math.Abs(first.Value.Height - start.Y) > .75 || Math.Abs(last.Value.Height - goal.Y) > .75)
            {
                output.Failure = "EndpointLayerMismatch";
                CheckRevision(nav, revision, output);
                yield break;
            }
            start.Y = first.Value.Height;
            goal.Y = last.Value.Height;
            double lowerBound = IncrementalNavigation.Distance(start, goal) / Math.Max(.1f, speed) * nav.MinimumTravelMultiplier;

            // Preserve this physically checked incumbent even if a bounded grid later
            // finds a longer alternative. All three proposals compete on the same cost.
            var direct = new IncrementalNavigation.SegmentResult();
            using (var work = nav.Segment(start, goal, radius, direct)) while (work.MoveNext()) yield return 0;
            if (direct.Success)
                using (var work = Consider(nav, direct.Profile, radius, speed, "direct", output))
                    while (work.MoveNext()) yield return 0;
            if (AtLowerBound(output, lowerBound))
            {
                CheckRevision(nav, revision, output);
                yield break;
            }

            maxExpanded = Math.Max(0, maxExpanded);
            var road = new IncrementalNavigation.Result();
            if (maxExpanded > 0 && roads != null && roads.Points.Count > 0)
            {
                using (var work = IncrementalRoadRoute.Find(roads, nav, start, goal, radius, road, Math.Max(1, maxExpanded / 2), SpawnRoadLimits.RoadSearchRadius, true) /* Fix46: 1000 m connectors, compact level legs */)
                    while (work.MoveNext()) yield return 0;
                output.Expanded += road.Expanded;
                if (road.Success)
                    using (var work = Consider(nav, road.Route, radius, speed, "road", output))
                        while (work.MoveNext()) yield return 0;
                if (AtLowerBound(output, lowerBound))
                {
                    CheckRevision(nav, revision, output);
                    yield break;
                }
            }

            var grid = new IncrementalNavigation.Result();
            int remaining = Math.Max(0, maxExpanded - output.Expanded);
            if (remaining > 0)
            {
                bool previous = nav.TravelWeighted;
                nav.TravelWeighted = true;
                try
                {
                    using (var work = nav.Find(start, goal, radius, grid, remaining))
                        while (work.MoveNext()) yield return 0;
                }
                finally { nav.TravelWeighted = previous; }
                output.Expanded += grid.Expanded;
                if (grid.Success)
                    using (var work = Consider(nav, grid.Route, radius, speed, "mixed/off-road", output))
                        while (work.MoveNext()) yield return 0;
            }
            if (!output.Success) output.Failure = remaining > 0 ? grid.Failure ?? "NoSafeRoute" : "ExpansionBudget";
            CheckRevision(nav, revision, output);
        }
    }
}
