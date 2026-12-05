using System.Runtime.InteropServices;
using Unity.Entities;

namespace WarSkylinesII.Defense
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public struct WarRadarBuildingTag : IComponentData, IQueryTypeParameter
	{
	}
}
