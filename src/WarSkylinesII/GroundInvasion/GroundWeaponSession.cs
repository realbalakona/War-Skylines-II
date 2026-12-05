using System;
using System.Collections.Generic;

namespace GroundInvasion
{
	public sealed class GroundWeaponSession
	{
		public readonly Dictionary<int, GroundShotRecord> Rounds = new Dictionary<int, GroundShotRecord>();

		public Func<int, TargetKinematics> ResolveNativeTarget;
	}
}
