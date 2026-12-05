using System;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Defense
{
	public sealed class DefenseProfile
	{
		public string Id;

		public string DisplayName;

		public string ClassName;

		public string Tag;

		public string Description;

		public string CardImage;

		public string Icon;

		public DefenseProfileType Type;

		public int Tier;

		public string SourceModId;

		public DefenseModelReference Model;

		public string[] WeaponIds;

		public ThreatClass[] BestAgainst;

		public ThreatClass[] WaitForThreats;

		public ThreatClass[] ReserveAmmoFor;

		public float ReserveAmmoPercent;

		public DefenseSpecialBehavior SpecialBehavior;

		public int CrewRequired;

		public long PurchaseCost;

		public long AcquisitionCostHard;

		public string[] AcquisitionPrerequisites;

		public long ResupplyCost;

		public float ResupplySeconds;

		public float AutoResupplyThreshold;

		public float RadarRange;

		public float TrackRange;

		public float ClassificationRange;

		public bool HasWeapon(string weaponId)
		{
			if (string.IsNullOrEmpty(weaponId) || WeaponIds == null)
			{
				return false;
			}
			for (int i = 0; i < WeaponIds.Length; i++)
			{
				if (string.Equals(WeaponIds[i], weaponId, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			return false;
		}
	}
}
