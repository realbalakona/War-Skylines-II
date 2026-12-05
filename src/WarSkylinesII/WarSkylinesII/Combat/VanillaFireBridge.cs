using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	internal static class VanillaFireBridge
	{
		internal static bool TryIgnite(EntityManager entityManager, float3 position, Entity source, Entity target)
		{
			NativeImpactConsequenceBridge.Enqueue(position, NativeImpactKind.DroneStrike, source, target);
			return true;
		}
	}
}
