using System;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	internal static class GeopoliticsNewsService
	{
		private const int MaxEntries = 6;

		private const int MaxChars = 440;

		internal static void Add(EntityManager em, Entity city, long minuteKey, string level, string kind, string headline, string body, string actors)
		{
			if (city == Entity.Null || !em.Exists(city) || !em.HasComponent<WarSavePreferences>(city))
			{
				return;
			}
			GeopoliticsRuntimeState state = GeopoliticsPersistence.LoadRuntime(em, city);
			state.Sequence++;
			string value = state.Sequence + "\t" + Math.Max(0L, minuteKey) + "\t" + Sanitize(level, 8) + "\t" + Sanitize(kind, 20) + "\t" + Sanitize(headline, 80) + "\t" + Sanitize(body, 160) + "\t" + Sanitize(actors, 48);
			string text = state.NewsEntries.ToString();
			string[] array = (string.IsNullOrEmpty(text) ? new string[0] : text.Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
			int num = Math.Min(array.Length, 5);
			StringBuilder stringBuilder = new StringBuilder(440);
			for (int i = array.Length - num; i < array.Length; i++)
			{
				if (i >= 0)
				{
					if (stringBuilder.Length > 0)
					{
						stringBuilder.Append('\n');
					}
					stringBuilder.Append(array[i]);
				}
			}
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append('\n');
			}
			stringBuilder.Append(value);
			string text2 = stringBuilder.ToString();
			if (text2.Length > 440)
			{
				int startIndex = text2.Length - 440;
				int num2 = text2.IndexOf('\n', startIndex);
				text2 = ((num2 >= 0 && num2 + 1 < text2.Length) ? text2.Substring(num2 + 1) : text2.Substring(startIndex));
			}
			state.NewsEntries = new FixedString4096Bytes(text2);
			state.Revision++;
			GeopoliticsPersistence.StoreRuntime(em, city, state);
			WorldNewsService.Record(em, city, state.Sequence, minuteKey, level, kind, headline, body, actors);
			UiTelemetryRevision.MarkPersistence();
		}

		private static string Sanitize(string value, int max)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			string text = value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')
				.Trim();
			if (text.Length <= max)
			{
				return text;
			}
			return text.Substring(0, max);
		}
	}
}
