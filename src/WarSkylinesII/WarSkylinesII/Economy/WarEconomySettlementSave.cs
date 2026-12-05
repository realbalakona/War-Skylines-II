using System.IO;
using Colossal.Serialization.Entities;
using GroundInvasion;
using Unity.Entities;

namespace WarSkylinesII.Economy
{
	public struct WarEconomySettlementSave : IComponentData, IQueryTypeParameter, ISerializable
	{
		public long Pending;

		public int Applications;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			byte[] array = EconomySettlementCodec.Encode(new EconomySettlementSnapshot
			{
				Pending = Pending,
				Applications = Applications
			});
			writer.Write(array.Length);
			byte[] array2 = array;
			foreach (byte value in array2)
			{
				writer.Write((int)value);
			}
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			int value = 0;
			reader.Read(out value);
			if (value != 20)
			{
				throw new InvalidDataException("Military settlement payload length.");
			}
			byte[] array = new byte[value];
			for (int i = 0; i < value; i++)
			{
				int value2 = 0;
				reader.Read(out value2);
				if (value2 < 0 || value2 > 255)
				{
					throw new InvalidDataException("Military settlement payload byte.");
				}
				array[i] = (byte)value2;
			}
			EconomySettlementSnapshot economySettlementSnapshot = EconomySettlementCodec.Decode(array);
			Pending = economySettlementSnapshot.Pending;
			Applications = economySettlementSnapshot.Applications;
		}
	}
}
