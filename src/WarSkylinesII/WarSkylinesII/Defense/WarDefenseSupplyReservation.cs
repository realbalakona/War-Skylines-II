using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Economy;

namespace WarSkylinesII.Defense
{
	public struct WarDefenseSupplyReservation : IComponentData, IQueryTypeParameter, ISerializable
	{
		public MilitaryProduct PrimaryProduct;

		public MilitaryProduct SecondaryProduct;

		public int PrimaryAmount;

		public int SecondaryAmount;

		public long HandlingFee;

		public byte HasSecondary;

		public byte ContinuePending;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			MilitaryProduct primaryProduct = PrimaryProduct;
			writer.Write((byte)primaryProduct);
			MilitaryProduct secondaryProduct = SecondaryProduct;
			writer.Write((byte)secondaryProduct);
			int primaryAmount = PrimaryAmount;
			writer.Write(primaryAmount);
			int secondaryAmount = SecondaryAmount;
			writer.Write(secondaryAmount);
			long handlingFee = HandlingFee;
			writer.Write(handlingFee);
			byte hasSecondary = HasSecondary;
			writer.Write(hasSecondary);
			byte continuePending = ContinuePending;
			writer.Write(continuePending);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out byte value);
			reader.Read(out byte value2);
			ref int primaryAmount = ref PrimaryAmount;
			reader.Read(out primaryAmount);
			ref int secondaryAmount = ref SecondaryAmount;
			reader.Read(out secondaryAmount);
			ref long handlingFee = ref HandlingFee;
			reader.Read(out handlingFee);
			ref byte hasSecondary = ref HasSecondary;
			reader.Read(out hasSecondary);
			ref byte continuePending = ref ContinuePending;
			reader.Read(out continuePending);
			PrimaryProduct = (MilitaryProduct)((value <= 2) ? value : 0);
			SecondaryProduct = (MilitaryProduct)((value2 <= 2) ? value2 : 0);
			PrimaryAmount = math.max(0, PrimaryAmount);
			SecondaryAmount = math.max(0, SecondaryAmount);
			HandlingFee = math.max(0L, HandlingFee);
			HasSecondary = ((HasSecondary != 0) ? ((byte)1) : ((byte)0));
			ContinuePending = ((ContinuePending != 0) ? ((byte)1) : ((byte)0));
		}
	}
}
