using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public delegate bool DefenseAmmoSupplyHandler(EntityManager entityManager, Entity entity, int primaryAmount, int secondaryAmount, out int appliedPrimary, out int appliedSecondary);
}
