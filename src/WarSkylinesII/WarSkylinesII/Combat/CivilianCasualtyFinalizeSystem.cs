using System.Runtime.CompilerServices;
using Game;
using Game.Citizens;
using Game.Common;
using Game.Events;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Scripting;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class CivilianCasualtyFinalizeSystem : SystemBase
	{
		private EntityQuery _pendingQuery;

		private EntityArchetype _healthArchetype;

		private EndFrameBarrier _endFrameBarrier;

		private float _nextProbe;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_pendingQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<Citizen>(),
					ComponentType.ReadWrite<PendingWsiiCasualty>()
				},
				None = new ComponentType[1] { ComponentType.ReadOnly<Deleted>() }
			});
			_healthArchetype = EntityManager.CreateArchetype(ComponentType.ReadWrite<Game.Common.Event>(), ComponentType.ReadWrite<AddHealthProblem>());
			_endFrameBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
			WarLog.Info("CIVILIAN CASUALTY FINALIZER READY v0.1.1.38: WSII fatality requests require vanilla Dead+RequireTransport before casualty credit; confirmed pedestrian avatars are retired from live pathing.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (realtimeSinceStartup < _nextProbe || _pendingQuery.IsEmptyIgnoreFilter || _endFrameBarrier == null)
			{
				return;
			}
			_nextProbe = realtimeSinceStartup + 0.1f;
			EntityCommandBuffer entityCommandBuffer = _endFrameBarrier.CreateCommandBuffer();
			using NativeArray<Entity> nativeArray = _pendingQuery.ToEntityArray(Allocator.Temp);
			using NativeArray<PendingWsiiCasualty> nativeArray2 = _pendingQuery.ToComponentDataArray<PendingWsiiCasualty>(Allocator.Temp);
			int num = ((nativeArray.Length < nativeArray2.Length) ? nativeArray.Length : nativeArray2.Length);
			for (int i = 0; i < num; i++)
			{
				Entity entity = nativeArray[i];
				PendingWsiiCasualty component = nativeArray2[i];
				if (entity == Entity.Null || !EntityManager.Exists(entity))
				{
					continue;
				}
				bool flag = false;
				HealthProblemFlags healthProblemFlags = HealthProblemFlags.None;
				if (EntityManager.HasComponent<HealthProblem>(entity))
				{
					healthProblemFlags = EntityManager.GetComponentData<HealthProblem>(entity).m_Flags;
					HealthProblemFlags healthProblemFlags2 = HealthProblemFlags.Dead | HealthProblemFlags.RequireTransport;
					flag = (healthProblemFlags & healthProblemFlags2) == healthProblemFlags2;
				}
				if (flag)
				{
					if (component.Resident != Entity.Null && EntityManager.Exists(component.Resident) && !EntityManager.HasComponent<Deleted>(component.Resident))
					{
						entityCommandBuffer.AddComponent<Deleted>(component.Resident);
					}
					entityCommandBuffer.RemoveComponent<PendingWsiiCasualty>(entity);
					bool flag2 = component.Category == 1;
					NativeImpactConsequencesSystem.RecordCommittedCasualty(flag2);
					WarLog.Info("CIVILIAN CASUALTY COMMITTED v0.1.1.38: citizen=" + entity.Index + ":" + entity.Version + " resident=" + ((component.Resident == Entity.Null) ? "none" : (component.Resident.Index + ":" + component.Resident.Version)) + " category=" + (flag2 ? "pedestrian" : "vehicle-occupant") + " dead=yes requireTransport=yes avatarStopped=" + ((component.Resident != Entity.Null) ? "yes" : "n/a") + ".");
					continue;
				}
				float num2 = realtimeSinceStartup - component.QueuedAt;
				if (component.RetryCount < 4 && num2 >= 0.75f * (float)(component.RetryCount + 1))
				{
					Entity e = entityCommandBuffer.CreateEntity(_healthArchetype);
					entityCommandBuffer.SetComponent(e, new AddHealthProblem
					{
						m_Event = Entity.Null,
						m_Target = entity,
						m_Flags = (HealthProblemFlags.Dead | HealthProblemFlags.RequireTransport)
					});
					component.RetryCount++;
					entityCommandBuffer.SetComponent(entity, component);
					WarLog.Warn("CIVILIAN CASUALTY RETRY v0.1.1.38: citizen=" + entity.Index + ":" + entity.Version + " age=" + num2.ToString("0.00") + "s retry=" + component.RetryCount + " observedFlags=" + healthProblemFlags.ToString() + ".");
				}
				else if (num2 >= 8f && component.RetryCount >= 4)
				{
					entityCommandBuffer.RemoveComponent<PendingWsiiCasualty>(entity);
					WarLog.Error("CIVILIAN CASUALTY REJECTED v0.1.1.38: citizen=" + entity.Index + ":" + entity.Version + " never reached Dead+RequireTransport; casualty was not credited. observedFlags=" + healthProblemFlags.ToString() + ".");
				}
			}
		}

		[Preserve]
		public CivilianCasualtyFinalizeSystem()
		{
		}
	}
}
