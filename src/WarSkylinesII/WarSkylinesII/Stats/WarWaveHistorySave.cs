using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Stats
{
	public struct WarWaveHistorySave : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Count;

		public WarWaveHistoryRecord R0;

		public WarWaveHistoryRecord R1;

		public WarWaveHistoryRecord R2;

		public WarWaveHistoryRecord R3;

		public WarWaveHistoryRecord R4;

		public WarWaveHistoryRecord R5;

		public WarWaveHistoryRecord R6;

		public WarWaveHistoryRecord R7;

		public WarWaveHistoryRecord R8;

		public WarWaveHistoryRecord R9;

		public WarWaveHistoryRecord R10;

		public WarWaveHistoryRecord R11;

		public WarWaveHistoryRecord Get(int index)
		{
			return index switch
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
				_ => R11, 
			};
		}

		public void Set(int index, WarWaveHistoryRecord value)
		{
			switch (index)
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
			default:
				R11 = value;
				break;
			}
		}

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(Count);
			for (int i = 0; i < 12; i++)
			{
				WriteRecord(writer, Get(i));
			}
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out Count);
			if (Count < 0)
			{
				Count = 0;
			}
			else if (Count > 12)
			{
				Count = 12;
			}
			for (int i = 0; i < 12; i++)
			{
				Set(i, ReadRecord(reader));
			}
		}

		private static void WriteRecord<TWriter>(TWriter writer, WarWaveHistoryRecord r) where TWriter : IWriter
		{
			int wave = r.Wave;
			writer.Write(wave);
			int ballistic = r.Ballistic;
			writer.Write(ballistic);
			int hypersonic = r.Hypersonic;
			writer.Write(hypersonic);
			int cruise = r.Cruise;
			writer.Write(cruise);
			int drones = r.Drones;
			writer.Write(drones);
			int aircraft = r.Aircraft;
			writer.Write(aircraft);
			int destroyed = r.Destroyed;
			writer.Write(destroyed);
			int impacts = r.Impacts;
			writer.Write(impacts);
			long cityDamage = r.CityDamage;
			writer.Write(cityDamage);
		}

		private static WarWaveHistoryRecord ReadRecord<TReader>(TReader reader) where TReader : IReader
		{
			WarWaveHistoryRecord result = default;
			ref int wave = ref result.Wave;
			reader.Read(out wave);
			ref int ballistic = ref result.Ballistic;
			reader.Read(out ballistic);
			ref int hypersonic = ref result.Hypersonic;
			reader.Read(out hypersonic);
			ref int cruise = ref result.Cruise;
			reader.Read(out cruise);
			ref int drones = ref result.Drones;
			reader.Read(out drones);
			ref int aircraft = ref result.Aircraft;
			reader.Read(out aircraft);
			ref int destroyed = ref result.Destroyed;
			reader.Read(out destroyed);
			ref int impacts = ref result.Impacts;
			reader.Read(out impacts);
			ref long cityDamage = ref result.CityDamage;
			reader.Read(out cityDamage);
			return result;
		}
	}
}
