using System;
using System.Collections.Generic;

namespace WarSkylinesII.Strategic
{
	internal static class StrategicNationLaunchRegistry
	{
		private static readonly Dictionary<string, StrategicNationLaunchPoints> Points = new Dictionary<string, StrategicNationLaunchPoints>(StringComparer.OrdinalIgnoreCase)
		{
			{
				"AFG",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(34.47363f, 65.2401f), new StrategicGeoPoint(32.351048f, 65.531784f), new StrategicGeoPoint(34.08362f, 65.27096f))
			},
			{
				"ALB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(39.76995f, 20.279083f), new StrategicGeoPoint(41.491974f, 20.084555f), new StrategicGeoPoint(40.78706f, 20.609636f))
			},
			{
				"DZA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(28.546143f, 1.030661f), new StrategicGeoPoint(26.200575f, -0.907642f), new StrategicGeoPoint(28.875826f, 1.362255f))
			},
			{
				"AGO",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-12.345901f, 19.06383f), new StrategicGeoPoint(-9.940776f, 17.808237f), new StrategicGeoPoint(-12.819034f, 19.268906f))
			},
			{
				"ATA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-78.36643f, 79.12761f), new StrategicGeoPoint(-76.30803f, 64.907585f), new StrategicGeoPoint(-77.87063f, 76.38793f))
			},
			{
				"ARG",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-37.005985f, -63.47832f), new StrategicGeoPoint(-38.092045f, -66.20637f), new StrategicGeoPoint(-35.735577f, -60.470978f))
			},
			{
				"ARM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(40.392258f, 44.061207f), new StrategicGeoPoint(39.26792f, 46.4649f), new StrategicGeoPoint(40.11566f, 44.71682f))
			},
			{
				"AUS",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-23.880432f, 135.71121f), new StrategicGeoPoint(-26.196415f, 129.73918f), new StrategicGeoPoint(-24.075018f, 135.01009f))
			},
			{
				"AUT",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(47.34763f, 10.823511f), new StrategicGeoPoint(48.385017f, 15.393131f), new StrategicGeoPoint(47.82657f, 14.184725f))
			},
			{
				"AZE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(39.58958f, 48.522743f), new StrategicGeoPoint(40.86383f, 46.162804f), new StrategicGeoPoint(40.45413f, 47.595436f))
			},
			{
				"BHS",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(26.685f, -78.396f), new StrategicGeoPoint(26.685f, -78.396f), new StrategicGeoPoint(26.769304f, -77.5686f))
			},
			{
				"BGD",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(22.076057f, 92.469604f), new StrategicGeoPoint(24.515892f, 88.27412f), new StrategicGeoPoint(23.170378f, 90.515594f))
			},
			{
				"BLR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(53.77313f, 26.287426f), new StrategicGeoPoint(53.576347f, 31.26322f), new StrategicGeoPoint(53.72358f, 27.196154f))
			},
			{
				"BEL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(50.83199f, 4.73219f), new StrategicGeoPoint(50.58f, 4.737f), new StrategicGeoPoint(51.286552f, 4.669527f))
			},
			{
				"BLZ",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(17.23162f, -89.14552f), new StrategicGeoPoint(17.395723f, -88.25456f), new StrategicGeoPoint(16.745424f, -88.5316f))
			},
			{
				"BEN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(10.483617f, 3.425075f), new StrategicGeoPoint(9.697955f, 2.912729f), new StrategicGeoPoint(9.258339f, 3.004947f))
			},
			{
				"BTN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(27.004793f, 90.16829f), new StrategicGeoPoint(27.102398f, 90.0713f), new StrategicGeoPoint(27.225262f, 91.99634f))
			},
			{
				"BOL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-17.237143f, -64.93872f), new StrategicGeoPoint(-16.144348f, -63.22793f), new StrategicGeoPoint(-17.461292f, -65.40658f))
			},
			{
				"BIH",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(44.067184f, 18.56519f), new StrategicGeoPoint(44.42695f, 16.774002f), new StrategicGeoPoint(42.88697f, 18.01749f))
			},
			{
				"BWA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-22.884575f, 23.879604f), new StrategicGeoPoint(-20.75257f, 26.24368f), new StrategicGeoPoint(-23.189995f, 23.51291f))
			},
			{
				"BRA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-12.34547f, -50.76259f), new StrategicGeoPoint(-14.300496f, -49.55382f), new StrategicGeoPoint(-12.725765f, -50.612206f))
			},
			{
				"BRN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(4.713f, 114.893f), new StrategicGeoPoint(4.713f, 114.893f), new StrategicGeoPoint(4.713f, 114.893f))
			},
			{
				"BGR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(42.84749f, 24.708878f), new StrategicGeoPoint(42.65281f, 24.691195f), new StrategicGeoPoint(43.22332f, 27.79889f))
			},
			{
				"BFA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(11.909954f, -0.604081f), new StrategicGeoPoint(12.788082f, -2.520281f), new StrategicGeoPoint(13.177542f, -1.620224f))
			},
			{
				"BDI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-3.410468f, 30.66569f), new StrategicGeoPoint(-4.311906f, 29.527588f), new StrategicGeoPoint(-3.464f, 29.957f))
			},
			{
				"KHM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(12.61538f, 104.96147f), new StrategicGeoPoint(12.762229f, 107.113174f), new StrategicGeoPoint(12.230056f, 104.87167f))
			},
			{
				"CMR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(8.183213f, 14.033438f), new StrategicGeoPoint(6.702914f, 13.150512f), new StrategicGeoPoint(8.525592f, 14.302067f))
			},
			{
				"CAN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(58.01973f, -103.97421f), new StrategicGeoPoint(55.89368f, -114.62941f), new StrategicGeoPoint(58.26843f, -102.118904f))
			},
			{
				"CAF",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(8.558187f, 21.928602f), new StrategicGeoPoint(5.406302f, 19.246744f), new StrategicGeoPoint(7.087009f, 20.762169f))
			},
			{
				"TCD",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(15.408981f, 19.497665f), new StrategicGeoPoint(15.009271f, 16.486736f), new StrategicGeoPoint(15.36331f, 18.93889f))
			},
			{
				"CHL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-54.24783f, -71.098335f), new StrategicGeoPoint(-53.42284f, -73.690315f), new StrategicGeoPoint(-53.674145f, -71.18288f))
			},
			{
				"CHN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(37.440178f, 100.77633f), new StrategicGeoPoint(35.792694f, 95.97671f), new StrategicGeoPoint(37.22568f, 100.00169f))
			},
			{
				"COL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(3.793946f, -72.73837f), new StrategicGeoPoint(5.200952f, -70.51294f), new StrategicGeoPoint(3.539289f, -73.15043f))
			},
			{
				"CRI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(8.591418f, -83.218796f), new StrategicGeoPoint(9.962444f, -83.167946f), new StrategicGeoPoint(9.670111f, -83.24016f))
			},
			{
				"HRV",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(43.11798f, 17.32172f), new StrategicGeoPoint(44.919968f, 15.109462f), new StrategicGeoPoint(43.473457f, 16.992504f))
			},
			{
				"CUB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(21.093744f, -78.20448f), new StrategicGeoPoint(21.065687f, -77.24593f), new StrategicGeoPoint(21.708893f, -78.17244f))
			},
			{
				"CYP",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(34.98938f, 33.976402f), new StrategicGeoPoint(34.84f, 33.033f), new StrategicGeoPoint(35.008747f, 33.967007f))
			},
			{
				"CZE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(49.925488f, 16.276278f), new StrategicGeoPoint(49.200733f, 13.186635f), new StrategicGeoPoint(48.892166f, 16.746857f))
			},
			{
				"CIV",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(7.239978f, -5.102534f), new StrategicGeoPoint(6.134045f, -5.388409f), new StrategicGeoPoint(6.985475f, -4.686829f))
			},
			{
				"COD",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-2.933771f, 24.324648f), new StrategicGeoPoint(-4.915993f, 20.881325f), new StrategicGeoPoint(-2.742718f, 24.808243f))
			},
			{
				"DNK",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(56.352528f, 8.833854f), new StrategicGeoPoint(56.308617f, 10.091027f), new StrategicGeoPoint(55.913017f, 9.288734f))
			},
			{
				"DJI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(12.152395f, 43.003693f), new StrategicGeoPoint(11.564927f, 41.81303f), new StrategicGeoPoint(12.137663f, 43.018063f))
			},
			{
				"DOM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(19.207054f, -69.55026f), new StrategicGeoPoint(18.691992f, -71.64374f), new StrategicGeoPoint(18.525946f, -70.395805f))
			},
			{
				"ECU",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-3.030381f, -78.95502f), new StrategicGeoPoint(-0.038949f, -77.5006f), new StrategicGeoPoint(-2.677652f, -78.71662f))
			},
			{
				"EGY",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(26.599026f, 29.193066f), new StrategicGeoPoint(27.629461f, 29.741644f), new StrategicGeoPoint(24.996521f, 28.351973f))
			},
			{
				"SLV",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(13.506093f, -89.022f), new StrategicGeoPoint(13.30529f, -87.969925f), new StrategicGeoPoint(13.187907f, -88.12648f))
			},
			{
				"GNQ",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(1.847861f, 11.062727f), new StrategicGeoPoint(2.094237f, 10.696965f), new StrategicGeoPoint(1.711f, 10.377f))
			},
			{
				"ERI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(15.70771f, 39.25203f), new StrategicGeoPoint(15.760369f, 38.48286f), new StrategicGeoPoint(15.419866f, 38.743664f))
			},
			{
				"EST",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(58.354877f, 24.620413f), new StrategicGeoPoint(59.33514f, 27.948168f), new StrategicGeoPoint(58.3355f, 26.852903f))
			},
			{
				"SWZ",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-26.566f, 31.36f), new StrategicGeoPoint(-26.566f, 31.36f), new StrategicGeoPoint(-27.009272f, 31.45062f))
			},
			{
				"ETH",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(11.09053f, 37.69319f), new StrategicGeoPoint(9.135504f, 38.8815f), new StrategicGeoPoint(10.710235f, 37.84103f))
			},
			{
				"FLK",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-51.155388f, -58.626385f), new StrategicGeoPoint(-51.25146f, -58.575047f), new StrategicGeoPoint(-52.016144f, -58.68054f))
			},
			{
				"FJI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-17.938f, 177.976f), new StrategicGeoPoint(-17.938f, 177.976f), new StrategicGeoPoint(-17.938f, 177.976f))
			},
			{
				"FIN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(65.11531f, 28.816961f), new StrategicGeoPoint(66.90664f, 25.718601f), new StrategicGeoPoint(65.240875f, 26.324785f))
			},
			{
				"ATF",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-49.154f, 69.647f), new StrategicGeoPoint(-49.154f, 69.647f), new StrategicGeoPoint(-49.154f, 69.647f))
			},
			{
				"FRA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(49.719513f, 4.302705f), new StrategicGeoPoint(46.29151f, 1.700454f), new StrategicGeoPoint(49.213074f, 3.721302f))
			},
			{
				"GAB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-2.232201f, 10.386964f), new StrategicGeoPoint(-0.068562f, 12.510407f), new StrategicGeoPoint(-2.51679f, 10.006712f))
			},
			{
				"GMB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(13.402f, -16.042f), new StrategicGeoPoint(13.535984f, -15.63176f), new StrategicGeoPoint(13.472966f, -14.385382f))
			},
			{
				"GEO",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(42.813488f, 42.36307f), new StrategicGeoPoint(42.250854f, 42.154594f), new StrategicGeoPoint(42.073826f, 43.181053f))
			},
			{
				"DEU",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(51.466724f, 11.570103f), new StrategicGeoPoint(50.48837f, 12.805528f), new StrategicGeoPoint(51.46249f, 12.4409f))
			},
			{
				"GHA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(8.042496f, -0.932131f), new StrategicGeoPoint(6.173633f, -2.363271f), new StrategicGeoPoint(8.383023f, -0.664335f))
			},
			{
				"GRC",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(39.561462f, 20.988533f), new StrategicGeoPoint(39.16089f, 20.627285f), new StrategicGeoPoint(37.016636f, 21.74156f))
			},
			{
				"GRL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(72.903496f, -30.938343f), new StrategicGeoPoint(71.59561f, -41.221184f), new StrategicGeoPoint(72.76715f, -32.597443f))
			},
			{
				"GTM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(14.451016f, -89.64859f), new StrategicGeoPoint(15.360764f, -89.298096f), new StrategicGeoPoint(14.869417f, -89.91414f))
			},
			{
				"GIN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(9.190474f, -9.468904f), new StrategicGeoPoint(10.265669f, -9.712481f), new StrategicGeoPoint(8.799861f, -9.429871f))
			},
			{
				"GNB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(11.885f, -15.037f), new StrategicGeoPoint(12.193612f, -16.240444f), new StrategicGeoPoint(12.461353f, -15.899019f))
			},
			{
				"GUY",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(4.742524f, -59.321644f), new StrategicGeoPoint(4.425936f, -59.065613f), new StrategicGeoPoint(6.565522f, -58.051796f))
			},
			{
				"HTI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(18.944f, -72.147f), new StrategicGeoPoint(19.455816f, -72.17325f), new StrategicGeoPoint(19.181442f, -71.838524f))
			},
			{
				"HND",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(13.461268f, -87.0732f), new StrategicGeoPoint(15.06437f, -87.27133f), new StrategicGeoPoint(13.068885f, -87.08565f))
			},
			{
				"HUN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(48.078163f, 21.939884f), new StrategicGeoPoint(47.245f, 19.103f), new StrategicGeoPoint(47.18076f, 16.595135f))
			},
			{
				"ISL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(64.44339f, -19.575891f), new StrategicGeoPoint(66.26313f, -15.941172f), new StrategicGeoPoint(64.76976f, -18.871899f))
			},
			{
				"IND",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(23.574947f, 78.59059f), new StrategicGeoPoint(20.989395f, 79.45977f), new StrategicGeoPoint(23.970655f, 78.568474f))
			},
			{
				"IDN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-2.789432f, 114.10604f), new StrategicGeoPoint(0.817196f, 112.97491f), new StrategicGeoPoint(2.540977f, 115.584015f))
			},
			{
				"IRN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(31.667847f, 52.16647f), new StrategicGeoPoint(33.286625f, 56.644768f), new StrategicGeoPoint(31.827774f, 52.75514f))
			},
			{
				"IRQ",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(33.866795f, 41.774105f), new StrategicGeoPoint(32.915524f, 42.653893f), new StrategicGeoPoint(34.224384f, 41.509186f))
			},
			{
				"IRL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(52.684193f, -8.129751f), new StrategicGeoPoint(52.96539f, -7.0122f), new StrategicGeoPoint(53.135605f, -7.984899f))
			},
			{
				"ISR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(31.421f, 34.691f), new StrategicGeoPoint(30.327757f, 34.84667f), new StrategicGeoPoint(31.821121f, 35.015686f))
			},
			{
				"ITA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(43.613228f, 13.296742f), new StrategicGeoPoint(43.73983f, 11.591877f), new StrategicGeoPoint(42.28044f, 11.759993f))
			},
			{
				"JAM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(18.024f, -77.152f), new StrategicGeoPoint(18.024f, -77.152f), new StrategicGeoPoint(18.272173f, -77.08809f))
			},
			{
				"JPN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(35.949596f, 136.95116f), new StrategicGeoPoint(35.483032f, 138.64963f), new StrategicGeoPoint(36.040607f, 137.92532f))
			},
			{
				"JOR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(30.39436f, 36.222466f), new StrategicGeoPoint(31.80711f, 36.319263f), new StrategicGeoPoint(31.632427f, 35.835243f))
			},
			{
				"KAZ",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(48.104073f, 66.83067f), new StrategicGeoPoint(47.90534f, 62.42394f), new StrategicGeoPoint(48.136127f, 67.63945f))
			},
			{
				"KEN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(0.472561f, 36.46384f), new StrategicGeoPoint(0.229946f, 37.938324f), new StrategicGeoPoint(0.593222f, 35.94642f))
			},
			{
				"XKX",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(42.530594f, 20.317457f), new StrategicGeoPoint(42.94586f, 20.695963f), new StrategicGeoPoint(42.960007f, 20.855234f))
			},
			{
				"KWT",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(29.203f, 47.393f), new StrategicGeoPoint(29.219591f, 46.88925f), new StrategicGeoPoint(29.992266f, 47.837708f))
			},
			{
				"KGZ",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(41.912617f, 77.555405f), new StrategicGeoPoint(42.605717f, 73.67116f), new StrategicGeoPoint(41.773678f, 76.87692f))
			},
			{
				"LAO",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(20.120106f, 103.593864f), new StrategicGeoPoint(18.513775f, 103.40655f), new StrategicGeoPoint(19.804312f, 103.24366f))
			},
			{
				"LVA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(56.777107f, 22.062412f), new StrategicGeoPoint(56.01007f, 25.856127f), new StrategicGeoPoint(56.622826f, 25.405994f))
			},
			{
				"LBN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(33.865f, 35.795f), new StrategicGeoPoint(33.865f, 35.795f), new StrategicGeoPoint(34.161957f, 35.98071f))
			},
			{
				"LSO",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-29.501f, 28.244f), new StrategicGeoPoint(-30.078138f, 28.252037f), new StrategicGeoPoint(-29.501f, 28.244f))
			},
			{
				"LBR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(6.651097f, -8.932823f), new StrategicGeoPoint(7.533504f, -10.93189f), new StrategicGeoPoint(6.46354f, -9.411362f))
			},
			{
				"LBY",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(26.11098f, 19.137325f), new StrategicGeoPoint(26.369345f, 16.676062f), new StrategicGeoPoint(25.994333f, 19.719217f))
			},
			{
				"LTU",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(54.596275f, 24.84944f), new StrategicGeoPoint(55.946888f, 22.726906f), new StrategicGeoPoint(55.6649f, 25.382113f))
			},
			{
				"LUX",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(49.716f, 5.964f), new StrategicGeoPoint(49.716f, 5.964f), new StrategicGeoPoint(49.716f, 5.964f))
			},
			{
				"MDG",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-19.183456f, 45.854706f), new StrategicGeoPoint(-18.439009f, 47.019726f), new StrategicGeoPoint(-19.424831f, 45.40271f))
			},
			{
				"MWI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-12.988653f, 34.03386f), new StrategicGeoPoint(-13.383917f, 33.869007f), new StrategicGeoPoint(-13.019853f, 33.95126f))
			},
			{
				"MYS",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(5.153725f, 101.975655f), new StrategicGeoPoint(5.658418f, 101.34338f), new StrategicGeoPoint(4.658291f, 101.97149f))
			},
			{
				"MLI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(19.4433f, -2.524286f), new StrategicGeoPoint(17.42125f, -0.02359f), new StrategicGeoPoint(19.10884f, -2.217818f))
			},
			{
				"MRT",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(21.125986f, -12.544852f), new StrategicGeoPoint(21.230804f, -8.601227f), new StrategicGeoPoint(21.143847f, -13.127175f))
			},
			{
				"MEX",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(23.671017f, -100.68908f), new StrategicGeoPoint(23.588926f, -103.12463f), new StrategicGeoPoint(23.648647f, -100.09519f))
			},
			{
				"MDA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(47.428368f, 27.954845f), new StrategicGeoPoint(47.138f, 28.649f), new StrategicGeoPoint(47.138f, 28.649f))
			},
			{
				"MNG",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(46.75268f, 103.511696f), new StrategicGeoPoint(47.059998f, 108.85667f), new StrategicGeoPoint(46.775726f, 104.304146f))
			},
			{
				"MNE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(43.21094f, 18.739037f), new StrategicGeoPoint(43.256504f, 19.539173f), new StrategicGeoPoint(42.242252f, 19.269567f))
			},
			{
				"MAR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(27.20097f, -11.692246f), new StrategicGeoPoint(28.83746f, -9.538368f), new StrategicGeoPoint(27.471483f, -11.240494f))
			},
			{
				"MOZ",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-18.564041f, 35.76845f), new StrategicGeoPoint(-17.739277f, 36.90652f), new StrategicGeoPoint(-18.462124f, 34.17873f))
			},
			{
				"MMR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(19.321009f, 95.5756f), new StrategicGeoPoint(17.967545f, 96.855f), new StrategicGeoPoint(20.715515f, 94.170334f))
			},
			{
				"NAM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-23.636133f, 17.105711f), new StrategicGeoPoint(-22.029198f, 17.243114f), new StrategicGeoPoint(-25.32664f, 17.036638f))
			},
			{
				"NPL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(28.973606f, 82.196365f), new StrategicGeoPoint(27.916376f, 84.10991f), new StrategicGeoPoint(29.261892f, 81.776215f))
			},
			{
				"NLD",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(52.640156f, 6.495357f), new StrategicGeoPoint(52.48708f, 5.38919f), new StrategicGeoPoint(52.67191f, 6.638317f))
			},
			{
				"NCL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-21.415f, 165.687f), new StrategicGeoPoint(-21.182182f, 165.83087f), new StrategicGeoPoint(-21.415f, 165.687f))
			},
			{
				"NZL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-38.604748f, 176.00467f), new StrategicGeoPoint(-39.5523f, 175.08336f), new StrategicGeoPoint(-39.16864f, 174.37402f))
			},
			{
				"NIC",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(12.907579f, -85.932175f), new StrategicGeoPoint(13.229975f, -85.98771f), new StrategicGeoPoint(12.957128f, -86.48398f))
			},
			{
				"NER",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(16.17142f, 8.532155f), new StrategicGeoPoint(17.909546f, 10.323377f), new StrategicGeoPoint(15.890317f, 8.12925f))
			},
			{
				"NGA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(7.668741f, 5.998676f), new StrategicGeoPoint(9.818632f, 9.272445f), new StrategicGeoPoint(7.453927f, 5.53033f))
			},
			{
				"PRK",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(40.91282f, 127.408714f), new StrategicGeoPoint(39.819973f, 126.32305f), new StrategicGeoPoint(40.85134f, 127.301346f))
			},
			{
				"MKD",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(41.580517f, 21.29024f), new StrategicGeoPoint(41.681f, 21.72f), new StrategicGeoPoint(41.37653f, 20.532932f))
			},
			{
				"NCY",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(35.309f, 33.451f), new StrategicGeoPoint(35.32658f, 33.023148f), new StrategicGeoPoint(35.309f, 33.451f))
			},
			{
				"NOR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(77.46576f, 15.611415f), new StrategicGeoPoint(79.28464f, 13.628405f), new StrategicGeoPoint(79.73867f, 22.107506f))
			},
			{
				"OMN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(19.386782f, 55.089172f), new StrategicGeoPoint(21.733175f, 58.36639f), new StrategicGeoPoint(19.076567f, 54.507217f))
			},
			{
				"PAK",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(30.31743f, 68.22307f), new StrategicGeoPoint(30.463083f, 73.32042f), new StrategicGeoPoint(30.30413f, 68.85301f))
			},
			{
				"PSE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(32.13f, 35.302f), new StrategicGeoPoint(32.13f, 35.302f), new StrategicGeoPoint(32.13f, 35.302f))
			},
			{
				"PAN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(8.428339f, -80.76467f), new StrategicGeoPoint(7.745557f, -80.2525f), new StrategicGeoPoint(8.481898f, -80.12905f))
			},
			{
				"PNG",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-8.104389f, 141.19138f), new StrategicGeoPoint(-6.737461f, 144.56473f), new StrategicGeoPoint(-6.000827f, 141.17448f))
			},
			{
				"PRY",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-23.395367f, -59.1617f), new StrategicGeoPoint(-23.094229f, -59.016376f), new StrategicGeoPoint(-23.617893f, -59.646797f))
			},
			{
				"PER",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-7.94977f, -75.316475f), new StrategicGeoPoint(-11.006927f, -76.49212f), new StrategicGeoPoint(-8.313607f, -75.52268f))
			},
			{
				"PHL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(11.481166f, 122.89994f), new StrategicGeoPoint(7.810809f, 126.04759f), new StrategicGeoPoint(11.305595f, 122.78739f))
			},
			{
				"POL",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(52.143032f, 16.077497f), new StrategicGeoPoint(51.63171f, 23.115232f), new StrategicGeoPoint(52.035328f, 16.92615f))
			},
			{
				"PRT",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(40.15123f, -7.590583f), new StrategicGeoPoint(39.25781f, -8.711476f), new StrategicGeoPoint(40.451443f, -7.137947f))
			},
			{
				"PRI",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(18.301f, -66.445f), new StrategicGeoPoint(18.301f, -66.445f), new StrategicGeoPoint(18.301f, -66.445f))
			},
			{
				"QAT",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(24.576742f, 51.179f), new StrategicGeoPoint(25.040092f, 51.069397f), new StrategicGeoPoint(25.164898f, 50.782333f))
			},
			{
				"COG",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(0.012443f, 17.161352f), new StrategicGeoPoint(-0.667502f, 16.564417f), new StrategicGeoPoint(-0.202928f, 16.707407f))
			},
			{
				"ROU",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(47.290123f, 23.58641f), new StrategicGeoPoint(45.214092f, 24.531635f), new StrategicGeoPoint(47.68194f, 23.51205f))
			},
			{
				"RUS",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(58.34986f, 90.541016f), new StrategicGeoPoint(59.731503f, 88.06327f), new StrategicGeoPoint(57.675655f, 91.54762f))
			},
			{
				"RWA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-1.935037f, 29.682129f), new StrategicGeoPoint(-2.001122f, 30.467293f), new StrategicGeoPoint(-1.918363f, 29.593704f))
			},
			{
				"SAU",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(23.734564f, 46.456787f), new StrategicGeoPoint(24.885006f, 41.957825f), new StrategicGeoPoint(23.918331f, 45.928864f))
			},
			{
				"SEN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(14.512579f, -15.089626f), new StrategicGeoPoint(15.477837f, -15.933194f), new StrategicGeoPoint(14.562128f, -15.645213f))
			},
			{
				"SRB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(45.117313f, 19.58339f), new StrategicGeoPoint(43.827904f, 21.447603f), new StrategicGeoPoint(45.462124f, 19.217348f))
			},
			{
				"SLE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(9.293311f, -12.414139f), new StrategicGeoPoint(8.653358f, -12.173315f), new StrategicGeoPoint(8.417876f, -12.341549f))
			},
			{
				"SVK",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(48.57084f, 18.593792f), new StrategicGeoPoint(48.345673f, 21.807434f), new StrategicGeoPoint(48.49371f, 17.787142f))
			},
			{
				"SVN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(46.127f, 14.732f), new StrategicGeoPoint(46.245064f, 15.460179f), new StrategicGeoPoint(46.127f, 14.732f))
			},
			{
				"SLB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-7.882535f, 159.10054f), new StrategicGeoPoint(-10.722839f, 161.90121f), new StrategicGeoPoint(-7.908144f, 159.02141f))
			},
			{
				"SOM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(6.601666f, 48.191998f), new StrategicGeoPoint(4.440006f, 46.054363f), new StrategicGeoPoint(6.877431f, 48.588303f))
			},
			{
				"SML",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(8.788963f, 47.241966f), new StrategicGeoPoint(9.672689f, 47.39308f), new StrategicGeoPoint(9.883453f, 43.486526f))
			},
			{
				"ZAF",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-28.1326f, 29.702585f), new StrategicGeoPoint(-28.5577f, 23.913982f), new StrategicGeoPoint(-28.358698f, 27.055897f))
			},
			{
				"KOR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(37.33546f, 128.97957f), new StrategicGeoPoint(37.204502f, 127.45608f), new StrategicGeoPoint(36.752083f, 126.39403f))
			},
			{
				"SSD",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(8.349813f, 31.100199f), new StrategicGeoPoint(7.855326f, 27.449677f), new StrategicGeoPoint(8.36437f, 31.653687f))
			},
			{
				"ESP",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(40.313374f, -2.603588f), new StrategicGeoPoint(38.981815f, -5.613559f), new StrategicGeoPoint(40.079983f, -3.170419f))
			},
			{
				"LKA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(7.625959f, 80.80774f), new StrategicGeoPoint(8.096465f, 80.554504f), new StrategicGeoPoint(7.193205f, 80.142624f))
			},
			{
				"SDN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(15.338493f, 29.167933f), new StrategicGeoPoint(15.170522f, 30.717054f), new StrategicGeoPoint(15.5921f, 26.760714f))
			},
			{
				"SUR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(5.316653f, -56.69988f), new StrategicGeoPoint(2.779974f, -55.636623f), new StrategicGeoPoint(5.707576f, -56.77745f))
			},
			{
				"SWE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(62.935253f, 14.029361f), new StrategicGeoPoint(60.44933f, 16.769764f), new StrategicGeoPoint(63.31263f, 13.719365f))
			},
			{
				"CHE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(46.661877f, 7.873283f), new StrategicGeoPoint(46.926727f, 6.871514f), new StrategicGeoPoint(46.45089f, 7.206599f))
			},
			{
				"SYR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(35.027f, 39.883812f), new StrategicGeoPoint(35.04359f, 38.037025f), new StrategicGeoPoint(34.98643f, 40.54441f))
			},
			{
				"TWN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(24.779856f, 121.339806f), new StrategicGeoPoint(23.831877f, 121.527466f), new StrategicGeoPoint(24.83316f, 121.412834f))
			},
			{
				"TJK",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(39.44463f, 69.52107f), new StrategicGeoPoint(37.841377f, 73.27713f), new StrategicGeoPoint(39.17962f, 70.034065f))
			},
			{
				"TZA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-6.541485f, 31.745125f), new StrategicGeoPoint(-6.051313f, 35.38347f), new StrategicGeoPoint(-6.542447f, 31.191902f))
			},
			{
				"THA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(15.019259f, 100.52123f), new StrategicGeoPoint(13.212158f, 102.349075f), new StrategicGeoPoint(14.930691f, 100.46101f))
			},
			{
				"TLS",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-8.958282f, 125.49363f), new StrategicGeoPoint(-8.608332f, 126.236664f), new StrategicGeoPoint(-8.949002f, 125.48515f))
			},
			{
				"TGO",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(6.428487f, 0.890608f), new StrategicGeoPoint(8.873796f, 1.189031f), new StrategicGeoPoint(6.887721f, 0.861837f))
			},
			{
				"TTO",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(10.563f, -61.29f), new StrategicGeoPoint(10.764256f, -61.075733f), new StrategicGeoPoint(10.364421f, -61.509197f))
			},
			{
				"TUN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(33.73047f, 9.813026f), new StrategicGeoPoint(32.697784f, 10.068636f), new StrategicGeoPoint(33.59738f, 10.543244f))
			},
			{
				"TUR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(41.264076f, 35.86412f), new StrategicGeoPoint(38.05296f, 35.418922f), new StrategicGeoPoint(40.77709f, 35.654697f))
			},
			{
				"TKM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(39.72137f, 55.3641f), new StrategicGeoPoint(38.914227f, 59.882774f), new StrategicGeoPoint(39.548965f, 56.00008f))
			},
			{
				"UGA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-0.119683f, 30.976973f), new StrategicGeoPoint(1.588917f, 32.742775f), new StrategicGeoPoint(0.161419f, 31.361572f))
			},
			{
				"UKR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(48.64444f, 29.38807f), new StrategicGeoPoint(48.854595f, 31.64132f), new StrategicGeoPoint(48.60314f, 28.566893f))
			},
			{
				"ARE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(23.539364f, 53.89528f), new StrategicGeoPoint(23.967655f, 54.25046f), new StrategicGeoPoint(23.293793f, 53.428783f))
			},
			{
				"GBR",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(54.181503f, -0.571886f), new StrategicGeoPoint(54.440712f, -6.628986f), new StrategicGeoPoint(54.729717f, -2.777122f))
			},
			{
				"USA",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(36.489986f, -100.1613f), new StrategicGeoPoint(38.782772f, -97.758095f), new StrategicGeoPoint(33.62661f, -103.09948f))
			},
			{
				"URY",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-33.104156f, -54.597565f), new StrategicGeoPoint(-31.964891f, -56.4664f), new StrategicGeoPoint(-33.41032f, -54.19367f))
			},
			{
				"UZB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(41.037174f, 63.391876f), new StrategicGeoPoint(42.124786f, 63.492867f), new StrategicGeoPoint(41.894283f, 64.462135f))
			},
			{
				"VUT",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-15.163f, 166.899f), new StrategicGeoPoint(-15.163f, 166.899f), new StrategicGeoPoint(-15.478171f, 166.7384f))
			},
			{
				"VEN",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(6.347055f, -66.396416f), new StrategicGeoPoint(6.81937f, -62.75151f), new StrategicGeoPoint(6.310326f, -66.94112f))
			},
			{
				"VNM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(13.986205f, 107.751686f), new StrategicGeoPoint(14.351069f, 108.88389f), new StrategicGeoPoint(13.986817f, 107.852936f))
			},
			{
				"ESH",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(23.867012f, -12.967436f), new StrategicGeoPoint(24.599464f, -12.186299f), new StrategicGeoPoint(23.993158f, -12.11659f))
			},
			{
				"YEM",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(15.093791f, 49.351173f), new StrategicGeoPoint(16.136097f, 46.67017f), new StrategicGeoPoint(17.610756f, 48.265526f))
			},
			{
				"ZMB",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-13.818389f, 22.312284f), new StrategicGeoPoint(-12.640398f, 27.299154f), new StrategicGeoPoint(-13.248746f, 24.582994f))
			},
			{
				"ZWE",
				new StrategicNationLaunchPoints(new StrategicGeoPoint(-18.755829f, 29.38628f), new StrategicGeoPoint(-20.833677f, 28.701492f), new StrategicGeoPoint(-18.37584f, 29.518133f))
			}
		};

		public static bool TryGet(int nationCode, out StrategicNationLaunchPoints points)
		{
			return Points.TryGetValue(NationRegistry.UnpackCode(nationCode), out points);
		}

		public static StrategicGeoPoint ResolveAircraftPosition(int nationCode, long minuteKey)
		{
			if (!TryGet(nationCode, out var points))
			{
				return new StrategicGeoPoint(0f, 0f);
			}
			long num = minuteKey % 120;
			if (num < 0)
			{
				num += 120;
			}
			float num2 = (float)num / 120f;
			float num3 = ((num2 < 0.5f) ? (num2 * 2f) : ((1f - num2) * 2f));
			return new StrategicGeoPoint(points.AirBase.Latitude + (points.MissileBattery.Latitude - points.AirBase.Latitude) * num3, points.AirBase.Longitude + (points.MissileBattery.Longitude - points.AirBase.Longitude) * num3);
		}

		public static double DistanceKm(float lat1, float lon1, float lat2, float lon2)
		{
			double d = (double)lat1 * (Math.PI / 180.0);
			double d2 = (double)lat2 * (Math.PI / 180.0);
			double num = (double)(lat2 - lat1) * (Math.PI / 180.0);
			double num2 = (double)(lon2 - lon1) * (Math.PI / 180.0);
			double val = Math.Sin(num * 0.5) * Math.Sin(num * 0.5) + Math.Cos(d) * Math.Cos(d2) * Math.Sin(num2 * 0.5) * Math.Sin(num2 * 0.5);
			val = Math.Max(0.0, Math.Min(1.0, val));
			return 12742.0 * Math.Asin(Math.Sqrt(val));
		}
	}
}
