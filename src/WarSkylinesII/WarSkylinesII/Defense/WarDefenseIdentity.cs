using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public struct WarDefenseIdentity : IComponentData, IQueryTypeParameter, ISerializable
	{
		public FixedString64Bytes ProfileId;

		public FixedString64Bytes CustomName;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			ref TWriter reference = ref writer;
			TWriter val = default;
			if (val == null)
			{
				val = reference;
				reference = ref val;
			}
			string value = ProfileId.ToString();
			reference.Write(value);
			ref TWriter reference2 = ref writer;
			val = default;
			if (val == null)
			{
				val = reference2;
				reference2 = ref val;
			}
			string value2 = CustomName.ToString();
			reference2.Write(value2);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			string value = string.Empty;
			string value2 = string.Empty;
			reader.Read(out value);
			reader.Read(out value2);
			if (value == null)
			{
				value = string.Empty;
			}
			if (value2 == null)
			{
				value2 = string.Empty;
			}
			if (value.Length > 63)
			{
				value = value.Substring(0, 63);
			}
			if (value2.Length > 63)
			{
				value2 = value2.Substring(0, 63);
			}
			ProfileId = new FixedString64Bytes(value);
			CustomName = new FixedString64Bytes(value2);
		}
	}
}
