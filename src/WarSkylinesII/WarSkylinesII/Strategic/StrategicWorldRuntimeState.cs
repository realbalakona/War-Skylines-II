using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Strategic
{
	public struct StrategicWorldRuntimeState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public byte Active;

		public int AttackId;

		public FixedString64Bytes PackageId;

		public FixedString64Bytes PackageDisplay;

		public int OriginNationCode;

		public long LaunchMinuteKey;

		public long ArrivalMinuteKey;

		public int TravelMinutes;

		public int DroneTravelMinutes;

		public int AircraftTravelMinutes;

		public int CruiseTravelMinutes;

		public int BallisticTravelMinutes;

		public int HypersonicTravelMinutes;

		public float DroneOriginLatitude;

		public float DroneOriginLongitude;

		public float AircraftOriginLatitude;

		public float AircraftOriginLongitude;

		public float CruiseOriginLatitude;

		public float CruiseOriginLongitude;

		public float BallisticOriginLatitude;

		public float BallisticOriginLongitude;

		public float HypersonicOriginLatitude;

		public float HypersonicOriginLongitude;

		public float TargetLatitude;

		public float TargetLongitude;

		public float DroneDistanceKm;

		public float AircraftDistanceKm;

		public float CruiseDistanceKm;

		public float BallisticDistanceKm;

		public float HypersonicDistanceKm;

		public float DroneSpeedKmh;

		public float AircraftSpeedKmh;

		public float CruiseSpeedKmh;

		public float BallisticSpeedKmh;

		public float HypersonicSpeedKmh;

		public float3 Anchor;

		public float3 Direction;

		public int Drones;

		public int Aircraft;

		public int CruiseMissiles;

		public int BallisticMissiles;

		public int Hypersonics;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			byte active = Active;
			writer.Write(active);
			int attackId = AttackId;
			writer.Write(attackId);
			ref TWriter reference = ref writer;
			TWriter val = default;
			if (val == null)
			{
				val = reference;
				reference = ref val;
			}
			string value = PackageId.ToString();
			reference.Write(value);
			ref TWriter reference2 = ref writer;
			val = default;
			if (val == null)
			{
				val = reference2;
				reference2 = ref val;
			}
			string value2 = PackageDisplay.ToString();
			reference2.Write(value2);
			int originNationCode = OriginNationCode;
			writer.Write(originNationCode);
			long launchMinuteKey = LaunchMinuteKey;
			writer.Write(launchMinuteKey);
			long arrivalMinuteKey = ArrivalMinuteKey;
			writer.Write(arrivalMinuteKey);
			int travelMinutes = TravelMinutes;
			writer.Write(travelMinutes);
			int droneTravelMinutes = DroneTravelMinutes;
			writer.Write(droneTravelMinutes);
			int aircraftTravelMinutes = AircraftTravelMinutes;
			writer.Write(aircraftTravelMinutes);
			int cruiseTravelMinutes = CruiseTravelMinutes;
			writer.Write(cruiseTravelMinutes);
			int ballisticTravelMinutes = BallisticTravelMinutes;
			writer.Write(ballisticTravelMinutes);
			int hypersonicTravelMinutes = HypersonicTravelMinutes;
			writer.Write(hypersonicTravelMinutes);
			float droneOriginLatitude = DroneOriginLatitude;
			writer.Write(droneOriginLatitude);
			float droneOriginLongitude = DroneOriginLongitude;
			writer.Write(droneOriginLongitude);
			float aircraftOriginLatitude = AircraftOriginLatitude;
			writer.Write(aircraftOriginLatitude);
			float aircraftOriginLongitude = AircraftOriginLongitude;
			writer.Write(aircraftOriginLongitude);
			float cruiseOriginLatitude = CruiseOriginLatitude;
			writer.Write(cruiseOriginLatitude);
			float cruiseOriginLongitude = CruiseOriginLongitude;
			writer.Write(cruiseOriginLongitude);
			float ballisticOriginLatitude = BallisticOriginLatitude;
			writer.Write(ballisticOriginLatitude);
			float ballisticOriginLongitude = BallisticOriginLongitude;
			writer.Write(ballisticOriginLongitude);
			float hypersonicOriginLatitude = HypersonicOriginLatitude;
			writer.Write(hypersonicOriginLatitude);
			float hypersonicOriginLongitude = HypersonicOriginLongitude;
			writer.Write(hypersonicOriginLongitude);
			float targetLatitude = TargetLatitude;
			writer.Write(targetLatitude);
			float targetLongitude = TargetLongitude;
			writer.Write(targetLongitude);
			float droneDistanceKm = DroneDistanceKm;
			writer.Write(droneDistanceKm);
			float aircraftDistanceKm = AircraftDistanceKm;
			writer.Write(aircraftDistanceKm);
			float cruiseDistanceKm = CruiseDistanceKm;
			writer.Write(cruiseDistanceKm);
			float ballisticDistanceKm = BallisticDistanceKm;
			writer.Write(ballisticDistanceKm);
			float hypersonicDistanceKm = HypersonicDistanceKm;
			writer.Write(hypersonicDistanceKm);
			float droneSpeedKmh = DroneSpeedKmh;
			writer.Write(droneSpeedKmh);
			float aircraftSpeedKmh = AircraftSpeedKmh;
			writer.Write(aircraftSpeedKmh);
			float cruiseSpeedKmh = CruiseSpeedKmh;
			writer.Write(cruiseSpeedKmh);
			float ballisticSpeedKmh = BallisticSpeedKmh;
			writer.Write(ballisticSpeedKmh);
			float hypersonicSpeedKmh = HypersonicSpeedKmh;
			writer.Write(hypersonicSpeedKmh);
			float x = Anchor.x;
			writer.Write(x);
			float y = Anchor.y;
			writer.Write(y);
			float z = Anchor.z;
			writer.Write(z);
			float x2 = Direction.x;
			writer.Write(x2);
			float y2 = Direction.y;
			writer.Write(y2);
			float z2 = Direction.z;
			writer.Write(z2);
			int drones = Drones;
			writer.Write(drones);
			int aircraft = Aircraft;
			writer.Write(aircraft);
			int cruiseMissiles = CruiseMissiles;
			writer.Write(cruiseMissiles);
			int ballisticMissiles = BallisticMissiles;
			writer.Write(ballisticMissiles);
			int hypersonics = Hypersonics;
			writer.Write(hypersonics);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			string value = string.Empty;
			string value2 = string.Empty;
			ref byte active = ref Active;
			reader.Read(out active);
			ref int attackId = ref AttackId;
			reader.Read(out attackId);
			reader.Read(out value);
			reader.Read(out value2);
			ref int originNationCode = ref OriginNationCode;
			reader.Read(out originNationCode);
			ref long launchMinuteKey = ref LaunchMinuteKey;
			reader.Read(out launchMinuteKey);
			ref long arrivalMinuteKey = ref ArrivalMinuteKey;
			reader.Read(out arrivalMinuteKey);
			ref int travelMinutes = ref TravelMinutes;
			reader.Read(out travelMinutes);
			ref int droneTravelMinutes = ref DroneTravelMinutes;
			reader.Read(out droneTravelMinutes);
			ref int aircraftTravelMinutes = ref AircraftTravelMinutes;
			reader.Read(out aircraftTravelMinutes);
			ref int cruiseTravelMinutes = ref CruiseTravelMinutes;
			reader.Read(out cruiseTravelMinutes);
			ref int ballisticTravelMinutes = ref BallisticTravelMinutes;
			reader.Read(out ballisticTravelMinutes);
			ref int hypersonicTravelMinutes = ref HypersonicTravelMinutes;
			reader.Read(out hypersonicTravelMinutes);
			ref float droneOriginLatitude = ref DroneOriginLatitude;
			reader.Read(out droneOriginLatitude);
			ref float droneOriginLongitude = ref DroneOriginLongitude;
			reader.Read(out droneOriginLongitude);
			ref float aircraftOriginLatitude = ref AircraftOriginLatitude;
			reader.Read(out aircraftOriginLatitude);
			ref float aircraftOriginLongitude = ref AircraftOriginLongitude;
			reader.Read(out aircraftOriginLongitude);
			ref float cruiseOriginLatitude = ref CruiseOriginLatitude;
			reader.Read(out cruiseOriginLatitude);
			ref float cruiseOriginLongitude = ref CruiseOriginLongitude;
			reader.Read(out cruiseOriginLongitude);
			ref float ballisticOriginLatitude = ref BallisticOriginLatitude;
			reader.Read(out ballisticOriginLatitude);
			ref float ballisticOriginLongitude = ref BallisticOriginLongitude;
			reader.Read(out ballisticOriginLongitude);
			ref float hypersonicOriginLatitude = ref HypersonicOriginLatitude;
			reader.Read(out hypersonicOriginLatitude);
			ref float hypersonicOriginLongitude = ref HypersonicOriginLongitude;
			reader.Read(out hypersonicOriginLongitude);
			ref float targetLatitude = ref TargetLatitude;
			reader.Read(out targetLatitude);
			ref float targetLongitude = ref TargetLongitude;
			reader.Read(out targetLongitude);
			ref float droneDistanceKm = ref DroneDistanceKm;
			reader.Read(out droneDistanceKm);
			ref float aircraftDistanceKm = ref AircraftDistanceKm;
			reader.Read(out aircraftDistanceKm);
			ref float cruiseDistanceKm = ref CruiseDistanceKm;
			reader.Read(out cruiseDistanceKm);
			ref float ballisticDistanceKm = ref BallisticDistanceKm;
			reader.Read(out ballisticDistanceKm);
			ref float hypersonicDistanceKm = ref HypersonicDistanceKm;
			reader.Read(out hypersonicDistanceKm);
			ref float droneSpeedKmh = ref DroneSpeedKmh;
			reader.Read(out droneSpeedKmh);
			ref float aircraftSpeedKmh = ref AircraftSpeedKmh;
			reader.Read(out aircraftSpeedKmh);
			ref float cruiseSpeedKmh = ref CruiseSpeedKmh;
			reader.Read(out cruiseSpeedKmh);
			ref float ballisticSpeedKmh = ref BallisticSpeedKmh;
			reader.Read(out ballisticSpeedKmh);
			ref float hypersonicSpeedKmh = ref HypersonicSpeedKmh;
			reader.Read(out hypersonicSpeedKmh);
			reader.Read(out float value3);
			reader.Read(out float value4);
			reader.Read(out float value5);
			reader.Read(out float value6);
			reader.Read(out float value7);
			reader.Read(out float value8);
			Anchor = new float3(value3, value4, value5);
			Direction = new float3(value6, value7, value8);
			ref int drones = ref Drones;
			reader.Read(out drones);
			ref int aircraft = ref Aircraft;
			reader.Read(out aircraft);
			ref int cruiseMissiles = ref CruiseMissiles;
			reader.Read(out cruiseMissiles);
			ref int ballisticMissiles = ref BallisticMissiles;
			reader.Read(out ballisticMissiles);
			ref int hypersonics = ref Hypersonics;
			reader.Read(out hypersonics);
			if (value == null)
			{
				value = string.Empty;
			}
			if (value2 == null)
			{
				value2 = string.Empty;
			}
			if (value.Length > 63)
			{
				value = value.Substring(0, 63);
			}
			if (value2.Length > 63)
			{
				value2 = value2.Substring(0, 63);
			}
			PackageId = new FixedString64Bytes(value);
			PackageDisplay = new FixedString64Bytes(value2);
			Active = ((Active != 0) ? ((byte)1) : ((byte)0));
			TravelMinutes = math.max(0, TravelMinutes);
			DroneTravelMinutes = math.max(0, DroneTravelMinutes);
			AircraftTravelMinutes = math.max(0, AircraftTravelMinutes);
			CruiseTravelMinutes = math.max(0, CruiseTravelMinutes);
			BallisticTravelMinutes = math.max(0, BallisticTravelMinutes);
			HypersonicTravelMinutes = math.max(0, HypersonicTravelMinutes);
			DroneOriginLatitude = math.clamp(DroneOriginLatitude, -90f, 90f);
			DroneOriginLongitude = math.clamp(DroneOriginLongitude, -180f, 180f);
			AircraftOriginLatitude = math.clamp(AircraftOriginLatitude, -90f, 90f);
			AircraftOriginLongitude = math.clamp(AircraftOriginLongitude, -180f, 180f);
			CruiseOriginLatitude = math.clamp(CruiseOriginLatitude, -90f, 90f);
			CruiseOriginLongitude = math.clamp(CruiseOriginLongitude, -180f, 180f);
			BallisticOriginLatitude = math.clamp(BallisticOriginLatitude, -90f, 90f);
			BallisticOriginLongitude = math.clamp(BallisticOriginLongitude, -180f, 180f);
			HypersonicOriginLatitude = math.clamp(HypersonicOriginLatitude, -90f, 90f);
			HypersonicOriginLongitude = math.clamp(HypersonicOriginLongitude, -180f, 180f);
			TargetLatitude = math.clamp(TargetLatitude, -90f, 90f);
			TargetLongitude = math.clamp(TargetLongitude, -180f, 180f);
			DroneDistanceKm = math.max(0f, DroneDistanceKm);
			AircraftDistanceKm = math.max(0f, AircraftDistanceKm);
			CruiseDistanceKm = math.max(0f, CruiseDistanceKm);
			BallisticDistanceKm = math.max(0f, BallisticDistanceKm);
			HypersonicDistanceKm = math.max(0f, HypersonicDistanceKm);
			DroneSpeedKmh = math.max(0f, DroneSpeedKmh);
			AircraftSpeedKmh = math.max(0f, AircraftSpeedKmh);
			CruiseSpeedKmh = math.max(0f, CruiseSpeedKmh);
			BallisticSpeedKmh = math.max(0f, BallisticSpeedKmh);
			HypersonicSpeedKmh = math.max(0f, HypersonicSpeedKmh);
			Drones = math.max(0, Drones);
			Aircraft = math.max(0, Aircraft);
			CruiseMissiles = math.max(0, CruiseMissiles);
			BallisticMissiles = math.max(0, BallisticMissiles);
			Hypersonics = math.max(0, Hypersonics);
			if (ArrivalMinuteKey < LaunchMinuteKey)
			{
				ArrivalMinuteKey = LaunchMinuteKey;
			}
		}
	}
}
