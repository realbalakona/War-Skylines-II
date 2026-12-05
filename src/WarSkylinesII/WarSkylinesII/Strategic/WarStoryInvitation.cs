using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarStoryInvitation : IComponentData, IQueryTypeParameter, ISerializable
	{
		public long NextMinute;

		public int TheaterOrder;

		public void Serialize<TWriter>(TWriter w) where TWriter : IWriter
		{
			long nextMinute = NextMinute;
			w.Write(nextMinute);
			int theaterOrder = TheaterOrder;
			w.Write(theaterOrder);
		}

		public void Deserialize<TReader>(TReader r) where TReader : IReader
		{
			ref long nextMinute = ref NextMinute;
			r.Read(out nextMinute);
			ref int theaterOrder = ref TheaterOrder;
			r.Read(out theaterOrder);
		}
	}
}
