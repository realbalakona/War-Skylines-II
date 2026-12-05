using System;
using System.Collections.Generic;

namespace WarSkylinesII.Strategic
{
	internal static class GeopoliticsMilitaryAssessment
	{
		private static readonly Dictionary<string, int[]> Profiles = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase)
		{
			{
				"USA",
				new int[4] { 100, 100, 100, 100 }
			},
			{
				"CHN",
				new int[4] { 94, 96, 91, 98 }
			},
			{
				"RUS",
				new int[4] { 91, 87, 93, 86 }
			},
			{
				"IND",
				new int[4] { 83, 78, 77, 86 }
			},
			{
				"FRA",
				new int[4] { 80, 85, 81, 79 }
			},
			{
				"GBR",
				new int[4] { 78, 86, 79, 80 }
			},
			{
				"KOR",
				new int[4] { 83, 77, 78, 82 }
			},
			{
				"JPN",
				new int[4] { 79, 81, 83, 84 }
			},
			{
				"TUR",
				new int[4] { 77, 73, 75, 79 }
			},
			{
				"DEU",
				new int[4] { 70, 76, 78, 86 }
			},
			{
				"ISR",
				new int[4] { 73, 87, 90, 71 }
			},
			{
				"ITA",
				new int[4] { 69, 76, 73, 77 }
			},
			{
				"PAK",
				new int[4] { 75, 69, 70, 66 }
			},
			{
				"IRN",
				new int[4] { 69, 58, 80, 68 }
			},
			{
				"EGY",
				new int[4] { 72, 68, 65, 64 }
			},
			{
				"AUS",
				new int[4] { 60, 79, 74, 75 }
			},
			{
				"SAU",
				new int[4] { 62, 78, 73, 67 }
			},
			{
				"UKR",
				new int[4] { 71, 58, 76, 63 }
			},
			{
				"POL",
				new int[4] { 70, 67, 70, 69 }
			},
			{
				"BRA",
				new int[4] { 65, 63, 59, 74 }
			},
			{
				"IDN",
				new int[4] { 64, 61, 59, 68 }
			},
			{
				"ESP",
				new int[4] { 59, 69, 65, 73 }
			},
			{
				"CAN",
				new int[4] { 52, 70, 64, 77 }
			},
			{
				"TWN",
				new int[4] { 61, 73, 81, 68 }
			},
			{
				"ARE",
				new int[4] { 48, 75, 78, 67 }
			},
			{
				"GRC",
				new int[4] { 59, 67, 64, 57 }
			},
			{
				"VNM",
				new int[4] { 65, 52, 62, 60 }
			},
			{
				"PRK",
				new int[4] { 70, 39, 67, 43 }
			},
			{
				"SWE",
				new int[4] { 46, 73, 73, 71 }
			},
			{
				"NOR",
				new int[4] { 41, 72, 70, 69 }
			},
			{
				"FIN",
				new int[4] { 51, 65, 70, 62 }
			},
			{
				"NLD",
				new int[4] { 39, 70, 69, 73 }
			},
			{
				"SGP",
				new int[4] { 38, 74, 76, 68 }
			},
			{
				"DZA",
				new int[4] { 60, 56, 62, 52 }
			},
			{
				"THA",
				new int[4] { 54, 54, 52, 60 }
			},
			{
				"MYS",
				new int[4] { 46, 58, 52, 60 }
			},
			{
				"MEX",
				new int[4] { 47, 39, 34, 66 }
			},
			{
				"ARG",
				new int[4] { 42, 40, 36, 55 }
			},
			{
				"ZAF",
				new int[4] { 42, 42, 40, 55 }
			},
			{
				"IRQ",
				new int[4] { 41, 40, 41, 39 }
			},
			{
				"QAT",
				new int[4] { 26, 66, 59, 53 }
			},
			{
				"KWT",
				new int[4] { 28, 58, 57, 50 }
			},
			{
				"OMN",
				new int[4] { 30, 48, 43, 46 }
			},
			{
				"JOR",
				new int[4] { 32, 47, 43, 40 }
			},
			{
				"BHR",
				new int[4] { 20, 49, 45, 40 }
			},
			{
				"YEM",
				new int[4] { 27, 16, 36, 18 }
			}
		};

		private static readonly int[] Global = new int[4] { 85, 85, 85, 85 };

		private static readonly int[] Major = new int[4] { 65, 65, 65, 65 };

		private static readonly int[] Regional = new int[4] { 45, 45, 45, 45 };

		private static readonly int[] Standard = new int[4] { 20, 20, 20, 20 };

		private static readonly Dictionary<string, int> Ranks = BuildRanks();

		private static Dictionary<string, int> BuildRanks()
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			GeopoliticsCountryData[] countries = GeopoliticsBaseline.Countries;
			for (int i = 0; i < countries.Length; i++)
			{
				GeopoliticsCountryData country = countries[i];
				int num = 1;
				int num2 = Score(country);
				GeopoliticsCountryData[] countries2 = GeopoliticsBaseline.Countries;
				for (int j = 0; j < countries2.Length; j++)
				{
					if (Score(countries2[j]) > num2)
					{
						num++;
					}
				}
				dictionary[country.Id] = num;
			}
			return dictionary;
		}

		internal static int[] Get(GeopoliticsCountryData country)
		{
			if (Profiles.TryGetValue(country.Id, out var value))
			{
				return value;
			}
			return country.Tier switch
			{
				"global" => Global, 
				"major" => Major, 
				"regional" => Regional, 
				_ => Standard, 
			};
		}

		internal static int Score(GeopoliticsCountryData country)
		{
			int[] array = Get(country);
			return array[0] * 25 + array[1] * 30 + array[2] * 30 + array[3] * 15;
		}

		internal static int Rank(GeopoliticsCountryData country)
		{
			if (!Ranks.TryGetValue(country.Id, out var value))
			{
				return 0;
			}
			return value;
		}

		internal static bool HasProfile(string id)
		{
			return Profiles.ContainsKey(id);
		}
	}
}
