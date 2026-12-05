using System.Collections.Generic;
using System.Numerics;

namespace GroundInvasion
{
    // Fix58: what the hull model wants drawn (fires, cook-offs, vented ammunition). The simulation only queues
    // events here; the presenter drains them each frame and turns them into particles. Nothing reads back.
    public static class GroundCombatFx
    {
        public enum Kind : byte { Fire, Ignite, Explosion, Vent }

        public struct Event
        {
            public Kind Kind;
            public Vector3 Position;
            public float Size;
        }

        public const int Capacity = 512;
        public static readonly List<Event> Pending = new List<Event>(Capacity); // sized up front: no allocation while the queue fills

        public static void Add(Kind kind, Vector3 position, float size)
        {
            lock (Pending)
            {
                if (Pending.Count >= Capacity) Pending.RemoveAt(0); // no presenter is draining (tests, hidden city)
                Pending.Add(new Event { Kind = kind, Position = position, Size = size });
            }
        }

        // Copies the queued events into 'into' and clears the queue; returns how many there were.
        public static int Drain(List<Event> into)
        {
            lock (Pending)
            {
                int n = Pending.Count;
                if (n == 0) return 0;
                into.AddRange(Pending);
                Pending.Clear();
                return n;
            }
        }
    }
}
