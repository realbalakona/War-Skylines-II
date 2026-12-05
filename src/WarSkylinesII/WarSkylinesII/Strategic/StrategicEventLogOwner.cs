using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct StrategicEventLogOwner : IComponentData, IQueryTypeParameter, ISerializable
	{
		public Entity City;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(City);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out City);
		}
	}
}
