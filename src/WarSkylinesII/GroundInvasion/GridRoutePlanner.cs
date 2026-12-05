using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace GroundInvasion
{
	public sealed partial class GridRoutePlanner
	{
		private struct SampleKey : IEquatable<SampleKey>
		{
			internal float X;

			internal float Z;

			internal float Radius;

			public bool Equals(SampleKey other)
			{
				if (X == other.X && Z == other.Z)
				{
					return Radius == other.Radius;
				}
				return false;
			}

			public override bool Equals(object obj)
			{
				if (obj is SampleKey)
				{
					return Equals((SampleKey)obj);
				}
				return false;
			}

			public override int GetHashCode()
			{
				return (((X.GetHashCode() * 397) ^ Z.GetHashCode()) * 397) ^ Radius.GetHashCode();
			}
		}

		private struct CachedSample
		{
			internal bool Known;

			internal GroundTerrainSample Value;
		}

		private struct OpenNode
		{
			internal int Index;

			internal double G;

			internal double F;
		}

		private readonly IGroundTerrain terrain;

		private readonly RoutePlannerSettings settings;

		private readonly Dictionary<SampleKey, CachedSample> cache = new Dictionary<SampleKey, CachedSample>();

		private int revision;

		public int LastExpandedNodes { get; private set; }

		public int CachedSampleCount => GroundGridNavigation.Count(this);

		public GridRoutePlanner(IGroundTerrain terrain, RoutePlannerSettings settings = null)
		{
			if (terrain == null)
			{
				throw new ArgumentNullException("terrain");
			}
			this.terrain = terrain;
			this.settings = settings ?? new RoutePlannerSettings();
			this.settings.Validate();
			revision = terrain.Revision;
		}

		public void ClearCache()
		{
			GroundGridNavigation.Clear(this);
		}

		public bool TrySamplePassable(Vector3 position, float radius, out GroundTerrainSample sample)
		{
			return GroundGridNavigation.SamplePassable(this, position, radius, out sample);
		}

		public bool IsSegmentPassable(Vector3 start, Vector3 end, float radius)
		{
			return GroundGridNavigation.Segment(this, start, end, radius);
		}

		public bool TryFindRoute(Vector3 start, Vector3 goal, float radius, out List<Vector3> route, int expansionBudget = 0)
		{
			return GroundGridNavigation.Find(this, start, goal, radius, out route, expansionBudget);
		}

		private int Cell(float coordinate)
		{
			double num = Math.Floor(coordinate / settings.CellSize);
			if (num < -10000000.0 || num > 10000000.0)
			{
				throw new ArgumentOutOfRangeException("coordinate", "Outside the bounded game navigation coordinate range.");
			}
			return (int)num;
		}

		private Vector3 Point(int x, int z)
		{
			return new Vector3(((float)x + 0.5f) * settings.CellSize, 0f, ((float)z + 0.5f) * settings.CellSize);
		}

		internal static double HorizontalDistance(Vector3 a, Vector3 b)
		{
			double num = (double)a.X - (double)b.X;
			double num2 = (double)a.Z - (double)b.Z;
			return Math.Sqrt(num * num + num2 * num2);
		}

		private static bool Earlier(OpenNode a, OpenNode b)
		{
			if (!(a.F < b.F))
			{
				if (a.F == b.F)
				{
					if (!(a.G < b.G))
					{
						if (a.G == b.G)
						{
							return a.Index < b.Index;
						}
						return false;
					}
					return true;
				}
				return false;
			}
			return true;
		}

		private static void Push(List<OpenNode> heap, OpenNode value)
		{
			int num = heap.Count;
			heap.Add(value);
			while (num > 0)
			{
				int num2 = (num - 1) / 2;
				if (!Earlier(value, heap[num2]))
				{
					break;
				}
				heap[num] = heap[num2];
				num = num2;
			}
			heap[num] = value;
		}

		private static OpenNode Pop(List<OpenNode> heap)
		{
			OpenNode result = heap[0];
			OpenNode openNode = heap[heap.Count - 1];
			heap.RemoveAt(heap.Count - 1);
			if (heap.Count == 0)
			{
				return result;
			}
			int num = 0;
			while (num * 2 + 1 < heap.Count)
			{
				int num2 = num * 2 + 1;
				if (num2 + 1 < heap.Count && Earlier(heap[num2 + 1], heap[num2]))
				{
					num2++;
				}
				if (!Earlier(heap[num2], openNode))
				{
					break;
				}
				heap[num] = heap[num2];
				num = num2;
			}
			heap[num] = openNode;
			return result;
		}
	}
}
