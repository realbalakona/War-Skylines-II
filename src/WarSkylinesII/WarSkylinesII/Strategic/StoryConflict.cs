namespace WarSkylinesII.Strategic
{
	internal sealed class StoryConflict
	{
		internal string Id;

		internal string Name;

		internal string Region;

		internal string Premise;

		internal int Order;

		internal float Latitude;

		internal float Longitude;

		internal StoryFaction SideA;

		internal StoryFaction SideB;

		internal string[] Chapters;

		internal bool[] Hostilities;

		internal StoryFaction Side(string id)
		{
			if (!(SideA.Id == id))
			{
				if (!(SideB.Id == id))
				{
					return null;
				}
				return SideB;
			}
			return SideA;
		}
	}
}
