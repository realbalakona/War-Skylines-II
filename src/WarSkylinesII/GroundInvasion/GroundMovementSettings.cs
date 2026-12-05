using System;

namespace GroundInvasion
{
	public sealed class GroundMovementSettings
	{
		public float Speed { get; set; } = 8f;

		public float Acceleration { get; set; } = 2f;

		public float Braking { get; set; } = 4f;

		public float TurnRateDegrees { get; set; } = 40f;

		public float Radius { get; set; } = 4.8f;

		public float RideHeight { get; set; }

		public void Validate()
		{
			PhysicsNumbers.Positive(Speed, "Speed");
			PhysicsNumbers.Positive(Acceleration, "Acceleration");
			PhysicsNumbers.Positive(Braking, "Braking");
			PhysicsNumbers.Positive(TurnRateDegrees, "TurnRateDegrees");
			PhysicsNumbers.Positive(Radius, "Radius");
			PhysicsNumbers.Nonnegative(RideHeight, "RideHeight");
			if (Speed > 100f || Acceleration > 100f || Braking > 100f || TurnRateDegrees > 180f || Radius > 30f || RideHeight > 10f)
			{
				throw new ArgumentOutOfRangeException("movement", "Movement settings exceed the bounded gameplay envelope.");
			}
		}
	}
}
