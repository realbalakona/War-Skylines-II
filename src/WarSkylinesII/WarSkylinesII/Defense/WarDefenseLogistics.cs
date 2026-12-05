using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public struct WarDefenseLogistics : IComponentData, IQueryTypeParameter, ISerializable
	{
		public DefenseLogisticsStatus Status;

		public int CrewRequired;

		public int CrewAssigned;

		public long PurchaseCost;

		public long ResupplyCost;

		public float ResupplyDurationSeconds;

		public float ResupplyRemainingSeconds;

		public byte ManualResupplyRequested;

		public byte Purchased;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			DefenseLogisticsStatus status = Status;
			writer.Write((byte)status);
			int crewRequired = CrewRequired;
			writer.Write(crewRequired);
			int crewAssigned = CrewAssigned;
			writer.Write(crewAssigned);
			long purchaseCost = PurchaseCost;
			writer.Write(purchaseCost);
			long resupplyCost = ResupplyCost;
			writer.Write(resupplyCost);
			float resupplyDurationSeconds = ResupplyDurationSeconds;
			writer.Write(resupplyDurationSeconds);
			float resupplyRemainingSeconds = ResupplyRemainingSeconds;
			writer.Write(resupplyRemainingSeconds);
			byte manualResupplyRequested = ManualResupplyRequested;
			writer.Write(manualResupplyRequested);
			byte purchased = Purchased;
			writer.Write(purchased);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out byte value);
			ref int crewRequired = ref CrewRequired;
			reader.Read(out crewRequired);
			ref int crewAssigned = ref CrewAssigned;
			reader.Read(out crewAssigned);
			ref long purchaseCost = ref PurchaseCost;
			reader.Read(out purchaseCost);
			ref long resupplyCost = ref ResupplyCost;
			reader.Read(out resupplyCost);
			ref float resupplyDurationSeconds = ref ResupplyDurationSeconds;
			reader.Read(out resupplyDurationSeconds);
			ref float resupplyRemainingSeconds = ref ResupplyRemainingSeconds;
			reader.Read(out resupplyRemainingSeconds);
			ref byte manualResupplyRequested = ref ManualResupplyRequested;
			reader.Read(out manualResupplyRequested);
			ref byte purchased = ref Purchased;
			reader.Read(out purchased);
			Status = (DefenseLogisticsStatus)((value <= 3) ? value : 0);
			CrewRequired = math.max(0, CrewRequired);
			CrewAssigned = math.clamp(CrewAssigned, 0, CrewRequired);
			PurchaseCost = math.max(0L, PurchaseCost);
			ResupplyCost = math.max(0L, ResupplyCost);
			ResupplyDurationSeconds = math.max(0f, ResupplyDurationSeconds);
			ResupplyRemainingSeconds = math.max(0f, ResupplyRemainingSeconds);
			ManualResupplyRequested = ((ManualResupplyRequested != 0) ? ((byte)1) : ((byte)0));
			Purchased = ((Purchased != 0) ? ((byte)1) : ((byte)0));
		}
	}
}
