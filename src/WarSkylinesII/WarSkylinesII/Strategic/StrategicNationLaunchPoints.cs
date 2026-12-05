namespace WarSkylinesII.Strategic
{
	internal struct StrategicNationLaunchPoints
	{
		public StrategicGeoPoint AirBase;

		public StrategicGeoPoint MissileBattery;

		public StrategicGeoPoint DroneLaunchSite;

		public StrategicNationLaunchPoints(StrategicGeoPoint airBase, StrategicGeoPoint missileBattery, StrategicGeoPoint droneLaunchSite)
		{
			AirBase = airBase;
			MissileBattery = missileBattery;
			DroneLaunchSite = droneLaunchSite;
		}
	}
}
