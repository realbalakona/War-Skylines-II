using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class AntiTankDirector
	{
		private sealed class Lock
		{
			internal int Target;

			internal float Age;
		}

		private readonly Dictionary<int, Lock> locks = new Dictionary<int, Lock>();

		public void Clear()
		{
			GroundArmorTargeting.Clear(this);
			locks.Clear();
		}

		public void Update(GroundSimulation simulation, IList<GroundVehicle> defenses, IReadOnlyList<GroundUnitMotion> attackers, float dt)
		{
			GroundArmorTargeting.Update(this, simulation, defenses, attackers, dt);
		}
	}
}
