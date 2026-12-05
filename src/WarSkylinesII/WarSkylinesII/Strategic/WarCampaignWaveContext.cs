using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarCampaignWaveContext : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Wave;

		public int Enemy;

		public int CommittedWave;

		public FixedString512Bytes WarKey;

		public long CasualtyBaseline;

		public void Serialize<T>(T w) where T : IWriter
		{
			w.Write(1);
			int wave = Wave;
			w.Write(wave);
			int enemy = Enemy;
			w.Write(enemy);
			int committedWave = CommittedWave;
			w.Write(committedWave);
			w.Write(WarKey.ToString());
			long casualtyBaseline = CasualtyBaseline;
			w.Write(casualtyBaseline);
		}

		public void Deserialize<T>(T r) where T : IReader
		{
			r.Read(out int value);
			ref int wave = ref Wave;
			r.Read(out wave);
			ref int enemy = ref Enemy;
			r.Read(out enemy);
			ref int committedWave = ref CommittedWave;
			r.Read(out committedWave);
			r.Read(out string value2);
			ref long casualtyBaseline = ref CasualtyBaseline;
			r.Read(out casualtyBaseline);
			WarKey = new FixedString512Bytes((value == 1 && value2 != null && value2.Length < 100) ? value2 : "");
			if (value != 1)
			{
				Wave = 0;
				Enemy = 0;
				CommittedWave = 0;
				CasualtyBaseline = 0L;
			}
		}
	}
}
