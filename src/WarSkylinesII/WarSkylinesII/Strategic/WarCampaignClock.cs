using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarCampaignClock : IComponentData, IQueryTypeParameter, ISerializable
	{
		public long NativeOrigin;

		public long CampaignOrigin;

		public int DaysPerYear;

		public void Serialize<T>(T w) where T : IWriter
		{
			w.Write(1);
			long nativeOrigin = NativeOrigin;
			w.Write(nativeOrigin);
			long campaignOrigin = CampaignOrigin;
			w.Write(campaignOrigin);
			int daysPerYear = DaysPerYear;
			w.Write(daysPerYear);
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			r.Read(out int value);
			ref long nativeOrigin = ref NativeOrigin;
			r.Read(out nativeOrigin);
			ref long campaignOrigin = ref CampaignOrigin;
			r.Read(out campaignOrigin);
			ref int daysPerYear = ref DaysPerYear;
			r.Read(out daysPerYear);
			if (value != 1 || DaysPerYear < 1 || DaysPerYear > 366)
			{
				NativeOrigin = 0L;
				CampaignOrigin = 0L;
				DaysPerYear = 12;
			}
		}
	}
}
