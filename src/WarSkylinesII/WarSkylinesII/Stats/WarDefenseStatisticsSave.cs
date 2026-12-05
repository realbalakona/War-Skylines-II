using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Stats
{
	public struct WarDefenseStatisticsSave : IComponentData, IQueryTypeParameter, ISerializable
	{
		public long MissilesLaunched;

		public long GunRoundsFired;

		public long MoneySpentOnResupply;

		public long AircraftDestroyed;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			long missilesLaunched = MissilesLaunched;
			writer.Write(missilesLaunched);
			long gunRoundsFired = GunRoundsFired;
			writer.Write(gunRoundsFired);
			long moneySpentOnResupply = MoneySpentOnResupply;
			writer.Write(moneySpentOnResupply);
			long aircraftDestroyed = AircraftDestroyed;
			writer.Write(aircraftDestroyed);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			ref long missilesLaunched = ref MissilesLaunched;
			reader.Read(out missilesLaunched);
			ref long gunRoundsFired = ref GunRoundsFired;
			reader.Read(out gunRoundsFired);
			ref long moneySpentOnResupply = ref MoneySpentOnResupply;
			reader.Read(out moneySpentOnResupply);
			ref long aircraftDestroyed = ref AircraftDestroyed;
			reader.Read(out aircraftDestroyed);
		}
	}
}
