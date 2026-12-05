using System.Collections.Generic;
using System.IO;

namespace GroundInvasion
{
	public static class GroundATAmmoCodec
	{
		public static byte[] Encode(IList<GroundATAmmoSnapshot> records)
		{
			if (records == null || records.Count > 12)
			{
				throw new InvalidDataException("AT ammo record count");
			}
			using MemoryStream memoryStream = new MemoryStream();
			using BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
			binaryWriter.Write(1296127047);
			binaryWriter.Write(1);
			binaryWriter.Write(records.Count);
			foreach (GroundATAmmoSnapshot record in records)
			{
				if (!record.Valid)
				{
					throw new InvalidDataException("Invalid AT ammo state");
				}
				binaryWriter.Write(record.Kind);
				binaryWriter.Write(record.X);
				binaryWriter.Write(record.Y);
				binaryWriter.Write(record.Z);
				binaryWriter.Write(record.Ready);
				binaryWriter.Write(record.Reserve);
				binaryWriter.Write(record.RackReload);
				binaryWriter.Write(record.Gap);
				binaryWriter.Write(record.Pending);
				binaryWriter.Write(record.SupplyRemaining);
				binaryWriter.Write(record.Paid);
			}
			return memoryStream.ToArray();
		}

		public static List<GroundATAmmoSnapshot> Decode(byte[] data)
		{
			if (data == null || data.Length > 1024)
			{
				throw new InvalidDataException("AT ammo payload size");
			}
			using MemoryStream memoryStream = new MemoryStream(data);
			using BinaryReader binaryReader = new BinaryReader(memoryStream);
			if (binaryReader.ReadInt32() != 1296127047 || binaryReader.ReadInt32() != 1)
			{
				throw new InvalidDataException("Unsupported AT ammo data");
			}
			int num = binaryReader.ReadInt32();
			if (num < 0 || num > 12)
			{
				throw new InvalidDataException("AT ammo record count");
			}
			List<GroundATAmmoSnapshot> list = new List<GroundATAmmoSnapshot>();
			for (int i = 0; i < num; i++)
			{
				GroundATAmmoSnapshot item = new GroundATAmmoSnapshot
				{
					Kind = binaryReader.ReadInt32(),
					X = binaryReader.ReadSingle(),
					Y = binaryReader.ReadSingle(),
					Z = binaryReader.ReadSingle(),
					Ready = binaryReader.ReadInt32(),
					Reserve = binaryReader.ReadInt32(),
					RackReload = binaryReader.ReadSingle(),
					Gap = binaryReader.ReadSingle(),
					Pending = binaryReader.ReadInt32(),
					SupplyRemaining = binaryReader.ReadSingle(),
					Paid = binaryReader.ReadBoolean()
				};
				if (!item.Valid)
				{
					throw new InvalidDataException("Invalid AT ammo state");
				}
				list.Add(item);
			}
			if (memoryStream.Position != memoryStream.Length)
			{
				throw new InvalidDataException("Trailing AT ammo data");
			}
			return list;
		}
	}
}
