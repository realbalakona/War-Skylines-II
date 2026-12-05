using System.Globalization;
using System.Text;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class NavalFleetUiProjection
	{
		internal static void AppendJson(StringBuilder sb, EntityManager em, Entity city, WarSavePreferences prefs, long minute)
		{
			sb.Append("\"navalFleets\":[");
			string text = CityStateDiplomacy.Home(in prefs);
			bool flag = true;
			NavalFleet[] all = NavalFleetRegistry.All;
			foreach (NavalFleet navalFleet in all)
			{
				if (!flag)
				{
					sb.Append(',');
				}
				flag = false;
				NavalFleetPosition navalFleetPosition = NavalFleetRegistry.PositionAt(navalFleet, minute);
				bool flag2 = StoryCoalitionService.IsEnemy(em, city, navalFleet.Nation) || ((prefs.StrategicEnemyRevealed != 0 || prefs.StrategicEnemySelectionMode == 1) && NationRegistry.PackCode(navalFleet.Nation) == prefs.StrategicEnemyNationCode);
				GeopoliticsRelationshipService.GetMetrics(em, city, text, navalFleet.Nation, out var affinity, out var cooperation, out var tension, out var _);
				bool flag3 = navalFleet.Nation == text || StoryCoalitionService.IsAlly(em, city, navalFleet.Nation) || (affinity >= 35 && cooperation >= 35 && tension < 60);
				string value;
				if (navalFleet.Nation == text)
				{
					value = "friendly";
				}
				else if (flag2)
				{
					value = "hostile";
				}
				else
				{
					value = (flag3 ? "friendly" : "neutral");
				}
				sb.Append('{');
				Text(sb, "id", "fleet-" + navalFleet.Id);
				sb.Append(',');
				Text(sb, "nation", navalFleet.Nation);
				sb.Append(',');
				Text(sb, "label", navalFleet.Nation + " / " + navalFleet.Name);
				sb.Append(',');
				Text(sb, "role", navalFleet.Role);
				sb.Append(',');
				Text(sb, "theater", navalFleet.Theater);
				sb.Append(',');
				Text(sb, "alignment", value);
				sb.Append(',');
				Text(sb, "status", "ON PATROL");
				sb.Append(',');
				sb.Append("\"carrier\":").Append(navalFleet.Carrier ? "true" : "false").Append(',')
					.Append("\"cruiseCapable\":")
					.Append(navalFleet.CruiseCapable ? "true" : "false")
					.Append(',')
					.Append("\"routeEpochMinute\":")
					.Append(NavalFleetRegistry.EpochMinute)
					.Append(',');
				sb.Append("\"routeLegMinutes\":").Append(NavalFleetRegistry.LegMinutes(navalFleet).ToString("R", CultureInfo.InvariantCulture)).Append(',');
				Number(sb, "routeStartLat", navalFleet.Latitude);
				sb.Append(',');
				Number(sb, "routeStartLon", navalFleet.Longitude);
				sb.Append(',');
				Number(sb, "routeEndLat", navalFleet.PatrolLatitude);
				sb.Append(',');
				Number(sb, "routeEndLon", navalFleet.PatrolLongitude);
				sb.Append(',');
				Number(sb, "patrolSpeedKmh", navalFleet.PatrolSpeedKmh);
				sb.Append(',');
				Number(sb, "cruiseRangeKm", navalFleet.CruiseRangeKm);
				sb.Append(',');
				Number(sb, "airRangeKm", navalFleet.AirRangeKm);
				sb.Append(',');
				Number(sb, "lat", navalFleetPosition.Latitude);
				sb.Append(',');
				Number(sb, "lon", navalFleetPosition.Longitude);
				sb.Append(',');
				Number(sb, "heading", navalFleetPosition.Heading);
				sb.Append('}');
			}
			sb.Append(']');
		}

		private static void Text(StringBuilder sb, string name, string value)
		{
			sb.Append('"').Append(name).Append("\":\"")
				.Append(UiJsonText.Escape(value))
				.Append('"');
		}

		private static void Number(StringBuilder sb, string name, float value)
		{
			sb.Append('"').Append(name).Append("\":")
				.Append(value.ToString("0.######", CultureInfo.InvariantCulture));
		}
	}
}
