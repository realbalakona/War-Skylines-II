using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Stats
{
	public static class DefenseStatisticsLedger
	{
		private static int _cityIndex = int.MinValue;

		private static int _cityVersion = int.MinValue;

		private static bool _dirty;

		public static long MissilesLaunched { get; private set; }

		public static long GunRoundsFired { get; private set; }

		public static long MoneySpentOnResupply { get; private set; }

		public static long AircraftDestroyed { get; private set; }

		public static long AmmunitionSpent => MissilesLaunched + GunRoundsFired;

		public static void EnsureCity(EntityManager em, Entity city)
		{
			if (!(city == Entity.Null) && em.Exists(city) && (_cityIndex != city.Index || _cityVersion != city.Version))
			{
				_cityIndex = city.Index;
				_cityVersion = city.Version;
				if (!em.HasComponent<WarDefenseStatisticsSave>(city))
				{
					em.AddComponentData<WarDefenseStatisticsSave>(city, default);
				}
				WarDefenseStatisticsSave componentData = em.GetComponentData<WarDefenseStatisticsSave>(city);
				MissilesLaunched = componentData.MissilesLaunched;
				GunRoundsFired = componentData.GunRoundsFired;
				MoneySpentOnResupply = componentData.MoneySpentOnResupply;
				AircraftDestroyed = componentData.AircraftDestroyed;
				_dirty = false;
				UiTelemetryRevision.MarkDefense();
			}
		}

		public static void Persist(EntityManager em, Entity city)
		{
			if (_dirty && !(city == Entity.Null) && em.Exists(city) && city.Index == _cityIndex && city.Version == _cityVersion)
			{
				WarDefenseStatisticsSave componentData = new WarDefenseStatisticsSave
				{
					MissilesLaunched = MissilesLaunched,
					GunRoundsFired = GunRoundsFired,
					MoneySpentOnResupply = MoneySpentOnResupply,
					AircraftDestroyed = AircraftDestroyed
				};
				if (em.HasComponent<WarDefenseStatisticsSave>(city))
				{
					em.SetComponentData(city, componentData);
				}
				else
				{
					em.AddComponentData(city, componentData);
				}
				_dirty = false;
			}
		}

		public static void RecordMissileLaunch()
		{
			MissilesLaunched++;
			Changed();
		}

		public static void RecordGunRounds(int rounds)
		{
			if (rounds > 0)
			{
				GunRoundsFired += rounds;
				Changed();
			}
		}

		public static void RecordResupplySpend(long amount)
		{
			if (amount > 0)
			{
				MoneySpentOnResupply += amount;
				Changed();
			}
		}

		public static void RecordAircraftDestroyed()
		{
			AircraftDestroyed++;
			Changed();
		}

		private static void Changed()
		{
			_dirty = true;
			UiTelemetryRevision.MarkDefense();
			UiTelemetryRevision.MarkPersistence();
		}
	}
}
