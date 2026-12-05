using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	internal static class WarLedgerStorage
	{
		internal static Entity World(EntityManager em, Entity city, bool create = false)
		{
			return Resolve(em, city, world: true, create);
		}

		internal static Entity Campaign(EntityManager em, Entity city, bool create = false)
		{
			return Resolve(em, city, world: false, create);
		}

		private static Entity Resolve(EntityManager em, Entity city, bool world, bool create)
		{
			WarLedgerStorageReferences componentData = (em.HasComponent<WarLedgerStorageReferences>(city) ? em.GetComponentData<WarLedgerStorageReferences>(city) : default(WarLedgerStorageReferences));
			Entity entity = (world ? componentData.World : componentData.Campaign);
			if (entity != Entity.Null && entity != city && em.Exists(entity))
			{
				return entity;
			}
			if (!create)
			{
				return city;
			}
			entity = em.CreateEntity();
			if (world)
			{
				Move<WarWorldLedgerState>(em, city, entity);
				Move<WarWorldLedgerOverflow>(em, city, entity);
				componentData.World = entity;
			}
			else
			{
				Move<WarCampaignLedgerState>(em, city, entity);
				Move<WarCampaignWaveContext>(em, city, entity);
				componentData.Campaign = entity;
			}
			if (!em.HasComponent<WarLedgerStorageReferences>(city))
			{
				em.AddComponent<WarLedgerStorageReferences>(city);
			}
			em.SetComponentData(city, componentData);
			return entity;
		}

		private static void Move<T>(EntityManager em, Entity from, Entity to) where T : unmanaged, IComponentData
		{
			if (em.HasComponent<T>(from))
			{
				T componentData = em.GetComponentData<T>(from);
				em.RemoveComponent<T>(from);
				em.AddComponent<T>(to);
				em.SetComponentData(to, componentData);
			}
		}
	}
}
