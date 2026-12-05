using System;
using System.Linq;
using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarStoryCoalition : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Version;

		public int Disposition;

		public int HomeCode;

		public int PrimaryEnemyCode;

		public int Revision;

		public long ChosenMinute;

		public long EvaluatedMinute;

		public FixedString512Bytes SideId;

		public FixedString512Bytes Allies;

		public FixedString512Bytes Enemies;

		public void Serialize<TWriter>(TWriter w) where TWriter : IWriter
		{
			w.Write(1);
			int disposition = Disposition;
			w.Write(disposition);
			int homeCode = HomeCode;
			w.Write(homeCode);
			int primaryEnemyCode = PrimaryEnemyCode;
			w.Write(primaryEnemyCode);
			int revision = Revision;
			w.Write(revision);
			long chosenMinute = ChosenMinute;
			w.Write(chosenMinute);
			long evaluatedMinute = EvaluatedMinute;
			w.Write(evaluatedMinute);
			ref TWriter reference = ref w;
			TWriter val = default;
			if (val == null)
			{
				val = reference;
				reference = ref val;
			}
			string value = SideId.ToString();
			reference.Write(value);
			ref TWriter reference2 = ref w;
			val = default;
			if (val == null)
			{
				val = reference2;
				reference2 = ref val;
			}
			string value2 = Allies.ToString();
			reference2.Write(value2);
			ref TWriter reference3 = ref w;
			val = default;
			if (val == null)
			{
				val = reference3;
				reference3 = ref val;
			}
			string value3 = Enemies.ToString();
			reference3.Write(value3);
		}

		public void Deserialize<TReader>(TReader r) where TReader : IReader
		{
			ref int version = ref Version;
			r.Read(out version);
			ref int disposition = ref Disposition;
			r.Read(out disposition);
			ref int homeCode = ref HomeCode;
			r.Read(out homeCode);
			ref int primaryEnemyCode = ref PrimaryEnemyCode;
			r.Read(out primaryEnemyCode);
			ref int revision = ref Revision;
			r.Read(out revision);
			ref long chosenMinute = ref ChosenMinute;
			r.Read(out chosenMinute);
			ref long evaluatedMinute = ref EvaluatedMinute;
			r.Read(out evaluatedMinute);
			r.Read(out string value);
			r.Read(out string value2);
			r.Read(out string value3);
			SideId = new FixedString512Bytes(Safe(value));
			Allies = new FixedString512Bytes(Safe(value2));
			Enemies = new FixedString512Bytes(Safe(value3));
			if (Version != 1 || Disposition < 0 || Disposition > 2)
			{
				Disposition = 0;
				SideId = default;
				Allies = default;
				Enemies = default;
				PrimaryEnemyCode = 0;
			}
			ChosenMinute = Math.Max(0L, ChosenMinute);
			EvaluatedMinute = Math.Max(0L, EvaluatedMinute);
			Revision = Math.Max(0, Revision);
		}

		private static string Safe(string text)
		{
			if (text == null || text.Length > 480 || !text.All((char c) => c < '\u0080'))
			{
				return "";
			}
			return text;
		}
	}
}
