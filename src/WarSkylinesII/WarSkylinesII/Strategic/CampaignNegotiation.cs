using System;

namespace WarSkylinesII.Strategic
{
	internal static class CampaignNegotiation
	{
		internal static bool Settlement(string action)
		{
			if (!(action == "peace_settlement") && !(action == "peace_normalization"))
			{
				return action == "peace_security";
			}
			return true;
		}

		internal static bool Peace(string action)
		{
			if (!(action == "ceasefire"))
			{
				return Settlement(action);
			}
			return true;
		}

		internal static int Hours(string action, bool limited = false)
		{
			if (!(action == "ceasefire"))
			{
				if (!(action == "peace_security"))
				{
					if (!limited)
					{
						return 168;
					}
					return 72;
				}
				if (!limited)
				{
					return 72;
				}
				return 48;
			}
			if (!limited)
			{
				return 72;
			}
			return 24;
		}

		internal static int Concession(string action)
		{
			if (!(action == "peace_normalization"))
			{
				if (!(action == "peace_security"))
				{
					return 0;
				}
				return 12;
			}
			return 8;
		}

		internal static int TalkWillingness(int affinity, int cooperation, int tension, int trust, bool war)
		{
			if (!war && tension < 20)
			{
				return 0;
			}
			return Math.Max(1, Math.Min(80, 30 + trust / 3 + cooperation / 4 + affinity / 10 - tension / 6 - (war ? 12 : 0)));
		}

		internal static bool GoalMet(int goal, int waves, int intercepted, int strikes, int hits, double durationHours)
		{
			if (goal == 0)
			{
				return true;
			}
			if (waves < 3 || strikes <= 0)
			{
				return false;
			}
			int num = intercepted * 100 / Math.Max(1, strikes);
			if (goal != 2)
			{
				if (num >= 50)
				{
					return hits * 100 <= strikes * 35;
				}
				return false;
			}
			if (durationHours >= 72.0)
			{
				return num >= 70;
			}
			return false;
		}

		internal static string Objective(int goal)
		{
			if (goal != 2)
			{
				return "Sovereignty: withstand at least three waves, intercept at least 50% of recorded threats, and keep recorded successful strikes below 35%.";
			}
			return "Containment: sustain three days of resistance and intercept at least 70% of recorded threats across three or more waves.";
		}
	}
}
