using System;

namespace WarSkylinesII.GroundIntegration
{
	[Serializable]
	internal sealed class GroundStatus
	{
		public bool ready;

		public bool automatic;

		public bool paused;

		public bool active;

		public bool searching;

		public bool assetsReady;

		public bool animatedModels;

		public int roadNodes;

		public bool towUnlocked;

		public bool m1167Unlocked;

		public bool canPlaceTOW;

		public bool canPlaceM1167;

		public bool placing;

		public int placementKind;

		public float placementYaw;

		public string towReason = "";

		public string m1167Reason = "";

		public string placementMessage = "";

		public int wave;

		public int units;

		public int projectiles;

		public int breaches;

		public int defensesLost;

		public int wavesCompleted;

		public float nextWave;

		public string message = "Load a city to begin.";

		public string lastResult = "";

		public GroundUnitStatus[] vehicles = new GroundUnitStatus[0];

		public GroundUnitStatus[] defenders = new GroundUnitStatus[0];

		public bool m1134Unlocked;

		public bool canPlaceM1134;

		public string m1134Reason;

		// Fix57: ground research mask and per-kind placement state for individually placed armor.
		public int groundResearchMask;

		public GroundKindStatus[] armorKinds = new GroundKindStatus[0];
	}
}
