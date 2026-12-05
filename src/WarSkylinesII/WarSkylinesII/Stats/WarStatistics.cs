using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Stats
{
	public struct WarStatistics : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int CurrentWave;

		public int CurrentExpected;

		public int CurrentDestroyed;

		public int CurrentEscaped;

		public int CurrentStrategicHits;

		public int LastWave;

		public int LastExpected;

		public int LastDestroyed;

		public int LastEscaped;

		public int LastStrategicHits;

		public int LastDefenseRating;

		public int AllTimeDestroyed;

		public int AllTimeEscaped;

		public int AllTimeStrategicHits;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			int currentWave = CurrentWave;
			writer.Write(currentWave);
			int currentExpected = CurrentExpected;
			writer.Write(currentExpected);
			int currentDestroyed = CurrentDestroyed;
			writer.Write(currentDestroyed);
			int currentEscaped = CurrentEscaped;
			writer.Write(currentEscaped);
			int currentStrategicHits = CurrentStrategicHits;
			writer.Write(currentStrategicHits);
			int lastWave = LastWave;
			writer.Write(lastWave);
			int lastExpected = LastExpected;
			writer.Write(lastExpected);
			int lastDestroyed = LastDestroyed;
			writer.Write(lastDestroyed);
			int lastEscaped = LastEscaped;
			writer.Write(lastEscaped);
			int lastStrategicHits = LastStrategicHits;
			writer.Write(lastStrategicHits);
			int lastDefenseRating = LastDefenseRating;
			writer.Write(lastDefenseRating);
			int allTimeDestroyed = AllTimeDestroyed;
			writer.Write(allTimeDestroyed);
			int allTimeEscaped = AllTimeEscaped;
			writer.Write(allTimeEscaped);
			int allTimeStrategicHits = AllTimeStrategicHits;
			writer.Write(allTimeStrategicHits);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			ref int currentWave = ref CurrentWave;
			reader.Read(out currentWave);
			ref int currentExpected = ref CurrentExpected;
			reader.Read(out currentExpected);
			ref int currentDestroyed = ref CurrentDestroyed;
			reader.Read(out currentDestroyed);
			ref int currentEscaped = ref CurrentEscaped;
			reader.Read(out currentEscaped);
			ref int currentStrategicHits = ref CurrentStrategicHits;
			reader.Read(out currentStrategicHits);
			ref int lastWave = ref LastWave;
			reader.Read(out lastWave);
			ref int lastExpected = ref LastExpected;
			reader.Read(out lastExpected);
			ref int lastDestroyed = ref LastDestroyed;
			reader.Read(out lastDestroyed);
			ref int lastEscaped = ref LastEscaped;
			reader.Read(out lastEscaped);
			ref int lastStrategicHits = ref LastStrategicHits;
			reader.Read(out lastStrategicHits);
			ref int lastDefenseRating = ref LastDefenseRating;
			reader.Read(out lastDefenseRating);
			ref int allTimeDestroyed = ref AllTimeDestroyed;
			reader.Read(out allTimeDestroyed);
			ref int allTimeEscaped = ref AllTimeEscaped;
			reader.Read(out allTimeEscaped);
			ref int allTimeStrategicHits = ref AllTimeStrategicHits;
			reader.Read(out allTimeStrategicHits);
			if (LastDefenseRating <= 0 && LastWave == 0)
			{
				LastDefenseRating = 100;
			}
		}
	}
}
