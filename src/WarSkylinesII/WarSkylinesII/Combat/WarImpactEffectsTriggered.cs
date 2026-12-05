using System.Runtime.InteropServices;
using Unity.Entities;

namespace WarSkylinesII.Combat
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public struct WarImpactEffectsTriggered : IComponentData, IQueryTypeParameter
	{
	}
}
