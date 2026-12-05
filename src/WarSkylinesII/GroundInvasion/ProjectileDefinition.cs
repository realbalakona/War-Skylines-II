using System;

namespace GroundInvasion
{
	public sealed class ProjectileDefinition
	{
		public float MuzzleSpeed { get; set; } = 120f;

		public float GravityScale { get; set; } = 1f;

		public float LinearDrag { get; set; }

		public float Radius { get; set; } = 0.015f;

		public float MaxLifetime { get; set; } = 12f;

		public float MaxRange { get; set; } = 2000f;

		public float Damage { get; set; } = 1f;

		public float GuidanceDegreesPerSecond { get; set; }

		public void Validate()
		{
			PhysicsNumbers.Positive(MuzzleSpeed, "MuzzleSpeed");
			PhysicsNumbers.Nonnegative(GravityScale, "GravityScale");
			PhysicsNumbers.Nonnegative(LinearDrag, "LinearDrag");
			PhysicsNumbers.Nonnegative(Radius, "Radius");
			PhysicsNumbers.Positive(MaxLifetime, "MaxLifetime");
			PhysicsNumbers.Positive(MaxRange, "MaxRange");
			PhysicsNumbers.Nonnegative(Damage, "Damage");
			PhysicsNumbers.Nonnegative(GuidanceDegreesPerSecond, "GuidanceDegreesPerSecond");
			if (GuidanceDegreesPerSecond > 180f)
			{
				throw new ArgumentOutOfRangeException("GuidanceDegreesPerSecond");
			}
		}
	}
}
