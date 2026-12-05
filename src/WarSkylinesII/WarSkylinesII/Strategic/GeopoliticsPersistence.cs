using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class GeopoliticsPersistence
	{
		internal static void MigrateLegacy(EntityManager em, Entity city)
		{
			if (city == Entity.Null || !em.Exists(city) || !em.HasComponent<WarSavePreferences>(city))
			{
				return;
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			if (componentData.SchemaVersion < 18)
			{
				bool flag = false;
				if (em.HasComponent<GeopoliticsRuntimeState>(city))
				{
					GeopoliticsRuntimeState componentData2 = em.GetComponentData<GeopoliticsRuntimeState>(city);
					componentData.GeopoliticsInitialized = componentData2.Initialized;
					componentData.GeopoliticsLastStoryPhaseOrder = componentData2.LastStoryPhaseOrder;
					componentData.GeopoliticsLastDynamicNewsMinute = componentData2.LastDynamicNewsMinute;
					componentData.GeopoliticsLastCivilianCasualties = componentData2.LastCivilianCasualties;
					componentData.GeopoliticsPendingCivilianCasualties = componentData2.PendingCivilianCasualties;
					componentData.GeopoliticsSequence = componentData2.Sequence;
					componentData.GeopoliticsRevision = componentData2.Revision;
					componentData.GeopoliticsNewsEntries = new FixedString512Bytes(CompactTail(componentData2.NewsEntries.ToString(), 440));
					flag = true;
				}
				if (em.HasComponent<GeopoliticsRelationshipState>(city))
				{
					GeopoliticsRelationshipState componentData3 = em.GetComponentData<GeopoliticsRelationshipState>(city);
					componentData.GeopoliticsRelationshipRevision = componentData3.Revision;
					componentData.GeopoliticsLastBaselineEventMinute = componentData3.LastBaselineEventMinute;
					componentData.GeopoliticsRelationshipEntries = new FixedString4096Bytes(CompactHead(componentData3.Entries.ToString(), 3800));
					flag = true;
				}
				componentData.SchemaVersion = 25;
				em.SetComponentData(city, componentData);
				if (flag)
				{
					WarLog.Info("GEOPOLITICS MIGRATION v0.1.1.40: v0.1.1.39 runtime/relationship state copied into WarSavePreferences without structural ECS changes.");
				}
			}
		}

		private static string CompactTail(string value, int maxChars)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			if (value.Length <= maxChars)
			{
				return value;
			}
			int startIndex = value.Length - maxChars;
			int num = value.IndexOf('\n', startIndex);
			if (num < 0 || num + 1 >= value.Length)
			{
				return value.Substring(startIndex);
			}
			return value.Substring(num + 1);
		}

		private static string CompactHead(string value, int maxChars)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			if (value.Length <= maxChars)
			{
				return value;
			}
			int num = value.LastIndexOf('\n', maxChars);
			if (num <= 0)
			{
				return value.Substring(0, maxChars);
			}
			return value.Substring(0, num);
		}

		internal static GeopoliticsRuntimeState LoadRuntime(EntityManager em, Entity city)
		{
			if (city == Entity.Null || !em.Exists(city) || !em.HasComponent<WarSavePreferences>(city))
			{
				return default;
			}
			return LoadRuntime(em.GetComponentData<WarSavePreferences>(city));
		}

		internal static GeopoliticsRuntimeState LoadRuntime(WarSavePreferences prefs)
		{
			return new GeopoliticsRuntimeState
			{
				Initialized = prefs.GeopoliticsInitialized,
				LastStoryPhaseOrder = prefs.GeopoliticsLastStoryPhaseOrder,
				LastDynamicNewsMinute = prefs.GeopoliticsLastDynamicNewsMinute,
				LastCivilianCasualties = prefs.GeopoliticsLastCivilianCasualties,
				PendingCivilianCasualties = prefs.GeopoliticsPendingCivilianCasualties,
				Sequence = prefs.GeopoliticsSequence,
				Revision = prefs.GeopoliticsRevision,
				NewsEntries = new FixedString4096Bytes(prefs.GeopoliticsNewsEntries.ToString())
			};
		}

		internal static void StoreRuntime(EntityManager em, Entity city, GeopoliticsRuntimeState state)
		{
			if (!(city == Entity.Null) && em.Exists(city) && em.HasComponent<WarSavePreferences>(city))
			{
				WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
				componentData.GeopoliticsInitialized = ((state.Initialized != 0) ? ((byte)1) : ((byte)0));
				componentData.GeopoliticsLastStoryPhaseOrder = math.max(0, state.LastStoryPhaseOrder);
				componentData.GeopoliticsLastDynamicNewsMinute = Math.Max(0L, state.LastDynamicNewsMinute);
				componentData.GeopoliticsLastCivilianCasualties = Math.Max(0L, state.LastCivilianCasualties);
				componentData.GeopoliticsPendingCivilianCasualties = Math.Max(0L, state.PendingCivilianCasualties);
				componentData.GeopoliticsSequence = math.max(0, state.Sequence);
				componentData.GeopoliticsRevision = math.max(0, state.Revision);
				componentData.GeopoliticsNewsEntries = new FixedString512Bytes(CompactTail(state.NewsEntries.ToString(), 440));
				em.SetComponentData(city, componentData);
			}
		}
	}
}
