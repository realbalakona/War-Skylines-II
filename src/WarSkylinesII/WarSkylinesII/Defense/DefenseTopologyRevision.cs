using System.Threading;
using WarSkylinesII.UI;

namespace WarSkylinesII.Defense
{
	public static class DefenseTopologyRevision
	{
		private static int _revision;

		public static int Revision => _revision;

		public static void MarkChanged()
		{
			Interlocked.Increment(ref _revision);
			UiTelemetryRevision.MarkDefense();
		}
	}
}
