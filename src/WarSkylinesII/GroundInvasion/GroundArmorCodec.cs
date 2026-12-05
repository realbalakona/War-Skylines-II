using System.Collections.Generic;

namespace GroundInvasion
{
	public static class GroundArmorCodec
	{
		public static byte[] Encode(IList<GroundArmorSnapshot> records)
		{
			return GroundWaveSave.EncodeArmor(records);
		}

		public static List<GroundArmorSnapshot> Decode(byte[] data)
		{
			return GroundWaveSave.DecodeArmor(data);
		}
	}
}
