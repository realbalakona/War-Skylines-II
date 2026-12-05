using System;
using System.Collections.Generic;
using System.IO;
using Colossal.Serialization.Entities;
using GroundInvasion;
using Unity.Entities;

namespace WarSkylinesII.GroundIntegration
{
	public struct WarGroundATAmmoSave : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Count;

		public GroundATAmmoSnapshot R0;

		public GroundATAmmoSnapshot R1;

		public GroundATAmmoSnapshot R2;

		public GroundATAmmoSnapshot R3;

		public GroundATAmmoSnapshot R4;

		public GroundATAmmoSnapshot R5;

		public GroundATAmmoSnapshot R6;

		public GroundATAmmoSnapshot R7;

		public GroundATAmmoSnapshot R8;

		public GroundATAmmoSnapshot R9;

		public GroundATAmmoSnapshot R10;

		public GroundATAmmoSnapshot R11;

		public GroundATAmmoSnapshot Get(int i)
		{
			return i switch
			{
				0 => R0, 
				1 => R1, 
				2 => R2, 
				3 => R3, 
				4 => R4, 
				5 => R5, 
				6 => R6, 
				7 => R7, 
				8 => R8, 
				9 => R9, 
				10 => R10, 
				11 => R11, 
				_ => throw new ArgumentOutOfRangeException("i"), 
			};
		}

		public void Set(int i, GroundATAmmoSnapshot r)
		{
			switch (i)
			{
			case 0:
				R0 = r;
				break;
			case 1:
				R1 = r;
				break;
			case 2:
				R2 = r;
				break;
			case 3:
				R3 = r;
				break;
			case 4:
				R4 = r;
				break;
			case 5:
				R5 = r;
				break;
			case 6:
				R6 = r;
				break;
			case 7:
				R7 = r;
				break;
			case 8:
				R8 = r;
				break;
			case 9:
				R9 = r;
				break;
			case 10:
				R10 = r;
				break;
			case 11:
				R11 = r;
				break;
			default:
				throw new ArgumentOutOfRangeException("i");
			}
		}

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			List<GroundATAmmoSnapshot> list = new List<GroundATAmmoSnapshot>();
			for (int i = 0; i < Count; i++)
			{
				list.Add(Get(i));
			}
			byte[] array = GroundATAmmoCodec.Encode(list);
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
			if (value < 12 || value > 1024)
			{
				throw new InvalidDataException("AT ammo payload length");
			}
			byte[] array = new byte[value];
			for (int i = 0; i < value; i++)
			{
				int value2 = 0;
				reader.Read(out value2);
				if (value2 < 0 || value2 > 255)
				{
					throw new InvalidDataException("AT ammo payload byte");
				}
				array[i] = (byte)value2;
			}
			List<GroundATAmmoSnapshot> list = GroundATAmmoCodec.Decode(array);
			Count = list.Count;
			for (int j = 0; j < Count; j++)
			{
				Set(j, list[j]);
			}
		}
	}
}
