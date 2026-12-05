using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Economy
{
	public struct WarIndustryState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public const int CurrentSchema = 1;

		public int SchemaVersion;

		public long GunAmmunition;

		public long GuidedMissiles;

		public long StrategicInterceptors;

		public long GunAmmunitionTarget;

		public long GuidedMissileTarget;

		public long StrategicInterceptorTarget;

		public MilitaryStockReason LastReason;

		public MilitaryProduct LastProduct;

		public long LastDelta;

		public static WarIndustryState CreateDefault()
		{
			return new WarIndustryState
			{
				SchemaVersion = 1,
				LastReason = MilitaryStockReason.AdministrativeAdjustment,
				LastProduct = MilitaryProduct.GunAmmunition
			};
		}

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			SchemaVersion = 1;
			int schemaVersion = SchemaVersion;
			writer.Write(schemaVersion);
			long gunAmmunition = GunAmmunition;
			writer.Write(gunAmmunition);
			long guidedMissiles = GuidedMissiles;
			writer.Write(guidedMissiles);
			long strategicInterceptors = StrategicInterceptors;
			writer.Write(strategicInterceptors);
			long gunAmmunitionTarget = GunAmmunitionTarget;
			writer.Write(gunAmmunitionTarget);
			long guidedMissileTarget = GuidedMissileTarget;
			writer.Write(guidedMissileTarget);
			long strategicInterceptorTarget = StrategicInterceptorTarget;
			writer.Write(strategicInterceptorTarget);
			MilitaryStockReason lastReason = LastReason;
			writer.Write((byte)lastReason);
			MilitaryProduct lastProduct = LastProduct;
			writer.Write((byte)lastProduct);
			long lastDelta = LastDelta;
			writer.Write(lastDelta);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			this = CreateDefault();
			reader.Read(out int value);
			SchemaVersion = value;
			if (value >= 1)
			{
				ref long gunAmmunition = ref GunAmmunition;
				reader.Read(out gunAmmunition);
				ref long guidedMissiles = ref GuidedMissiles;
				reader.Read(out guidedMissiles);
				ref long strategicInterceptors = ref StrategicInterceptors;
				reader.Read(out strategicInterceptors);
				ref long gunAmmunitionTarget = ref GunAmmunitionTarget;
				reader.Read(out gunAmmunitionTarget);
				ref long guidedMissileTarget = ref GuidedMissileTarget;
				reader.Read(out guidedMissileTarget);
				ref long strategicInterceptorTarget = ref StrategicInterceptorTarget;
				reader.Read(out strategicInterceptorTarget);
				reader.Read(out byte value2);
				reader.Read(out byte value3);
				ref long lastDelta = ref LastDelta;
				reader.Read(out lastDelta);
				LastReason = (MilitaryStockReason)((value2 <= 5) ? value2 : 5);
				LastProduct = (MilitaryProduct)((value3 <= 2) ? value3 : 0);
			}
			GunAmmunition = math.max(0L, GunAmmunition);
			GuidedMissiles = math.max(0L, GuidedMissiles);
			StrategicInterceptors = math.max(0L, StrategicInterceptors);
			GunAmmunitionTarget = math.max(0L, GunAmmunitionTarget);
			GuidedMissileTarget = math.max(0L, GuidedMissileTarget);
			StrategicInterceptorTarget = math.max(0L, StrategicInterceptorTarget);
		}
	}
}
