using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Targeting
{
	public struct WarStrategicDamage : IComponentData, IQueryTypeParameter
	{
		public float Integrity;

		public StrategicDamageState State;

		public StrategicAssetCategory Category;

		public int HitCount;

		public int RepairDelayHours;

		public long LastProcessedHourKey;

		public FixedString64Bytes Name;
	}
}
