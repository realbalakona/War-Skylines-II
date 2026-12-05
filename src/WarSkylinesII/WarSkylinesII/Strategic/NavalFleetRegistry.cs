using System;

namespace WarSkylinesII.Strategic
{
	internal static class NavalFleetRegistry
	{
		internal static readonly long EpochMinute = new DateTime(2026, 1, 1).Ticks / 600000000;

		internal static readonly NavalFleet[] All = new NavalFleet[25]
		{
			new NavalFleet("us-hormuz", "USA", "Hormuz Maritime Patrol", "Gulf of Oman", "Surface escort", 26.3f, 56.8f, 24.5f, 59.2f, carrier: false, cruise: true),
			new NavalFleet("us-gulf", "USA", "Gulf Expeditionary Group", "Arabian Sea", "Carrier strike group", 24.3f, 59.5f, 21.5f, 62.2f, carrier: true, cruise: true),
			new NavalFleet("us-pacific", "USA", "Pacific Carrier Group", "Western Pacific", "Carrier strike group", 20.5f, 128f, 24f, 134f, carrier: true, cruise: true),
			new NavalFleet("us-med", "USA", "Mediterranean Surface Group", "Eastern Mediterranean", "Surface strike group", 34.1f, 24.5f, 33.8f, 29f, carrier: false, cruise: true),
			new NavalFleet("uk-atlantic", "GBR", "Atlantic Task Group", "North Atlantic", "Carrier escort group", 47f, -13f, 50f, -19f, carrier: true, cruise: true),
			new NavalFleet("fr-med", "FRA", "Mediterranean Carrier Group", "Western Mediterranean", "Carrier strike group", 36f, 8f, 38f, 5f, carrier: true, cruise: true),
			new NavalFleet("cn-south", "CHN", "South Sea Task Group", "South China Sea", "Carrier strike group", 16f, 114.5f, 12f, 114f, carrier: true, cruise: true),
			new NavalFleet("cn-pacific", "CHN", "Eastern Sea Escort Group", "Western Pacific", "Surface strike group", 25f, 126f, 22f, 128f, carrier: false, cruise: true),
			new NavalFleet("ru-north", "RUS", "Northern Surface Group", "Barents Sea", "Surface strike group", 71f, 32f, 73f, 38f, carrier: false, cruise: true, 16f),
			new NavalFleet("ru-pacific", "RUS", "Pacific Surface Group", "Northwest Pacific", "Surface strike group", 41f, 147f, 44f, 153f, carrier: false, cruise: true, 16f),
			new NavalFleet("in-arabian", "IND", "Arabian Sea Task Group", "Arabian Sea", "Carrier strike group", 14f, 67f, 18f, 65f, carrier: true, cruise: true),
			new NavalFleet("in-bengal", "IND", "Bay of Bengal Escort Group", "Bay of Bengal", "Surface escort", 12f, 87f, 16f, 89f, carrier: false, cruise: true),
			new NavalFleet("ir-gulf", "IRN", "Gulf Patrol Flotilla", "Persian Gulf", "Coastal patrol", 26.2f, 54.5f, 27f, 52f, carrier: false, cruise: false, 14f),
			new NavalFleet("jp-pacific", "JPN", "Western Pacific Escort Group", "Western Pacific", "Air-defense escort", 29f, 137f, 32f, 142f, carrier: false, cruise: false),
			new NavalFleet("kr-south", "KOR", "Southern Sea Escort Group", "East China Sea", "Surface escort", 31f, 127f, 29f, 125f, carrier: false, cruise: true),
			new NavalFleet("au-coral", "AUS", "Coral Sea Task Group", "Coral Sea", "Surface escort", -17f, 153f, -20f, 158f, carrier: false, cruise: true),
			new NavalFleet("tr-med", "TUR", "Eastern Mediterranean Group", "Eastern Mediterranean", "Surface escort", 34f, 31f, 35f, 28f, carrier: false, cruise: false),
			new NavalFleet("it-central", "ITA", "Central Mediterranean Group", "Central Mediterranean", "Carrier escort group", 34f, 16f, 35f, 20f, carrier: true, cruise: false),
			new NavalFleet("es-atlantic", "ESP", "Atlantic Escort Group", "Eastern Atlantic", "Surface escort", 35f, -11f, 39f, -14f, carrier: false, cruise: false),
			new NavalFleet("eg-redsea", "EGY", "Red Sea Escort Group", "Red Sea", "Shipping protection", 25f, 35.5f, 22f, 38f, carrier: false, cruise: false, 16f),
			new NavalFleet("br-south", "BRA", "South Atlantic Patrol", "South Atlantic", "Shipping protection", -22f, -34f, -27f, -37f, carrier: false, cruise: false, 16f),
			new NavalFleet("za-cape", "ZAF", "Cape Passage Patrol", "Cape sea route", "Shipping protection", -36f, 18f, -36f, 25f, carrier: false, cruise: false, 15f),
			new NavalFleet("ca-north", "CAN", "Northern Atlantic Escort", "North Atlantic", "Surface escort", 47f, -45f, 51f, -40f, carrier: false, cruise: false, 16f),
			new NavalFleet("id-java", "IDN", "Java Sea Patrol", "Java Sea", "Coastal patrol", -5f, 109f, -5f, 113f, carrier: false, cruise: false, 15f),
			new NavalFleet("sg-strait", "SGP", "Strait Escort Detachment", "Singapore approaches", "Shipping protection", 1f, 104.5f, 2f, 105.5f, carrier: false, cruise: false, 14f)
		};

		internal static NavalFleetPosition PositionAt(NavalFleet fleet, long minute)
		{
			if (fleet == null)
			{
				return default;
			}
			double num = LegMinutes(fleet);
			double num2 = Math.Max(0.0, minute - EpochMinute) % (num * 2.0) / num;
			bool flag = num2 > 1.0;
			double num3 = (flag ? (2.0 - num2) : num2);
			float latitude = (float)((double)fleet.Latitude + (double)(fleet.PatrolLatitude - fleet.Latitude) * num3);
			float longitude = (float)NormalizeLongitude((double)fleet.Longitude + NormalizeLongitude(fleet.PatrolLongitude - fleet.Longitude) * num3);
			double num4 = Heading(fleet.Latitude, fleet.Longitude, fleet.PatrolLatitude, fleet.PatrolLongitude);
			if (flag)
			{
				num4 = (num4 + 180.0) % 360.0;
			}
			return new NavalFleetPosition
			{
				Latitude = latitude,
				Longitude = longitude,
				Heading = (float)num4,
				Returning = flag
			};
		}

		internal static double LegMinutes(NavalFleet fleet)
		{
			if (fleet == null)
			{
				return 1.0;
			}
			double num = StrategicNationLaunchRegistry.DistanceKm(fleet.Latitude, fleet.Longitude, fleet.PatrolLatitude, fleet.PatrolLongitude);
			return Math.Max(1.0, num / Math.Max(1.0, fleet.PatrolSpeedKmh) * 60.0);
		}

		internal static double NormalizeLongitude(double value)
		{
			return ((value + 180.0) % 360.0 + 360.0) % 360.0 - 180.0;
		}

		private static double Heading(double aLat, double aLon, double bLat, double bLon)
		{
			double num = Math.PI / 180.0;
			double num2 = aLat * num;
			double num3 = bLat * num;
			double num4 = NormalizeLongitude(bLon - aLon) * num;
			return (Math.Atan2(Math.Sin(num4) * Math.Cos(num3), Math.Cos(num2) * Math.Sin(num3) - Math.Sin(num2) * Math.Cos(num3) * Math.Cos(num4)) / num + 360.0) % 360.0;
		}

		internal static NavalFleet ResolveCruise(int nation, float lat, float lon, long minute)
		{
			return ResolveLaunch(nation, lat, lon, minute, aircraft: false);
		}

		internal static NavalFleet ResolveAircraft(int nation, float lat, float lon, long minute)
		{
			return ResolveLaunch(nation, lat, lon, minute, aircraft: true);
		}

		internal static NavalFleet Resolve(int nation, float lat, float lon)
		{
			return ResolveCruise(nation, lat, lon, EpochMinute);
		}

		private static NavalFleet ResolveLaunch(int nation, float lat, float lon, long minute, bool aircraft)
		{
			string text = NationRegistry.UnpackCode(nation);
			NavalFleet result = null;
			double num = double.MaxValue;
			NavalFleet[] all = All;
			foreach (NavalFleet navalFleet in all)
			{
				if (!(navalFleet.Nation != text) && !(aircraft ? (!navalFleet.Carrier) : (!navalFleet.CruiseCapable)))
				{
					NavalFleetPosition navalFleetPosition = PositionAt(navalFleet, minute);
					double num2 = StrategicNationLaunchRegistry.DistanceKm(lat, lon, navalFleetPosition.Latitude, navalFleetPosition.Longitude);
					if (!(num2 > (double)(aircraft ? navalFleet.AirRangeKm : navalFleet.CruiseRangeKm)) && !(num2 >= num))
					{
						result = navalFleet;
						num = num2;
					}
				}
			}
			return result;
		}
	}
}
