using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarLedgerStorageReferences : IComponentData, IQueryTypeParameter, ISerializable
	{
		public Entity World;

		public Entity Campaign;

		public void Serialize<T>(T w) where T : IWriter
		{
			w.Write(1);
			Entity world = World;
			w.Write(world);
			Entity campaign = Campaign;
			w.Write(campaign);
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			r.Read(out int value);
			ref Entity world = ref World;
			r.Read(out world);
			ref Entity campaign = ref Campaign;
			r.Read(out campaign);
			if (value != 1)
			{
				World = Entity.Null;
				Campaign = Entity.Null;
			}
		}
	}
}
