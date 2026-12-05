using System;
using System.Collections.Generic;

namespace WarSkylinesII.Strategic
{
	public static class NationRegistry
	{
		private static readonly Dictionary<string, NationProfile> Profiles;

		private static readonly List<string> Ids;

		private static readonly HashSet<string> NonActorIds;

		public static IReadOnlyList<string> AllIds => Ids;

		static NationRegistry()
		{
			Profiles = new Dictionary<string, NationProfile>(StringComparer.OrdinalIgnoreCase);
			Ids = new List<string>();
			NonActorIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ATA", "FLK", "ATF", "GRL", "NCL", "PRI", "NCY", "SML", "ESH" };
			Register("AFG", "Afghanistan", "Asia");
			Register("ALB", "Albania", "Europe");
			Register("DZA", "Algeria", "Africa");
			Register("AGO", "Angola", "Africa");
			Register("ATA", "Antarctica", "Antarctica");
			Register("ARG", "Argentina", "South America");
			Register("ARM", "Armenia", "Asia");
			Register("AUS", "Australia", "Oceania");
			Register("AUT", "Austria", "Europe");
			Register("AZE", "Azerbaijan", "Asia");
			Register("BHS", "Bahamas", "North America");
			Register("BGD", "Bangladesh", "Asia");
			Register("BLR", "Belarus", "Europe");
			Register("BEL", "Belgium", "Europe");
			Register("BLZ", "Belize", "North America");
			Register("BEN", "Benin", "Africa");
			Register("BTN", "Bhutan", "Asia");
			Register("BOL", "Bolivia", "South America");
			Register("BIH", "Bosnia and Herzegovina", "Europe");
			Register("BWA", "Botswana", "Africa");
			Register("BRA", "Brazil", "South America");
			Register("BRN", "Brunei", "Asia");
			Register("BGR", "Bulgaria", "Europe");
			Register("BFA", "Burkina Faso", "Africa");
			Register("BDI", "Burundi", "Africa");
			Register("KHM", "Cambodia", "Asia");
			Register("CMR", "Cameroon", "Africa");
			Register("CAN", "Canada", "North America");
			Register("CAF", "Central African Republic", "Africa");
			Register("TCD", "Chad", "Africa");
			Register("CHL", "Chile", "South America");
			Register("CHN", "China", "Asia");
			Register("COL", "Colombia", "South America");
			Register("CRI", "Costa Rica", "North America");
			Register("HRV", "Croatia", "Europe");
			Register("CUB", "Cuba", "North America");
			Register("CYP", "Cyprus", "Asia");
			Register("CZE", "Czechia", "Europe");
			Register("CIV", "Côte d'Ivoire", "Africa");
			Register("COD", "DR Congo", "Africa");
			Register("DNK", "Denmark", "Europe");
			Register("DJI", "Djibouti", "Africa");
			Register("DOM", "Dominican Republic", "North America");
			Register("ECU", "Ecuador", "South America");
			Register("EGY", "Egypt", "Africa");
			Register("SLV", "El Salvador", "North America");
			Register("GNQ", "Equatorial Guinea", "Africa");
			Register("ERI", "Eritrea", "Africa");
			Register("EST", "Estonia", "Europe");
			Register("SWZ", "Eswatini", "Africa");
			Register("ETH", "Ethiopia", "Africa");
			Register("FLK", "Falkland Is.", "South America");
			Register("FJI", "Fiji", "Oceania");
			Register("FIN", "Finland", "Europe");
			Register("ATF", "Fr. S. Antarctic Lands", "Seven seas (open ocean)");
			Register("FRA", "France", "Europe");
			Register("GAB", "Gabon", "Africa");
			Register("GMB", "Gambia", "Africa");
			Register("GEO", "Georgia", "Asia");
			Register("DEU", "Germany", "Europe");
			Register("GHA", "Ghana", "Africa");
			Register("GRC", "Greece", "Europe");
			Register("GRL", "Greenland", "North America");
			Register("GTM", "Guatemala", "North America");
			Register("GIN", "Guinea", "Africa");
			Register("GNB", "Guinea-Bissau", "Africa");
			Register("GUY", "Guyana", "South America");
			Register("HTI", "Haiti", "North America");
			Register("HND", "Honduras", "North America");
			Register("HUN", "Hungary", "Europe");
			Register("ISL", "Iceland", "Europe");
			Register("IND", "India", "Asia");
			Register("IDN", "Indonesia", "Asia");
			Register("IRN", "Iran", "Asia");
			Register("IRQ", "Iraq", "Asia");
			Register("IRL", "Ireland", "Europe");
			Register("ISR", "Israel", "Asia");
			Register("ITA", "Italy", "Europe");
			Register("JAM", "Jamaica", "North America");
			Register("JPN", "Japan", "Asia");
			Register("JOR", "Jordan", "Asia");
			Register("KAZ", "Kazakhstan", "Asia");
			Register("KEN", "Kenya", "Africa");
			Register("XKX", "Kosovo", "Europe");
			Register("KWT", "Kuwait", "Asia");
			Register("KGZ", "Kyrgyzstan", "Asia");
			Register("LAO", "Laos", "Asia");
			Register("LVA", "Latvia", "Europe");
			Register("LBN", "Lebanon", "Asia");
			Register("LSO", "Lesotho", "Africa");
			Register("LBR", "Liberia", "Africa");
			Register("LBY", "Libya", "Africa");
			Register("LTU", "Lithuania", "Europe");
			Register("LUX", "Luxembourg", "Europe");
			Register("MDG", "Madagascar", "Africa");
			Register("MWI", "Malawi", "Africa");
			Register("MYS", "Malaysia", "Asia");
			Register("MLI", "Mali", "Africa");
			Register("MRT", "Mauritania", "Africa");
			Register("MEX", "Mexico", "North America");
			Register("MDA", "Moldova", "Europe");
			Register("MNG", "Mongolia", "Asia");
			Register("MNE", "Montenegro", "Europe");
			Register("MAR", "Morocco", "Africa");
			Register("MOZ", "Mozambique", "Africa");
			Register("MMR", "Myanmar", "Asia");
			Register("NAM", "Namibia", "Africa");
			Register("NPL", "Nepal", "Asia");
			Register("NLD", "Netherlands", "Europe");
			Register("NCL", "New Caledonia", "Oceania");
			Register("NZL", "New Zealand", "Oceania");
			Register("NIC", "Nicaragua", "North America");
			Register("NER", "Niger", "Africa");
			Register("NGA", "Nigeria", "Africa");
			Register("PRK", "North Korea", "Asia");
			Register("MKD", "North Macedonia", "Europe");
			Register("NCY", "Northern Cyprus", "Asia");
			Register("NOR", "Norway", "Europe");
			Register("OMN", "Oman", "Asia");
			Register("PAK", "Pakistan", "Asia");
			Register("PSE", "Palestine", "Asia");
			Register("PAN", "Panama", "North America");
			Register("PNG", "Papua New Guinea", "Oceania");
			Register("PRY", "Paraguay", "South America");
			Register("PER", "Peru", "South America");
			Register("PHL", "Philippines", "Asia");
			Register("POL", "Poland", "Europe");
			Register("PRT", "Portugal", "Europe");
			Register("PRI", "Puerto Rico", "North America");
			Register("QAT", "Qatar", "Asia");
			Register("COG", "Republic of the Congo", "Africa");
			Register("ROU", "Romania", "Europe");
			Register("RUS", "Russia", "Europe");
			Register("RWA", "Rwanda", "Africa");
			Register("SAU", "Saudi Arabia", "Asia");
			Register("SEN", "Senegal", "Africa");
			Register("SRB", "Serbia", "Europe");
			Register("SLE", "Sierra Leone", "Africa");
			Register("SVK", "Slovakia", "Europe");
			Register("SVN", "Slovenia", "Europe");
			Register("SLB", "Solomon Islands", "Oceania");
			Register("SOM", "Somalia", "Africa");
			Register("SML", "Somaliland", "Africa");
			Register("ZAF", "South Africa", "Africa");
			Register("KOR", "South Korea", "Asia");
			Register("SSD", "South Sudan", "Africa");
			Register("ESP", "Spain", "Europe");
			Register("LKA", "Sri Lanka", "Asia");
			Register("SDN", "Sudan", "Africa");
			Register("SUR", "Suriname", "South America");
			Register("SWE", "Sweden", "Europe");
			Register("CHE", "Switzerland", "Europe");
			Register("SYR", "Syria", "Asia");
			Register("TWN", "Taiwan", "Asia");
			Register("TJK", "Tajikistan", "Asia");
			Register("TZA", "Tanzania", "Africa");
			Register("THA", "Thailand", "Asia");
			Register("TLS", "Timor-Leste", "Asia");
			Register("TGO", "Togo", "Africa");
			Register("TTO", "Trinidad and Tobago", "North America");
			Register("TUN", "Tunisia", "Africa");
			Register("TUR", "Turkey", "Asia");
			Register("TKM", "Turkmenistan", "Asia");
			Register("UGA", "Uganda", "Africa");
			Register("UKR", "Ukraine", "Europe");
			Register("ARE", "United Arab Emirates", "Asia");
			Register("GBR", "United Kingdom", "Europe");
			Register("USA", "United States", "North America");
			Register("URY", "Uruguay", "South America");
			Register("UZB", "Uzbekistan", "Asia");
			Register("VUT", "Vanuatu", "Oceania");
			Register("VEN", "Venezuela", "South America");
			Register("VNM", "Vietnam", "Asia");
			Register("ESH", "Western Sahara", "Africa");
			Register("YEM", "Yemen", "Asia");
			Register("ZMB", "Zambia", "Africa");
			Register("ZWE", "Zimbabwe", "Africa");
			Register("AND", "Andorra", "Europe");
			Register("ATG", "Antigua and Barbuda", "North America");
			Register("BHR", "Bahrain", "Asia");
			Register("BRB", "Barbados", "North America");
			Register("CPV", "Cabo Verde", "Africa");
			Register("COM", "Comoros", "Africa");
			Register("DMA", "Dominica", "North America");
			Register("GRD", "Grenada", "North America");
			Register("VAT", "Holy See", "Europe");
			Register("KIR", "Kiribati", "Oceania");
			Register("LIE", "Liechtenstein", "Europe");
			Register("MDV", "Maldives", "Asia");
			Register("MLT", "Malta", "Europe");
			Register("MHL", "Marshall Islands", "Oceania");
			Register("MUS", "Mauritius", "Africa");
			Register("FSM", "Micronesia", "Oceania");
			Register("MCO", "Monaco", "Europe");
			Register("NRU", "Nauru", "Oceania");
			Register("PLW", "Palau", "Oceania");
			Register("KNA", "Saint Kitts and Nevis", "North America");
			Register("LCA", "Saint Lucia", "North America");
			Register("VCT", "Saint Vincent and the Grenadines", "North America");
			Register("WSM", "Samoa", "Oceania");
			Register("SMR", "San Marino", "Europe");
			Register("STP", "Sao Tome and Principe", "Africa");
			Register("SYC", "Seychelles", "Africa");
			Register("SGP", "Singapore", "Asia");
			Register("TON", "Tonga", "Oceania");
			Register("TUV", "Tuvalu", "Oceania");
		}

		private static void Register(string id, string name, string continent)
		{
			if (!string.IsNullOrWhiteSpace(id) && !Profiles.ContainsKey(id))
			{
				Profiles[id] = new NationProfile
				{
					Id = id,
					DisplayName = name,
					Continent = continent
				};
				Ids.Add(id);
			}
		}

		public static bool TryGet(string id, out NationProfile profile)
		{
			return Profiles.TryGetValue(id ?? string.Empty, out profile);
		}

		public static bool IsStrategicActor(string id)
		{
			if (!string.IsNullOrWhiteSpace(id) && Profiles.ContainsKey(id))
			{
				return !NonActorIds.Contains(id);
			}
			return false;
		}

		public static int PackCode(string id)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				return 0;
			}
			string text = id.Trim().ToUpperInvariant();
			if (text.Length < 3)
			{
				return 0;
			}
			return (int)(((uint)text[0] << 16) | ((uint)text[1] << 8) | text[2]);
		}

		public static string UnpackCode(int code)
		{
			if (code == 0)
			{
				return string.Empty;
			}
			char c = (char)((code >> 16) & 0xFF);
			char c2 = (char)((code >> 8) & 0xFF);
			char c3 = (char)(code & 0xFF);
			return new string(new char[3] { c, c2, c3 });
		}
	}
}
