using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.UI
{
	public struct WarLocalFlag : IComponentData, IQueryTypeParameter, ISerializable
	{
		public FixedString512Bytes Path;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(Path.ToString());
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out string value);
			Path = new FixedString512Bytes(value ?? "");
		}
	}
}
