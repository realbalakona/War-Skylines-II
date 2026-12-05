using Colossal.Serialization.Entities;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.Defense
{
	public struct WarDefenseCrewExperience : IComponentData, IQueryTypeParameter, ISerializable
	{
		public int Level;

		public int Experience;

		public int LifetimeKills;

		public int LifetimeHits;

		public int LifetimeMissilesFired;

		public int LifetimeGunBurstsFired;

		public int LifetimeGunRoundsFired;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			int level = Level;
			writer.Write(level);
			int experience = Experience;
			writer.Write(experience);
			int lifetimeKills = LifetimeKills;
			writer.Write(lifetimeKills);
			int lifetimeHits = LifetimeHits;
			writer.Write(lifetimeHits);
			int lifetimeMissilesFired = LifetimeMissilesFired;
			writer.Write(lifetimeMissilesFired);
			int lifetimeGunBurstsFired = LifetimeGunBurstsFired;
			writer.Write(lifetimeGunBurstsFired);
			int lifetimeGunRoundsFired = LifetimeGunRoundsFired;
			writer.Write(lifetimeGunRoundsFired);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			ref int level = ref Level;
			reader.Read(out level);
			ref int experience = ref Experience;
			reader.Read(out experience);
			ref int lifetimeKills = ref LifetimeKills;
			reader.Read(out lifetimeKills);
			ref int lifetimeHits = ref LifetimeHits;
			reader.Read(out lifetimeHits);
			ref int lifetimeMissilesFired = ref LifetimeMissilesFired;
			reader.Read(out lifetimeMissilesFired);
			ref int lifetimeGunBurstsFired = ref LifetimeGunBurstsFired;
			reader.Read(out lifetimeGunBurstsFired);
			ref int lifetimeGunRoundsFired = ref LifetimeGunRoundsFired;
			reader.Read(out lifetimeGunRoundsFired);
			Level = math.clamp((Level <= 0) ? 1 : Level, 1, 5);
			Experience = math.max(0, Experience);
			LifetimeKills = math.max(0, LifetimeKills);
			LifetimeHits = math.max(0, LifetimeHits);
			LifetimeMissilesFired = math.max(0, LifetimeMissilesFired);
			LifetimeGunBurstsFired = math.max(0, LifetimeGunBurstsFired);
			LifetimeGunRoundsFired = math.max(0, LifetimeGunRoundsFired);
		}
	}
}
