using System.Collections.Generic;
using Unity.Entities;

namespace WarSkylinesII.UI
{
	public static class RadarUiTrackRegistry
	{
		private static readonly object Sync = new object();

		private static readonly HashSet<Entity> Threats = new HashSet<Entity>();

		private static int _revision;

		public static int Revision
		{
			get
			{
				lock (Sync)
				{
					return _revision;
				}
			}
		}

		public static int Count
		{
			get
			{
				lock (Sync)
				{
					return Threats.Count;
				}
			}
		}

		public static void Register(Entity entity)
		{
			if (entity == Entity.Null)
			{
				return;
			}
			lock (Sync)
			{
				if (Threats.Add(entity))
				{
					_revision++;
				}
			}
		}

		public static void Remove(Entity entity)
		{
			if (entity == Entity.Null)
			{
				return;
			}
			lock (Sync)
			{
				if (Threats.Remove(entity))
				{
					_revision++;
				}
			}
		}

		public static void Clear()
		{
			lock (Sync)
			{
				if (Threats.Count != 0)
				{
					Threats.Clear();
					_revision++;
				}
			}
		}

		public static void CopyTo(List<Entity> destination)
		{
			if (destination == null)
			{
				return;
			}
			destination.Clear();
			lock (Sync)
			{
				foreach (Entity threat in Threats)
				{
					destination.Add(threat);
				}
			}
		}
	}
}
