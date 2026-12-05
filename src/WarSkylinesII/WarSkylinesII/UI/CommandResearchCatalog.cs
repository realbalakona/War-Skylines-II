namespace WarSkylinesII.UI
{
	internal static class CommandResearchCatalog
	{
		internal const int ValidMask = 16777215;

		internal static bool TryGet(string id, out int bit, out int prerequisite, out long cost, out int hours)
		{
			bit = (prerequisite = 0);
			cost = 0L;
			hours = 0;
			switch (id)
			{
			case "central_staff":
				bit = 128;
				prerequisite = 0;
				cost = 20000L;
				hours = 2;
				return true;
			case "personnel_registry":
				bit = 4;
				prerequisite = 128;
				cost = 30000L;
				hours = 4;
				return true;
			case "reserve_corps":
				bit = 8;
				prerequisite = 4;
				cost = 55000L;
				hours = 6;
				return true;
			case "officer_school":
				bit = 256;
				prerequisite = 4;
				cost = 35000L;
				hours = 4;
				return true;
			case "procurement_office":
				bit = 1;
				prerequisite = 264;
				cost = 25000L;
				hours = 4;
				return true;
			case "standard_parts":
				bit = 2;
				prerequisite = 1;
				cost = 37500L;
				hours = 6;
				return true;
			case "strategic_stockpiles":
				bit = 32;
				prerequisite = 1;
				cost = 62500L;
				hours = 8;
				return true;
			case "regional_command":
				bit = 512;
				prerequisite = 34;
				cost = 70000L;
				hours = 8;
				return true;
			case "observer_network":
				bit = 131072;
				prerequisite = 0;
				cost = 22500L;
				hours = 2;
				return true;
			case "signal_analysis":
				bit = 262144;
				prerequisite = 131072;
				cost = 40000L;
				hours = 4;
				return true;
			case "radar_fusion":
				bit = 64;
				prerequisite = 262144;
				cost = 50000L;
				hours = 6;
				return true;
			case "threat_library":
				bit = 524288;
				prerequisite = 262144;
				cost = 45000L;
				hours = 6;
				return true;
			case "joint_air_picture":
				bit = 1048576;
				prerequisite = 524352;
				cost = 75000L;
				hours = 8;
				return true;
			case "counter_deception":
				bit = 2097152;
				prerequisite = 1048576;
				cost = 55000L;
				hours = 8;
				return true;
			case "allied_liaison":
				bit = 4194304;
				prerequisite = 1048576;
				cost = 55000L;
				hours = 6;
				return true;
			case "integrated_intelligence":
				bit = 8388608;
				prerequisite = 6291456;
				cost = 90000L;
				hours = 12;
				return true;
			case "defense_principles":
				bit = 1024;
				prerequisite = 0;
				cost = 22500L;
				hours = 2;
				return true;
			case "layered_defense":
				bit = 2048;
				prerequisite = 1024;
				cost = 40000L;
				hours = 4;
				return true;
			case "point_protection":
				bit = 4096;
				prerequisite = 2048;
				cost = 45000L;
				hours = 6;
				return true;
			case "area_denial":
				bit = 8192;
				prerequisite = 2048;
				cost = 45000L;
				hours = 6;
				return true;
			case "joint_logistics":
				bit = 16;
				prerequisite = 12288;
				cost = 45000L;
				hours = 6;
				return true;
			case "shoot_assess_shoot":
				bit = 16384;
				prerequisite = 16;
				cost = 60000L;
				hours = 8;
				return true;
			case "defense_in_depth":
				bit = 32768;
				prerequisite = 16;
				cost = 60000L;
				hours = 8;
				return true;
			case "integrated_air_defense":
				bit = 65536;
				prerequisite = 49152;
				cost = 90000L;
				hours = 12;
				return true;
			default:
				return false;
			}
		}

		internal static string RequiredResearch(string action, int mask)
		{
			switch (action)
			{
			case "share_radar":
				if ((mask & 0x100000) != 0)
				{
					return null;
				}
				return "Joint Air Picture";
			case "intelligence_sharing":
				if ((mask & 0x40000) != 0)
				{
					return null;
				}
				return "Secure Intelligence Channels";
			case "military_cooperation":
			case "base_access":
				if ((mask & 0x200) != 0)
				{
					return null;
				}
				return "Defense Liaison Office";
			case "joint_exercise":
				if ((mask & 0x4000) != 0)
				{
					return null;
				}
				return "Joint Exercise Doctrine";
			default:
				return null;
			}
		}
	}
}
