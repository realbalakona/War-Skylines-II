using System.Runtime.CompilerServices;
using Unity.Entities;
using UnityEngine.Scripting;
using WarSkylinesII.Core;

namespace WarSkylinesII.Debug
{
	[CompilerGenerated]
	public sealed class WarDebugSystem : SystemBase
	{
		private EntityQuery _stateQuery;

		private bool _printed;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_stateQuery = GetEntityQuery(ComponentType.ReadOnly<WarState>(), ComponentType.ReadOnly<WarRuntimeFlags>());
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (!_printed && !_stateQuery.IsEmptyIgnoreFilter)
			{
				_printed = true;
				Entity singletonEntity = _stateQuery.GetSingletonEntity();
				WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
				WarLog.Info("DEBUG SANDBOX LIVE: phase=" + componentData.Phase.ToString() + ", wave=" + componentData.WaveNumber + ". Open the War Skylines II debug panel to spawn an independent Shahed and early-warning radar.");
			}
		}

		[Preserve]
		public WarDebugSystem()
		{
		}
	}
}
