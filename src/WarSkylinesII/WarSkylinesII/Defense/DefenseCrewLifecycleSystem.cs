using System.Runtime.CompilerServices;
using Game.Common;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.Scripting;

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class DefenseCrewLifecycleSystem : SystemBase
	{
		private EntityQuery _deletedDefenses;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_deletedDefenses = GetEntityQuery(ComponentType.ReadOnly<WarDefenseLogistics>(), ComponentType.ReadOnly<Deleted>());
			RequireForUpdate(_deletedDefenses);
			WarLog.Info("DEFENSE REMOVAL LIFECYCLE READY v0.0.27.6: native Deleted events refund purchased AA, release crew, and detach all WSII gameplay components.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_deletedDefenses.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _deletedDefenses.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					long num = DefenseLogisticsService.RefundRemovedDefense(EntityManager, entity);
					DetachDefenseGameplay(entity);
					WarLog.Info("NATIVE DEFENSE REMOVED v0.0.27.6: entity=" + entity.Index + ":" + entity.Version + " refund=" + num + " gameplayEntity=detached.");
				}
			}
			if (nativeArray.Length > 0)
			{
				DefenseTopologyRevision.MarkChanged();
			}
		}

		private void DetachDefenseGameplay(Entity entity)
		{
			if (EntityManager.Exists(entity))
			{
				if (EntityManager.HasComponent<WarRadarInstallation>(entity))
				{
					EntityManager.RemoveComponent<WarRadarInstallation>(entity);
				}
				if (EntityManager.HasComponent<WarGepardInstallation>(entity))
				{
					EntityManager.RemoveComponent<WarGepardInstallation>(entity);
				}
				if (EntityManager.HasComponent<WarPatriotInstallation>(entity))
				{
					EntityManager.RemoveComponent<WarPatriotInstallation>(entity);
				}
				if (EntityManager.HasComponent<WarPantsirInstallation>(entity))
				{
					EntityManager.RemoveComponent<WarPantsirInstallation>(entity);
				}
				if (EntityManager.HasComponent<WarThaadInstallation>(entity))
				{
					EntityManager.RemoveComponent<WarThaadInstallation>(entity);
				}
				if (EntityManager.HasComponent<WarCramInstallation>(entity))
				{
					EntityManager.RemoveComponent<WarCramInstallation>(entity);
				}
				if (EntityManager.HasComponent<WarMsamInstallation>(entity))
				{
					EntityManager.RemoveComponent<WarMsamInstallation>(entity);
				}
				if (EntityManager.HasComponent<DefensePosition>(entity))
				{
					EntityManager.RemoveComponent<DefensePosition>(entity);
				}
				if (EntityManager.HasComponent<WarNativePlacedDefense>(entity))
				{
					EntityManager.RemoveComponent<WarNativePlacedDefense>(entity);
				}
				if (EntityManager.HasComponent<WarDefenseIdentity>(entity))
				{
					EntityManager.RemoveComponent<WarDefenseIdentity>(entity);
				}
				if (EntityManager.HasComponent<WarDefenseLogistics>(entity))
				{
					EntityManager.RemoveComponent<WarDefenseLogistics>(entity);
				}
			}
		}

		[Preserve]
		public DefenseCrewLifecycleSystem()
		{
		}
	}
}
