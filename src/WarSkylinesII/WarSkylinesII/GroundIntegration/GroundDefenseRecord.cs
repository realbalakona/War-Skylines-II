using Unity.Mathematics;

namespace WarSkylinesII.GroundIntegration
{
	public struct GroundDefenseRecord
	{
		public int Kind;

		public float3 Position;

		public quaternion Rotation;

		public float Health;

		public float Reload;

		public bool MobilityDisabled;

		public bool IsValid => GroundInvasionSystem.GroundArmoredModelDriver.Valid(this);
	}
}
