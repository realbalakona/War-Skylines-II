using System;
using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Strategic
{
	public struct GeopoliticsRuntimeState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public byte Initialized;

		public int LastStoryPhaseOrder;

		public long LastDynamicNewsMinute;

		public long LastCivilianCasualties;

		public long PendingCivilianCasualties;

		public int Sequence;

		public int Revision;

		public FixedString4096Bytes NewsEntries;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			byte initialized = Initialized;
			writer.Write(initialized);
			int lastStoryPhaseOrder = LastStoryPhaseOrder;
			writer.Write(lastStoryPhaseOrder);
			long lastDynamicNewsMinute = LastDynamicNewsMinute;
			writer.Write(lastDynamicNewsMinute);
			long lastCivilianCasualties = LastCivilianCasualties;
			writer.Write(lastCivilianCasualties);
			long pendingCivilianCasualties = PendingCivilianCasualties;
			writer.Write(pendingCivilianCasualties);
			int sequence = Sequence;
			writer.Write(sequence);
			int revision = Revision;
			writer.Write(revision);
			writer.Write(NewsEntries.ToString());
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			string value = string.Empty;
			ref byte initialized = ref Initialized;
			reader.Read(out initialized);
			ref int lastStoryPhaseOrder = ref LastStoryPhaseOrder;
			reader.Read(out lastStoryPhaseOrder);
			ref long lastDynamicNewsMinute = ref LastDynamicNewsMinute;
			reader.Read(out lastDynamicNewsMinute);
			ref long lastCivilianCasualties = ref LastCivilianCasualties;
			reader.Read(out lastCivilianCasualties);
			ref long pendingCivilianCasualties = ref PendingCivilianCasualties;
			reader.Read(out pendingCivilianCasualties);
			ref int sequence = ref Sequence;
			reader.Read(out sequence);
			ref int revision = ref Revision;
			reader.Read(out revision);
			reader.Read(out value);
			Initialized = ((Initialized != 0) ? ((byte)1) : ((byte)0));
			LastStoryPhaseOrder = math.max(0, LastStoryPhaseOrder);
			LastDynamicNewsMinute = Math.Max(0L, LastDynamicNewsMinute);
			LastCivilianCasualties = Math.Max(0L, LastCivilianCasualties);
			PendingCivilianCasualties = Math.Max(0L, PendingCivilianCasualties);
			Sequence = math.max(0, Sequence);
			Revision = math.max(0, Revision);
			if (value == null)
			{
				value = string.Empty;
			}
			if (value.Length > 3900)
			{
				value = value.Substring(value.Length - 3900);
			}
			NewsEntries = new FixedString4096Bytes(value);
		}
	}
}
