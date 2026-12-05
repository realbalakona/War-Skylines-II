using System;
using System.Text;
using Unity.Collections;
using Unity.Entities;

namespace WarSkylinesII.Strategic
{
	public static class StrategicEventLogService
	{
		private const int MaxEntries = 18;

		private const int MaxChars = 3850;

		public static Entity Find(EntityManager em, Entity city)
		{
			using (EntityQuery entityQuery = em.CreateEntityQuery(ComponentType.ReadOnly<StrategicEventLogOwner>(), ComponentType.ReadOnly<StrategicEventLogState>()))
			{
				using NativeArray<Entity> nativeArray = entityQuery.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					if (em.GetComponentData<StrategicEventLogOwner>(nativeArray[i]).City == city)
					{
						return nativeArray[i];
					}
				}
			}
			return Entity.Null;
		}

		public static Entity Ensure(EntityManager em, Entity city)
		{
			Entity entity = Find(em, city);
			bool flag = em.HasComponent<StrategicEventLogState>(city);
			StrategicEventLogState componentData = (flag ? em.GetComponentData<StrategicEventLogState>(city) : default(StrategicEventLogState));
			if (flag)
			{
				em.RemoveComponent<StrategicEventLogState>(city);
			}
			if (entity == Entity.Null)
			{
				entity = em.CreateEntity(typeof(StrategicEventLogOwner), typeof(StrategicEventLogState));
				em.SetComponentData(entity, new StrategicEventLogOwner
				{
					City = city
				});
				em.SetComponentData(entity, componentData);
			}
			else if (flag && componentData.Sequence > em.GetComponentData<StrategicEventLogState>(entity).Sequence)
			{
				em.SetComponentData(entity, componentData);
			}
			return entity;
		}

		public static void Add(EntityManager em, Entity city, long minuteKey, string tag, string message)
		{
			if (city == Entity.Null || !em.Exists(city))
			{
				return;
			}
			Entity entity = Ensure(em, city);
			StrategicEventLogState componentData = em.GetComponentData<StrategicEventLogState>(entity);
			string text = Sanitize(tag).ToUpperInvariant();
			if (text != "ALLIED" && text != "HOSTILE")
			{
				text = "NEUTRAL";
			}
			string text2 = Sanitize(message);
			string value = Math.Max(0L, minuteKey) + "\t" + text + "\t" + text2;
			string text3 = componentData.Entries.ToString();
			string[] array = (string.IsNullOrEmpty(text3) ? new string[0] : text3.Split(new char[1] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
			int num = Math.Min(array.Length, 17);
			StringBuilder stringBuilder = new StringBuilder(3850);
			for (int i = array.Length - num; i < array.Length; i++)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append('\n');
				}
				stringBuilder.Append(array[i]);
			}
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append('\n');
			}
			stringBuilder.Append(value);
			string text4 = stringBuilder.ToString();
			if (text4.Length > 3850)
			{
				int startIndex = text4.Length - 3850;
				int num2 = text4.IndexOf('\n', startIndex);
				text4 = ((num2 >= 0 && num2 + 1 < text4.Length) ? text4.Substring(num2 + 1) : text4.Substring(startIndex));
			}
			componentData.Entries = new FixedString4096Bytes(text4);
			componentData.Sequence++;
			em.SetComponentData(entity, componentData);
		}

		private static string Sanitize(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			string text = value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')
				.Trim();
			if (text.Length <= 180)
			{
				return text;
			}
			return text.Substring(0, 180);
		}
	}
}
