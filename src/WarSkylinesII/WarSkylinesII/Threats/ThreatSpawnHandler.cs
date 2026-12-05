using Unity.Entities;

namespace WarSkylinesII.Threats
{
	public delegate Entity ThreatSpawnHandler(EntityManager entityManager, ThreatSpawnContext context);
}
