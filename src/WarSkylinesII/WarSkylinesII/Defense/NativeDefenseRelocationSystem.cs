using System.Runtime.CompilerServices;
using Game.Common;
using Game.Objects;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class NativeDefenseRelocationSystem : SystemBase
	{
		private EntityQuery _relocated;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_relocated = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[4]
				{
					ComponentType.ReadOnly<WarNativePlacedDefense>(),
					ComponentType.ReadWrite<DefensePosition>(),
					ComponentType.ReadOnly<Transform>(),
					ComponentType.ReadOnly<Updated>()
				},
				None = new ComponentType[3]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Destroyed>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			RequireForUpdate(_relocated);
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_relocated.IsEmptyIgnoreFilter)
			{
				return;
			}
			bool flag = false;
			using (NativeArray<Entity> nativeArray = _relocated.ToEntityArray(Allocator.Temp))
			{
				using NativeArray<Transform> nativeArray2 = _relocated.ToComponentDataArray<Transform>(Allocator.Temp);
				int num = math.min(nativeArray.Length, nativeArray2.Length);
				for (int i = 0; i < num; i++)
				{
					Entity entity = nativeArray[i];
					if (!(entity == Entity.Null) && EntityManager.Exists(entity))
					{
						DefensePosition componentData = EntityManager.GetComponentData<DefensePosition>(entity);
						float3 position = nativeArray2[i].m_Position;
						if (!(math.distancesq(componentData.Value, position) <= 0.0001f))
						{
							componentData.Value = position;
							EntityManager.SetComponentData(entity, componentData);
							flag = true;
						}
					}
				}
			}
			if (flag)
			{
				DefenseTopologyRevision.MarkChanged();
			}
		}

		[Preserve]
		public NativeDefenseRelocationSystem()
		{
		}
	}
}
