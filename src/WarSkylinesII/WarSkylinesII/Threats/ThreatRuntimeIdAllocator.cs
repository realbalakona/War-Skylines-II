namespace WarSkylinesII.Threats
{
	internal static class ThreatRuntimeIdAllocator
	{
		private static int s_next = 1;

		internal static int Next()
		{
			return s_next++;
		}
	}
}
