using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarCampaignLedgerState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public FixedString4096Bytes Entries;

		public void Serialize<T>(T w) where T : IWriter
		{
			w.Write(1);
			w.Write(Entries.ToString());
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			r.Read(out int value);
			r.Read(out string value2);
			Entries = new FixedString4096Bytes((value == 1 && value2 != null && value2.Length <= 3800) ? value2 : "");
		}
	}
}
