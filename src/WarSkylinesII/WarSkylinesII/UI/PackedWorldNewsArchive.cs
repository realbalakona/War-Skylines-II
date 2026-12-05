using System;

namespace WarSkylinesII.UI
{
	internal struct PackedWorldNewsArchive
	{
		internal const int Capacity = 2850;

		private ushort _length;

		private unsafe fixed byte _bytes[2850];

		internal bool HasData => _length != 0;

		internal unsafe string ToBase64()
		{
			if (_length == 0)
			{
				return string.Empty;
			}
			if (_length > 2850)
			{
				throw new InvalidOperationException("Invalid WSII news archive length.");
			}
			byte[] array = new byte[_length];
			fixed (byte* bytes = _bytes)
			{
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = bytes[i];
				}
			}
			return Convert.ToBase64String(array);
		}

		internal unsafe void SetBase64(string encoded)
		{
			if (string.IsNullOrEmpty(encoded))
			{
				_length = 0;
				return;
			}
			byte[] array;
			try
			{
				array = Convert.FromBase64String(encoded);
			}
			catch (FormatException)
			{
				_length = 0;
				return;
			}
			if (array.Length > 2850)
			{
				throw new ArgumentOutOfRangeException("encoded", "WSII news archive exceeds its existing save limit.");
			}
			fixed (byte* bytes = _bytes)
			{
				for (int i = 0; i < array.Length; i++)
				{
					bytes[i] = array[i];
				}
			}
			_length = (ushort)array.Length;
		}
	}
}
