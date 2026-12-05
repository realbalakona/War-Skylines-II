using WarSkylinesII.Threats;

namespace WarSkylinesII.Combat
{
	public static class EngagementPolicy
	{
		public static bool CanEngage(string weaponId, WarThreat threat)
		{
			if (!WeaponRegistry.TryGet(weaponId, out var profile) || profile == null || profile.ValidTargets == null)
			{
				return false;
			}
			for (int i = 0; i < profile.ValidTargets.Length; i++)
			{
				if (profile.ValidTargets[i] == threat.Class)
				{
					return true;
				}
			}
			return false;
		}

		public static int GetPriority(string weaponId, WarThreat threat)
		{
			if (!WeaponRegistry.TryGet(weaponId, out var profile) || profile == null)
			{
				return int.MaxValue;
			}
			if (profile.TargetPriorities != null)
			{
				for (int i = 0; i < profile.TargetPriorities.Length; i++)
				{
					TargetPriorityRule targetPriorityRule = profile.TargetPriorities[i];
					if (targetPriorityRule != null && targetPriorityRule.Class == threat.Class)
					{
						return targetPriorityRule.Priority;
					}
				}
			}
			if (!CanEngage(weaponId, threat))
			{
				return int.MaxValue;
			}
			return 1000;
		}

		public static bool IsHigherPriority(string weaponId, WarThreat candidate, float candidateDistance, float candidateTrackQuality, WarThreat current, float currentDistance, float currentTrackQuality)
		{
			int priority = GetPriority(weaponId, candidate);
			int priority2 = GetPriority(weaponId, current);
			if (priority != priority2)
			{
				return priority < priority2;
			}
			float num = candidateDistance - candidateTrackQuality * 900f;
			float num2 = currentDistance - currentTrackQuality * 900f;
			return num < num2;
		}
	}
}
