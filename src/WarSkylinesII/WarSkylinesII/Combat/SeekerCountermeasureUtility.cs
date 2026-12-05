using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Threats;

namespace WarSkylinesII.Combat
{
	public static class SeekerCountermeasureUtility
	{
		public static bool TryGetRadarChaffAimPoint(EntityManager em, NativeArray<Entity> chaffEntities, Entity target, float3 missilePosition, float3 targetPosition, out float3 aimPoint, out int cloudOwnerRuntimeId)
		{
			aimPoint = targetPosition;
			cloudOwnerRuntimeId = 0;
			float3 float5 = targetPosition - missilePosition;
			float num = math.length(float5);
			if (num < 1f)
			{
				return false;
			}
			float3 x = float5 / num;
			float num2 = -1f;
			for (int i = 0; i < chaffEntities.Length; i++)
			{
				Entity entity = chaffEntities[i];
				if (!em.Exists(entity) || !em.HasComponent<WarChaffCloud>(entity))
				{
					continue;
				}
				WarChaffCloud componentData = em.GetComponentData<WarChaffCloud>(entity);
				if (componentData.Owner != target || componentData.LifeRemaining <= 0f || componentData.Strength <= 0.02f)
				{
					continue;
				}
				float3 float6 = componentData.Position - missilePosition;
				float num3 = math.length(float6);
				if (num3 < 1f || num3 > num + 650f)
				{
					continue;
				}
				float3 y = float6 / num3;
				float num4 = math.dot(x, y);
				if (num4 < 0.958f)
				{
					continue;
				}
				float num5 = math.distance(componentData.Position, targetPosition);
				if (!(num5 > math.max(720f, componentData.Radius * 2.7f)))
				{
					float num6 = math.saturate((num4 - 0.958f) / 0.042f);
					float num7 = 1f - math.saturate(num5 / math.max(1f, componentData.Radius * 2.7f));
					float num8 = componentData.Strength * (0.62f + 0.38f * num6) * (0.45f + 0.55f * num7);
					if (!(num8 <= num2))
					{
						num2 = num8;
						aimPoint = componentData.Position;
						cloudOwnerRuntimeId = componentData.OwnerRuntimeId;
					}
				}
			}
			return num2 > 0.24f;
		}
	}
}
