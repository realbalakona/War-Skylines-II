using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Threats;
using WarSkylinesII.UI;

namespace WarSkylinesII.Defense
{
	public static class DefenseCrewExperienceService
	{
		private static readonly int[] Thresholds = new int[5] { 0, 100, 300, 700, 1500 };

		public static void Ensure(EntityManager em, Entity entity)
		{
			if (entity == Entity.Null || !em.Exists(entity))
			{
				return;
			}
			if (!em.HasComponent<WarDefenseCrewExperience>(entity))
			{
				em.AddComponentData(entity, new WarDefenseCrewExperience
				{
					Level = 1,
					Experience = 0
				});
				return;
			}
			WarDefenseCrewExperience componentData = em.GetComponentData<WarDefenseCrewExperience>(entity);
			int num = LevelForExperience(componentData.Experience);
			if (componentData.Level != num)
			{
				componentData.Level = num;
				em.SetComponentData(entity, componentData);
			}
		}

		public static void ImportLifetimeMinimums(EntityManager em, Entity entity, int kills, int hits, int missiles, int gunBursts, int gunRounds)
		{
			if (!(entity == Entity.Null) && em.Exists(entity))
			{
				Ensure(em, entity);
				WarDefenseCrewExperience componentData = em.GetComponentData<WarDefenseCrewExperience>(entity);
				bool flag = false;
				int num = math.max(0, kills);
				if (num > componentData.LifetimeKills)
				{
					componentData.LifetimeKills = num;
					flag = true;
				}
				num = math.max(0, hits);
				if (num > componentData.LifetimeHits)
				{
					componentData.LifetimeHits = num;
					flag = true;
				}
				num = math.max(0, missiles);
				if (num > componentData.LifetimeMissilesFired)
				{
					componentData.LifetimeMissilesFired = num;
					flag = true;
				}
				num = math.max(0, gunBursts);
				if (num > componentData.LifetimeGunBurstsFired)
				{
					componentData.LifetimeGunBurstsFired = num;
					flag = true;
				}
				num = math.max(0, gunRounds);
				if (num > componentData.LifetimeGunRoundsFired)
				{
					componentData.LifetimeGunRoundsFired = num;
					flag = true;
				}
				if (flag)
				{
					em.SetComponentData(entity, componentData);
					UiTelemetryRevision.MarkPersistence();
				}
			}
		}

		public static void RecordMissileLaunch(EntityManager em, Entity entity)
		{
			if (TryGet(em, entity, out var xp))
			{
				xp.LifetimeMissilesFired++;
				em.SetComponentData(entity, xp);
				MarkChanged();
			}
		}

		public static void RecordGunBurst(EntityManager em, Entity entity, int rounds)
		{
			if (TryGet(em, entity, out var xp))
			{
				xp.LifetimeGunBurstsFired++;
				xp.LifetimeGunRoundsFired += math.max(0, rounds);
				em.SetComponentData(entity, xp);
				MarkChanged();
			}
		}

		public static void RecordHit(EntityManager em, Entity entity)
		{
			if (TryGet(em, entity, out var xp))
			{
				xp.LifetimeHits++;
				em.SetComponentData(entity, xp);
				MarkChanged();
			}
		}

		public static void RecordKill(EntityManager em, Entity entity, ThreatKind kind)
		{
			if (TryGet(em, entity, out var xp))
			{
				int level = xp.Level;
				xp.LifetimeKills++;
				xp.Experience = math.max(0, xp.Experience + ExperienceForKill(kind));
				xp.Level = LevelForExperience(xp.Experience);
				em.SetComponentData(entity, xp);
				MarkChanged();
				if (xp.Level > level)
				{
					WarLog.Info("DEFENSE CREW LEVEL UP: entity=" + entity.Index + ":" + entity.Version + " level=" + xp.Level + " xp=" + xp.Experience + ".");
				}
			}
		}

		public static int LevelForExperience(int experience)
		{
			int num = math.max(0, experience);
			if (num >= Thresholds[4])
			{
				return 5;
			}
			if (num >= Thresholds[3])
			{
				return 4;
			}
			if (num >= Thresholds[2])
			{
				return 3;
			}
			if (num >= Thresholds[1])
			{
				return 2;
			}
			return 1;
		}

		public static int LevelStartXp(int level)
		{
			return Thresholds[math.clamp(level, 1, 5) - 1];
		}

		public static int NextLevelXp(int level)
		{
			int num = math.clamp(level, 1, 5);
			if (num < 5)
			{
				return Thresholds[num];
			}
			return Thresholds[4];
		}

		public static float ProgressPercent(WarDefenseCrewExperience xp)
		{
			int num = math.clamp(xp.Level, 1, 5);
			if (num >= 5)
			{
				return 100f;
			}
			int num2 = LevelStartXp(num);
			int num3 = NextLevelXp(num);
			if (num3 <= num2)
			{
				return 100f;
			}
			return math.clamp((float)(xp.Experience - num2) * 100f / (float)(num3 - num2), 0f, 100f);
		}

		private static bool TryGet(EntityManager em, Entity entity, out WarDefenseCrewExperience xp)
		{
			xp = default;
			if (entity == Entity.Null || !em.Exists(entity))
			{
				return false;
			}
			Ensure(em, entity);
			xp = em.GetComponentData<WarDefenseCrewExperience>(entity);
			return true;
		}

		private static void MarkChanged()
		{
			UiTelemetryRevision.MarkDefense();
			UiTelemetryRevision.MarkPersistence();
		}

		private static int ExperienceForKill(ThreatKind kind)
		{
			return kind switch
			{
				ThreatKind.Shahed => 20, 
				ThreatKind.A10 => 45, 
				ThreatKind.GlideBomb => 30, 
				ThreatKind.CruiseMissile => 30, 
				ThreatKind.BallisticMissile => 40, 
				ThreatKind.HypersonicMissile => 60, 
				_ => 35, 
			};
		}
	}
}
