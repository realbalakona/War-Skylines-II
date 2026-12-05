using System;

namespace WarSkylinesII.Strategic
{
	internal struct GeopoliticsStoryPhaseData
	{
		internal int Order;

		internal int StartYear;

		internal int StartMonth;

		internal int StartDay;

		internal string Id;

		internal string Title;

		internal string Classification;

		internal string Summary;

		internal string Primary;

		internal string Secondary;

		internal string Effects;

		internal DateTime StartDate => new DateTime(StartYear, StartMonth, Math.Max(1, StartDay));
	}
}
