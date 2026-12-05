using System.IO;

namespace GroundInvasion
{
	public static class EconomySettlementCodec
	{
		public const int Size = 20;

		private const int Magic = 827540293;

		public static byte[] Encode(EconomySettlementSnapshot snapshot)
		{
			if (!snapshot.Valid)
			{
				throw new InvalidDataException("Invalid pending military settlement.");
			}
			using MemoryStream memoryStream = new MemoryStream();
			using BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
			binaryWriter.Write(827540293);
			binaryWriter.Write(1);
			binaryWriter.Write(snapshot.Pending);
			binaryWriter.Write(snapshot.Applications);
			return memoryStream.ToArray();
		}

		public static EconomySettlementSnapshot Decode(byte[] bytes)
		{
			if (bytes == null || bytes.Length != 20)
			{
				throw new InvalidDataException("Military settlement payload length.");
			}
			using MemoryStream input = new MemoryStream(bytes, writable: false);
			using BinaryReader binaryReader = new BinaryReader(input);
			if (binaryReader.ReadInt32() != 827540293 || binaryReader.ReadInt32() != 1)
			{
				throw new InvalidDataException("Unsupported military settlement payload.");
			}
			EconomySettlementSnapshot result = new EconomySettlementSnapshot
			{
				Pending = binaryReader.ReadInt64(),
				Applications = binaryReader.ReadInt32()
			};
			if (!result.Valid)
			{
				throw new InvalidDataException("Invalid saved military settlement.");
			}
			return result;
		}
	}
}
