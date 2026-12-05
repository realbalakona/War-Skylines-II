using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public delegate bool DefenseAmmoReadHandler(EntityManager entityManager, Entity entity, out DefenseAmmoSnapshot snapshot);
}
