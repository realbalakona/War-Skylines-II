using Unity.Entities;
using WarSkylinesII.Defense;
using WarSkylinesII.UI;

namespace WarSkylinesII.Core
{
	public static class WarEventBus
	{
		public static Entity Publish(EntityManager entityManager, WarEvent evt)
		{
			UiTelemetryRevision.OnWarEvent(evt);
			if (evt.Type == WarEventType.DefenseDestroyed)
			{
				DefenseTopologyRevision.MarkChanged();
			}
			Entity entity = entityManager.CreateEntity();
			entityManager.AddComponent<WarEvent>(entity);
			entityManager.SetComponentData(entity, evt);
			return entity;
		}
	}
}
