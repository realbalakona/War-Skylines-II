using System.Runtime.CompilerServices;
using Unity.Entities;
using UnityEngine.Scripting;

namespace WarSkylinesII.Core
{
	[CompilerGenerated]
	public sealed class WarSimulationClockSystem : SystemBase
	{
		private EntityQuery _stateQuery;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_stateQuery = GetEntityQuery(ComponentType.ReadWrite<WarState>());
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (!_stateQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _stateQuery.GetSingletonEntity();
				WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
				componentData.WarElapsedSeconds += World.Time.DeltaTime;
				EntityManager.SetComponentData(singletonEntity, componentData);
			}
		}

		[Preserve]
		public WarSimulationClockSystem()
		{
		}
	}
}
