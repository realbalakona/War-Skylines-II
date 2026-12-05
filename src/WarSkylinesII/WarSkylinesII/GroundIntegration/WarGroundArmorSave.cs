using System;
using System.Collections.Generic;
using System.IO;
using Colossal.Serialization.Entities;
using GroundInvasion;
using Unity.Entities;

namespace WarSkylinesII.GroundIntegration
{
	public struct WarGroundArmorSave : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Count;

		public GroundArmorSnapshot R0;

		public GroundArmorSnapshot R1;

		public GroundArmorSnapshot R2;

		public GroundArmorSnapshot R3;

		public GroundArmorSnapshot R4;

		public GroundArmorSnapshot R5;

		public GroundArmorSnapshot R6;

		public GroundArmorSnapshot R7;

		public GroundArmorSnapshot R8;

		public GroundArmorSnapshot R9;

		public GroundArmorSnapshot R10;

		public GroundArmorSnapshot R11;

		public GroundArmorSnapshot Get(int i)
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

		public void Set(int i, GroundArmorSnapshot value)
		{
			switch (i)
			{
			case 0:
				R0 = value;
				break;
			case 1:
				R1 = value;
				break;
			case 2:
				R2 = value;
				break;
			case 3:
				R3 = value;
				break;
			case 4:
				R4 = value;
				break;
			case 5:
				R5 = value;
				break;
			case 6:
				R6 = value;
				break;
			case 7:
				R7 = value;
				break;
			case 8:
				R8 = value;
				break;
			case 9:
				R9 = value;
				break;
			case 10:
				R10 = value;
				break;
			case 11:
				R11 = value;
				break;
			default:
				throw new ArgumentOutOfRangeException("i");
			}
		}

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			List<GroundArmorSnapshot> list = new List<GroundArmorSnapshot>();
			for (int i = 0; i < Count; i++)
			{
				list.Add(Get(i));
			}
			byte[] array = GroundArmorCodec.Encode(list);
			writer.Write(array.Length);
			byte[] array2 = array;
			foreach (byte value in array2)
			{
				writer.Write((int)value);
			}
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out int value);
			if (value < 12 || value > 65536)
			{
				throw new InvalidDataException("Armor save length");
			}
			byte[] array = new byte[value];
			for (int i = 0; i < value; i++)
			{
				reader.Read(out int value2);
				if (value2 < 0 || value2 > 255)
				{
					throw new InvalidDataException("Armor byte");
				}
				array[i] = (byte)value2;
			}
			List<GroundArmorSnapshot> list = GroundArmorCodec.Decode(array);
			Count = list.Count;
			for (int j = 0; j < Count; j++)
			{
				Set(j, list[j]);
			}
		}
	}
}
