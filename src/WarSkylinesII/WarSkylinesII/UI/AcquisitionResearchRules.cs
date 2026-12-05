using System;
using GroundInvasion;

namespace WarSkylinesII.UI
{
	internal static class AcquisitionResearchRules
	{
		internal static long Minutes(int hours, int percent)
		{
			return (long)hours * 60L * Math.Max(0, Math.Min(200, percent)) / 100;
		}

		internal static long RetimedDue(long due, long now, int oldPercent, int nextPercent)
		{
			return now + ((oldPercent > 0) ? (Math.Max(0L, due - now) * Math.Max(0, Math.Min(200, nextPercent)) / oldPercent) : 0);
		}

		internal static int Hours(string id)
		{
			int num = GroundPlayerArmorCatalog.Hours(id);
			if (num != 0)
			{
				return num;
			}
			GroundResearchEntry ground = GroundResearch.Find(id);
			if (ground != null)
			{
				return ground.Hours;
			}
			switch (id)
			{
			default:
				return 6;
			case "pantsir_s3":
				return 12;
			case "pantsir_s2":
				return 8;
			case "radar":
			case "zu23":
			case "stationary_tow":
				return 2;
			}
		}

		internal static bool Advance(ref WarSavePreferences p, long now)
		{
			if (now <= 0)
			{
				return false;
			}
			bool result = false;
			// Fix57: a ground project holds the defense slot, so it shares DefenseResearchDue.
			int ground = p.GroundResearchBit;
			if (ground != 0 && p.DefenseResearchBit == 0 && now >= p.DefenseResearchDue)
			{
				p.GroundResearchMask |= ground;
				p.GroundResearchBit = 0;
				p.DefenseResearchDue = 0L;
				result = true;
			}
			if (p.DefenseResearchBit != 0 && now >= p.DefenseResearchDue)
			{
				p.AcquisitionMask |= p.DefenseResearchBit;
				p.DefenseResearchBit = 0;
				p.DefenseResearchDue = 0L;
				result = true;
			}
			int command = p.CommandResearchPending;
			if (command != 0 && now >= p.CommandResearchDue)
			{
				p.CommandResearchMask |= command;
				p.GeopoliticsRevision++;
				p.PendingCommandBit &= ~GroundResearch.CommandBits;
				p.CommandResearchDue = 0L;
				result = true;
			}
			return result;
		}
	}
}
