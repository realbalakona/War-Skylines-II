using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Combat
{
	internal struct NativeImpactRequest
	{
		internal float3 Position;

		internal NativeImpactKind Kind;

		internal Entity Source;

		internal Entity PrimaryTarget;

		internal float QueuedAt;
	}
}
