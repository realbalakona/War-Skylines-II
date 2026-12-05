using System;
using Unity.Mathematics;

namespace WarSkylinesII.Core
{
	public static class WarRuntimeSettings
	{
		public static int CombatEffectsQuality = 1;

		public static int SmokeQuality = 1;

		public static int CountermeasureQuality = 1;

		public static int Difficulty = 1;

		public static float ThreatScale = 1f;

		public static int AttackDirectionMask = 15;

		public static bool CityDamageEnabled = true;

		public static float ResupplyCostMultiplier = 1f;

		public static float AudioMaster = 1f;

		public static float AudioCombat = 1f;

		public static float AudioInterface = 1f;

		public static float AudioEngines = 1f;

		public static float CommandResupplyFactor = 1f;

		public static float DiplomaticResupplyFactor = 1f;

		public static float DiplomaticReloadRate = 1f;

		public static float DiplomaticSensorFactor = 1f;

		public static int CommandResearchMask;

		public static int PantsirUpgrade;

		public static int UiScalePercent = 100;

		public static int SirenSelection = 0;

		public static float SirenVolume = 0.7f;

		public static float EscalationMultiplier = 1f;

		private static int s_smokeCounter;

		public static int CommandManpowerBonus => (((CommandResearchMask & 4) != 0) ? 30 : 0) + (((CommandResearchMask & 8) != 0) ? 50 : 0) + (((CommandResearchMask & 0x20) != 0) ? 40 : 0) + (((CommandResearchMask & 0x8000) != 0) ? 40 : 0);

		public static float CommandReloadRate => (((CommandResearchMask & 0x10) != 0) ? 1.2f : 1f) * (((CommandResearchMask & 0x400) != 0) ? 1.05f : 1f) * (((CommandResearchMask & 0x1000) != 0) ? 1.05f : 1f) * (((CommandResearchMask & 0x10000) != 0) ? 1.1f : 1f) * (((CommandResearchMask & 0x100) != 0) ? 1.05f : 1f) * DiplomaticReloadRate;

		public static float CommandSensorFactor => (((CommandResearchMask & 0x40) != 0) ? 1.2f : 1f) * (((CommandResearchMask & 0x20000) != 0) ? 1.05f : 1f) * (((CommandResearchMask & 0x200000) != 0) ? 1.05f : 1f) * (((CommandResearchMask & 0x800000) != 0) ? 1.1f : 1f) * (((CommandResearchMask & 0x800) != 0) ? 1.05f : 1f) * (((CommandResearchMask & 0x2000) != 0) ? 1.05f : 1f) * DiplomaticSensorFactor;

		public static float LowAmmoWarningRatio { get; set; } = 0.25f;

		public static bool UltraCombatEffects => CombatEffectsQuality >= 3;

		public static float CombatEffectSizeMultiplier
		{
			get
			{
				if (CombatEffectsQuality < 3)
				{
					return 1f;
				}
				return 1.42f;
			}
		}

		public static float CombatEffectLightMultiplier
		{
			get
			{
				if (CombatEffectsQuality < 3)
				{
					return 1f;
				}
				return 1.6f;
			}
		}

		public static float DifficultyCadenceMultiplier
		{
			get
			{
				if (Difficulty > 0)
				{
					if (Difficulty < 2)
					{
						return 1f;
					}
					return 0.75f;
				}
				return 1.3f;
			}
		}

		public static float DifficultyEscalationMultiplier
		{
			get
			{
				if (Difficulty > 0)
				{
					if (Difficulty < 2)
					{
						return 1f;
					}
					return 1.25f;
				}
				return 0.75f;
			}
		}

		public static float DifficultyAcquisitionCostMultiplier
		{
			get
			{
				if (Difficulty > 0)
				{
					if (Difficulty < 2)
					{
						return 0.75f;
					}
					return 1f;
				}
				return 0.5f;
			}
		}

		public static void ApplyCommandResearch(int mask)
		{
			CommandResearchMask = mask & 0xFFFFFF;
			CommandResupplyFactor = (((mask & 2) != 0) ? 0.95f : 1f) * (((mask & 0x80000) != 0) ? 0.95f : 1f) * (((mask & 0x80) != 0) ? 0.97f : 1f) * (((mask & 0x400000) != 0) ? 0.97f : 1f);
		}

		public static long ApplyResupplyCost(long baseCost)
		{
			if (baseCost <= 0)
			{
				return 0L;
			}
			double num = (double)baseCost * (double)math.clamp(ResupplyCostMultiplier, 0.25f, 2f) * (double)CommandResupplyFactor * (double)DiplomaticResupplyFactor;
			if (num >= 9.223372036854776E+18)
			{
				return long.MaxValue;
			}
			return Math.Max(0L, (long)Math.Round(num));
		}

		public static int ScaleEffectCount(int baseCount)
		{
			if (baseCount <= 0)
			{
				return 0;
			}
			float num;
			if (CombatEffectsQuality <= 0)
			{
				num = 0.5f;
			}
			else if (CombatEffectsQuality == 1)
			{
				num = 0.75f;
			}
			else
			{
				num = ((CombatEffectsQuality == 2) ? 1f : 1.65f);
			}
			return math.max(1, (int)math.round((float)baseCount * num));
		}

		public static bool ShouldSpawnSmoke()
		{
			s_smokeCounter++;
			if (SmokeQuality >= 2)
			{
				return true;
			}
			if (SmokeQuality <= 0)
			{
				return s_smokeCounter % 3 == 0;
			}
			return s_smokeCounter % 3 != 0;
		}

		public static int ScaleCountermeasureCount(int baseCount)
		{
			if (baseCount <= 0)
			{
				return 0;
			}
			float num;
			if (CountermeasureQuality <= 0)
			{
				num = 0.4f;
			}
			else if (CountermeasureQuality == 1)
			{
				num = 0.7f;
			}
			else
			{
				num = ((CountermeasureQuality == 2) ? 1f : 1.35f);
			}
			return math.max(1, (int)math.round((float)baseCount * num));
		}

		public static int ScaleThreatCount(int baseCount)
		{
			if (baseCount <= 0)
			{
				return 0;
			}
			return math.max(1, (int)math.round((float)baseCount * math.clamp(ThreatScale, 0.25f, 3f)));
		}
	}
}
