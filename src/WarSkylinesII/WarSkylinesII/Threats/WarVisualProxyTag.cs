using System.Runtime.InteropServices;
using Unity.Entities;

namespace WarSkylinesII.Threats
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	public struct WarVisualProxyTag : IComponentData, IQueryTypeParameter
	{
	}
}
