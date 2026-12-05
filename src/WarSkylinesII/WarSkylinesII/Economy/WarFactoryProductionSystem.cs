using System.Runtime.CompilerServices;
using Game;
using Game.Common;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.Scripting;
using WarSkylinesII.Defense;

namespace WarSkylinesII.Economy
{
	[CompilerGenerated]
	public sealed class WarFactoryProductionSystem : GameSystemBase
	{
		private EntityQuery _legacy;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_legacy = GetEntityQuery(new EntityQueryDesc
			{
				Any = new ComponentType[4]
				{
					ComponentType.ReadOnly<WarFactoryInstallation>(),
					ComponentType.ReadOnly<WarIndustryState>(),
					ComponentType.ReadOnly<WarFactoryMaterialInventory>(),
					ComponentType.ReadOnly<WarDefenseSupplyReservation>()
				}
			});
		}

		public override int GetUpdateInterval(SystemUpdatePhase phase)
		{
			return 256;
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_legacy.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _legacy.ToEntityArray(Allocator.Temp);
			foreach (Entity item in nativeArray)
			{
				if (EntityManager.HasComponent<WarFactoryInstallation>(item))
				{
					if (!EntityManager.HasComponent<Deleted>(item))
					{
						EntityManager.AddComponent<Deleted>(item);
					}
					EntityManager.RemoveComponent<WarFactoryInstallation>(item);
				}
				EntityManager.RemoveComponent<WarFactoryMaterialInventory>(item);
				EntityManager.RemoveComponent<WarIndustryState>(item);
				EntityManager.RemoveComponent<WarDefenseSupplyReservation>(item);
			}
			WarLog.Info("Legacy factory economy removed from loaded save; paid defense resupply restored.");
		}

		[Preserve]
		public WarFactoryProductionSystem()
		{
		}
	}
}
