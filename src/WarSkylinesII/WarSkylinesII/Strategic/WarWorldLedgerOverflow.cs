using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarWorldLedgerOverflow : IComponentData, IQueryTypeParameter, ISerializable
	{
		public FixedString4096Bytes Data;

		public void Serialize<T>(T w) where T : IWriter
		{
			w.Write(1);
			w.Write(Data.ToString());
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			r.Read(out int value);
			r.Read(out string value2);
			Data = new FixedString4096Bytes((value == 1 && value2 != null && value2.Length <= 3800) ? value2 : "");
		}
	}
}
