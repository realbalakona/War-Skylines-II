using Unity.Entities;

namespace WarSkylinesII.Combat
{
	internal struct PendingWsiiCasualty : IComponentData, IQueryTypeParameter
	{
		internal Entity Resident;

		internal float QueuedAt;

		internal byte Category;

		internal byte RetryCount;
	}
}
