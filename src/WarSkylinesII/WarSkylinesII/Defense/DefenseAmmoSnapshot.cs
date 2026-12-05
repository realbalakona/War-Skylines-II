using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public struct DefenseAmmoSnapshot
	{
		public int Primary;

		public int PrimaryCapacity;

		public int Secondary;

		public int SecondaryCapacity;

		public bool HasAnyCapacity
		{
			get
			{
				if (PrimaryCapacity <= 0)
				{
					return SecondaryCapacity > 0;
				}
				return true;
			}
		}

		public bool IsFull
		{
			get
			{
				if (PrimaryCapacity <= 0 || Primary >= PrimaryCapacity)
				{
					if (SecondaryCapacity > 0)
					{
						return Secondary >= SecondaryCapacity;
					}
					return true;
				}
				return false;
			}
		}

		public float LowestFillRatio
		{
			get
			{
				float num = 1f;
				bool flag = false;
				if (PrimaryCapacity > 0)
				{
					num = (float)Primary / (float)PrimaryCapacity;
					flag = true;
				}
				if (SecondaryCapacity > 0)
				{
					float num2 = (float)Secondary / (float)SecondaryCapacity;
					num = (flag ? math.min(num, num2) : num2);
					flag = true;
				}
				if (!flag)
				{
					return 1f;
				}
				return math.clamp(num, 0f, 1f);
			}
		}
	}
}
