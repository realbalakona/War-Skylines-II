using System;
using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.GroundIntegration
{
	public struct WarGroundDefenseSave : IComponentData, IQueryTypeParameter, ISerializable
	{
		public const int Capacity = 12;

		public int Count;

		public GroundDefenseRecord R0;

		public GroundDefenseRecord R1;

		public GroundDefenseRecord R2;

		public GroundDefenseRecord R3;

		public GroundDefenseRecord R4;

		public GroundDefenseRecord R5;

		public GroundDefenseRecord R6;

		public GroundDefenseRecord R7;

		public GroundDefenseRecord R8;

		public GroundDefenseRecord R9;

		public GroundDefenseRecord R10;

		public GroundDefenseRecord R11;

		public GroundDefenseRecord Get(int i)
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

		public void Set(int i, GroundDefenseRecord r)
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
			writer.Write(1);
			int count = Count;
			writer.Write(count);
			for (int i = 0; i < 12; i++)
			{
				GroundDefenseRecord groundDefenseRecord = Get(i);
				int kind = groundDefenseRecord.Kind;
				writer.Write(kind);
				float3 position = groundDefenseRecord.Position;
				writer.Write(position);
				quaternion rotation = groundDefenseRecord.Rotation;
				writer.Write(rotation);
				float health = groundDefenseRecord.Health;
				writer.Write(health);
				float reload = groundDefenseRecord.Reload;
				writer.Write(reload);
				bool mobilityDisabled = groundDefenseRecord.MobilityDisabled;
				writer.Write(mobilityDisabled);
			}
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out int value);
			reader.Read(out int value2);
			if (value != 1)
			{
				throw new InvalidOperationException("Unsupported WSII ground-defense save version: " + value);
			}
			Count = 0;
			for (int i = 0; i < 12; i++)
			{
				GroundDefenseRecord r = default;
				ref int kind = ref r.Kind;
				reader.Read(out kind);
				ref float3 position = ref r.Position;
				reader.Read(out position);
				ref quaternion rotation = ref r.Rotation;
				reader.Read(out rotation);
				ref float health = ref r.Health;
				reader.Read(out health);
				ref float reload = ref r.Reload;
				reader.Read(out reload);
				ref bool mobilityDisabled = ref r.MobilityDisabled;
				reader.Read(out mobilityDisabled);
				if (i < math.clamp(value2, 0, 12) && r.IsValid)
				{
					// Fix55: keep the rotation's length (it carries the battalion number); restore normalizes it.
					Set(Count++, r);
				}
			}
		}
	}
}
