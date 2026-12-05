using System;
using System.Collections.Generic;

namespace WarSkylinesII.Strategic
{
	internal static class NationDecisionRules
	{
		internal static string Dispatch(NationDecision plan, string actor, string target)
		{
			string text;
			switch (plan.Action)
			{
			case "base_access":
			case "trade_deal":
				text = "The arrangement will ease logistical coordination between the two governments and improve the readiness of eligible operations. It does not transfer territory or bring either side into an unrelated war.";
				break;
			case "intelligence_sharing":
			case "military_cooperation":
			case "joint_exercise":
				text = "The agreement gives friendly forces better coordination and threat information in theaters where they already operate on the same side. Officials did not announce a new alliance or a separate commitment to enter another conflict.";
				break;
			case "sanctions":
				text = "The restrictions add pressure to bilateral military and logistical activity. The targeted government has not consented to the measure, and officials acknowledge that relations are likely to worsen before any settlement can be discussed.";
				break;
			case "lift_sanctions":
				text = "The withdrawal removes a source of bilateral pressure and allows eligible commercial arrangements to operate again. It does not by itself restore lost trust or end any conflict that remains unresolved.";
				break;
			case "truce_talks":
				text = "Negotiators will now have a formal basis for discussing a pause. Operations continue unless a separate ceasefire is agreed; officials cautioned against treating the opening of talks as a peace settlement.";
				break;
			case "ceasefire":
				text = "New exchanges between the signatories are suspended for the agreed period. The arrangement does not settle every political dispute, and operations involving other belligerents remain subject to their own agreements.";
				break;
			case "humanitarian_corridor":
				text = "The liaison is intended to limit civilian harm as the fighting continues. It does not establish a physical relief route or end military operations, but it provides a channel for civilian concerns between the governments.";
				break;
			default:
				text = "Officials will maintain direct contact on urgent incidents and practical concerns. The arrangement creates no automatic alliance and leaves unrelated commitments in place.";
				break;
			}
			return actor + " and " + target + " are at the center of a new diplomatic development linked to " + plan.Place + ". " + plan.Reason + "\n\n" + text + " Officials say the next phase will depend on further developments in the region. The measure is limited in scope; other governments have not been included without a separate commitment.";
		}

		internal static List<NationDecision> Recommend(NationDecisionContext c)
		{
			List<NationDecision> result = new List<NationDecision>();
			Action<string, int, string> action = (string a, int p, string r) =>
			{
				result.Add(new NationDecision
				{
					Action = a,
					Priority = p,
					Reason = r,
					Place = c.Theater
				});
			};
			bool flag = c.Affinity >= 0 && c.Trust >= 55 && c.Cooperation >= 40 && c.Tension <= 50;
			if (c.War)
			{
				int num = Math.Max(c.Exhaustion, c.OtherExhaustion);
				action("incident_hotline", 70 + c.Tension / 5, "Active hostilities make direct incident-prevention contact more urgent; officials want to reduce the risk of an unintended escalation.");
				if (num >= 15)
				{
					action("humanitarian_corridor", 72 + num / 3, "Accumulating losses have increased pressure for civilian liaison and practical arrangements to reduce harm.");
				}
				if (num >= 25)
				{
					action("truce_talks", 80 + num / 3, "The prolonged fighting and mounting exhaustion have made formal talks more useful than another exchange of threats.");
					if (!c.StoryProtected)
					{
						action("ceasefire", 90 + num / 3, "Both governments face continued military costs; an established negotiating channel could now support a limited pause.");
					}
				}
				if (c.Affinity < -30 && c.Tension > 55 && num < 40)
				{
					action("sanctions", 60 + c.Tension / 4, "The government is seeking diplomatic pressure against an active opponent rather than offering a security partnership.");
				}
				return result;
			}
			if (c.Tension >= 45)
			{
				action("incident_hotline", 65 + c.Tension / 4, "Heightened bilateral tension makes a reliable channel for urgent messages more valuable than a broad security agreement.");
				if (c.Affinity < -30 && c.Tension >= 65)
				{
					action("sanctions", 65 + c.Tension / 3, "Poor relations and sustained tension have prompted a pressure measure aimed at changing the other government's position.");
				}
			}
			if (c.RegionalWar)
			{
				action("humanitarian_corridor", 48 + c.Exhaustion / 3, "Nearby fighting threatens civilians and transport links, giving both governments a practical reason to keep relief contacts open.");
			}
			if (flag && (c.SharedEnemy || c.SharedInstitution))
			{
				action("military_cooperation", 64 + c.Cooperation / 5, "The governments already share strategic commitments; improving coordination serves an identifiable common security interest.");
				action("intelligence_sharing", 63 + c.Trust / 5, "Existing trust and a shared security interest make exchanging threat information useful to both parties.");
				action("joint_exercise", 58 + c.Cooperation / 5, "Compatible commitments and working military contacts make a limited exercise more realistic than a new alliance.");
				if (c.Incoming && c.Trust >= 75 && c.Cooperation >= 65)
				{
					action("share_radar", 70 + c.Trust / 5, "A trusted regional partner sees a mutual benefit in joining radar pictures against common aerial threats.");
				}
			}
			if (c.Trust >= 25 && c.Affinity >= -15 && c.Tension <= 40 && (c.SameRegion || c.SharedInstitution || c.DistanceKm <= 1800.0))
			{
				action("trade_deal", 50 + c.Cooperation / 5 + (c.SameRegion ? 8 : 0), "Geographic ties and manageable political differences make a limited commercial arrangement a practical next step.");
			}
			if (c.Incoming & flag)
			{
				if (c.PlayerCampaign && c.SharedEnemy)
				{
					action("supply_assistance", 88 + c.Cooperation / 6, "A partner with a common adversary is prepared to help meet resupply costs while the campaign continues.");
					action("join_war", 78 + c.Trust / 6, "The proposed intervention follows an existing common threat; the offer covers strategic interception support for this campaign.");
				}
				if (c.RegionalWar || c.SharedEnemy)
				{
					action("defensive_pact", 69 + c.Trust / 6, "Regional instability has made a defensive commitment useful, but the proposed pact does not support wars initiated by your government.");
				}
			}
			return result;
		}
	}
}
