using Unity.Entities;
using WarSkylinesII.Combat;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Defense
{
	internal static class DefenseTargetPolicy
	{
		internal static int Supported(string profileId)
		{
			if (!DefenseRegistry.TryGet(profileId, out var profile) || profile.WeaponIds == null)
			{
				return 0;
			}
			int num = 0;
			string[] weaponIds = profile.WeaponIds;
			for (int i = 0; i < weaponIds.Length; i++)
			{
				if (WeaponRegistry.TryGet(weaponIds[i], out var profile2) && profile2.ValidTargets != null)
				{
					ThreatClass[] validTargets = profile2.ValidTargets;
					foreach (ThreatClass threatClass in validTargets)
					{
						num |= 1 << (int)threatClass;
					}
				}
			}
			return num;
		}

		internal static bool Allows(EntityManager em, Entity owner, ThreatClass kind)
		{
			if (em.HasComponent<WarDefenseTargetFilter>(owner))
			{
				return (em.GetComponentData<WarDefenseTargetFilter>(owner).DisabledMask & (1 << (int)kind)) == 0;
			}
			return true;
		}
	}
}
