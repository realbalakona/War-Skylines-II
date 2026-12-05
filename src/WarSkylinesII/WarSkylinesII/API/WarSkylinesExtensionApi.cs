using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Combat;
using WarSkylinesII.Conflict;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.Threats;

namespace WarSkylinesII.API
{
	public static class WarSkylinesExtensionApi
	{
		public const int DefenseProfileApiVersion = 1;

		private static readonly Dictionary<string, ThreatProfile> ThreatExtensions = new Dictionary<string, ThreatProfile>();

		private static readonly Dictionary<string, WeaponProfile> WeaponExtensions = new Dictionary<string, WeaponProfile>();

		private static readonly Dictionary<string, DefenseProfile> DefenseExtensions = new Dictionary<string, DefenseProfile>();

		private static readonly Dictionary<string, AttackPackageProfile> AttackPackageExtensions = new Dictionary<string, AttackPackageProfile>();

		private static readonly Dictionary<string, ThreatSpawnHandler> ThreatSpawnerExtensions = new Dictionary<string, ThreatSpawnHandler>();

		private static readonly Dictionary<string, DefenseAmmoAdapter> DefenseAmmoAdapterExtensions = new Dictionary<string, DefenseAmmoAdapter>();

		public static void RegisterThreat(ThreatProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				ThreatExtensions[profile.Id] = profile;
				ThreatRegistry.Register(profile);
			}
		}

		public static void RegisterWeapon(WeaponProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				WeaponExtensions[profile.Id] = profile;
				WeaponRegistry.Register(profile);
			}
		}

		public static void RegisterDefense(DefenseProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				DefenseExtensions[profile.Id] = profile;
				DefenseRegistry.Register(profile);
			}
		}

		public static void RegisterDefenseBundle(DefenseProfile profile, params WeaponProfile[] weapons)
		{
			if (weapons != null)
			{
				for (int i = 0; i < weapons.Length; i++)
				{
					if (weapons[i] != null)
					{
						RegisterWeapon(weapons[i]);
					}
				}
			}
			RegisterDefense(profile);
		}

		public static bool TryGetDefenseProfile(string profileId, out DefenseProfile profile)
		{
			return DefenseRegistry.TryGet(profileId, out profile);
		}

		public static bool TryGetWeaponProfile(string weaponId, out WeaponProfile profile)
		{
			return WeaponRegistry.TryGet(weaponId, out profile);
		}

		public static void RegisterAttackPackage(AttackPackageProfile profile)
		{
			if (profile != null && !string.IsNullOrEmpty(profile.Id))
			{
				AttackPackageExtensions[profile.Id] = profile;
				AttackPackageRegistry.Register(profile);
			}
		}

		public static void RegisterThreatSpawner(string profileId, ThreatSpawnHandler handler)
		{
			if (!string.IsNullOrEmpty(profileId) && handler != null)
			{
				ThreatSpawnerExtensions[profileId] = handler;
				ThreatSpawnRouter.Register(profileId, handler);
			}
		}

		public static void RegisterDefenseAmmoAdapter(string defenseProfileId, DefenseAmmoAdapter adapter)
		{
			if (!string.IsNullOrEmpty(defenseProfileId) && adapter != null)
			{
				DefenseAmmoAdapterExtensions[defenseProfileId] = adapter;
				DefenseAmmoAdapterRegistry.Register(defenseProfileId, adapter);
			}
		}

		public static bool AttachPurchasedDefense(EntityManager entityManager, Entity entity, string defenseProfileId)
		{
			return DefenseLogisticsService.TryAttachPurchasedDefense(entityManager, entity, defenseProfileId);
		}

		public static void SetDefensePosition(EntityManager entityManager, Entity entity, float3 position)
		{
			DefenseLogisticsService.SetDefensePosition(entityManager, entity, position);
		}

		public static bool SpendMilitaryFunds(EntityManager entityManager, long amount, string reason, out long fundsAfter)
		{
			return WarEconomyService.TrySpendMilitaryFunds(entityManager, amount, reason, out fundsAfter);
		}

		public static long CreditMilitaryFunds(EntityManager entityManager, long amount, string source)
		{
			return WarEconomyService.CreditMilitaryFunds(entityManager, amount, source);
		}

		public static bool CanWeaponEngage(string weaponId, WarThreat threat)
		{
			return EngagementPolicy.CanEngage(weaponId, threat);
		}

		public static int GetWeaponPriority(string weaponId, WarThreat threat)
		{
			return EngagementPolicy.GetPriority(weaponId, threat);
		}

		internal static void ReapplyExtensions()
		{
			foreach (ThreatProfile value in ThreatExtensions.Values)
			{
				ThreatRegistry.Register(value);
			}
			foreach (WeaponProfile value2 in WeaponExtensions.Values)
			{
				WeaponRegistry.Register(value2);
			}
			foreach (DefenseProfile value3 in DefenseExtensions.Values)
			{
				DefenseRegistry.Register(value3);
			}
			foreach (AttackPackageProfile value4 in AttackPackageExtensions.Values)
			{
				AttackPackageRegistry.Register(value4);
			}
			foreach (KeyValuePair<string, ThreatSpawnHandler> threatSpawnerExtension in ThreatSpawnerExtensions)
			{
				ThreatSpawnRouter.Register(threatSpawnerExtension.Key, threatSpawnerExtension.Value);
			}
			foreach (KeyValuePair<string, DefenseAmmoAdapter> defenseAmmoAdapterExtension in DefenseAmmoAdapterExtensions)
			{
				DefenseAmmoAdapterRegistry.Register(defenseAmmoAdapterExtension.Key, defenseAmmoAdapterExtension.Value);
			}
			WarLog.Info("EXTENSION API READY v0.1.1.11: cached registrations reapplied threats=" + ThreatExtensions.Count + " weapons=" + WeaponExtensions.Count + " defenses=" + DefenseExtensions.Count + " packages=" + AttackPackageExtensions.Count + " spawners=" + ThreatSpawnerExtensions.Count + " ammoAdapters=" + DefenseAmmoAdapterExtensions.Count + ".");
		}
	}
}
