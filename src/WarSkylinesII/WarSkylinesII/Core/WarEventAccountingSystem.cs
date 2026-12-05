using Unity.Entities;
using UnityEngine.Scripting;

namespace WarSkylinesII.Core
{
	public sealed class WarEventAccountingSystem : SystemBase
	{
		private EntityQuery _events;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_events = GetEntityQuery(ComponentType.ReadOnly<WarEvent>());
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (!_events.IsEmptyIgnoreFilter)
			{
				EntityManager.DestroyEntity(_events);
			}
		}

		[Preserve]
		public WarEventAccountingSystem()
		{
		}
	}
}
