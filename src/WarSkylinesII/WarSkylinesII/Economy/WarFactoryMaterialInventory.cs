using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Economy
{
	public struct WarFactoryMaterialInventory : IComponentData, IQueryTypeParameter, ISerializable
	{
		public const int CurrentSchema = 1;

		public int SchemaVersion;

		public int Metals;

		public int Chemicals;

		public int Machinery;

		public int Electronics;

		public int IncomingMetals;

		public int IncomingChemicals;

		public int IncomingMachinery;

		public int IncomingElectronics;

		public float DeliveryRemainingGameHours;

		public long LastDispatchHourKey;

		public long CompletedDeliveries;

		public byte DeliveryInProgress;

		public static WarFactoryMaterialInventory CreateDefault()
		{
			return new WarFactoryMaterialInventory
			{
				SchemaVersion = 1
			};
		}

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			SchemaVersion = 1;
			int schemaVersion = SchemaVersion;
			writer.Write(schemaVersion);
			int metals = Metals;
			writer.Write(metals);
			int chemicals = Chemicals;
			writer.Write(chemicals);
			int machinery = Machinery;
			writer.Write(machinery);
			int electronics = Electronics;
			writer.Write(electronics);
			int incomingMetals = IncomingMetals;
			writer.Write(incomingMetals);
			int incomingChemicals = IncomingChemicals;
			writer.Write(incomingChemicals);
			int incomingMachinery = IncomingMachinery;
			writer.Write(incomingMachinery);
			int incomingElectronics = IncomingElectronics;
			writer.Write(incomingElectronics);
			float deliveryRemainingGameHours = DeliveryRemainingGameHours;
			writer.Write(deliveryRemainingGameHours);
			long lastDispatchHourKey = LastDispatchHourKey;
			writer.Write(lastDispatchHourKey);
			long completedDeliveries = CompletedDeliveries;
			writer.Write(completedDeliveries);
			byte deliveryInProgress = DeliveryInProgress;
			writer.Write(deliveryInProgress);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			this = CreateDefault();
			reader.Read(out int value);
			SchemaVersion = value;
			if (value >= 1)
			{
				ref int metals = ref Metals;
				reader.Read(out metals);
				ref int chemicals = ref Chemicals;
				reader.Read(out chemicals);
				ref int machinery = ref Machinery;
				reader.Read(out machinery);
				ref int electronics = ref Electronics;
				reader.Read(out electronics);
				ref int incomingMetals = ref IncomingMetals;
				reader.Read(out incomingMetals);
				ref int incomingChemicals = ref IncomingChemicals;
				reader.Read(out incomingChemicals);
				ref int incomingMachinery = ref IncomingMachinery;
				reader.Read(out incomingMachinery);
				ref int incomingElectronics = ref IncomingElectronics;
				reader.Read(out incomingElectronics);
				ref float deliveryRemainingGameHours = ref DeliveryRemainingGameHours;
				reader.Read(out deliveryRemainingGameHours);
				ref long lastDispatchHourKey = ref LastDispatchHourKey;
				reader.Read(out lastDispatchHourKey);
				ref long completedDeliveries = ref CompletedDeliveries;
				reader.Read(out completedDeliveries);
				ref byte deliveryInProgress = ref DeliveryInProgress;
				reader.Read(out deliveryInProgress);
			}
			Metals = math.max(0, Metals);
			Chemicals = math.max(0, Chemicals);
			Machinery = math.max(0, Machinery);
			Electronics = math.max(0, Electronics);
			IncomingMetals = math.max(0, IncomingMetals);
			IncomingChemicals = math.max(0, IncomingChemicals);
			IncomingMachinery = math.max(0, IncomingMachinery);
			IncomingElectronics = math.max(0, IncomingElectronics);
			DeliveryRemainingGameHours = math.max(0f, DeliveryRemainingGameHours);
			CompletedDeliveries = math.max(0L, CompletedDeliveries);
			DeliveryInProgress = ((DeliveryInProgress != 0) ? ((byte)1) : ((byte)0));
		}
	}
}
