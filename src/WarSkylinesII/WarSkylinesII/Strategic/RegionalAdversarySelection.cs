using System;
using System.Collections.Generic;
using System.Linq;

namespace WarSkylinesII.Strategic
{
	internal static class RegionalAdversarySelection
	{
		internal static int Choose(float lat, float lon, string home, bool independent, int seed)
		{
			int rank = (GeopoliticsBaseline.TryGetCountry(home, out var data) ? GeopoliticsMilitaryAssessment.Rank(data) : 100);
			List<Tuple<int, double, int>> list = new List<Tuple<int, double, int>>();
			GeopoliticsCountryData[] countries = GeopoliticsBaseline.Countries;
			for (int i = 0; i < countries.Length; i++)
			{
				GeopoliticsCountryData country = countries[i];
				int num = NationRegistry.PackCode(country.Id);
				if (!(country.Id == home) && NationRegistry.IsStrategicActor(country.Id) && StrategicNationLaunchRegistry.TryGet(num, out var points))
				{
					int num2 = GeopoliticsMilitaryAssessment.Rank(country);
					if (independent || num2 <= rank + Math.Max(8, rank / 5))
					{
						double item = StrategicNationLaunchRegistry.DistanceKm(lat, lon, points.AirBase.Latitude, points.AirBase.Longitude);
						list.Add(Tuple.Create(num, item, num2));
					}
				}
			}
			Tuple<int, double, int>[] array = list.OrderBy((Tuple<int, double, int> x) => x.Item2).Take(12).ToArray();
			if (array.Length == 0)
			{
				return 0;
			}
			double radius = Math.Max(1800.0, array[0].Item2 + 800.0);
			Tuple<int, double, int>[] array2 = array.Where((Tuple<int, double, int> x) => x.Item2 <= radius).ToArray();
			double[] array3 = array2.Select((Tuple<int, double, int> x) => 1.0 / (1.0 + x.Item2 / 600.0) * (independent ? 1.0 : (1.0 / (1.0 + (double)Math.Abs(x.Item3 - rank) / 25.0)))).ToArray();
			double num3 = new Random(seed).NextDouble() * array3.Sum();
			for (int num4 = 0; num4 < array2.Length; num4++)
			{
				num3 -= array3[num4];
				if (num3 <= 0.0)
				{
					return array2[num4].Item1;
				}
			}
			return array2[^1].Item1;
		}
	}
}
