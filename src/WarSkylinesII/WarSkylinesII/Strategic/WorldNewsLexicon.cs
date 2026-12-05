using System.Collections.Generic;

namespace WarSkylinesII.Strategic
{
	internal static class WorldNewsLexicon
	{
		internal static readonly string[] WorldPrefixes = new string[8] { "Special edition", "World dispatch", "The strategic picture", "Across the world", "A changing balance", "The world watches", "Dispatch from the front", "A moment of consequence" };

		internal static readonly string[] Editions = new string[6] { "The World Dispatch", "The Strategic Register", "The City Sentinel", "The Evening Dispatch", "The Regional Observer", "The Continental Ledger" };

		internal static readonly string[] Acknowledgements = new string[6] { "Continue", "Close edition", "Continue", "Close edition", "Continue", "Close edition" };

		internal static readonly string[] Closings = new string[2] { "Further developments will be reported as details become available.", "The longer-term outcome remains uncertain." };

		internal static readonly Dictionary<string, string[]> Context = new Dictionary<string, string[]>
		{
			{
				"crisis",
				new string[1] { "The developments involving {actors} bring renewed uncertainty for the region. Any effect on travel, shipping and essential supplies will depend on how the situation develops; the report does not establish new restrictions on civilian services." }
			},
			{
				"defense",
				new string[1] { "The incident places air security and civilian preparedness in focus. Residents should distinguish confirmed alerts from unverified reports; the military development alone does not establish damage or casualties." }
			},
			{
				"humanitarian",
				new string[1] { "The report highlights the human cost of instability involving {actors}. The immediate priorities are civilian safety and access to essential services. The extent of any disruption remains dependent on conditions on the ground." }
			},
			{
				"diplomacy",
				new string[1] { "The diplomatic development involving {actors} may influence regional relations. Agreement to discuss an issue is distinct from a final settlement, and a limited understanding does not resolve every point of disagreement." }
			},
			{
				"logistics",
				new string[1] { "The development involving {actors} could affect commercial confidence and supply planning. Any implications for prices or deliveries depend on implementation; an announcement alone does not confirm changes at shops, ports or warehouses." }
			},
			{
				"intelligence",
				new string[1] { "The report concerns assessments involving {actors}. Intelligence cooperation can inform official decisions, but it does not by itself establish a new threat or justify treating unverified information as confirmed." }
			},
			{
				"civil",
				new string[1] { "For residents, clear information and continuity of essential services remain central concerns. This report should be read alongside confirmed local notices; it does not itself announce new public restrictions." }
			},
			{
				"radar_sharing",
				new string[1] { "Radar cooperation allows participating countries to exchange sensor readings. Access depends on the agreement remaining in force. A shared air picture does not amount to a mutual-defence treaty or a guarantee of interception." }
			},
			{
				"joint_exercise",
				new string[1] { "Defence cooperation can improve contacts between military staffs. It does not by itself establish a new alliance or commit either country to intervene in a conflict." }
			},
			{
				"humanitarian_corridor",
				new string[1] { "Relief access depends on practical coordination and security conditions. A diplomatic understanding should not be taken as confirmation that a route is already open or that supplies have arrived." }
			},
			{
				"incident_hotline",
				new string[1] { "Direct communications can help officials clarify incidents and reduce misunderstandings. A hotline is a precaution against escalation, rather than a settlement of the underlying dispute." }
			}
		};

		internal static readonly string[] BriefKinds = new string[6] { "civil_defense_brief", "logistics_brief", "situation_update", "civil_defense_brief", "logistics_brief", "intelligence_brief" };

		internal static readonly string[] BriefTitles = new string[6] { "Civil-defense desk reviews public guidance", "Supply contingencies enter the planning digest", "Regional watch continues between major incidents", "Clear instructions remain a preparedness priority", "Maintenance planning stays on the staff agenda", "Analysts distinguish reports from confirmed tracks" };

		internal static readonly string[] BriefBodies = new string[6] { "The municipal planning bulletin has returned to public information and the clarity of emergency instructions. No new incident or compulsory measure is announced.", "A routine planning bulletin examines the value of keeping supply alternatives under review. The dispatch records a planning theme rather than a new shipment or a change to available stockpiles.", "The situation desk is maintaining its ordinary watch. This edition introduces no new verified hostile movement; confirmed local notices remain the reference for immediate alerts.", "The municipal digest highlights the importance of consistent public guidance during a period of uncertainty. This is a routine information item, with no change to city services.", "The planning digest revisits maintenance and the continuity of support. No repair completion, equipment delivery or spending decision is claimed by this bulletin.", "The intelligence desk's routine digest examines the difference between general reporting and verified operational observations. No additional enemy identity or force count is disclosed." };
	}
}
