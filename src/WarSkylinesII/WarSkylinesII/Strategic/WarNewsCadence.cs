using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarNewsCadence : IComponentData, IQueryTypeParameter, ISerializable
	{
		public long LastProposal;

		public long LastWorld;

		public void Serialize<T>(T w) where T : IWriter
		{
			w.Write(1);
			long lastProposal = LastProposal;
			w.Write(lastProposal);
			long lastWorld = LastWorld;
			w.Write(lastWorld);
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			r.Read(out int value);
			ref long lastProposal = ref LastProposal;
			r.Read(out lastProposal);
			ref long lastWorld = ref LastWorld;
			r.Read(out lastWorld);
			if (value != 1)
			{
				LastProposal = 0L;
				LastWorld = 0L;
			}
		}
	}
}
