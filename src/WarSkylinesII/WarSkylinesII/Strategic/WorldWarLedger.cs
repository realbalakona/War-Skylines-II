using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class WorldWarLedger
	{
		internal const long TurnMinutes = 360L;

		private static string[] Members(string text)
		{
			return (from x in (text ?? "").Split('|')
				where x.Length == 3
				select x).Distinct().ToArray();
		}

		internal static List<WorldWarDefinition> Definitions(EntityManager em, Entity city, in WarSavePreferences p, long now)
		{
			List<WorldWarDefinition> list = new List<WorldWarDefinition>();
			string home = CityStateDiplomacy.Home(in p);
			if (p.StrategicWorldEnabled == 0 || p.StrategicSetupCompleted == 0)
			{
				return list;
			}
			long num = ((p.StrategicWorldEpochMinute > 1) ? p.StrategicWorldEpochMinute : now);
			if (p.GeopoliticsMode == 0)
			{
				DateTime date = StoryCoalitionService.StoryDate(p, now);
				WarStoryCoalition warStoryCoalition = StoryCoalitionService.Load(em, city);
				StoryConflict[] conflicts = StoryCampaignCatalog.Conflicts;
				foreach (StoryConflict storyConflict in conflicts)
				{
					if (!StoryBranchService.AtWar(em, city, storyConflict, date))
					{
						continue;
					}
					List<string> list2 = StoryBranchService.SideMembers(em, city, storyConflict, sideA: true).ToList();
					List<string> list3 = StoryBranchService.SideMembers(em, city, storyConflict, sideA: false).ToList();
					bool flag = StoryBranchService.IsParticipant(em, city, storyConflict) || list2.Contains(home) || list3.Contains(home);
					if (flag && !list2.Contains(home) && !list3.Contains(home))
					{
						string[] array = warStoryCoalition.Allies.ToString().Split('|');
						if (list2.Any(array.Contains))
						{
							list2.Add(home);
						}
						else if (list3.Any(array.Contains))
						{
							list3.Add(home);
						}
					}
					list.Add(new WorldWarDefinition
					{
						Id = "story_" + storyConflict.Id,
						Name = storyConflict.Name,
						A = list2.ToArray(),
						B = list3.ToArray(),
						Start = num + storyConflict.Order % 3 * 1440,
						PlayerInvolved = flag,
						Branch = StoryBranchService.Route(em, city, storyConflict),
						Goal = StoryBranchService.Stakes[storyConflict.Order],
						Summary = storyConflict.Premise
					});
				}
			}
			else
			{
				GeopoliticsConflictData[] conflicts2 = GeopoliticsBaseline.Conflicts;
				for (int i = 0; i < conflicts2.Length; i++)
				{
					GeopoliticsConflictData geopoliticsConflictData = conflicts2[i];
					if (geopoliticsConflictData.Intensity >= 50)
					{
						GeopoliticsUiProjection.DynamicSides(geopoliticsConflictData.Id, out var sideA, out var sideB);
						string[] array2 = Members(sideA);
						string[] array3 = Members(sideB);
						if (array2.Length != 0 && array3.Length != 0)
						{
							list.Add(new WorldWarDefinition
							{
								Id = "dynamic_" + geopoliticsConflictData.Id,
								Name = geopoliticsConflictData.Name,
								A = array2,
								B = array3,
								Start = num,
								PlayerInvolved = (array2.Contains(home) || array3.Contains(home)),
								Branch = "Dynamic",
								Goal = "Limit hostile military pressure in the theater",
								Summary = geopoliticsConflictData.Status
							});
						}
					}
				}
			}
			WarDiplomaticCampaign declared = (em.HasComponent<WarDiplomaticCampaign>(city) ? em.GetComponentData<WarDiplomaticCampaign>(city) : default(WarDiplomaticCampaign));
			string enemy = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			if (enemy.Length == 3 && (p.GeopoliticsMode != 0 || declared.Goal > 0) && CampaignDiplomacy.HasActiveCampaign(em, city, in p, now))
			{
				WorldWarDefinition worldWarDefinition = list.FirstOrDefault((WorldWarDefinition x) => (x.A.Contains(home) && x.B.Contains(enemy)) || (x.B.Contains(home) && x.A.Contains(enemy)));
				if (worldWarDefinition == null)
				{
					int enemyCode = p.StrategicEnemyNationCode;
					IEnumerable<string> second = (from x in DiplomaticAgreements.Load(in p)
						where x.State == 1 && x.Until > now && ((x.Action == "join_war" && declared.SupportEnemy == enemyCode) || (x.Action == "defensive_pact" && declared.Goal == 0)) && x.Pair.Split(':').Contains(home)
						select x.Pair.Split(':').First((string n) => n != home) into n
						where n != enemy && !StoryCoalitionService.IsEnemy(em, city, n)
						select n).Distinct();
					list.Add(new WorldWarDefinition
					{
						Id = "war_" + enemy,
						Name = DiplomacyDispatchCatalog.NationName(home) + "–" + DiplomacyDispatchCatalog.NationName(enemy) + " Conflict",
						A = new string[1] { home }.Concat(second).ToArray(),
						B = new string[1] { enemy },
						Start = ((declared.DeclaredMinute > 0) ? declared.DeclaredMinute : num),
						PlayerInvolved = true,
						Branch = ((declared.Goal > 0) ? "Declared campaign" : "Dynamic"),
						Goal = ((declared.Goal == 2) ? "Contain military pressure" : "Defend sovereignty"),
						Summary = "Military operations between the opposing governments remain active. Negotiations may secure a stand-down."
					});
				}
				else if (declared.Goal > 0)
				{
					worldWarDefinition.Goal = ((declared.Goal == 2) ? "Contain military pressure" : "Defend sovereignty");
				}
			}
			HashSet<string> peacePairs = new HashSet<string>(from x in DiplomaticAgreements.Load(in p)
				where x.State == 1 && x.Until > now && DiplomaticAgreements.IsPeace(x.Action)
				select x.Pair);
			return list.Where((WorldWarDefinition w) => w.A.Any((string a) => w.B.Any((string b) => !peacePairs.Contains(RadarSharingService.Key(a, b))))).ToList();
		}

		internal static List<WorldNationWarRecord> Load(EntityManager em, Entity city)
		{
			city = WarLedgerStorage.World(em, city);
			List<WorldNationWarRecord> list = new List<WorldNationWarRecord>();
			if (!em.HasComponent<WarWorldLedgerState>(city))
			{
				return list;
			}
			string text = em.GetComponentData<WarWorldLedgerState>(city).Data.ToString();
			if (em.HasComponent<WarWorldLedgerOverflow>(city))
			{
				text += em.GetComponentData<WarWorldLedgerOverflow>(city).Data.ToString();
			}
			if (text.Length == 0)
			{
				return list;
			}
			try
			{
				using MemoryStream stream = new MemoryStream(Convert.FromBase64String(text));
				using DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress);
				using MemoryStream memoryStream = new MemoryStream();
				byte[] array = new byte[2048];
				int num;
				while ((num = deflateStream.Read(array, 0, array.Length)) > 0)
				{
					if (memoryStream.Length + num > 48000)
					{
						return list;
					}
					memoryStream.Write(array, 0, num);
				}
				string[] array2 = Encoding.UTF8.GetString(memoryStream.ToArray()).Split('\n');
				for (int i = 0; i < array2.Length; i++)
				{
					string[] array3 = array2[i].Split(',');
					if (array3.Length == 8 && long.TryParse(array3[2], out var result) && int.TryParse(array3[3], out var result2) && int.TryParse(array3[4], out var result3) && long.TryParse(array3[5], out var result4) && int.TryParse(array3[6], out var result5) && int.TryParse(array3[7], out var result6))
					{
						list.Add(new WorldNationWarRecord
						{
							War = array3[0],
							Code = array3[1],
							Start = result,
							Strikes = Math.Max(0, result2),
							Hits = Math.Max(0, result3),
							Damage = Math.Max(0L, result4),
							Casualties = Math.Max(0, result5),
							Lost = Math.Max(0, result6)
						});
						if (list.Count >= 128)
						{
							break;
						}
					}
				}
			}
			catch
			{
				return new List<WorldNationWarRecord>();
			}
			return list;
		}

		private static void Store(EntityManager em, Entity city, List<WorldNationWarRecord> records, long now)
		{
			Entity entity = city;
			city = WarLedgerStorage.World(em, city, create: true);
			string s = string.Join("\n", from x in records.Take(128)
				select string.Join(",", x.War, x.Code, x.Start, x.Strikes, x.Hits, x.Damage, x.Casualties, x.Lost));
			string text;
			using (MemoryStream memoryStream = new MemoryStream())
			{
				using (DeflateStream deflateStream = new DeflateStream(memoryStream, CompressionLevel.Optimal, leaveOpen: true))
				{
					byte[] bytes = Encoding.UTF8.GetBytes(s);
					deflateStream.Write(bytes, 0, bytes.Length);
				}
				text = Convert.ToBase64String(memoryStream.ToArray());
			}
			if (text.Length > 7600)
			{
				throw new InvalidOperationException("World war ledger exceeded its bounded storage.");
			}
			if (!em.HasComponent<WarWorldLedgerState>(city))
			{
				em.AddComponent<WarWorldLedgerState>(city);
			}
			em.SetComponentData(city, new WarWorldLedgerState
			{
				LastTurn = now,
				Data = new FixedString4096Bytes(text.Substring(0, Math.Min(3800, text.Length)))
			});
			if (text.Length > 3800 || em.HasComponent<WarWorldLedgerOverflow>(city))
			{
				if (!em.HasComponent<WarWorldLedgerOverflow>(city))
				{
					em.AddComponent<WarWorldLedgerOverflow>(city);
				}
				em.SetComponentData(city, new WarWorldLedgerOverflow
				{
					Data = new FixedString4096Bytes((text.Length > 3800) ? text.Substring(3800) : "")
				});
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(entity);
			componentData.GeopoliticsRevision++;
			em.SetComponentData(entity, componentData);
			UiTelemetryRevision.MarkPersistence();
		}

		private static WorldNationWarRecord Ensure(List<WorldNationWarRecord> records, string war, string code, long now)
		{
			WorldNationWarRecord worldNationWarRecord = records.FirstOrDefault((WorldNationWarRecord x) => x.War == war && x.Code == code);
			if (worldNationWarRecord != null)
			{
				return worldNationWarRecord;
			}
			worldNationWarRecord = new WorldNationWarRecord
			{
				War = war,
				Code = code,
				Start = now
			};
			records.Add(worldNationWarRecord);
			return worldNationWarRecord;
		}

		internal static int Strength(string code)
		{
			if (!GeopoliticsBaseline.TryGetCountry(code, out var data))
			{
				return 2000;
			}
			return GeopoliticsMilitaryAssessment.Score(data);
		}

		internal static int Exhaustion(WorldNationWarRecord r, long now)
		{
			if (r == null)
			{
				return 0;
			}
			double num = Math.Max(1000, Strength(r.Code));
			return (int)Math.Min(100.0, (double)r.Casualties * 100.0 / num + (double)r.Damage / (num * 1000.0) + (double)r.Lost * 10.0 / (double)Math.Max(1, r.Strikes) + Math.Min(25.0, (double)Math.Max(0L, now - r.Start) / 1440.0 * 0.5));
		}

		private static uint Seed(string text)
		{
			uint num = 2166136261u;
			foreach (char c in text)
			{
				num = (num ^ c) * 16777619;
			}
			return num;
		}

		internal static WorldOperationSupport Support(string code, string[] coalition, IEnumerable<DiplomaticAgreement> agreements, long now)
		{
			DiplomaticAgreement[] source = agreements.Where((DiplomaticAgreement x) => x.State == 1 && x.Until > now && x.Pair.Split(':').Contains(code)).ToArray();
			DiplomaticAgreement[] friendly = source.Where((DiplomaticAgreement x) => x.Pair.Split(':').All(coalition.Contains)).ToArray();
			Func<string, bool> func = (string action) => friendly.Any((DiplomaticAgreement x) => x.Action == action);
			return new WorldOperationSupport
			{
				DefenseBonus = (func("military_cooperation") ? 0.04 : 0.0) + (func("joint_exercise") ? 0.03 : 0.0) + (func("intelligence_sharing") ? 0.04 : 0.0),
				Logistics = ((func("trade_deal") || func("base_access")) ? 1 : 0),
				Sanctions = (source.Any((DiplomaticAgreement x) => x.Action == "sanctions") ? 1 : 0),
				CivilianLiaison = source.Any((DiplomaticAgreement x) => x.Action == "humanitarian_corridor")
			};
		}

		internal static void Tick(EntityManager em, Entity city, long now)
		{
			WarSavePreferences p = em.GetComponentData<WarSavePreferences>(city);
			if (p.StrategicWorldEnabled == 0 || p.StrategicSetupCompleted == 0 || now <= 0)
			{
				return;
			}
			Entity entity = WarLedgerStorage.World(em, city);
			long num = (em.HasComponent<WarWorldLedgerState>(entity) ? em.GetComponentData<WarWorldLedgerState>(entity).LastTurn : 0);
			if (num > 0 && now - num < 360)
			{
				return;
			}
			List<WorldWarDefinition> list = Definitions(em, city, in p, now);
			List<WorldNationWarRecord> list2 = Load(em, city);
			List<DiplomaticAgreement> agreements = DiplomaticAgreements.Load(in p);
			HashSet<string> live = new HashSet<string>(list.Select((WorldWarDefinition x) => x.Id));
			list2.RemoveAll((WorldNationWarRecord x) => !live.Contains(x.War) && now - x.Start > 43200);
			CityStateDiplomacy.Home(in p);
			foreach (WorldWarDefinition item in list)
			{
				foreach (string item2 in item.A.Concat(item.B))
				{
					Ensure(list2, item.Id, item2, now);
				}
				if (num <= 0)
				{
					continue;
				}
				for (int num2 = 0; num2 < 2; num2++)
				{
					string[] array = ((num2 == 0) ? item.A : item.B).Where((string x) => x != "CST").ToArray();
					string[] array2 = ((num2 == 0) ? item.B : item.A).Where((string x) => x != "CST").ToArray();
					if (array.Length != 0 && array2.Length != 0)
					{
						uint num3 = Seed(item.Id + ":" + now / 360 + ":" + num2);
						string text = array[num3 % (uint)array.Length];
						string text2 = array2[num3 / 7 % (uint)array2.Length];
						if (!DiplomaticAgreements.AnyPeace(in p, text, text2, now))
						{
							WorldNationWarRecord worldNationWarRecord = Ensure(list2, item.Id, text, now);
							WorldNationWarRecord worldNationWarRecord2 = Ensure(list2, item.Id, text2, now);
							WorldOperationSupport worldOperationSupport = Support(text, (num2 == 0) ? item.A : item.B, agreements, now);
							WorldOperationSupport worldOperationSupport2 = Support(text2, (num2 == 0) ? item.B : item.A, agreements, now);
							int num4 = Math.Max(1, Math.Min(7, (int)(1 + num3 % 4) + Strength(text) / 4000 + worldOperationSupport.Logistics - worldOperationSupport.Sanctions - Exhaustion(worldNationWarRecord, now) / 35));
							double num5 = Math.Min(0.9, 0.25 + (double)Strength(text2) / 18000.0 + worldOperationSupport2.DefenseBonus);
							int num6 = (int)Math.Round((double)num4 * (1.0 - num5));
							int b = num4 - num6;
							worldNationWarRecord.Strikes = Sat(worldNationWarRecord.Strikes, num4);
							worldNationWarRecord.Lost = Sat(worldNationWarRecord.Lost, b);
							worldNationWarRecord2.Hits = Sat(worldNationWarRecord2.Hits, num6);
							worldNationWarRecord2.Damage = Math.Min(9223372036844775807L, worldNationWarRecord2.Damage) + num6 * (50000L + (long)(num3 % 350000));
							worldNationWarRecord2.Casualties = Sat(worldNationWarRecord2.Casualties, (int)Math.Round((double)(num6 * (1 + num3 % 12)) * (worldOperationSupport2.CivilianLiaison ? 0.8 : 1.0)));
						}
					}
				}
			}
			list2 = (from x in list2
				orderby live.Contains(x.War) descending, x.Start descending
				select x).Take(128).ToList();
			Store(em, city, list2, now);
		}

		private static int Sat(int a, int b)
		{
			return (int)Math.Min(2147483647L, (long)a + (long)b);
		}

		internal static int Tension(EntityManager em, Entity city, WarSavePreferences p, long now, List<WorldWarDefinition> wars)
		{
			if (wars.Count == 0)
			{
				return 0;
			}
			int num = Math.Min(60, wars.Count * 4);
			int val = Enumerable.Count(wars, (WorldWarDefinition x) => x.A.Concat(x.B).Any((string c) => Strength(c) >= 8000)) * 2;
			int num2 = 0;
			string text = NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			if (text.Length == 3)
			{
				GeopoliticsRelationshipService.GetMetrics(em, city, CityStateDiplomacy.Home(in p), text, out var _, out var _, out var tension, out var _);
				num2 = tension / 5;
			}
			return Math.Min(100, num + Math.Min(20, val) + num2);
		}

		private static void S(StringBuilder b, string key, string value)
		{
			b.Append('"').Append(key).Append("\":\"")
				.Append(UiJsonText.Escape(value ?? ""))
				.Append('"');
		}

		internal static string RecordWar(List<WorldWarDefinition> wars, WarCampaignRecord record, string home)
		{
			WorldWarDefinition worldWarDefinition = wars.FirstOrDefault((WorldWarDefinition x) => x.Id == record.Key && x.PlayerInvolved);
			if (worldWarDefinition != null)
			{
				return worldWarDefinition.Id;
			}
			if (record.Key.StartsWith("story_"))
			{
				return "";
			}
			string enemy = NationRegistry.UnpackCode(record.Enemy);
			return wars.FirstOrDefault((WorldWarDefinition x) => x.PlayerInvolved && ((x.A.Contains(home) && x.B.Contains(enemy)) || (x.B.Contains(home) && x.A.Contains(enemy))))?.Id ?? "";
		}

		private static void AppendAssessment(StringBuilder b, WarTheaterAssessment a)
		{
			S(b, "playerSide", a.PlayerSide);
			b.Append(",\"balanceA\":").Append(a.BalanceA).Append(',');
			S(b, "balanceLabel", a.BalanceLabel);
			b.Append(',');
			S(b, "winningConditionsLabel", a.ConditionsLabel);
			b.Append(',');
			S(b, "conditionsSide", a.ConditionsSide);
			b.Append(",\"conditionsMet\":").Append(a.ConditionsMet ? "true" : "false").Append(",\"winningConditions\":[");
			WarWinningCondition[] conditions = a.Conditions;
			foreach (WarWinningCondition warWinningCondition in conditions)
			{
				if (b[b.Length - 1] != '[')
				{
					b.Append(',');
				}
				b.Append('{');
				S(b, "id", warWinningCondition.Id);
				b.Append(',');
				S(b, "label", warWinningCondition.Label);
				b.Append(',');
				S(b, "current", warWinningCondition.Current);
				b.Append(',');
				S(b, "target", warWinningCondition.Target);
				b.Append(",\"met\":").Append(warWinningCondition.Met ? "true" : "false").Append('}');
			}
			b.Append(']');
		}

		internal static void AppendJson(StringBuilder b, EntityManager em, Entity city, WarSavePreferences p, long now)
		{
			List<WorldWarDefinition> wars = Definitions(em, city, in p, now);
			List<WorldNationWarRecord> source = Load(em, city);
			List<WarCampaignRecord> source2 = WarCampaignLedger.Load(em, city);
			string home = CityStateDiplomacy.Home(in p);
			string localKey = WarCampaignLedger.CurrentKey(em, city, p);
			b.Append("\"worldTension\":").Append(Tension(em, city, p, now, wars)).Append(',');
			S(b, "worldTensionExplanation", "Global pressure index: active conflicts, major-power participation and tension with the campaign adversary. This is a game assessment.");
			b.Append(",\"wars\":[");
			WarDiplomaticCampaign warDiplomaticCampaign = (em.HasComponent<WarDiplomaticCampaign>(city) ? em.GetComponentData<WarDiplomaticCampaign>(city) : default(WarDiplomaticCampaign));
			string text = RecordWar(wars, new WarCampaignRecord
			{
				Key = localKey,
				Enemy = p.StrategicEnemyNationCode
			}, home);
			foreach (WorldWarDefinition war in wars)
			{
				if (b[b.Length - 1] != '[')
				{
					b.Append(',');
				}
				List<WorldNationWarRecord> list = source.Where((WorldNationWarRecord x) => x.War == war.Id).ToList();
				WarCampaignRecord warCampaignRecord = source2.FirstOrDefault((WarCampaignRecord x) => x.Key == localKey && war.PlayerInvolved && RecordWar(wars, x, home) == war.Id) ?? source2.FirstOrDefault((WarCampaignRecord x) => war.PlayerInvolved && RecordWar(wars, x, home) == war.Id);
				int cityGoal = ((warCampaignRecord != null || text == war.Id) ? ((warDiplomaticCampaign.Goal <= 0 || !war.A.Concat(war.B).Contains(NationRegistry.UnpackCode(warDiplomaticCampaign.Enemy))) ? 1 : warDiplomaticCampaign.Goal) : 0);
				WarTheaterAssessment a = WarBalanceRules.Assess(war, list, warCampaignRecord, home, now, cityGoal);
				b.Append('{');
				AppendAssessment(b, a);
				b.Append(',');
				S(b, "id", war.Id);
				b.Append(',');
				S(b, "name", war.Name);
				b.Append(',');
				S(b, "goal", war.Goal);
				b.Append(',');
				S(b, "summary", war.Summary);
				b.Append(',');
				S(b, "pressureExplanation", (warCampaignRecord == null) ? "The balance of operations depends on successful strikes, defensive performance and the ability of each coalition to sustain its campaign. Diplomatic terms remain subject to agreement by the opposing governments." : ("The city has recorded " + warCampaignRecord.Waves + " completed waves in this campaign. Peace negotiations consider sustained interceptions, successful strikes, campaign duration and the declared objective; one successful defense does not guarantee a settlement."));
				b.Append(',');
				S(b, "branch", war.Branch);
				b.Append(',');
				S(b, "status", "Active");
				b.Append(',');
				S(b, "startedAt", StoryCoalitionService.Date(war.Start).ToString("dd MMM yyyy", CultureInfo.InvariantCulture));
				b.Append(",\"durationHours\":").Append(Math.Max(0L, (now - war.Start) / 60));
				b.Append(",\"playerInvolved\":").Append(war.PlayerInvolved ? "true" : "false");
				b.Append(',');
				S(b, "statsScope", "Foreign strikes and losses are simulated theater estimates, accumulated every six campaign hours. City combat records are shown separately; damage values are estimates, not treasury debits.");
				long value = list.Sum((WorldNationWarRecord x) => x.Damage) + (warCampaignRecord?.Damage ?? 0);
				long value2 = ((IEnumerable<WorldNationWarRecord>)list).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Casualties)) + (warCampaignRecord?.Casualties ?? 0);
				long value3 = ((IEnumerable<WorldNationWarRecord>)list).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Strikes)) + (warCampaignRecord?.Strikes ?? 0);
				b.Append(",\"strikes\":").Append(value3).Append(",\"damage\":")
					.Append(value)
					.Append(",\"casualties\":")
					.Append(value2)
					.Append(",\"waves\":")
					.Append(warCampaignRecord?.Waves ?? 0)
					.Append(",\"intercepted\":")
					.Append(((IEnumerable<WorldNationWarRecord>)list).Sum((Func<WorldNationWarRecord, long>)((WorldNationWarRecord x) => x.Lost)) + (warCampaignRecord?.Intercepted ?? 0))
					.Append(",\"hits\":")
					.Append(list.Sum((WorldNationWarRecord x) => x.Hits) + (warCampaignRecord?.Hits ?? 0));
				int[] array = new int[2] { 0, 1 };
				foreach (int num2 in array)
				{
					string[] array2 = ((num2 == 0) ? war.A : war.B);
					b.Append(',');
					S(b, (num2 == 0) ? "sideAName" : "sideBName", (num2 == 0) ? "Side A" : "Side B");
					b.Append((num2 == 0) ? ",\"partyA\":{" : ",\"partyB\":{");
					S(b, "code", array2[0]);
					b.Append(',');
					S(b, "name", DiplomacyDispatchCatalog.NationName(array2[0]));
					b.Append('}');
					b.Append((num2 == 0) ? ",\"sideA\":[" : ",\"sideB\":[");
					List<int> list2 = new List<int>();
					string[] array3 = array2;
					foreach (string code in array3)
					{
						if (b[b.Length - 1] != '[')
						{
							b.Append(',');
						}
						WorldNationWarRecord worldNationWarRecord = list.FirstOrDefault((WorldNationWarRecord x) => x.Code == code);
						WarCampaignPressure warCampaignPressure = ((code == home) ? WarCampaignLedger.Calculate(warCampaignRecord, now) : null);
						int num4 = ((warCampaignPressure != null) ? Math.Max(warCampaignPressure.PlayerExhaustion, Exhaustion(worldNationWarRecord, now)) : Exhaustion(worldNationWarRecord, now));
						list2.Add(num4);
						b.Append('{');
						S(b, "code", code);
						b.Append(',');
						S(b, "name", DiplomacyDispatchCatalog.NationName(code));
						b.Append(',');
						StringBuilder b2 = b;
						string value4;
						if (code == home)
						{
							value4 = ((code == "CST") ? "Recorded city combat" : "National estimates + recorded city combat");
						}
						else
						{
							value4 = "Simulated theater estimate";
						}
						S(b2, "source", value4);
						b.Append(",\"strikes\":").Append(worldNationWarRecord?.Strikes ?? 0).Append(",\"incomingStrikes\":")
							.Append((code == home) ? (warCampaignRecord?.Strikes ?? 0) : 0)
							.Append(",\"damage\":")
							.Append((worldNationWarRecord?.Damage ?? 0) + ((code == home) ? (warCampaignRecord?.Damage ?? 0) : 0))
							.Append(",\"casualties\":")
							.Append((long)(worldNationWarRecord?.Casualties ?? 0) + (long)((code == home) ? (warCampaignRecord?.Casualties ?? 0) : 0))
							.Append(",\"exhaustion\":")
							.Append(num4)
							.Append('}');
					}
					b.Append(']').Append((num2 == 0) ? ",\"exhaustionA\":" : ",\"exhaustionB\":").Append((list2.Count != 0) ? ((int)list2.Average()) : 0);
				}
				b.Append('}');
			}
			b.Append(']');
		}
	}
}
