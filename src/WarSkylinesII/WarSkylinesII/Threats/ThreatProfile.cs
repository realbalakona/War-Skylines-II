namespace WarSkylinesII.Threats
{
	public sealed class ThreatProfile
	{
		public string Id;

		public string DisplayName;

		public ThreatKind Kind;

		public ThreatClass Class;

		public float CruiseSpeed;

		public float StrategicCruiseSpeedKmh;

		public float RadarSignature;

		public float Durability;

		public string ExternalPrefabName;

		public float ExternalVisualYawDegrees;

		public float ExternalVisualPitchDegrees;

		public float ExternalVisualRollDegrees;

		public float EvasionTopSpeed;

		public float EvasionBankLimitDegrees;

		public float EvasionLateralStrength;

		public float EvasionVerticalStrength;

		public float DefensiveBreakDistance;

		public float DefensiveBreakDuration;

		public float ReattackOrbitRadius;

		public float ReattackAngleDegrees;

		public byte MaxReattackPasses;

		public byte FlareSalvos;

		public byte ChaffSalvos;
	}
}
