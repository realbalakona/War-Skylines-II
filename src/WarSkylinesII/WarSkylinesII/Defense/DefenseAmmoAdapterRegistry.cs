using System;
using System.Collections.Generic;
using Unity.Entities;

namespace WarSkylinesII.Defense
{
	public static class DefenseAmmoAdapterRegistry
	{
		private static readonly Dictionary<string, DefenseAmmoAdapter> Adapters = new Dictionary<string, DefenseAmmoAdapter>();

		public static bool TryGet(string profileId, out DefenseAmmoAdapter adapter)
		{
			return Adapters.TryGetValue(profileId, out adapter);
		}

		public static void Register(string profileId, DefenseAmmoAdapter adapter)
		{
			if (!string.IsNullOrEmpty(profileId) && adapter != null && adapter.Read != null && adapter.Refill != null)
			{
				Adapters[profileId] = adapter;
			}
		}

		public static void ResetToBuiltIns()
		{
			Adapters.Clear();
			Register("gepard", new DefenseAmmoAdapter
			{
				Read = ReadGepard,
				Refill = RefillGepard,
				ApplySupply = SupplyGepard,
				IsEngaged = GepardEngaged,
				StandDown = StandDownGepard
			});
			Register("zu23", new DefenseAmmoAdapter
			{
				Read = ReadGepard,
				Refill = RefillGepard,
				ApplySupply = SupplyGepard,
				IsEngaged = GepardEngaged,
				StandDown = StandDownGepard
			});
			Register("shika", new DefenseAmmoAdapter
			{
				Read = ReadGepard,
				Refill = RefillGepard,
				ApplySupply = SupplyGepard,
				IsEngaged = GepardEngaged,
				StandDown = StandDownGepard
			});
			Register("pgz09", new DefenseAmmoAdapter
			{
				Read = ReadGepard,
				Refill = RefillGepard,
				ApplySupply = SupplyGepard,
				IsEngaged = GepardEngaged,
				StandDown = StandDownGepard
			});
			Register("skyranger30", new DefenseAmmoAdapter
			{
				Read = ReadGepard,
				Refill = RefillGepard,
				ApplySupply = SupplyGepard,
				IsEngaged = GepardEngaged,
				StandDown = StandDownGepard
			});
			Register("patriot", new DefenseAmmoAdapter
			{
				Read = ReadPatriot,
				Refill = RefillPatriot,
				ApplySupply = SupplyPatriot,
				IsEngaged = PatriotEngaged,
				StandDown = StandDownPatriot
			});
			Register("pantsir", new DefenseAmmoAdapter
			{
				Read = ReadPantsir,
				Refill = RefillPantsir,
				ApplySupply = SupplyPantsir,
				IsEngaged = PantsirEngaged,
				StandDown = StandDownPantsir
			});
			Register("thaad", new DefenseAmmoAdapter
			{
				Read = ReadThaad,
				Refill = RefillThaad,
				ApplySupply = SupplyThaad,
				IsEngaged = ThaadEngaged,
				StandDown = StandDownThaad
			});
			Register("cram", new DefenseAmmoAdapter
			{
				Read = ReadCram,
				Refill = RefillCram,
				ApplySupply = SupplyCram,
				IsEngaged = CramEngaged,
				StandDown = StandDownCram
			});
			Register("msam", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("type93", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("iron_dome", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("avenger", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("nasams3", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("iris_t_slm", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("barak8", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("samp_t_ng", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("skysonic", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
			Register("k30_biho", new DefenseAmmoAdapter
			{
				Read = ReadPantsir,
				Refill = RefillPantsir,
				ApplySupply = SupplyPantsir,
				IsEngaged = PantsirEngaged,
				StandDown = StandDownPantsir
			});
			Register("tunguska", new DefenseAmmoAdapter
			{
				Read = ReadPantsir,
				Refill = RefillPantsir,
				ApplySupply = SupplyPantsir,
				IsEngaged = PantsirEngaged,
				StandDown = StandDownPantsir
			});
			Register("skyknight", new DefenseAmmoAdapter
			{
				Read = ReadMsam,
				Refill = RefillMsam,
				ApplySupply = SupplyMsam,
				IsEngaged = MsamEngaged,
				StandDown = StandDownMsam
			});
		}

		private static bool ReadGepard(EntityManager em, Entity e, out DefenseAmmoSnapshot s)
		{
			s = default;
			if (!em.Exists(e) || !em.HasComponent<WarGepardInstallation>(e))
			{
				return false;
			}
			WarGepardInstallation componentData = em.GetComponentData<WarGepardInstallation>(e);
			s.Primary = componentData.Ammo;
			s.PrimaryCapacity = componentData.MagazineCapacity;
			return true;
		}

		private static bool RefillGepard(EntityManager em, Entity e)
		{
			if (!em.Exists(e) || !em.HasComponent<WarGepardInstallation>(e))
			{
				return false;
			}
			WarGepardInstallation componentData = em.GetComponentData<WarGepardInstallation>(e);
			componentData.Ammo = componentData.MagazineCapacity;
			componentData.State = DefenseCombatState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool SupplyGepard(EntityManager em, Entity e, int primary, int secondary, out int appliedPrimary, out int appliedSecondary)
		{
			appliedPrimary = 0;
			appliedSecondary = 0;
			if (!em.Exists(e) || !em.HasComponent<WarGepardInstallation>(e))
			{
				return false;
			}
			WarGepardInstallation componentData = em.GetComponentData<WarGepardInstallation>(e);
			appliedPrimary = Math.Min(Math.Max(0, primary), Math.Max(0, componentData.MagazineCapacity - componentData.Ammo));
			componentData.Ammo += appliedPrimary;
			componentData.State = DefenseCombatState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool GepardEngaged(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarGepardInstallation>(e))
			{
				return em.GetComponentData<WarGepardInstallation>(e).Target != Entity.Null;
			}
			return false;
		}

		private static void StandDownGepard(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarGepardInstallation>(e))
			{
				WarGepardInstallation componentData = em.GetComponentData<WarGepardInstallation>(e);
				componentData.State = DefenseCombatState.Disabled;
				componentData.Target = Entity.Null;
				componentData.TargetRuntimeId = 0;
				em.SetComponentData(e, componentData);
			}
		}

		private static bool ReadPatriot(EntityManager em, Entity e, out DefenseAmmoSnapshot s)
		{
			s = default;
			if (!em.Exists(e) || !em.HasComponent<WarPatriotInstallation>(e))
			{
				return false;
			}
			WarPatriotInstallation componentData = em.GetComponentData<WarPatriotInstallation>(e);
			s.Primary = componentData.Ammo;
			s.PrimaryCapacity = componentData.MagazineCapacity;
			return true;
		}

		private static bool RefillPatriot(EntityManager em, Entity e)
		{
			if (!em.Exists(e) || !em.HasComponent<WarPatriotInstallation>(e))
			{
				return false;
			}
			WarPatriotInstallation componentData = em.GetComponentData<WarPatriotInstallation>(e);
			componentData.Ammo = componentData.MagazineCapacity;
			componentData.State = PatriotState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool SupplyPatriot(EntityManager em, Entity e, int primary, int secondary, out int appliedPrimary, out int appliedSecondary)
		{
			appliedPrimary = 0;
			appliedSecondary = 0;
			if (!em.Exists(e) || !em.HasComponent<WarPatriotInstallation>(e))
			{
				return false;
			}
			WarPatriotInstallation componentData = em.GetComponentData<WarPatriotInstallation>(e);
			appliedPrimary = Math.Min(Math.Max(0, primary), Math.Max(0, componentData.MagazineCapacity - componentData.Ammo));
			componentData.Ammo += appliedPrimary;
			componentData.State = PatriotState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool PatriotEngaged(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarPatriotInstallation>(e))
			{
				return em.GetComponentData<WarPatriotInstallation>(e).Target != Entity.Null;
			}
			return false;
		}

		private static void StandDownPatriot(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarPatriotInstallation>(e))
			{
				WarPatriotInstallation componentData = em.GetComponentData<WarPatriotInstallation>(e);
				componentData.State = PatriotState.Reloading;
				componentData.Target = Entity.Null;
				componentData.TargetRuntimeId = 0;
				em.SetComponentData(e, componentData);
			}
		}

		private static bool ReadPantsir(EntityManager em, Entity e, out DefenseAmmoSnapshot s)
		{
			s = default;
			if (!em.Exists(e) || !em.HasComponent<WarPantsirInstallation>(e))
			{
				return false;
			}
			WarPantsirInstallation componentData = em.GetComponentData<WarPantsirInstallation>(e);
			s.Primary = componentData.MissileAmmo;
			s.PrimaryCapacity = componentData.MissileCapacity;
			s.Secondary = componentData.GunAmmo;
			s.SecondaryCapacity = componentData.GunCapacity;
			return true;
		}

		private static bool RefillPantsir(EntityManager em, Entity e)
		{
			if (!em.Exists(e) || !em.HasComponent<WarPantsirInstallation>(e))
			{
				return false;
			}
			WarPantsirInstallation componentData = em.GetComponentData<WarPantsirInstallation>(e);
			componentData.MissileAmmo = componentData.MissileCapacity;
			componentData.GunAmmo = componentData.GunCapacity;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool SupplyPantsir(EntityManager em, Entity e, int primary, int secondary, out int appliedPrimary, out int appliedSecondary)
		{
			appliedPrimary = 0;
			appliedSecondary = 0;
			if (!em.Exists(e) || !em.HasComponent<WarPantsirInstallation>(e))
			{
				return false;
			}
			WarPantsirInstallation componentData = em.GetComponentData<WarPantsirInstallation>(e);
			appliedPrimary = Math.Min(Math.Max(0, primary), Math.Max(0, componentData.MissileCapacity - componentData.MissileAmmo));
			appliedSecondary = Math.Min(Math.Max(0, secondary), Math.Max(0, componentData.GunCapacity - componentData.GunAmmo));
			componentData.MissileAmmo += appliedPrimary;
			componentData.GunAmmo += appliedSecondary;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool PantsirEngaged(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarPantsirInstallation>(e))
			{
				return em.GetComponentData<WarPantsirInstallation>(e).Target != Entity.Null;
			}
			return false;
		}

		private static void StandDownPantsir(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarPantsirInstallation>(e))
			{
				WarPantsirInstallation componentData = em.GetComponentData<WarPantsirInstallation>(e);
				componentData.State = AdvancedDefenseState.Disabled;
				componentData.Target = Entity.Null;
				componentData.TargetRuntimeId = 0;
				em.SetComponentData(e, componentData);
			}
		}

		private static bool ReadThaad(EntityManager em, Entity e, out DefenseAmmoSnapshot s)
		{
			s = default;
			if (!em.Exists(e) || !em.HasComponent<WarThaadInstallation>(e))
			{
				return false;
			}
			WarThaadInstallation componentData = em.GetComponentData<WarThaadInstallation>(e);
			s.Primary = componentData.MissileAmmo;
			s.PrimaryCapacity = componentData.MissileCapacity;
			return true;
		}

		private static bool RefillThaad(EntityManager em, Entity e)
		{
			if (!em.Exists(e) || !em.HasComponent<WarThaadInstallation>(e))
			{
				return false;
			}
			WarThaadInstallation componentData = em.GetComponentData<WarThaadInstallation>(e);
			componentData.MissileAmmo = componentData.MissileCapacity;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool SupplyThaad(EntityManager em, Entity e, int primary, int secondary, out int appliedPrimary, out int appliedSecondary)
		{
			appliedPrimary = 0;
			appliedSecondary = 0;
			if (!em.Exists(e) || !em.HasComponent<WarThaadInstallation>(e))
			{
				return false;
			}
			WarThaadInstallation componentData = em.GetComponentData<WarThaadInstallation>(e);
			appliedPrimary = Math.Min(Math.Max(0, primary), Math.Max(0, componentData.MissileCapacity - componentData.MissileAmmo));
			componentData.MissileAmmo += appliedPrimary;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool ThaadEngaged(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarThaadInstallation>(e))
			{
				return em.GetComponentData<WarThaadInstallation>(e).Target != Entity.Null;
			}
			return false;
		}

		private static void StandDownThaad(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarThaadInstallation>(e))
			{
				WarThaadInstallation componentData = em.GetComponentData<WarThaadInstallation>(e);
				componentData.State = AdvancedDefenseState.Disabled;
				componentData.Target = Entity.Null;
				componentData.TargetRuntimeId = 0;
				em.SetComponentData(e, componentData);
			}
		}

		private static bool ReadCram(EntityManager em, Entity e, out DefenseAmmoSnapshot s)
		{
			s = default;
			if (!em.Exists(e) || !em.HasComponent<WarCramInstallation>(e))
			{
				return false;
			}
			WarCramInstallation componentData = em.GetComponentData<WarCramInstallation>(e);
			s.Primary = componentData.GunAmmo;
			s.PrimaryCapacity = componentData.GunCapacity;
			return true;
		}

		private static bool RefillCram(EntityManager em, Entity e)
		{
			if (!em.Exists(e) || !em.HasComponent<WarCramInstallation>(e))
			{
				return false;
			}
			WarCramInstallation componentData = em.GetComponentData<WarCramInstallation>(e);
			componentData.GunAmmo = componentData.GunCapacity;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool SupplyCram(EntityManager em, Entity e, int primary, int secondary, out int appliedPrimary, out int appliedSecondary)
		{
			appliedPrimary = 0;
			appliedSecondary = 0;
			if (!em.Exists(e) || !em.HasComponent<WarCramInstallation>(e))
			{
				return false;
			}
			WarCramInstallation componentData = em.GetComponentData<WarCramInstallation>(e);
			appliedPrimary = Math.Min(Math.Max(0, primary), Math.Max(0, componentData.GunCapacity - componentData.GunAmmo));
			componentData.GunAmmo += appliedPrimary;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool CramEngaged(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarCramInstallation>(e))
			{
				return em.GetComponentData<WarCramInstallation>(e).Target != Entity.Null;
			}
			return false;
		}

		private static void StandDownCram(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarCramInstallation>(e))
			{
				WarCramInstallation componentData = em.GetComponentData<WarCramInstallation>(e);
				componentData.State = AdvancedDefenseState.Disabled;
				componentData.Target = Entity.Null;
				componentData.TargetRuntimeId = 0;
				em.SetComponentData(e, componentData);
			}
		}

		private static bool ReadMsam(EntityManager em, Entity e, out DefenseAmmoSnapshot s)
		{
			s = default;
			if (!em.Exists(e) || !em.HasComponent<WarMsamInstallation>(e))
			{
				return false;
			}
			WarMsamInstallation componentData = em.GetComponentData<WarMsamInstallation>(e);
			s.Primary = componentData.MissileAmmo;
			s.PrimaryCapacity = componentData.MissileCapacity;
			return true;
		}

		private static bool RefillMsam(EntityManager em, Entity e)
		{
			if (!em.Exists(e) || !em.HasComponent<WarMsamInstallation>(e))
			{
				return false;
			}
			WarMsamInstallation componentData = em.GetComponentData<WarMsamInstallation>(e);
			componentData.MissileAmmo = componentData.MissileCapacity;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool SupplyMsam(EntityManager em, Entity e, int primary, int secondary, out int appliedPrimary, out int appliedSecondary)
		{
			appliedPrimary = 0;
			appliedSecondary = 0;
			if (!em.Exists(e) || !em.HasComponent<WarMsamInstallation>(e))
			{
				return false;
			}
			WarMsamInstallation componentData = em.GetComponentData<WarMsamInstallation>(e);
			appliedPrimary = Math.Min(Math.Max(0, primary), Math.Max(0, componentData.MissileCapacity - componentData.MissileAmmo));
			componentData.MissileAmmo += appliedPrimary;
			componentData.State = AdvancedDefenseState.Idle;
			componentData.Target = Entity.Null;
			componentData.TargetRuntimeId = 0;
			em.SetComponentData(e, componentData);
			return true;
		}

		private static bool MsamEngaged(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarMsamInstallation>(e))
			{
				return em.GetComponentData<WarMsamInstallation>(e).Target != Entity.Null;
			}
			return false;
		}

		private static void StandDownMsam(EntityManager em, Entity e)
		{
			if (em.Exists(e) && em.HasComponent<WarMsamInstallation>(e))
			{
				WarMsamInstallation componentData = em.GetComponentData<WarMsamInstallation>(e);
				componentData.State = AdvancedDefenseState.Disabled;
				componentData.Target = Entity.Null;
				componentData.TargetRuntimeId = 0;
				em.SetComponentData(e, componentData);
			}
		}
	}
}
