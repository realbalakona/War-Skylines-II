using Unity.Entities;

namespace WarSkylinesII.Combat
{
	internal struct WarImpactVehicleCleanup : IComponentData, IQueryTypeParameter
	{
		internal float StartedAt;
	}
}
