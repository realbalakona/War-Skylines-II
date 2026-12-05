using System;
using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Strategic
{
	public struct GeopoliticsRelationshipState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Revision;

		public long LastBaselineEventMinute;

		public FixedString4096Bytes Entries;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			int revision = Revision;
			writer.Write(revision);
			long lastBaselineEventMinute = LastBaselineEventMinute;
			writer.Write(lastBaselineEventMinute);
			writer.Write(Entries.ToString());
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			string value = string.Empty;
			ref int revision = ref Revision;
			reader.Read(out revision);
			ref long lastBaselineEventMinute = ref LastBaselineEventMinute;
			reader.Read(out lastBaselineEventMinute);
			reader.Read(out value);
			Revision = math.max(0, Revision);
			LastBaselineEventMinute = Math.Max(0L, LastBaselineEventMinute);
			if (value == null)
			{
				value = string.Empty;
			}
			if (value.Length > 3900)
			{
				value = value.Substring(value.Length - 3900);
			}
			Entries = new FixedString4096Bytes(value);
		}
	}
}
