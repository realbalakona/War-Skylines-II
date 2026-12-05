namespace WarSkylinesII.Strategic
{
	internal sealed class StoryFaction
	{
		internal string Id;

		internal string Label;

		internal string Nations;

		internal string Patron;

		internal string[] NationIds => Nations.Split('|');
	}
}
