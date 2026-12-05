using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Economy
{
	public struct WarFactoryInstallation : IComponentData, IQueryTypeParameter, ISerializable
	{
		public byte Level;

		public MilitaryProduct SelectedLine;

		public float ProgressGameHours;

		public float RetoolRemainingGameHours;

		public int LastUpkeepPaidMonthKey;

		public long LastUpkeepAttemptHourKey;

		public long CompletedCycles;

		public FactoryWaitingReason WaitingReason;

		public byte Purchased;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			byte level = Level;
			writer.Write(level);
			MilitaryProduct selectedLine = SelectedLine;
			writer.Write((byte)selectedLine);
			float progressGameHours = ProgressGameHours;
			writer.Write(progressGameHours);
			float retoolRemainingGameHours = RetoolRemainingGameHours;
			writer.Write(retoolRemainingGameHours);
			int lastUpkeepPaidMonthKey = LastUpkeepPaidMonthKey;
			writer.Write(lastUpkeepPaidMonthKey);
			long lastUpkeepAttemptHourKey = LastUpkeepAttemptHourKey;
			writer.Write(lastUpkeepAttemptHourKey);
			long completedCycles = CompletedCycles;
			writer.Write(completedCycles);
			FactoryWaitingReason waitingReason = WaitingReason;
			writer.Write((byte)waitingReason);
			byte purchased = Purchased;
			writer.Write(purchased);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			ref byte level = ref Level;
			reader.Read(out level);
			reader.Read(out byte value);
			ref float progressGameHours = ref ProgressGameHours;
			reader.Read(out progressGameHours);
			ref float retoolRemainingGameHours = ref RetoolRemainingGameHours;
			reader.Read(out retoolRemainingGameHours);
			ref int lastUpkeepPaidMonthKey = ref LastUpkeepPaidMonthKey;
			reader.Read(out lastUpkeepPaidMonthKey);
			ref long lastUpkeepAttemptHourKey = ref LastUpkeepAttemptHourKey;
			reader.Read(out lastUpkeepAttemptHourKey);
			ref long completedCycles = ref CompletedCycles;
			reader.Read(out completedCycles);
			reader.Read(out byte value2);
			ref byte purchased = ref Purchased;
			reader.Read(out purchased);
			Level = (byte)math.clamp(Level, 1, 3);
			SelectedLine = (MilitaryProduct)((value <= 2) ? value : 0);
			ProgressGameHours = math.max(0f, ProgressGameHours);
			RetoolRemainingGameHours = math.max(0f, RetoolRemainingGameHours);
			CompletedCycles = math.max(0L, CompletedCycles);
			WaitingReason = (FactoryWaitingReason)((value2 <= 9) ? value2 : 0);
			Purchased = ((Purchased != 0) ? ((byte)1) : ((byte)0));
		}
	}
}
