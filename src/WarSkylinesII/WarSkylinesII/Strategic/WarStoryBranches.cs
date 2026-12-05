using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarStoryBranches : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Negotiated;

		public int Expanded;

		public int Contained;

		public int Offered;

		public int ProgressLow;

		public int ProgressHigh;

		public void Serialize<T>(T w) where T : IWriter
		{
			w.Write(1);
			int negotiated = Negotiated;
			w.Write(negotiated);
			int expanded = Expanded;
			w.Write(expanded);
			int contained = Contained;
			w.Write(contained);
			int offered = Offered;
			w.Write(offered);
			int progressLow = ProgressLow;
			w.Write(progressLow);
			int progressHigh = ProgressHigh;
			w.Write(progressHigh);
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			r.Read(out int value);
			ref int negotiated = ref Negotiated;
			r.Read(out negotiated);
			ref int expanded = ref Expanded;
			r.Read(out expanded);
			ref int contained = ref Contained;
			r.Read(out contained);
			ref int offered = ref Offered;
			r.Read(out offered);
			ref int progressLow = ref ProgressLow;
			r.Read(out progressLow);
			ref int progressHigh = ref ProgressHigh;
			r.Read(out progressHigh);
			if (value != 1)
			{
				this = default;
				return;
			}
			Negotiated &= 4095;
			Expanded &= 4095;
			Contained &= 4095;
			Offered &= 4095;
			ProgressLow &= 4095;
			ProgressHigh &= 4095;
			Expanded &= ~Negotiated;
		}
	}
}
