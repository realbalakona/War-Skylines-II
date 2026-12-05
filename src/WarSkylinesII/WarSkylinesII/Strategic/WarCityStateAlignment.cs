using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarCityStateAlignment : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int OfferedOrder;

		public int SideCode;

		public int OpponentCode;

		public void Serialize<TWriter>(TWriter w) where TWriter : IWriter
		{
			int offeredOrder = OfferedOrder;
			w.Write(offeredOrder);
			int sideCode = SideCode;
			w.Write(sideCode);
			int opponentCode = OpponentCode;
			w.Write(opponentCode);
		}

		public void Deserialize<TReader>(TReader r) where TReader : IReader
		{
			ref int offeredOrder = ref OfferedOrder;
			r.Read(out offeredOrder);
			ref int sideCode = ref SideCode;
			r.Read(out sideCode);
			ref int opponentCode = ref OpponentCode;
			r.Read(out opponentCode);
		}
	}
}
