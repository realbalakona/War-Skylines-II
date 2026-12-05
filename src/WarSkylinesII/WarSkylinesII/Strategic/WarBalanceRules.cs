using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WarSkylinesII.Strategic
{
	internal static class WarBalanceRules
	{
		internal static int Balance(long inflictedA, long inflictedB, long incomingA, long incomingB, long interceptedA, long interceptedB, int exhaustionA, int exhaustionB)
		{
			if (incomingA + incomingB <= 0 && inflictedA + inflictedB <= 0)
			{
				return 50;
			}
			double num = ((double)inflictedA - (double)inflictedB) / ((double)inflictedA + (double)inflictedB + 6.0);
			double num2 = ((incomingA > 0) ? Math.Min(1.0, (double)interceptedA / (double)incomingA) : 0.5);
			double num3 = ((incomingB > 0) ? Math.Min(1.0, (double)interceptedB / (double)incomingB) : 0.5);
			double num4 = Math.Min(1.0, ((double)incomingA + (double)incomingB) / 20.0);
			return (int)Math.Round(Math.Max(0.0, Math.Min(100.0, 50.0 + num * 24.0 + (num2 - num3) * 20.0 * num4 + (double)(exhaustionB - exhaustionA) * 0.35)));
		}

		internal static WarWinningCondition[] CityConditions(int goal, WarCampaignPressure p)
		{
			p = p ?? new WarCampaignPressure();
			double num = ((p.Strikes > 0) ? Math.Min(100.0, (double)p.Intercepted * 100.0 / (double)p.Strikes) : 0.0);
			double num2 = ((p.Strikes > 0) ? Math.Min(100.0, (double)p.Hits * 100.0 / (double)p.Strikes) : 0.0);
			return new WarWinningCondition[3]
			{
				Condition("waves", "Withstand three attack waves", p.Waves >= 3, p.Waves + " / 3", "3 waves"),
				Condition("interceptions", "Intercept at least " + ((goal == 2) ? 70 : 50) + "% of threats", p.Strikes > 0 && num >= (double)((goal == 2) ? 70 : 50), Percent(num), (goal == 2) ? "70%" : "50%"),
				(goal == 2) ? Condition("duration", "Sustain resistance for 72 hours", p.DurationHours >= 72.0, Math.Floor(p.DurationHours) + " / 72h", "72h") : Condition("hits", "Keep successful enemy strikes at or below 35%", p.Strikes > 0 && num2 <= 35.0, (p.Strikes > 0) ? Percent(num2) : "No combat yet", "35% maximum")
			};
		}

		internal static WarWinningCondition[] TheaterConditions(int ownBalance, int opposingExhaustion, double hours, long strikes)
		{
			return new WarWinningCondition[3]
			{
				Condition("duration", "Sustain the campaign for 72 hours", hours >= 72.0, Math.Floor(Math.Max(0.0, hours)) + " / 72h", "72h"),
				Condition("advantage", "Establish a decisive theater advantage", strikes > 0 && ownBalance >= 65, ownBalance + "% / 65%", "65%"),
				Condition("exhaustion", "Wear down the opposing coalition", strikes > 0 && opposingExhaustion >= 25, opposingExhaustion + " / 25", "25 exhaustion")
			};
		}

		private static string Percent(double n)
		{
			return n.ToString("0.#", CultureInfo.InvariantCulture) + "%";
		}

		private static WarWinningCondition Condition(string id, string label, bool met, string current, string target)
		{
			return new WarWinningCondition
			{
				Id = id,
				Label = label,
				Met = met,
				Current = current,
				Target = target
			};
		}

		internal static WarTheaterAssessment Assess(WorldWarDefinition war, IEnumerable<WorldNationWarRecord> records, WarCampaignRecord local, string home, long now, int cityGoal)
		{
			WorldNationWarRecord[] array = records.Where((WorldNationWarRecord x) => x.War == war.Id && war.A.Contains(x.Code)).ToArray();
			WorldNationWarRecord[] array2 = records.Where((WorldNationWarRecord x) => x.War == war.Id && war.B.Contains(x.Code)).ToArray();
			WarTheaterAssessment warTheaterAssessment = new WarTheaterAssessment
			{
				PlayerSide = (war.A.Contains(home) ? "A" : (war.B.Contains(home) ? "B" : ""))
			};
			WarCampaignPressure warCampaignPressure = WarCampaignLedger.Calculate(local, now);
			int num = ((array.Length != 0) ? ((int)array.Average((WorldNationWarRecord x) => WorldWarLedger.Exhaustion(x, now))) : 0);
			int num2 = ((array2.Length != 0) ? ((int)array2.Average((WorldNationWarRecord x) => WorldWarLedger.Exhaustion(x, now))) : 0);
			long num3 = ((IEnumerable<WorldNationWarRecord>)array2).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Hits));
			long num4 = ((IEnumerable<WorldNationWarRecord>)array).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Hits));
			long num5 = ((IEnumerable<WorldNationWarRecord>)array2).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Strikes));
			long num6 = ((IEnumerable<WorldNationWarRecord>)array).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Strikes));
			long num7 = ((IEnumerable<WorldNationWarRecord>)array2).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Lost));
			long num8 = ((IEnumerable<WorldNationWarRecord>)array).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Lost));
			if (local != null && warTheaterAssessment.PlayerSide == "A")
			{
				num5 += warCampaignPressure.Strikes;
				num7 += warCampaignPressure.Intercepted;
				num4 += warCampaignPressure.Hits;
				num = Math.Max(num, warCampaignPressure.PlayerExhaustion);
				num2 = Math.Max(num2, warCampaignPressure.OpponentExhaustion);
			}
			else if (local != null && warTheaterAssessment.PlayerSide == "B")
			{
				num6 += warCampaignPressure.Strikes;
				num8 += warCampaignPressure.Intercepted;
				num3 += warCampaignPressure.Hits;
				num2 = Math.Max(num2, warCampaignPressure.PlayerExhaustion);
				num = Math.Max(num, warCampaignPressure.OpponentExhaustion);
			}
			warTheaterAssessment.BalanceA = Balance(num3, num4, num5, num6, num7, num8, num, num2);
			warTheaterAssessment.BalanceLabel = ((warTheaterAssessment.BalanceA >= 47 && warTheaterAssessment.BalanceA <= 53) ? "Contested — neither side holds the advantage" : (DiplomacyDispatchCatalog.NationName((warTheaterAssessment.BalanceA > 50) ? war.A[0] : war.B[0]) + " coalition holds the advantage"));
			warTheaterAssessment.ConditionsSide = ((warTheaterAssessment.PlayerSide == "B") ? "B" : "A");
			warTheaterAssessment.ConditionsLabel = ((warTheaterAssessment.PlayerSide.Length > 0) ? "Your coalition's supportive winning conditions" : (DiplomacyDispatchCatalog.NationName(war.A[0]) + " coalition's supportive winning conditions"));
			warTheaterAssessment.Conditions = ((cityGoal > 0 && warTheaterAssessment.PlayerSide.Length > 0) ? CityConditions(cityGoal, warCampaignPressure) : TheaterConditions((warTheaterAssessment.ConditionsSide == "A") ? warTheaterAssessment.BalanceA : (100 - warTheaterAssessment.BalanceA), (warTheaterAssessment.ConditionsSide == "A") ? num2 : num, Math.Max(0.0, (double)(now - war.Start) / 60.0), num5 + num6));
			return warTheaterAssessment;
		}
	}
}
