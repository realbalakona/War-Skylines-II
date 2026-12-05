using System;
using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class GroundWreckPolicy
	{
		private sealed class Entry
		{
			internal int Id;

			internal float Age;
		}

		public const int Capacity = 8;

		public const float Lifetime = 45f;

		public const float SmokeSeconds = 15f;

		private readonly List<Entry> entries = new List<Entry>();

		public int Count => entries.Count;

		public bool Add(int id, bool destroyed, out int evicted)
		{
			evicted = 0;
			if (!destroyed || id <= 0)
			{
				return false;
			}
			foreach (Entry entry in entries)
			{
				if (entry.Id == id)
				{
					return false;
				}
			}
			if (entries.Count >= 8)
			{
				evicted = entries[0].Id;
				entries.RemoveAt(0);
			}
			entries.Add(new Entry
			{
				Id = id
			});
			return true;
		}

		public float Age(int id)
		{
			foreach (Entry entry in entries)
			{
				if (entry.Id == id)
				{
					return entry.Age;
				}
			}
			return 45f;
		}

		public bool EmitsSmoke(int id)
		{
			return Age(id) < 15f;
		}

		public List<int> Advance(float dt, bool paused)
		{
			if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f)
			{
				throw new ArgumentOutOfRangeException("dt");
			}
			List<int> list = new List<int>();
			if (paused || dt == 0f)
			{
				return list;
			}
			for (int num = entries.Count - 1; num >= 0; num--)
			{
				entries[num].Age += dt;
				if (entries[num].Age >= 45f)
				{
					list.Add(entries[num].Id);
					entries.RemoveAt(num);
				}
			}
			return list;
		}

		public void Clear()
		{
			entries.Clear();
		}
	}
}
