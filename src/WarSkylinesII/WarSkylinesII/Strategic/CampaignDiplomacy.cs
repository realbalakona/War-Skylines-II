using System;
using System.Linq;
using Unity.Entities;
using WarSkylinesII.Core;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class CampaignDiplomacy
	{
		internal static bool Declaration(string action)
		{
			if (!(action == "declare_war"))
			{
				return action == "declare_containment";
			}
			return true;
		}

		internal static bool Support(string action)
		{
			if (!(action == "defensive_pact") && !(action == "join_war"))
			{
				return action == "supply_assistance";
			}
			return true;
		}

		internal static bool Expanded(string action)
		{
			if (!Declaration(action) && !Support(action))
			{
				return CampaignNegotiation.Settlement(action);
			}
			return true;
		}

		internal static bool HasActiveCampaign(EntityManager em, Entity city, in WarSavePreferences p, long now)
		{
			string text = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			if (p.StrategicSetupCompleted != 0 && !string.IsNullOrEmpty(text) && text != CityStateDiplomacy.Home(in p))
			{
				return !DiplomaticAgreements.BlocksAllAttacks(em, city, in p, now);
			}
			return false;
		}

		internal static DiplomaticAssessment Assess(EntityManager em, Entity city, WarSavePreferences p, string home, string target, string action, long now, int a, int c, int t, int trust)
		{
			if (!Declaration(action) && !Support(action))
			{
				return null;
			}
			DiplomaticAssessment diplomaticAssessment = new DiplomaticAssessment
			{
				Terms = action,
				Hours = 168
			};
			if (Declaration(action))
			{
				WarStoryCoalition warStoryCoalition = StoryCoalitionService.Load(em, city);
				if (p.GeopoliticsMode == 0 && p.StrategicEnemySelectionMode == 2 && warStoryCoalition.Disposition == 0)
				{
					diplomaticAssessment.Reasons = "Answer the pending Story-side invitation before making a declaration.";
					return diplomaticAssessment;
				}
				if (StoryCoalitionService.IsAlly(em, city, target))
				{
					diplomaticAssessment.Reasons = "This nation belongs to your chosen Story side. Leave that alignment before declaring war on an ally.";
					return diplomaticAssessment;
				}
				if (DiplomaticAgreements.Exists(p, home, target, "defensive_pact", now) || DiplomaticAgreements.PeaceOnRecord(p, home, target, now))
				{
					diplomaticAssessment.Reasons = "End the existing pact or peace agreement before declaring war. Suspended commitments must also be cancelled.";
					return diplomaticAssessment;
				}
				if (em.HasComponent<WarDiplomaticCampaign>(city) && em.GetComponentData<WarDiplomaticCampaign>(city).Goal != 0)
				{
					diplomaticAssessment.Reasons = "A declared campaign is already active. Negotiate its settlement first.";
					return diplomaticAssessment;
				}
				diplomaticAssessment.Score = 100;
				diplomaticAssessment.Reasons = "A unilateral declaration. The selected nation becomes your campaign adversary; already airborne packages remain. Goal: " + ((action == "declare_war") ? "defend sovereignty" : "contain military pressure") + ". Strategic escalation rises; the local Story theater can change course. " + CampaignNegotiation.Objective((action == "declare_war") ? 1 : 2);
				return diplomaticAssessment;
			}
			string text = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			if (target == text || StoryCoalitionService.IsEnemy(em, city, target) || NationDiplomacyAI.AtWar(in p, home, target, a, t))
			{
				diplomaticAssessment.Reasons = "This nation is an adversary. Military support requires a nation outside the opposing side.";
				return diplomaticAssessment;
			}
			if (DiplomaticAgreements.Has(p, home, target, "sanctions", now))
			{
				diplomaticAssessment.Reasons = "Withdraw the active sanctions before requesting military cooperation or supply support.";
				return diplomaticAssessment;
			}
			if (action == "join_war" && !HasActiveCampaign(em, city, in p, now))
			{
				diplomaticAssessment.Reasons = "There is no active campaign to support. A ceasefire or peace settlement also prevents a new war-support pledge.";
				return diplomaticAssessment;
			}
			if (action == "join_war" && p.StrategicEnemySelectionMode == 2 && p.StrategicEnemyRevealed == 0)
			{
				diplomaticAssessment.Reasons = "Identify the campaign adversary before asking another nation to join the war.";
				return diplomaticAssessment;
			}
			if (trust < 55 || c < 40 || a < 0 || t > 50)
			{
				diplomaticAssessment.Reasons = "Requires trust 55 (current " + trust + "), cooperation 40 (current " + c + "), affinity at least 0 (current " + a + ") and tension at most 50 (current " + t + ").";
				return diplomaticAssessment;
			}
			GeopoliticsRelationshipService.GetMetrics(em, city, target, text, out var affinity, out var _, out var _, out var _);
			diplomaticAssessment.Score = Math.Max(0, Math.Min(90, trust / 2 + c / 3 + a / 5 - t / 3 + ((action == "supply_assistance") ? 20 : 0) - ((action == "join_war" && affinity > 25) ? 35 : 0)));
			ref string reasons = ref diplomaticAssessment.Reasons;
			string text2;
			if (action == "join_war")
			{
				text2 = "Friendly relations with your adversary reduce willingness to intervene. Support is committed to this campaign.";
			}
			else
			{
				text2 = ((action == "defensive_pact") ? "The pact provides interception assistance against incoming campaigns; it does not support wars you initiate." : "A time-limited subsidy covers 15% of military resupply costs; no free equipment is spawned.");
			}
			reasons = "Trust, cooperation and regional commitments determine willingness. " + text2;
			return diplomaticAssessment;
		}

		internal static bool Declare(EntityManager em, Entity city, string home, string target, string action, long now, out string result)
		{
			DiplomaticAvailability diplomaticAvailability = DiplomaticAgreements.Availability(em, city, home, target, action, now);
			if (!Declaration(action) || !diplomaticAvailability.Available)
			{
				result = diplomaticAvailability.Reason;
				return false;
			}
			if (!GeopoliticsRelationshipService.Apply(em, city, home, target, -35, -20, 40, -30, now, markInteraction: true))
			{
				result = "Relationship ledger full; no declaration applied.";
				return false;
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			componentData.StrategicEnemyNationCode = NationRegistry.PackCode(target);
			componentData.StrategicEnemySelectionMode = 1;
			componentData.StrategicEnemyRevealed = 1;
			componentData.GeopoliticsRevision++;
			em.SetComponentData(city, componentData);
			if (!em.HasComponent<WarDiplomaticCampaign>(city))
			{
				em.AddComponent<WarDiplomaticCampaign>(city);
			}
			em.SetComponentData(city, new WarDiplomaticCampaign
			{
				Enemy = componentData.StrategicEnemyNationCode,
				Goal = ((action == "declare_war") ? 1 : 2),
				DeclaredMinute = now
			});
			WarCampaignLedger.BeginCampaign(em, city, target, now);
			GeopoliticsNewsService.Add(em, city, now, "WORLD", action, DiplomacyDispatchCatalog.NationName(home) + " declares war on " + DiplomacyDispatchCatalog.NationName(target), "The government has announced a campaign to " + ((action == "declare_war") ? "defend sovereignty" : "contain military pressure") + ". Air defences are on alert. Diplomatic channels remain open, but a halt to new attacks requires a negotiated agreement.", home + "|" + target);
			if (em.HasComponent<WarState>(city))
			{
				WarState componentData2 = em.GetComponentData<WarState>(city);
				componentData2.Intensity = Math.Min(1f, Math.Max(0.25f, componentData2.Intensity + ((action == "declare_war") ? 0.1f : 0.2f)));
				em.SetComponentData(city, componentData2);
			}
			StoryBranchService.OnDiplomacy(em, city, target, action, now);
			DiplomaticAgreements.Tick(em, city, now);
			UiTelemetryRevision.MarkPersistence();
			result = "War declared. The campaign goal is recorded.";
			return true;
		}

		internal static int SupportingNation(EntityManager em, Entity city, WarSavePreferences p, long now)
		{
			if (!HasActiveCampaign(em, city, in p, now))
			{
				return 0;
			}
			string home = CityStateDiplomacy.Home(in p);
			string text = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			bool offensive = em.HasComponent<WarDiplomaticCampaign>(city) && em.GetComponentData<WarDiplomaticCampaign>(city).Goal != 0;
			int supportEnemy = (em.HasComponent<WarDiplomaticCampaign>(city) ? em.GetComponentData<WarDiplomaticCampaign>(city).SupportEnemy : 0);
			foreach (DiplomaticAgreement item in from x in DiplomaticAgreements.Load(in p)
				where x.State == 1 && x.Until > now && ((x.Action == "join_war" && supportEnemy == p.StrategicEnemyNationCode) || (x.Action == "defensive_pact" && !offensive))
				select x)
			{
				string[] source = item.Pair.Split(':');
				if (source.Contains(home))
				{
					string text2 = source.First((string n) => n != home);
					if (text2 != text && !StoryCoalitionService.IsEnemy(em, city, text2))
					{
						return NationRegistry.PackCode(text2);
					}
				}
			}
			return 0;
		}
	}
}
