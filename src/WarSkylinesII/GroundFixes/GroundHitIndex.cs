using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using GroundInvasion;
using static GroundInvasion.GroundSimulation;
using static GroundInvasion.SimpleCollisionWorld;

namespace GroundInvasion
{
    partial class SimpleCollisionWorld
    {
        // Fix51 (rewrite plan item 8): broad phase for projectile sweeps against vehicle hit boxes.
        // Nested into SimpleCollisionWorld by the patcher. Before Fix51 every shell step tested every hit box of
        // every vehicle (plus three small array allocations per box). The index is a flat XZ grid rebuilt with the
        // hit boxes each simulation tick; a sweep only tests boxes in the cells its segment touches, in the
        // original box order, with the original narrow-phase test, so the chosen hit is identical.
        internal static class GroundHitIndex
        {
            public const float Cell = 16f;
            public const int MinimumBoxes = 24;
            public const int MaximumCells = 64;

            public sealed class Stats { public long Builds, Queries, Fallbacks, Tested, Skipped; }

            sealed class Index
            {
                public int Count = -1;
                public readonly Dictionary<long, List<int>> Cells = new Dictionary<long, List<int>>();
                public readonly List<List<int>> Used = new List<List<int>>();
                public readonly Stack<List<int>> Spare = new Stack<List<int>>();
                public int[] Stamp = new int[0];
                public int StampValue;
                public readonly List<int> Candidates = new List<int>(64);
                public readonly Stats Stats = new Stats();
            }

            static readonly ConditionalWeakTable<SimpleCollisionWorld, Index> Indexes = new ConditionalWeakTable<SimpleCollisionWorld, Index>();

            public static Stats Statistics(SimpleCollisionWorld world)
            {
                Index index;
                return world != null && Indexes.TryGetValue(world, out index) ? index.Stats : new Stats();
            }

            static long Key(int x, int z) { return ((long)x << 32) ^ (uint)z; }
            static int CellOf(float v) { return (int)Math.Floor(v / Cell); }

            public static void Rebuild(SimpleCollisionWorld world)
            {
                if (world == null) return;
                var index = Indexes.GetOrCreateValue(world);
                foreach (var list in index.Used) { list.Clear(); index.Spare.Push(list); }
                index.Used.Clear();
                index.Cells.Clear();
                var boxes = world.Boxes;
                index.Count = -1;
                if (boxes.Count < MinimumBoxes) return;
                for (int i = 0; i < boxes.Count; i++)
                {
                    var box = boxes[i];
                    float reach = box.HalfExtents.Length();
                    if (!PhysicsNumbers.Finite(reach) || !PhysicsNumbers.Finite(box.Center.X) || !PhysicsNumbers.Finite(box.Center.Z) || reach > Cell * 8)
                        return; // leave the index disabled; the original linear sweep handles (and reports) it
                    int x0 = CellOf(box.Center.X - reach), x1 = CellOf(box.Center.X + reach);
                    int z0 = CellOf(box.Center.Z - reach), z1 = CellOf(box.Center.Z + reach);
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                        {
                            List<int> list;
                            long key = Key(x, z);
                            if (!index.Cells.TryGetValue(key, out list))
                            {
                                list = index.Spare.Count > 0 ? index.Spare.Pop() : new List<int>(8);
                                index.Cells.Add(key, list);
                                index.Used.Add(list);
                            }
                            list.Add(i);
                        }
                }
                if (index.Stamp.Length < boxes.Count) index.Stamp = new int[Math.Max(boxes.Count, index.Stamp.Length * 2)];
                index.Count = boxes.Count;
                index.Stats.Builds++;
            }

            // Same contract as SimpleCollisionWorld.Sweep.
            public static bool Sweep(SimpleCollisionWorld world, Vector3 start, Vector3 end, float radius, int ignoredEntityId, out HitResult hit)
            {
                Index index;
                if (world.GroundHeight.HasValue || !Indexes.TryGetValue(world, out index) || index.Count < 0 || index.Count != world.Boxes.Count)
                {
                    if (world.Boxes.Count >= MinimumBoxes && Indexes.TryGetValue(world, out index)) index.Stats.Fallbacks++;
                    return world.Sweep(start, end, radius, ignoredEntityId, out hit);
                }
                PhysicsNumbers.Vector(start, "start");
                PhysicsNumbers.Vector(end, "end");
                PhysicsNumbers.Nonnegative(radius, "radius");
                int x0 = CellOf(Math.Min(start.X, end.X) - radius), x1 = CellOf(Math.Max(start.X, end.X) + radius);
                int z0 = CellOf(Math.Min(start.Z, end.Z) - radius), z1 = CellOf(Math.Max(start.Z, end.Z) + radius);
                if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > MaximumCells)
                {
                    index.Stats.Fallbacks++;
                    return world.Sweep(start, end, radius, ignoredEntityId, out hit);
                }
                index.Stats.Queries++;
                var candidates = index.Candidates;
                candidates.Clear();
                if (++index.StampValue == int.MaxValue) { Array.Clear(index.Stamp, 0, index.Stamp.Length); index.StampValue = 1; }
                int stamp = index.StampValue;
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        List<int> list;
                        if (!index.Cells.TryGetValue(Key(x, z), out list)) continue;
                        for (int k = 0; k < list.Count; k++)
                        {
                            int i = list[k];
                            if (index.Stamp[i] == stamp) continue;
                            index.Stamp[i] = stamp;
                            candidates.Add(i);
                        }
                    }
                candidates.Sort();
                index.Stats.Tested += candidates.Count;
                index.Stats.Skipped += world.Boxes.Count - candidates.Count;
                hit = default(HitResult);
                bool found = false;
                var boxes = world.Boxes;
                for (int c = 0; c < candidates.Count; c++)
                {
                    var box = boxes[candidates[c]];
                    HitResult candidate;
                    if (box.EntityId != ignoredEntityId && SimpleCollisionWorld.SweepBox(start, end, radius, box, out candidate) && (!found || SimpleCollisionWorld.Before(candidate, hit)))
                    {
                        hit = candidate;
                        found = true;
                    }
                }
                return found;
            }
        }
    }
}

namespace GroundInvasion
{
    partial class GroundSimulation
    {

        // Nested into GroundSimulation: rebuilds the vehicle index right after the hit boxes are refreshed.
        internal static class GroundHitIndexHook
        {
            public static void AfterRefresh(GroundSimulation sim) { GroundHitIndex.Rebuild(sim.world.Vehicles); }
        }
    }
}
