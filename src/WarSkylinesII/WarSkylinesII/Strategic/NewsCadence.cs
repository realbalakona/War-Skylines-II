using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	internal static class NewsCadence
	{
		internal static WarNewsCadence Read(EntityManager em, Entity city)
		{
			if (!em.HasComponent<WarNewsCadence>(city))
			{
				return default;
			}
			return em.GetComponentData<WarNewsCadence>(city);
		}

		internal static void Store(EntityManager em, Entity city, WarNewsCadence state)
		{
			if (!em.HasComponent<WarNewsCadence>(city))
			{
				em.AddComponent<WarNewsCadence>(city);
			}
			em.SetComponentData(city, state);
		}
	}
}
