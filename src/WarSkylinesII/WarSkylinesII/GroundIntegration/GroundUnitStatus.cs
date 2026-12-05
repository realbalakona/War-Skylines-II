using System;

namespace WarSkylinesII.GroundIntegration
{
	[Serializable]
	internal sealed class GroundUnitStatus
	{
		public int id;

		public string name;

		public string state;

		public float health;

		public float speed;

		// Fix57: hull damage summary ("Engine hit · Fire", "Knocked out", ...).
		public string detail = "";
	}

	// Fix57: whether one placeable armor kind can be placed now, for the Defense page cards.
	[Serializable]
	internal sealed class GroundKindStatus
	{
		public int kind;

		public bool owned;

		public bool place;

		public string reason = "";
	}
}
