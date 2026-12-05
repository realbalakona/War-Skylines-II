using Unity.Entities;

namespace WarSkylinesII.Conflict
{
	public struct WarAttackStrategicModifiers : IComponentData, IQueryTypeParameter
	{
		public float DroneAttrition;

		public float AircraftAttrition;

		public float CruiseAttrition;

		public float BallisticAttrition;

		public float HypersonicAttrition;
	}
}
