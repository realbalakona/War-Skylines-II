using System;

namespace GroundInvasion
{
	public sealed class GroundMissileRack
	{
		internal static class GroundATAmmoRackBridge
		{
			public static void Restore(GroundMissileRack rack, GroundATAmmoSnapshot s)
			{
				GroundATRackStateBridge.Restore(rack, s);
			}
		}

		internal static class GroundATRackStateBridge
		{
			public static void Restore(GroundMissileRack rack, GroundATAmmoSnapshot s)
			{
				rack.Ready = s.Ready;
				rack.Reserve = s.Reserve;
				rack.ReloadRemaining = s.RackReload;
				rack.GapRemaining = s.Gap;
				rack.mask = (1 << s.Ready) - 1;
			}

			public static int Mask(GroundMissileRack rack)
			{
				return rack?.mask ?? 0;
			}

			public static void RestoreMask(GroundMissileRack rack, int mask)
			{
				if (rack == null || mask < 0 || mask >= 1 << rack.Capacity)
				{
					return;
				}
				int num = 0;
				for (int i = 0; i < rack.Capacity; i++)
				{
					if ((mask & (1 << i)) != 0)
					{
						num++;
					}
				}
				if (num == rack.Ready)
				{
					rack.mask = mask;
				}
			}
		}

		private readonly float reload;

		private readonly float gap;

		private int mask;

		public int Capacity { get; private set; }

		public int Ready { get; private set; }

		public int Reserve { get; private set; }

		public float ReloadRemaining { get; private set; }

		public float GapRemaining { get; private set; }

		public int NextSlot
		{
			get
			{
				for (int i = 0; i < Capacity; i++)
				{
					if ((mask & (1 << i)) != 0)
					{
						return i;
					}
				}
				return -1;
			}
		}

		public bool CanFire
		{
			get
			{
				if (Ready > 0 && GapRemaining <= 0f)
				{
					return ReloadRemaining <= 0f;
				}
				return false;
			}
		}

		public GroundMissileRack(int capacity, int reserve, float reloadSeconds, float gapSeconds)
		{
			if (capacity < 1 || capacity > 2 || reserve < -1 || float.IsNaN(reloadSeconds) || float.IsInfinity(reloadSeconds) || float.IsNaN(gapSeconds) || float.IsInfinity(gapSeconds) || reloadSeconds <= 0f || gapSeconds < 0f)
			{
				throw new ArgumentOutOfRangeException();
			}
			Capacity = (Ready = capacity);
			Reserve = reserve;
			reload = reloadSeconds;
			gap = gapSeconds;
			mask = (1 << capacity) - 1;
		}

		public bool TryConsume(out int slot)
		{
			slot = -1;
			if (!CanFire)
			{
				return false;
			}
			slot = NextSlot;
			mask &= ~(1 << slot);
			Ready--;
			GapRemaining = gap;
			return true;
		}

		public void Advance(float dt, bool mayReload)
		{
			if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f)
			{
				throw new ArgumentOutOfRangeException("dt");
			}
			GapRemaining = Math.Max(0f, GapRemaining - dt);
			if (Ready != 0 || Reserve == 0 || !mayReload || dt == 0f)
			{
				return;
			}
			if (ReloadRemaining <= 0f)
			{
				ReloadRemaining = reload;
			}
			ReloadRemaining = Math.Max(0f, ReloadRemaining - dt);
			if (!(ReloadRemaining > 0f))
			{
				Ready = ((Reserve < 0) ? Capacity : Math.Min(Capacity, Reserve));
				if (Reserve >= 0)
				{
					Reserve -= Ready;
				}
				mask = (1 << Ready) - 1;
			}
		}

		public void Resupply(int missiles)
		{
			if (missiles < 0 || missiles > 1000)
			{
				throw new ArgumentOutOfRangeException("missiles");
			}
			if (Reserve >= 0)
			{
				Reserve = Math.Min(1000, Reserve + missiles);
			}
		}
	}
}
