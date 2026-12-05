using System.Collections.Generic;

namespace WarSkylinesII.Strategic
{
	internal static class DiplomacyDispatchCatalog
	{
		private static readonly Dictionary<string, string[]> Reports = new Dictionary<string, string[]>
		{
			{
				"declare_war",
				new string[3] { "declares a defensive war against", "defend sovereignty", "The declaration identifies a campaign adversary and raises escalation. Air defences remain active, and existing attacks will continue. A negotiated settlement is needed to end the campaign." }
			},
			{
				"declare_containment",
				new string[3] { "declares a containment war against", "contain military pressure", "The government has adopted containment as its campaign goal. Tension and escalation rise. Forces already in flight are unaffected; diplomatic channels remain open for a negotiated settlement." }
			},
			{
				"peace_settlement",
				new string[3] { "reach a peace settlement", "end the campaign under agreed terms", "The settlement stops new attacks for the agreed term. Units already in flight remain a threat. In a Story theater, the agreement redirects subsequent chapters toward verification rather than automatically restarting the confrontation." }
			},
			{
				"defensive_pact",
				new string[3] { "sign defensive pact", "coordinate a defensive response", "Partner aircraft can assist with incoming threats. The pact excludes wars initiated by the requesting government." }
			},
			{
				"join_war",
				new string[3] { "agree campaign support", "join the campaign through interception support", "The partner will help intercept incoming attacks during the agreed term. Military planners have not announced new offensive missions." }
			},
			{
				"supply_assistance",
				new string[3] { "agree military supply assistance", "subsidise military resupply", "The partner will cover 15 percent of military resupply costs during the agreed term. Equipment deployment remains under local control." }
			},
			{
				"improve_relations",
				new string[3] { "launches diplomatic outreach to", "strengthen regular diplomatic contact", "The initiative directs diplomats to hold more regular discussions and identify practical areas of cooperation. It does not suggest that relations had broken down, and no treaty or foreign approval is required. The other government retains its existing position on military and political disputes." }
			},
			{
				"trade_deal",
				new string[3] { "reach trade agreement", "open a trade agreement", "The accord eases military resupply costs while it remains in force. Other security arrangements are unchanged." }
			},
			{
				"truce_talks",
				new string[3] { "agree to open peace talks", "open preliminary peace talks", "The decision opens negotiations on a separate ceasefire. Attacks can continue while those talks take place." }
			},
			{
				"ceasefire",
				new string[3] { "agree temporary ceasefire", "halt new attacks temporarily", "New attacks between the signatories are suspended for the agreed period. Missiles and aircraft already in flight are not covered; air defences remain on alert." }
			},
			{
				"military_cooperation",
				new string[3] { "approve defence cooperation", "coordinate military support", "The agreement improves the speed of defence resupply. It does not authorise the deployment of foreign troops." }
			},
			{
				"intelligence_sharing",
				new string[3] { "agree intelligence exchange", "share threat assessments", "The exchange expands detection and tracking coverage. Neither government is opening unrestricted access to its intelligence files." }
			},
			{
				"base_access",
				new string[3] { "approve military logistics access", "grant military logistics access", "The arrangement lowers defence resupply costs through access to logistics support. It does not establish a new military base." }
			},
			{
				"share_radar",
				new string[3] { "link air-surveillance networks", "exchange radar readings", "Both sides will share radar readings, extending their view of regional air activity. The link depends on continued trust and cooperation." }
			},
			{
				"joint_exercise",
				new string[3] { "approve joint defence exercises", "hold joint defence exercises", "The programme improves coordination of defence resupply during its term. It is separate from an alliance or mutual-defence commitment." }
			},
			{
				"humanitarian_corridor",
				new string[3] { "open civilian liaison channel", "establish civilian liaison", "Officials will maintain a channel for civilian concerns and further negotiations. No relief route or delivery has yet been established." }
			},
			{
				"incident_hotline",
				new string[3] { "establish crisis hotline", "open a crisis hotline", "Duty officers will have a direct channel to clarify incidents. The hotline supports further talks but does not suspend hostilities." }
			},
			{
				"sanctions",
				new string[3] { "imposes sanctions on", "impose economic restrictions", "The measures suspend bilateral commercial and security benefits and put further strain on relations. They were imposed unilaterally, without the other government's agreement." }
			},
			{
				"lift_sanctions",
				new string[3] { "lifts sanctions on", "lift economic restrictions", "The decision removes the restrictions on bilateral cooperation. It does not automatically restore trust or resolve the political dispute." }
			},
			{
				"end_radar",
				new string[3] { "ends radar-sharing link with", "end the radar-sharing arrangement", "The shared feed is being withdrawn. Each side will rely on its own readings unless another agreement provides coverage." }
			},
			{
				"end_agreements",
				new string[3] { "withdraws from agreements with", "end bilateral commitments", "The affected temporary arrangements are no longer in force. Early withdrawal damages confidence in future commitments." }
			},
			{
				"peace_security",
				new string[3] { "agree a military stand-down", "accept a military-restraint settlement", "The city will suspend its radar-sharing, intelligence-sharing and military-cooperation arrangements for the agreed term. In return, the opposing government accepts a halt to new attacks. Existing airborne threats remain dangerous, and civilian authorities will keep their warning systems active while commanders implement the stand-down." }
			},
			{
				"peace_normalization",
				new string[3] { "agree peace and sanctions relief", "settle the campaign with sanctions relief", "The agreement withdraws bilateral sanctions and suspends new attacks for its duration. The concession removes an existing source of economic pressure; it does not instantly restore trust or reverse damage already sustained. Follow-up contacts will address implementation while both sides assess whether the undertaking is being observed." }
			}
		};

		internal static string NationName(string id)
		{
			if (id == "CST")
			{
				if (!string.IsNullOrWhiteSpace(CityStateDiplomacy.DisplayName))
				{
					return CityStateDiplomacy.DisplayName;
				}
				return "the city-state";
			}
			if (!GeopoliticsBaseline.TryGetCountry(id, out var data))
			{
				if (!string.IsNullOrEmpty(id))
				{
					return id;
				}
				return "the city";
			}
			return data.Name;
		}

		private static string[] Get(string a)
		{
			if (!Reports.TryGetValue(a, out var value))
			{
				return new string[3] { "agree diplomatic contacts", "maintain diplomatic contact", "Further talks are needed to resolve outstanding differences." };
			}
			return value;
		}

		internal static string PublicHeadline(string action, string home, string nation, long minute = 0L)
		{
			string[] array = Get(action);
			if (!DiplomaticAgreements.Unilateral(action))
			{
				return home + " and " + nation + " " + array[0];
			}
			return home + " " + array[0] + " " + nation;
		}

		internal static string Headline(string action, string nation, int verdict, long minute)
		{
			string[] array = Get(action);
			string[] array2 = new string[3] { " offers terms to ", " proposes an agreement to ", " sets out terms to " };
			return nation + verdict switch
			{
				1 => " offers limited terms to ", 
				0 => " declines request to ", 
				_ => array2[(uint)((ulong)minute % 3uL)], 
			} + array[1];
		}

		internal static string Body(string action, string home, string nation, int verdict, long minute)
		{
			string[] array = Get(action);
			if (DiplomaticAgreements.Unilateral(action))
			{
				return Announcement(action, home, nation, verdict);
			}
			if (verdict == 0)
			{
				return nation + " has declined " + home + "'s request to " + array[1] + ". The government has not accepted the proposed commitments, and no new agreement is in force. Existing arrangements continue under their original terms.\n\nThe refusal leaves scope for a revised approach if the conditions behind it change. Diplomatic staff will need to address the stated concerns before submitting a new proposal; repeating the same request does not create an obligation to reconsider.";
			}
			return nation + ((verdict == 1) ? " has returned a narrower proposal following talks with " : " has set out an agreement following talks with ") + home + ". The proposal concerns efforts to " + array[1] + ". " + array[2] + "\n\n" + ((verdict == 1) ? "The shorter term limits the commitments either side must carry while confidence is tested. " : "The governments have agreed on a basis for cooperation, but the arrangement has not yet taken effect. ") + "A final decision is due within 24 campaign hours. Accepting will activate the listed obligations; declining leaves the current position unchanged.";
		}

		internal static string Announcement(string action, string home, string nation, int verdict)
		{
			string text = Get(action)[2];
			string text2;
			switch (action)
			{
			case "improve_relations":
				text2 = "The outreach gives officials a way to raise concerns and build cooperation without reopening questions that are already settled. Military commitments remain separate from this initiative, and residents should continue to follow existing public warnings.";
				break;
			case "sanctions":
				text2 = "The announcement represents a decision by the issuing government, not an agreement with the country targeted. Commercial and security cooperation covered by the measures is suspended. Diplomatic pressure has increased, but no ceasefire or recall of attacks follows automatically.";
				break;
			case "supply_assistance":
			case "base_access":
			case "trade_deal":
				text2 = "Defense administrators will apply the agreed support to eligible resupply during the arrangement's term. Local procurement and deployment decisions remain with the city. The practical benefit depends on the agreement remaining active, so a deterioration in relations may interrupt that support.";
				break;
			case "ceasefire":
			case "peace_settlement":
			case "peace_security":
			case "peace_normalization":
				text2 = "Residents should distinguish the political agreement from immediate safety on the ground: attacks launched before the orders took effect may still arrive. Air defenses remain active while officials monitor compliance and maintain contact with the other side.";
				break;
			case "share_radar":
			case "intelligence_sharing":
				text2 = "The change gives defense operators a broader picture of regional activity, but it does not eliminate gaps or guarantee that every threat will be detected. Access depends on the partner continuing to meet the agreed conditions, and the link can be suspended if trust deteriorates.";
				break;
			default:
				text2 = "The decision sets out a practical commitment between the governments. It does not erase their other disputes or place every military operation under a joint command. Officials will assess compliance over the agreed period before deciding whether deeper cooperation is justified.";
				break;
			}
			return PublicHeadline(action, home, nation, 0L) + ". " + text + "\n\n" + text2;
		}
	}
}
