using System.Runtime.CompilerServices;
using Unity.Entities;
using UnityEngine.Scripting;
using WarSkylinesII.Core;

namespace WarSkylinesII.Stats
{
	[CompilerGenerated]
	public sealed class DefenseRatingSystem : SystemBase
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
				if (componentData.DefenseRating < 0 || componentData.DefenseRating > 100)
				{
					componentData.DefenseRating = ((componentData.DefenseRating >= 0) ? 100 : 0);
					EntityManager.SetComponentData(singletonEntity, componentData);
				}
			}
		}

		[Preserve]
		public DefenseRatingSystem()
		{
		}
	}
}
