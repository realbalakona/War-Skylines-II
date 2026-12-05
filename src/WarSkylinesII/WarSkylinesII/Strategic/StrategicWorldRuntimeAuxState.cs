using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Strategic
{
	public struct StrategicWorldRuntimeAuxState : IComponentData, IQueryTypeParameter, ISerializable
	{
		public byte LocalDelivered;

		public long DisplayUntilMinuteKey;

		public byte AlliedAssistanceActive;

		public float DroneAttrition;

		public float AircraftAttrition;

		public float CruiseAttrition;

		public float BallisticAttrition;

		public float HypersonicAttrition;

		public float InterceptorLatitude;

		public float InterceptorLongitude;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			byte localDelivered = LocalDelivered;
			writer.Write(localDelivered);
			long displayUntilMinuteKey = DisplayUntilMinuteKey;
			writer.Write(displayUntilMinuteKey);
			byte alliedAssistanceActive = AlliedAssistanceActive;
			writer.Write(alliedAssistanceActive);
			float droneAttrition = DroneAttrition;
			writer.Write(droneAttrition);
			float aircraftAttrition = AircraftAttrition;
			writer.Write(aircraftAttrition);
			float cruiseAttrition = CruiseAttrition;
			writer.Write(cruiseAttrition);
			float ballisticAttrition = BallisticAttrition;
			writer.Write(ballisticAttrition);
			float hypersonicAttrition = HypersonicAttrition;
			writer.Write(hypersonicAttrition);
			float interceptorLatitude = InterceptorLatitude;
			writer.Write(interceptorLatitude);
			float interceptorLongitude = InterceptorLongitude;
			writer.Write(interceptorLongitude);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			ref byte localDelivered = ref LocalDelivered;
			reader.Read(out localDelivered);
			ref long displayUntilMinuteKey = ref DisplayUntilMinuteKey;
			reader.Read(out displayUntilMinuteKey);
			ref byte alliedAssistanceActive = ref AlliedAssistanceActive;
			reader.Read(out alliedAssistanceActive);
			ref float droneAttrition = ref DroneAttrition;
			reader.Read(out droneAttrition);
			ref float aircraftAttrition = ref AircraftAttrition;
			reader.Read(out aircraftAttrition);
			ref float cruiseAttrition = ref CruiseAttrition;
			reader.Read(out cruiseAttrition);
			ref float ballisticAttrition = ref BallisticAttrition;
			reader.Read(out ballisticAttrition);
			ref float hypersonicAttrition = ref HypersonicAttrition;
			reader.Read(out hypersonicAttrition);
			ref float interceptorLatitude = ref InterceptorLatitude;
			reader.Read(out interceptorLatitude);
			ref float interceptorLongitude = ref InterceptorLongitude;
			reader.Read(out interceptorLongitude);
			LocalDelivered = ((LocalDelivered != 0) ? ((byte)1) : ((byte)0));
			AlliedAssistanceActive = ((AlliedAssistanceActive != 0) ? ((byte)1) : ((byte)0));
			DroneAttrition = math.clamp(DroneAttrition, 0f, 0.4f);
			AircraftAttrition = math.clamp(AircraftAttrition, 0f, 0.4f);
			CruiseAttrition = math.clamp(CruiseAttrition, 0f, 0.3f);
			BallisticAttrition = math.clamp(BallisticAttrition, 0f, 0.2f);
			HypersonicAttrition = math.clamp(HypersonicAttrition, 0f, 0.1f);
			InterceptorLatitude = math.clamp(InterceptorLatitude, -90f, 90f);
			InterceptorLongitude = math.clamp(InterceptorLongitude, -180f, 180f);
		}
	}
}
