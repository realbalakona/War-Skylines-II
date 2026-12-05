using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class WarCampaignLedger
	{
		internal const int Capacity = 16;

		internal static List<WarCampaignRecord> Load(EntityManager em, Entity city)
		{
			city = WarLedgerStorage.Campaign(em, city);
			List<WarCampaignRecord> list = new List<WarCampaignRecord>();
			if (!em.HasComponent<WarCampaignLedgerState>(city))
			{
				return list;
			}
			string[] array = em.GetComponentData<WarCampaignLedgerState>(city).Entries.ToString().Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				string[] array2 = array[i].Split(',');
				if (array2.Length == 11 && long.TryParse(array2[1], out var result) && long.TryParse(array2[2], out var result2) && long.TryParse(array2[3], out var result3) && long.TryParse(array2[4], out var result4) && long.TryParse(array2[5], out var result5) && long.TryParse(array2[6], out var result6) && long.TryParse(array2[7], out var result7) && long.TryParse(array2[8], out var result8) && long.TryParse(array2[9], out var result9) && long.TryParse(array2[10], out var result10) && result10 == 1)
				{
					list.Add(new WarCampaignRecord
					{
						Key = array2[0],
						Enemy = (int)result,
						StartMinute = Math.Max(0L, result2),
						LastMinute = Math.Max(0L, result3),
						Waves = Clamp(result4),
						Strikes = Clamp(result5),
						Intercepted = Clamp(result6),
						Hits = Clamp(result7),
						Casualties = Clamp(result8),
						Damage = Math.Max(0L, result9)
					});
					if (list.Count >= 16)
					{
						break;
					}
				}
			}
			return list;
		}

		private static int Clamp(long n)
		{
			return (int)Math.Max(0L, Math.Min(2147483647L, n));
		}

		private static void Store(EntityManager em, Entity city, List<WarCampaignRecord> records)
		{
			Entity entity = city;
			city = WarLedgerStorage.Campaign(em, city, create: true);
			IEnumerable<WarCampaignRecord> source = records.OrderByDescending((WarCampaignRecord x) => x.LastMinute).Take(16);
			string text = string.Join("\n", source.Select((WarCampaignRecord x) => string.Join(",", x.Key, x.Enemy, x.StartMinute, x.LastMinute, x.Waves, x.Strikes, x.Intercepted, x.Hits, x.Casualties, x.Damage, 1)));
			if (text.Length > 3800)
			{
				throw new InvalidOperationException("Campaign ledger capacity exceeded.");
			}
			if (!em.HasComponent<WarCampaignLedgerState>(city))
			{
				em.AddComponent<WarCampaignLedgerState>(city);
			}
			em.SetComponentData(city, new WarCampaignLedgerState
			{
				Entries = new FixedString4096Bytes(text)
			});
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(entity);
			componentData.GeopoliticsRevision++;
			em.SetComponentData(entity, componentData);
			UiTelemetryRevision.MarkPersistence();
		}

		internal static string CurrentKey(EntityManager em, Entity city, WarSavePreferences p)
		{
			if (em.HasComponent<WarDiplomaticCampaign>(city))
			{
				WarDiplomaticCampaign componentData = em.GetComponentData<WarDiplomaticCampaign>(city);
				if (componentData.Goal > 0 && componentData.Enemy != 0)
				{
					return "war_" + NationRegistry.UnpackCode(componentData.Enemy);
				}
			}
			if (p.GeopoliticsMode == 0)
			{
				StoryConflict storyConflict = StoryCampaignCatalog.ForSide(StoryCoalitionService.Load(em, city).SideId.ToString());
				if (storyConflict != null)
				{
					return "story_" + storyConflict.Id;
				}
			}
			if (p.StrategicEnemyNationCode != 0)
			{
				return "war_" + NationRegistry.UnpackCode(p.StrategicEnemyNationCode);
			}
			return "";
		}

		private static WarCampaignRecord Ensure(List<WarCampaignRecord> records, string key, int enemy, long now)
		{
			WarCampaignRecord warCampaignRecord = records.FirstOrDefault((WarCampaignRecord x) => x.Key == key);
			if (warCampaignRecord != null)
			{
				return warCampaignRecord;
			}
			warCampaignRecord = new WarCampaignRecord
			{
				Key = key,
				Enemy = enemy,
				StartMinute = now,
				LastMinute = now
			};
			records.Add(warCampaignRecord);
			return warCampaignRecord;
		}

		internal static void BeginCampaign(EntityManager em, Entity city, string target, long now)
		{
			if (!string.IsNullOrEmpty(target) && target.Length == 3)
			{
				List<WarCampaignRecord> list = Load(em, city);
				list.RemoveAll((WarCampaignRecord x) => x.Key == "war_" + target);
				Ensure(list, "war_" + target, NationRegistry.PackCode(target), now);
				Store(em, city, list);
			}
		}

		internal static void BeginWave(EntityManager em, Entity city, int wave, long now, long casualtyTotal)
		{
			if (!em.HasComponent<WarSavePreferences>(city) || wave <= 0)
			{
				return;
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			if (componentData.StrategicWorldEnabled == 0 || componentData.StrategicSetupCompleted == 0)
			{
				return;
			}
			WarCampaignWaveContext warCampaignWaveContext = (em.HasComponent<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city)) ? em.GetComponentData<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city)) : default(WarCampaignWaveContext));
			if (warCampaignWaveContext.Wave == wave)
			{
				return;
			}
			string text = CurrentKey(em, city, componentData);
			if (text.Length != 0)
			{
				SyncCasualties(em, city, now, casualtyTotal);
				warCampaignWaveContext = new WarCampaignWaveContext
				{
					Wave = wave,
					Enemy = componentData.StrategicEnemyNationCode,
					CommittedWave = warCampaignWaveContext.CommittedWave,
					WarKey = new FixedString512Bytes(text),
					CasualtyBaseline = casualtyTotal
				};
				if (!em.HasComponent<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city)))
				{
					em.AddComponent<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city, create: true));
				}
				em.SetComponentData(WarLedgerStorage.Campaign(em, city, create: true), warCampaignWaveContext);
				List<WarCampaignRecord> records = Load(em, city);
				Ensure(records, text, warCampaignWaveContext.Enemy, now);
				Store(em, city, records);
			}
		}

		internal static void CompleteWave(EntityManager em, Entity city, int wave, int expected, int destroyed, int hits, long damage, long now, long casualties)
		{
			if (!em.HasComponent<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city)))
			{
				BeginWave(em, city, wave, now, casualties);
			}
			if (em.HasComponent<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city)))
			{
				WarCampaignWaveContext componentData = em.GetComponentData<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city));
				if (componentData.Wave == wave && componentData.CommittedWave != wave)
				{
					List<WarCampaignRecord> records = Load(em, city);
					WarCampaignRecord warCampaignRecord = Ensure(records, componentData.WarKey.ToString(), componentData.Enemy, now);
					warCampaignRecord.Waves = Clamp((long)warCampaignRecord.Waves + 1L);
					warCampaignRecord.Strikes = Clamp((long)warCampaignRecord.Strikes + (long)Math.Max(0, expected));
					warCampaignRecord.Intercepted = Clamp((long)warCampaignRecord.Intercepted + (long)Math.Max(0, destroyed));
					warCampaignRecord.Hits = Clamp((long)warCampaignRecord.Hits + (long)Math.Max(0, hits));
					warCampaignRecord.Damage = Math.Min(long.MaxValue - Math.Max(0L, damage), warCampaignRecord.Damage) + Math.Max(0L, damage);
					warCampaignRecord.Casualties = Clamp(warCampaignRecord.Casualties + Math.Max(0L, casualties - componentData.CasualtyBaseline));
					warCampaignRecord.LastMinute = now;
					Store(em, city, records);
					componentData.CommittedWave = wave;
					componentData.CasualtyBaseline = casualties;
					em.SetComponentData(WarLedgerStorage.Campaign(em, city, create: true), componentData);
				}
			}
		}

		internal static void SyncCasualties(EntityManager em, Entity city, long now, long casualties)
		{
			if (!em.HasComponent<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city)))
			{
				return;
			}
			WarCampaignWaveContext c = em.GetComponentData<WarCampaignWaveContext>(WarLedgerStorage.Campaign(em, city));
			if (c.Wave > 0 && casualties > c.CasualtyBaseline)
			{
				List<WarCampaignRecord> list = Load(em, city);
				WarCampaignRecord warCampaignRecord = list.FirstOrDefault((WarCampaignRecord x) => x.Key == c.WarKey.ToString());
				if (warCampaignRecord != null)
				{
					warCampaignRecord.Casualties = Clamp(warCampaignRecord.Casualties + casualties - c.CasualtyBaseline);
					warCampaignRecord.LastMinute = now;
					c.CasualtyBaseline = casualties;
					em.SetComponentData(WarLedgerStorage.Campaign(em, city, create: true), c);
					Store(em, city, list);
				}
			}
		}

		internal static WarCampaignPressure Calculate(WarCampaignRecord r, long now)
		{
			WarCampaignPressure warCampaignPressure = new WarCampaignPressure();
			if (r == null)
			{
				return warCampaignPressure;
			}
			warCampaignPressure.Waves = r.Waves;
			warCampaignPressure.Strikes = r.Strikes;
			warCampaignPressure.Intercepted = r.Intercepted;
			warCampaignPressure.Hits = r.Hits;
			warCampaignPressure.Casualties = r.Casualties;
			warCampaignPressure.Damage = r.Damage;
			warCampaignPressure.DurationHours = Math.Max(0.0, (double)(now - r.StartMinute) / 60.0);
			double num = (double)r.Intercepted / (double)Math.Max(1, r.Strikes);
			double num2 = (double)r.Hits / (double)Math.Max(1, r.Strikes);
			warCampaignPressure.PlayerExhaustion = (int)Math.Min(100.0, (double)(r.Hits * 3) + Math.Min(25.0, (double)r.Casualties * 0.25) + Math.Min(20.0, (double)r.Damage / 1000000.0) + Math.Min(20.0, warCampaignPressure.DurationHours / 24.0));
			warCampaignPressure.OpponentExhaustion = (int)Math.Min(100.0, Math.Min(55.0, num * (double)r.Waves * 7.0) + (double)Math.Min(25, r.Waves * 2) + Math.Min(20.0, warCampaignPressure.DurationHours / 48.0));
			warCampaignPressure.PressureScore = ((r.Waves >= 3) ? ((int)Math.Max(-20.0, Math.Min(25.0, num * 30.0 - num2 * 45.0 + Math.Min(10.0, warCampaignPressure.DurationHours / 72.0) - 10.0))) : 0);
			return warCampaignPressure;
		}

		internal static WarCampaignPressure Pressure(EntityManager em, Entity city, string target, long now)
		{
			if (string.IsNullOrEmpty(target) || target.Length != 3)
			{
				return new WarCampaignPressure();
			}
			WarSavePreferences componentData = em.GetComponentData<WarSavePreferences>(city);
			List<WarCampaignRecord> source = Load(em, city);
			string key = CurrentKey(em, city, componentData);
			return Calculate(source.FirstOrDefault((WarCampaignRecord x) => x.Key == key && (x.Enemy == NationRegistry.PackCode(target) || (key.StartsWith("story_") && StoryCoalitionService.IsEnemy(em, city, target)))) ?? source.FirstOrDefault((WarCampaignRecord x) => NationRegistry.UnpackCode(x.Enemy) == target), now);
		}
	}
}
