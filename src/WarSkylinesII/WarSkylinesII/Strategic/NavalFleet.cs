namespace WarSkylinesII.Strategic
{
	internal sealed class NavalFleet
	{
		internal readonly string Id;

		internal readonly string Nation;

		internal readonly string Name;

		internal readonly string Theater;

		internal readonly string Role;

		internal readonly float Latitude;

		internal readonly float Longitude;

		internal readonly float PatrolLatitude;

		internal readonly float PatrolLongitude;

		internal readonly float PatrolSpeedKmh;

		internal readonly float CruiseRangeKm;

		internal readonly float AirRangeKm;

		internal readonly bool Carrier;

		internal readonly bool CruiseCapable;

		internal NavalFleet(string id, string nation, string name, string theater, string role, float lat, float lon, float endLat, float endLon, bool carrier, bool cruise, float knots = 18f)
		{
			Id = id;
			Nation = nation;
			Name = name;
			Theater = theater;
			Role = role;
			Latitude = lat;
			Longitude = lon;
			PatrolLatitude = endLat;
			PatrolLongitude = endLon;
			Carrier = carrier;
			CruiseCapable = cruise;
			PatrolSpeedKmh = knots * 1.852f;
			CruiseRangeKm = (cruise ? 1800f : 0f);
			AirRangeKm = (carrier ? 1000f : 0f);
		}
	}
}
