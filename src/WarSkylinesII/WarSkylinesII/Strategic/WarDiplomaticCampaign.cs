using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public struct WarDiplomaticCampaign : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Enemy;

		public int Goal;

		public int SupportEnemy;

		public long DeclaredMinute;

		public void Serialize<TWriter>(TWriter w) where TWriter : IWriter
		{
			int enemy = Enemy;
			w.Write(enemy);
			int goal = Goal;
			w.Write(goal);
			long declaredMinute = DeclaredMinute;
			w.Write(declaredMinute);
			int supportEnemy = SupportEnemy;
			w.Write(supportEnemy);
		}

		public void Deserialize<TReader>(TReader r) where TReader : IReader
		{
			ref int enemy = ref Enemy;
			r.Read(out enemy);
			ref int goal = ref Goal;
			r.Read(out goal);
			ref long declaredMinute = ref DeclaredMinute;
			r.Read(out declaredMinute);
			ref int supportEnemy = ref SupportEnemy;
			r.Read(out supportEnemy);
		}
	}
}
