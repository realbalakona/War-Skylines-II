using System;
using System.Numerics;

namespace GroundInvasion
{
	public static class ProjectileStepper
	{
		public const float MaximumSubstepSeconds = 0.004166667f;

		public const int MaximumSubstepsPerCall = 100000;

		public static bool Step(ProjectileState state, ProjectileDefinition definition, Vector3 gravity, float dt, ICollisionWorld world, out HitResult hit)
		{
			if (state == null)
			{
				throw new ArgumentNullException("state");
			}
			if (definition == null)
			{
				throw new ArgumentNullException("definition");
			}
			if (world == null)
			{
				throw new ArgumentNullException("world");
			}
			definition.Validate();
			PhysicsNumbers.Vector(gravity, "gravity");
			PhysicsNumbers.Nonnegative(dt, "dt");
			PhysicsNumbers.Vector(state.Position, "state.Position");
			PhysicsNumbers.Vector(state.Velocity, "state.Velocity");
			PhysicsNumbers.Nonnegative(state.Age, "state.Age");
			PhysicsNumbers.Nonnegative(state.DistanceTravelled, "state.DistanceTravelled");
			hit = default;
			if (!state.Active)
			{
				return false;
			}
			if (state.Age >= definition.MaxLifetime || state.DistanceTravelled >= definition.MaxRange)
			{
				state.Active = false;
				return false;
			}
			if (dt == 0f)
			{
				return false;
			}
			double num = Math.Min(dt, (double)definition.MaxLifetime - (double)state.Age);
			if (Math.Ceiling(num / 0.004166666883975267) > 100000.0)
			{
				throw new ArgumentOutOfRangeException("dt", "Step exceeds the bounded substep budget; divide elapsed time into smaller calls.");
			}
			double num2 = 0.0;
			double num3 = state.Age;
			double num4 = state.DistanceTravelled;
			bool flag = num < (double)dt || num + num3 >= (double)definition.MaxLifetime;
			for (int i = 0; i < 100000; i++)
			{
				if (!(num2 < num))
				{
					break;
				}
				float num5 = (float)Math.Min(0.004166666883975267, num - num2);
				if (num5 <= 0f)
				{
					break;
				}
				Vector3 position = state.Position;
				Vector3 velocity = state.Velocity;
				Vector3 vector = Ballistics.PositionAtTime(position, velocity, gravity, definition.LinearDrag, num5);
				double num6 = PhysicsNumbers.Length(vector - position);
				double num7 = (double)definition.MaxRange - num4;
				bool flag2 = num6 >= num7;
				if (flag2 && num6 > 0.0)
				{
					float num8 = 0f;
					float num9 = num5;
					for (int j = 0; j < 40; j++)
					{
						float num10 = (num8 + num9) * 0.5f;
						if (PhysicsNumbers.Length(Ballistics.PositionAtTime(position, velocity, gravity, definition.LinearDrag, num10) - position) <= num7)
						{
							num8 = num10;
						}
						else
						{
							num9 = num10;
						}
					}
					num5 = num8;
					vector = Ballistics.PositionAtTime(position, velocity, gravity, definition.LinearDrag, num5);
					num6 = PhysicsNumbers.Length(vector - position);
				}
				if (world.Sweep(position, vector, definition.Radius, state.OwnerId, out var hit2))
				{
					if (!PhysicsNumbers.Finite(hit2.Fraction) || hit2.Fraction < 0f || hit2.Fraction > 1f)
					{
						throw new InvalidOperationException("Collision world returned a fraction outside [0,1].");
					}
					PhysicsNumbers.Vector(hit2.Point, "hit.Point");
					PhysicsNumbers.Vector(hit2.Normal, "hit.Normal");
					float num11 = num5 * hit2.Fraction;
					state.Position = Vector3.Lerp(position, vector, hit2.Fraction);
					state.Velocity = Ballistics.VelocityAtTime(velocity, gravity, definition.LinearDrag, num11);
					state.Age = (float)Math.Min(definition.MaxLifetime, num3 + num2 + (double)num11);
					state.DistanceTravelled = (float)Math.Min(definition.MaxRange, num4 + num6 * (double)hit2.Fraction);
					state.Active = false;
					hit = hit2;
					return true;
				}
				state.Position = vector;
				state.Velocity = Ballistics.VelocityAtTime(velocity, gravity, definition.LinearDrag, num5);
				num2 += (double)num5;
				num4 += num6;
				state.Age = (float)Math.Min(definition.MaxLifetime, num3 + num2);
				state.DistanceTravelled = (float)Math.Min(definition.MaxRange, num4);
				if (flag2)
				{
					state.Active = false;
					return false;
				}
			}
			if (flag)
			{
				state.Age = definition.MaxLifetime;
				state.Active = false;
			}
			return false;
		}
	}
}
