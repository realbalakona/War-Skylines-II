using WarSkylinesII.Threats;

namespace WarSkylinesII.Combat
{
	public sealed class WeaponProfile
	{
		public string Id;

		public string DisplayName;

		public WeaponKind Kind;

		public WeaponFireType FireType;

		public float MinimumRange;

		public float Range;

		public float ProjectileSpeed;

		public float CooldownSeconds;

		public int Magazine;

		public SeekerKind Seeker;

		public ThreatClass[] ValidTargets;

		public TargetPriorityRule[] TargetPriorities;

		public float FireRateRpm;

		public float CaliberMm;

		public byte Barrels;

		public int RoundsPerPacket;

		public int RoundsPerBurst;

		public float BurstDurationSeconds;

		public float BurstCooldownSeconds;

		public float DispersionMrad;

		public float TraverseSpeedDegreesPerSecond;

		public float TurnRateDegreesPerSecond;

		public byte SalvoSize;

		public float RippleDelaySeconds;

		public float DetonationRadius;

		public MissileFlightProfile FlightProfile;

		public float ChaffSusceptibility;

		public float FlareSusceptibility;
	}
}
