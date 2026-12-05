using System;

namespace WarSkylinesII.Strategic
{
	internal sealed class StoryCampaignEvent
	{
		internal int Order;

		internal int Chapter;

		internal DateTime Date;

		internal string Id;

		internal string Title;

		internal string Body;

		internal StoryConflict Conflict;

		internal bool AtWar;
	}
}
