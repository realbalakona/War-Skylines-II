namespace GroundInvasion
{
	public sealed class GroundSpawnReport
	{
		public int Requested;

		public int Heavy;

		public int Light;

		public int Water;

		public int Buildings;

		public int Slopes;

		public int Terrain;

		public int Separated;

		public int Routes;

		public int ExpandedNodes;

		public int Skipped;

		public string Summary => "Deployed " + (Heavy + Light) + "/" + Requested + " (" + Heavy + " heavy, " + Light + " light); skipped " + Skipped + ". Rejected samples: water " + Water + ", occupied " + Buildings + ", slope " + Slopes + ", separation " + Separated + ", terrain " + Terrain + "; route attempts " + Routes + ".";
	}
}
