using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarDefenseTargetFilter : IComponentData, IQueryTypeParameter, ISerializable
	{
		public byte DisabledMask;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(DisabledMask);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out DisabledMask);
			DisabledMask &= 63;
		}
	}
}
