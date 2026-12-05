using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Strategic
{
	public struct StrategicEventLogState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public FixedString4096Bytes Entries;

		public long LastPassiveMinuteKey;

		public int Sequence;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(Entries.ToString());
			long lastPassiveMinuteKey = LastPassiveMinuteKey;
			writer.Write(lastPassiveMinuteKey);
			int sequence = Sequence;
			writer.Write(sequence);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			string value = string.Empty;
			reader.Read(out value);
			ref long lastPassiveMinuteKey = ref LastPassiveMinuteKey;
			reader.Read(out lastPassiveMinuteKey);
			ref int sequence = ref Sequence;
			reader.Read(out sequence);
			if (value == null)
			{
				value = string.Empty;
			}
			if (value.Length > 3900)
			{
				value = value.Substring(value.Length - 3900);
			}
			Entries = new FixedString4096Bytes(value);
			Sequence = math.max(0, Sequence);
		}
	}
}
