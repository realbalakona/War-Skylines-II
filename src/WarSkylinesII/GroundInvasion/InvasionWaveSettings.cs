using System;

namespace GroundInvasion
{
	public sealed class InvasionWaveSettings
	{
		public int HeavyCount { get; set; } = 2;

		public int LightCount { get; set; } = 3;

		public int MaxUnits { get; set; } = 16;

		public int FirstVehicleId { get; set; } = 100000;

		public float SpawnSearchRadius { get; set; } = 80f;

		public float SpawnSeparation { get; set; } = 1f;

		public int MaximumSpawnCandidates { get; set; } = 256;

		public int MaximumRouteAttempts { get; set; } = 24;

		public int MaximumPlanningNodesPerWave { get; set; } = 36000;

		public float ArrivalRadius { get; set; } = 10f;

		public float WaveTimeoutSeconds { get; set; } = 240f;

		public float CooldownSeconds { get; set; } = 60f;

		public float StallTimeoutSeconds { get; set; } = 20f;

		public float RepathIntervalSeconds { get; set; } = 2f;

		public int MaximumRepathsPerUnit { get; set; } = 4;

		public GroundMovementSettings HeavyMovement { get; set; } = new GroundMovementSettings();

		public GroundMovementSettings LightMovement { get; set; } = new GroundMovementSettings
		{
			Speed = 12f,
			Acceleration = 3f,
			Braking = 5f,
			TurnRateDegrees = 55f,
			Radius = 4.4f
		};

		public RoutePlannerSettings Navigation { get; set; } = new RoutePlannerSettings();

		public void Validate()
		{
			if (HeavyCount < 0 || LightCount < 0 || (long)HeavyCount + (long)LightCount < 1 || MaxUnits < 1 || MaxUnits > 128 || (long)HeavyCount + (long)LightCount > MaxUnits || FirstVehicleId <= 0 || MaximumSpawnCandidates < 1 || MaximumSpawnCandidates > 4096 || MaximumRepathsPerUnit < 0 || MaximumRepathsPerUnit > 32 || MaximumRouteAttempts < 1 || MaximumRouteAttempts > 256 || MaximumPlanningNodesPerWave < 1 || MaximumPlanningNodesPerWave > 200000)
			{
				throw new ArgumentOutOfRangeException("settings", "Wave composition or work budget is invalid.");
			}
			PhysicsNumbers.Nonnegative(SpawnSearchRadius, "SpawnSearchRadius");
			PhysicsNumbers.Nonnegative(SpawnSeparation, "SpawnSeparation");
			PhysicsNumbers.Positive(ArrivalRadius, "ArrivalRadius");
			PhysicsNumbers.Positive(WaveTimeoutSeconds, "WaveTimeoutSeconds");
			PhysicsNumbers.Nonnegative(CooldownSeconds, "CooldownSeconds");
			PhysicsNumbers.Positive(StallTimeoutSeconds, "StallTimeoutSeconds");
			PhysicsNumbers.Positive(RepathIntervalSeconds, "RepathIntervalSeconds");
			if (SpawnSearchRadius > 500f || WaveTimeoutSeconds > 3600f || CooldownSeconds > 3600f || SpawnSeparation > 100f || ArrivalRadius > 100f)
			{
				throw new ArgumentOutOfRangeException("settings", "Wave settings exceed the bounded gameplay envelope.");
			}
			if (HeavyMovement == null || LightMovement == null || Navigation == null)
			{
				throw new ArgumentException("Movement and navigation settings are required.");
			}
			HeavyMovement.Validate();
			LightMovement.Validate();
			Navigation.Validate();
		}
	}
}
