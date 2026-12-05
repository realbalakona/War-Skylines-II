using System;
using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarStoryCalendarState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Version;

		public int LastEventOrder;

		public long LastMinute;

		public void Serialize<TWriter>(TWriter w) where TWriter : IWriter
		{
			w.Write(2);
			int lastEventOrder = LastEventOrder;
			w.Write(lastEventOrder);
			long lastMinute = LastMinute;
			w.Write(lastMinute);
		}

		public void Deserialize<TReader>(TReader r) where TReader : IReader
		{
			ref int version = ref Version;
			r.Read(out version);
			ref int lastEventOrder = ref LastEventOrder;
			r.Read(out lastEventOrder);
			ref long lastMinute = ref LastMinute;
			r.Read(out lastMinute);
			if (Version != 1 && Version != 2)
			{
				LastEventOrder = 0;
				LastMinute = 0L;
			}
			LastEventOrder = Math.Max(0, LastEventOrder);
			LastMinute = Math.Max(0L, LastMinute);
		}
	}
}
