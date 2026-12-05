using Unity.Entities;

namespace WarSkylinesII.Core
{
	public struct WarRuntimeFlags : IComponentData, IQueryTypeParameter
	{
		public byte Initialized;

		public byte RegistriesReady;

		public byte SaveRestorePending;
	}
}
