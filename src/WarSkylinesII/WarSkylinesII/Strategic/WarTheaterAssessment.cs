using System.Linq;

namespace WarSkylinesII.Strategic
{
	internal sealed class WarTheaterAssessment
	{
		internal int BalanceA = 50;

		internal string PlayerSide;

		internal string ConditionsSide;

		internal string BalanceLabel;

		internal string ConditionsLabel;

		internal WarWinningCondition[] Conditions;

		internal bool ConditionsMet
		{
			get
			{
				if (Conditions != null && Conditions.Length != 0)
				{
					return Conditions.All((WarWinningCondition x) => x.Met);
				}
				return false;
			}
		}
	}
}
