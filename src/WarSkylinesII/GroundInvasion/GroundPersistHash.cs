using System.Runtime.InteropServices;

namespace GroundInvasion
{
	public static class GroundPersistHash
	{
		[StructLayout(LayoutKind.Explicit)]
		private struct Bits
		{
			[FieldOffset(0)]
			internal float Float;

			[FieldOffset(0)]
			internal int Int;
		}

		public const ulong Seed = 14695981039346656037uL;

		public static void Add(ref ulong hash, int value)
		{
			hash = (hash ^ (uint)value) * 1099511628211L;
		}

		public static void Float(ref ulong hash, float value)
		{
			Bits bits = new Bits
			{
				Float = value
			};
			Add(ref hash, bits.Int);
		}
	}
}
