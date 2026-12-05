using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Game;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Threats;
using WarSkylinesII.UI;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Defense
{
	[CompilerGenerated]
	public sealed class NativeDefensePlacementIntegrationSystem : SystemBase
	{
		private EntityQuery _objects;

		private EntityQuery _allPlacementObjects;

		private float _nextScan;

		private int _nextNativeId = 100000;

		private int _seenSessionVersion = -1;

		private readonly Dictionary<Entity, float> _candidateFirstSeen = new Dictionary<Entity, float>();

		private readonly HashSet<Entity> _seenCandidates = new HashSet<Entity>();

		private readonly List<Entity> _staleCandidates = new List<Entity>();

		private readonly HashSet<Entity> _sessionBaseline = new HashSet<Entity>();

		private EndFrameBarrier _placementBarrier;

		private readonly HashSet<Entity> _pendingRemoval = new HashSet<Entity>();

		private float _placementToolLostAt = -1f;

		private float _loadStartedAt;

		private float _nextRecoveryScan;

		private int _recoveryPass;

		private bool _loadRecoveryComplete;

		private int _stableRecoveryPasses;

		private float _recoveryFoundationReadyAt = -1f;

		private bool _recoveryFoundationWaitLogged;

		private CitySystem _citySystem;

		private readonly Dictionary<string, Entity> _recoveryPrefabs = new Dictionary<string, Entity>();

		private static readonly string[] RecoveryPrefabNames = new string[24]
		{
			"giraffeambws2", "trml4dws2", "skysonicws2", "radarstationaryws2", "gepardnewws2", "gepardws2", "patriotm901ws2", "96K6Pantsir", "thaadws2", "cramws2",
			"msamws2", "zu23ws2", "shikaws2", "pgz90ws2", "skyranger30ws2", "type93ws2", "irondomews2", "avengerws2", "nasams3ws2", "iristslmws2",
			"barak8ws2", "k30bihows2", "2k22tunguskaws2", "skyknightws2"
		};

		private int _recoveryPrefabProbe;

		private int _recoveryCursor;

		private int _batchRecognized;

		private int _batchRecovered;

		private Entity[] _recoveryEntities;

		private Entity _recoveryCity = Entity.Null;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_objects = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<PrefabRef>(),
					ComponentType.ReadOnly<Game.Objects.Transform>()
				},
				None = new ComponentType[5]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>(),
					ComponentType.ReadOnly<WarVisualProxyTag>(),
					ComponentType.ReadOnly<Prefab>(),
					ComponentType.ReadOnly<Unspawned>()
				}
			});
			_allPlacementObjects = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[2]
				{
					ComponentType.ReadOnly<PrefabRef>(),
					ComponentType.ReadOnly<Game.Objects.Transform>()
				},
				None = new ComponentType[4]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>(),
					ComponentType.ReadOnly<WarVisualProxyTag>(),
					ComponentType.ReadOnly<Prefab>()
				}
			});
			_placementBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
			NativeDefensePlacementBridge.ClearExpectedPlacement();
			NativeDefensePlacementBridge.SessionVersion = 0;
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			_loadStartedAt = 0f;
			_nextRecoveryScan = float.MaxValue;
			_recoveryPass = 0;
			_loadRecoveryComplete = true;
			_stableRecoveryPasses = 0;
			WarLog.Info("NATIVE DEFENSE PLACEMENT INTEGRATION READY v0.1.1.16: UIUpdate/realtime scanner registers committed objects while paused; one successful WSII placement ends the native preview/session; post-tool commit grace retained.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("DefensePlacement"))
			{
				_pendingRemoval.RemoveWhere((Entity e) => !EntityManager.Exists(e) || EntityManager.HasComponent<Deleted>(e));
				float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
				BeginRecoveryForLoadedCityIfNeeded(realtimeSinceStartup);
				TryRecoverLoadedDefenses(realtimeSinceStartup);
				if (NativeDefensePlacementBridge.ExpectedPrefab == Entity.Null || _allPlacementObjects.IsEmptyIgnoreFilter)
				{
					return;
				}
				if (NativeDefensePlacementBridge.IsExpectedPlacementToolActive())
				{
					_placementToolLostAt = -1f;
				}
				else
				{
					if (_placementToolLostAt < 0f)
					{
						_placementToolLostAt = realtimeSinceStartup;
						WarLog.Info("NATIVE DEFENSE PLACEMENT COMMIT GRACE v0.1.1.16: ObjectTool became inactive; continuing committed-object scan for 1.75 realtime seconds.");
					}
					if (realtimeSinceStartup - _placementToolLostAt > 1.75f)
					{
						NativeDefensePlacementBridge.ClearExpectedPlacement();
						_candidateFirstSeen.Clear();
						_seenCandidates.Clear();
						_sessionBaseline.Clear();
						_seenSessionVersion = -1;
						_placementToolLostAt = -1f;
						WarLog.Info("NATIVE DEFENSE PLACEMENT WATCH STOPPED v0.1.1.16: no stable committed object appeared during post-tool grace; WSII scanner returned idle.");
						return;
					}
				}
				if (realtimeSinceStartup < _nextScan)
				{
					return;
				}
				_nextScan = realtimeSinceStartup + 0.12f;
				Entity expectedPrefab = NativeDefensePlacementBridge.ExpectedPrefab;
				NativeDefensePlacementKind expectedKind = NativeDefensePlacementBridge.ExpectedKind;
				if (_seenSessionVersion != NativeDefensePlacementBridge.SessionVersion)
				{
					_seenSessionVersion = NativeDefensePlacementBridge.SessionVersion;
					_candidateFirstSeen.Clear();
					_seenCandidates.Clear();
					_staleCandidates.Clear();
					_sessionBaseline.Clear();
					_placementToolLostAt = -1f;
					RecoverSessionBaseline(expectedPrefab, expectedKind);
				}
				_seenCandidates.Clear();
				using (NativeArray<Entity> nativeArray = _allPlacementObjects.ToEntityArray(Allocator.Temp))
				{
					for (int num = 0; num < nativeArray.Length; num++)
					{
						Entity entity = nativeArray[num];
						if (!EntityManager.Exists(entity) || _pendingRemoval.Contains(entity) || EntityManager.HasComponent<Deleted>(entity) || EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab != expectedPrefab)
						{
							continue;
						}
						if (_sessionBaseline.Contains(entity))
						{
							if (!HasAnyDefenseComponent(entity) && AttachPlacedDefense(entity, EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position, expectedKind, chargePurchase: false))
							{
								WarLog.Info("NATIVE DEFENSE BASELINE LATE-SPAWN RECOVERY v0.0.26.1: kind=" + expectedKind.ToString() + " entity=" + Label(entity) + " charged=no.");
							}
						}
						else
						{
							if (HasAnyDefenseComponent(entity))
							{
								continue;
							}
							_seenCandidates.Add(entity);
							if (!_candidateFirstSeen.TryGetValue(entity, out var value))
							{
								_candidateFirstSeen[entity] = realtimeSinceStartup;
							}
							else if (!(realtimeSinceStartup - value < 0.55f))
							{
								float3 position = EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position;
								bool flag = AttachPlacedDefense(entity, position, expectedKind, chargePurchase: true);
								_candidateFirstSeen.Remove(entity);
								if (flag)
								{
									WarLog.Info("NATIVE DEFENSE PLACED v0.1.1.47: kind=" + expectedKind.ToString() + " entity=" + Label(entity) + " pos=" + Format(position) + " independentPurchase=yes commitWatch=retained.");
								}
								else
								{
									QueueRejectedPlacement(entity);
									WarLog.Warn("NATIVE DEFENSE PLACEMENT REJECTED v0.1.1.47: kind=" + expectedKind.ToString() + " entity=" + Label(entity) + " purchase/manpower check failed; native removal queued through EndFrameBarrier.");
								}
								NativeDefensePlacementBridge.TryEndPlacementAfterCommit(out var _, retainCommitWatch: true);
							}
						}
					}
				}
				_staleCandidates.Clear();
				foreach (KeyValuePair<Entity, float> item in _candidateFirstSeen)
				{
					if (!_seenCandidates.Contains(item.Key) || !EntityManager.Exists(item.Key))
					{
						_staleCandidates.Add(item.Key);
					}
				}
				for (int num2 = 0; num2 < _staleCandidates.Count; num2++)
				{
					_candidateFirstSeen.Remove(_staleCandidates[num2]);
				}
			}
		}

		internal void CapturePlacementBaseline(Entity prefab, NativeDefensePlacementKind kind, int sessionVersion)
		{
			_seenSessionVersion = sessionVersion;
			_candidateFirstSeen.Clear();
			_seenCandidates.Clear();
			_staleCandidates.Clear();
			_sessionBaseline.Clear();
			_placementToolLostAt = -1f;
			RecoverSessionBaseline(prefab, kind);
		}

		private void QueueRejectedPlacement(Entity entity)
		{
			if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity) && _pendingRemoval.Add(entity))
			{
				_placementBarrier.CreateCommandBuffer().AddComponent<Deleted>(entity);
			}
		}

		private void RecoverSessionBaseline(Entity wanted, NativeDefensePlacementKind kind)
		{
			if (wanted == Entity.Null || _allPlacementObjects.IsEmptyIgnoreFilter)
			{
				return;
			}
			int num = 0;
			using (NativeArray<Entity> nativeArray = _allPlacementObjects.ToEntityArray(Allocator.Temp))
			{
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity) || _pendingRemoval.Contains(entity) || EntityManager.HasComponent<Deleted>(entity) || EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab != wanted)
					{
						continue;
					}
					_sessionBaseline.Add(entity);
					if (!HasAnyDefenseComponent(entity) && !EntityManager.HasComponent<Unspawned>(entity))
					{
						Game.Objects.Transform componentData = EntityManager.GetComponentData<Game.Objects.Transform>(entity);
						if (AttachPlacedDefense(entity, componentData.m_Position, kind, chargePurchase: false))
						{
							num++;
							WarLog.Info("NATIVE DEFENSE SESSION BASELINE RECOVERY v0.0.26.1: kind=" + kind.ToString() + " entity=" + Label(entity) + " pos=" + Format(componentData.m_Position) + " charged=no.");
						}
					}
				}
			}
			if (num > 0 || _sessionBaseline.Count > 0)
			{
				int num2 = DefenseLogisticsService.ReconcileAssignedManpower(EntityManager);
				WarLog.Info("NATIVE DEFENSE SESSION BASELINE COMPLETE v0.0.26.1: kind=" + kind.ToString() + " existing=" + _sessionBaseline.Count + " recoveredNow=" + num + " assignedManpower=" + num2 + ". New commits after this baseline remain purchase-gated.");
			}
		}

		private bool HasAnyDefenseComponent(Entity e)
		{
			if (!EntityManager.HasComponent<WarRadarInstallation>(e) && !EntityManager.HasComponent<WarGepardInstallation>(e) && !EntityManager.HasComponent<WarPatriotInstallation>(e) && !EntityManager.HasComponent<WarPantsirInstallation>(e) && !EntityManager.HasComponent<WarThaadInstallation>(e) && !EntityManager.HasComponent<WarCramInstallation>(e))
			{
				return EntityManager.HasComponent<WarMsamInstallation>(e);
			}
			return true;
		}

		private bool AttachPlacedDefense(Entity e, float3 position, NativeDefensePlacementKind kind, bool chargePurchase)
		{
			string text = ProfileIdForKind(kind);
			if (chargePurchase && !DefenseLogisticsService.CanPurchase(EntityManager, text, out var reason))
			{
				WarLog.Warn("DEFENSE COMMIT REFUSED: profile='" + text + "' reason=" + reason);
				return false;
			}
			int runtimeId = _nextNativeId++;
			if (!EntityManager.HasComponent<DefensePosition>(e))
			{
				EntityManager.AddComponent<DefensePosition>(e);
			}
			EntityManager.SetComponentData(e, new DefensePosition
			{
				Value = position
			});
			if (!EntityManager.HasComponent<WarNativePlacedDefense>(e))
			{
				EntityManager.AddComponent<WarNativePlacedDefense>(e);
			}
			EntityManager.SetComponentData(e, new WarNativePlacedDefense
			{
				Kind = kind
			});
			string text2;
			switch (kind)
			{
			case NativeDefensePlacementKind.Radar:
			case NativeDefensePlacementKind.Trml4d:
			{
				text2 = ProfileIdForKind(kind);
				if (!DefenseRegistry.TryGet(text2, out var profile2) || profile2 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarRadarInstallation>(e);
				EntityManager.SetComponentData(e, new WarRadarInstallation
				{
					RuntimeId = runtimeId,
					State = RadarState.Online,
					DetectionRange = profile2.RadarRange,
					TrackRange = profile2.TrackRange,
					ClassificationRange = profile2.ClassificationRange
				});
				break;
			}
			case NativeDefensePlacementKind.Gepard:
			{
				text2 = "gepard";
				if (!WeaponRegistry.TryGet("gepard_35mm", out var profile3) || profile3 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarGepardInstallation>(e);
				EntityManager.SetComponentData(e, new WarGepardInstallation
				{
					RuntimeId = runtimeId,
					State = DefenseCombatState.Idle,
					Ammo = profile3.Magazine,
					MagazineCapacity = profile3.Magazine,
					EngagementRange = profile3.Range,
					ProjectileSpeed = profile3.ProjectileSpeed,
					BurstCooldown = ((profile3.BurstCooldownSeconds > 0f) ? profile3.BurstCooldownSeconds : 0.18f),
					CooldownRemaining = 0f,
					Target = Entity.Null,
					TargetRuntimeId = 0,
					BurstsFired = 0,
					ConfirmedHits = 0
				});
				break;
			}
			case NativeDefensePlacementKind.Zu23:
			case NativeDefensePlacementKind.Shika:
			case NativeDefensePlacementKind.Pgz09:
			case NativeDefensePlacementKind.Skyranger30:
			{
				text2 = ProfileIdForKind(kind);
				if (!DefenseRegistry.TryGet(text2, out var profile8) || profile8 == null || profile8.WeaponIds == null || profile8.WeaponIds.Length == 0 || !WeaponRegistry.TryGet(profile8.WeaponIds[0], out var profile9) || profile9 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarGepardInstallation>(e);
				EntityManager.SetComponentData(e, new WarGepardInstallation
				{
					RuntimeId = runtimeId,
					State = DefenseCombatState.Idle,
					Ammo = profile9.Magazine,
					MagazineCapacity = profile9.Magazine,
					EngagementRange = profile9.Range,
					ProjectileSpeed = profile9.ProjectileSpeed,
					BurstCooldown = ((profile9.BurstCooldownSeconds > 0f) ? profile9.BurstCooldownSeconds : 0.18f),
					CooldownRemaining = 0f,
					Target = Entity.Null,
					TargetRuntimeId = 0,
					BurstsFired = 0,
					ConfirmedHits = 0
				});
				break;
			}
			case NativeDefensePlacementKind.Type93:
			case NativeDefensePlacementKind.IronDome:
			case NativeDefensePlacementKind.Avenger:
			case NativeDefensePlacementKind.Nasams3:
			case NativeDefensePlacementKind.IrisTSlm:
			case NativeDefensePlacementKind.Barak8:
			case NativeDefensePlacementKind.SampTNg:
			case NativeDefensePlacementKind.SkySonic:
			case NativeDefensePlacementKind.SkyKnight:
			{
				text2 = ProfileIdForKind(kind);
				if (!DefenseRegistry.TryGet(text2, out var profile6) || profile6 == null || profile6.WeaponIds == null || profile6.WeaponIds.Length == 0 || !WeaponRegistry.TryGet(profile6.WeaponIds[0], out var profile7) || profile7 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarMsamInstallation>(e);
				EntityManager.SetComponentData(e, new WarMsamInstallation
				{
					RuntimeId = runtimeId,
					State = AdvancedDefenseState.Idle,
					MissileAmmo = profile7.Magazine,
					MissileCapacity = profile7.Magazine,
					EngagementRange = profile7.Range,
					CooldownRemaining = 0f,
					CooldownSeconds = profile7.CooldownSeconds,
					MissilesFired = 0,
					ConfirmedHits = 0,
					Target = Entity.Null,
					TargetRuntimeId = 0
				});
				break;
			}
			case NativeDefensePlacementKind.Patriot:
			{
				text2 = "patriot";
				if (!WeaponRegistry.TryGet("patriot_sam", out var profile4) || profile4 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarPatriotInstallation>(e);
				EntityManager.SetComponentData(e, new WarPatriotInstallation
				{
					RuntimeId = runtimeId,
					State = PatriotState.Idle,
					Ammo = profile4.Magazine,
					MagazineCapacity = profile4.Magazine,
					EngagementRange = profile4.Range,
					MinimumRange = profile4.MinimumRange,
					MissileSpeed = profile4.ProjectileSpeed,
					CooldownRemaining = 0f,
					CooldownSeconds = profile4.CooldownSeconds,
					Target = Entity.Null,
					TargetRuntimeId = 0,
					MissilesFired = 0,
					ConfirmedHits = 0
				});
				break;
			}
			case NativeDefensePlacementKind.Pantsir:
			case NativeDefensePlacementKind.K30Biho:
			case NativeDefensePlacementKind.Tunguska:
			{
				text2 = ProfileIdForKind(kind);
				WeaponProfile weaponProfile = null;
				WeaponProfile weaponProfile2 = null;
				if (!DefenseRegistry.TryGet(text2, out var profile10) || profile10 == null || profile10.WeaponIds == null)
				{
					return false;
				}
				for (int i = 0; i < profile10.WeaponIds.Length; i++)
				{
					if (WeaponRegistry.TryGet(profile10.WeaponIds[i], out var profile11) && profile11 != null)
					{
						if (profile11.Kind == WeaponKind.Gun && weaponProfile2 == null)
						{
							weaponProfile2 = profile11;
						}
						else if ((profile11.Kind == WeaponKind.SurfaceToAirMissile || profile11.Kind == WeaponKind.AntiBallisticMissile) && weaponProfile == null)
						{
							weaponProfile = profile11;
						}
					}
				}
				if (weaponProfile == null || weaponProfile2 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarPantsirInstallation>(e);
				EntityManager.SetComponentData(e, new WarPantsirInstallation
				{
					RuntimeId = runtimeId,
					State = AdvancedDefenseState.Idle,
					MissileAmmo = weaponProfile.Magazine,
					MissileCapacity = weaponProfile.Magazine,
					GunAmmo = weaponProfile2.Magazine,
					GunCapacity = weaponProfile2.Magazine,
					MissileRange = weaponProfile.Range,
					GunRange = weaponProfile2.Range,
					MissileCooldownRemaining = 0f,
					GunCooldownRemaining = 0f,
					MissileCooldownSeconds = weaponProfile.CooldownSeconds,
					GunCooldownSeconds = weaponProfile2.CooldownSeconds,
					MissilesFired = 0,
					GunBurstsFired = 0,
					ConfirmedHits = 0,
					Target = Entity.Null,
					TargetRuntimeId = 0
				});
				break;
			}
			case NativeDefensePlacementKind.Cram:
			{
				text2 = "cram";
				if (!WeaponRegistry.TryGet("cram_20mm", out var profile12) || profile12 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarCramInstallation>(e);
				EntityManager.SetComponentData(e, new WarCramInstallation
				{
					RuntimeId = runtimeId,
					State = AdvancedDefenseState.Idle,
					GunAmmo = profile12.Magazine,
					GunCapacity = profile12.Magazine,
					GunRange = profile12.Range,
					GunCooldownRemaining = 0f,
					GunCooldownSeconds = profile12.CooldownSeconds,
					AudioCooldownRemaining = 0f,
					GunBurstsFired = 0,
					ConfirmedHits = 0,
					Target = Entity.Null,
					TargetRuntimeId = 0
				});
				break;
			}
			case NativeDefensePlacementKind.Msam:
			{
				text2 = "msam";
				if (!WeaponRegistry.TryGet("msam_sam", out var profile5) || profile5 == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarMsamInstallation>(e);
				EntityManager.SetComponentData(e, new WarMsamInstallation
				{
					RuntimeId = runtimeId,
					State = AdvancedDefenseState.Idle,
					MissileAmmo = profile5.Magazine,
					MissileCapacity = profile5.Magazine,
					EngagementRange = profile5.Range,
					CooldownRemaining = 0f,
					CooldownSeconds = profile5.CooldownSeconds,
					MissilesFired = 0,
					ConfirmedHits = 0,
					Target = Entity.Null,
					TargetRuntimeId = 0
				});
				break;
			}
			default:
			{
				text2 = "thaad";
				if (!WeaponRegistry.TryGet("thaad_abm", out var profile) || profile == null)
				{
					return false;
				}
				EntityManager.AddComponent<WarThaadInstallation>(e);
				EntityManager.SetComponentData(e, new WarThaadInstallation
				{
					RuntimeId = runtimeId,
					State = AdvancedDefenseState.Idle,
					MissileAmmo = profile.Magazine,
					MissileCapacity = profile.Magazine,
					EngagementRange = profile.Range,
					CooldownRemaining = 0f,
					CooldownSeconds = profile.CooldownSeconds,
					MissilesFired = 0,
					ConfirmedHits = 0,
					Target = Entity.Null,
					TargetRuntimeId = 0
				});
				break;
			}
			}
			if (!(chargePurchase ? DefenseLogisticsService.TryAttachPurchasedDefense(EntityManager, e, text2) : DefenseLogisticsService.TryAttachRecoveredDefense(EntityManager, e, text2)))
			{
				return false;
			}
			if (kind != NativeDefensePlacementKind.Radar && kind != NativeDefensePlacementKind.Trml4d)
			{
				DefenseCrewExperienceService.Ensure(EntityManager, e);
				SyncCrewLifetimeFromWeaponCounters(e, kind);
			}
			EntityManager.SetName(e, "WSII Native " + kind.ToString() + " #" + runtimeId);
			DefenseTopologyRevision.MarkChanged();
			return true;
		}

		private void BeginRecoveryForLoadedCityIfNeeded(float now)
		{
			if (_citySystem == null)
			{
				try
				{
					_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
				}
				catch
				{
					return;
				}
			}
			Entity entity;
			try
			{
				entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			}
			catch
			{
				entity = Entity.Null;
			}
			if (!(entity == Entity.Null) && EntityManager.Exists(entity) && !(entity == _recoveryCity))
			{
				_recoveryCity = entity;
				_recoveryPrefabs.Clear();
				_recoveryPrefabProbe = 0;
				_recoveryEntities = null;
				_recoveryCursor = 0;
				_loadStartedAt = now;
				_nextRecoveryScan = now + 0.2f;
				_recoveryPass = 0;
				_stableRecoveryPasses = 0;
				_recoveryFoundationReadyAt = -1f;
				_recoveryFoundationWaitLogged = false;
				_loadRecoveryComplete = false;
				WarLog.Info("NATIVE DEFENSE RECOVERY START v0.1.1.2: city=" + Label(entity) + " bounded post-load recovery armed; timer waits for WSII logistics foundation.");
			}
		}

		private void TryRecoverLoadedDefenses(float now)
		{
			if (NativeDefensePlacementBridge.ExpectedPrefab != Entity.Null || _loadRecoveryComplete || now < _nextRecoveryScan || _allPlacementObjects.IsEmptyIgnoreFilter)
			{
				return;
			}
			if (!DefenseLogisticsService.TryGetGlobal(EntityManager, out var _, out var _))
			{
				if (!_recoveryFoundationWaitLogged)
				{
					_recoveryFoundationWaitLogged = true;
					WarLog.Info("NATIVE DEFENSE RECOVERY WAIT v0.1.1.2: city static objects will not consume recovery passes until WarState/WarLogisticsState are ready.");
				}
				_nextRecoveryScan = now + 0.5f;
				return;
			}
			if (_recoveryFoundationReadyAt < 0f)
			{
				_recoveryFoundationReadyAt = now;
				WarLog.Info("NATIVE DEFENSE RECOVERY FOUNDATION READY v0.1.1.2: post-load hydration window starts now.");
			}
			if (now - _recoveryFoundationReadyAt >= 30f)
			{
				_loadRecoveryComplete = true;
				_nextRecoveryScan = float.MaxValue;
				_recoveryEntities = null;
				List<string> list = new List<string>();
				string[] recoveryPrefabNames = RecoveryPrefabNames;
				foreach (string text in recoveryPrefabNames)
				{
					if (!_recoveryPrefabs.TryGetValue(text, out var value) || value == Entity.Null)
					{
						list.Add(text);
					}
				}
				WarLog.Warn("NATIVE DEFENSE RECOVERY BUDGET COMPLETE: missing=" + string.Join(",", list.ToArray()) + ". Missing assets will not trigger repeated registry scans.");
				return;
			}
			PrefabSystem orCreateSystemManaged;
			try
			{
				orCreateSystemManaged = World.GetOrCreateSystemManaged<PrefabSystem>();
			}
			catch
			{
				return;
			}
			while (_recoveryPrefabProbe < RecoveryPrefabNames.Length)
			{
				string text2 = RecoveryPrefabNames[_recoveryPrefabProbe++];
				if (!_recoveryPrefabs.TryGetValue(text2, out var value2) || !(value2 != Entity.Null) || !EntityManager.Exists(value2))
				{
					_recoveryPrefabs[text2] = ExternalStaticPrefabUtility.FindPrefabEntity(orCreateSystemManaged, EntityManager, text2);
					return;
				}
			}
			if (_recoveryEntities == null)
			{
				using (NativeArray<Entity> nativeArray = _allPlacementObjects.ToEntityArray(Allocator.Temp))
				{
					_recoveryEntities = nativeArray.ToArray();
				}
				_recoveryCursor = 0;
				_batchRecognized = 0;
				_batchRecovered = 0;
				_recoveryPass++;
			}
			Entity entity = _recoveryPrefabs["radarstationaryws2"];
			Entity entity2 = _recoveryPrefabs["giraffeambws2"];
			Entity entity3 = _recoveryPrefabs["trml4dws2"];
			Entity entity4 = _recoveryPrefabs["skysonicws2"];
			Entity entity5 = _recoveryPrefabs["gepardnewws2"];
			Entity entity6 = _recoveryPrefabs["gepardws2"];
			Entity entity7 = _recoveryPrefabs["patriotm901ws2"];
			Entity entity8 = _recoveryPrefabs["96K6Pantsir"];
			Entity entity9 = _recoveryPrefabs["thaadws2"];
			Entity entity10 = _recoveryPrefabs["cramws2"];
			Entity entity11 = _recoveryPrefabs["msamws2"];
			Entity entity12 = _recoveryPrefabs["zu23ws2"];
			Entity entity13 = _recoveryPrefabs["shikaws2"];
			Entity entity14 = _recoveryPrefabs["pgz90ws2"];
			Entity entity15 = _recoveryPrefabs["skyranger30ws2"];
			Entity entity16 = _recoveryPrefabs["type93ws2"];
			Entity entity17 = _recoveryPrefabs["irondomews2"];
			Entity entity18 = _recoveryPrefabs["avengerws2"];
			Entity entity19 = _recoveryPrefabs["nasams3ws2"];
			Entity entity20 = _recoveryPrefabs["iristslmws2"];
			Entity entity21 = _recoveryPrefabs["barak8ws2"];
			Entity entity22 = _recoveryPrefabs["k30bihows2"];
			Entity entity23 = _recoveryPrefabs["2k22tunguskaws2"];
			Entity entity24 = _recoveryPrefabs["skyknightws2"];
			bool flag = (entity != Entity.Null || entity2 != Entity.Null) && entity5 != Entity.Null && entity7 != Entity.Null && entity8 != Entity.Null && entity9 != Entity.Null;
			if (!(entity2 != Entity.Null) && !(entity3 != Entity.Null) && !(entity4 != Entity.Null) && !(entity != Entity.Null) && !(entity5 != Entity.Null) && !(entity6 != Entity.Null) && !(entity7 != Entity.Null) && !(entity8 != Entity.Null) && !(entity9 != Entity.Null) && !(entity10 != Entity.Null) && !(entity11 != Entity.Null) && !(entity12 != Entity.Null) && !(entity13 != Entity.Null) && !(entity14 != Entity.Null) && !(entity15 != Entity.Null) && !(entity16 != Entity.Null) && !(entity17 != Entity.Null) && !(entity18 != Entity.Null) && !(entity19 != Entity.Null) && !(entity20 != Entity.Null) && !(entity21 != Entity.Null) && !(entity22 != Entity.Null) && !(entity23 != Entity.Null) && !(entity24 != Entity.Null))
			{
				_recoveryEntities = null;
				_recoveryPrefabProbe = 0;
				_nextRecoveryScan = now + 1.25f;
				return;
			}
			int num = _batchRecovered;
			int num2 = _batchRecognized;
			Entity[] array = _recoveryEntities;
			Stopwatch stopwatch = Stopwatch.StartNew();
			while (_recoveryCursor < array.Length)
			{
				if (stopwatch.Elapsed.TotalMilliseconds >= 2.0)
				{
					_batchRecognized = num2;
					_batchRecovered = num;
					return;
				}
				Entity entity25 = array[_recoveryCursor++];
				if (!EntityManager.Exists(entity25) || _pendingRemoval.Contains(entity25) || !EntityManager.HasComponent<PrefabRef>(entity25) || EntityManager.HasComponent<Deleted>(entity25))
				{
					continue;
				}
				PrefabRef componentData = EntityManager.GetComponentData<PrefabRef>(entity25);
				NativeDefensePlacementKind nativeDefensePlacementKind;
				if (componentData.m_Prefab == entity && entity != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Radar;
				}
				else if (componentData.m_Prefab == entity2 && entity2 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Radar;
				}
				else if (componentData.m_Prefab == entity3 && entity3 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Trml4d;
				}
				else if (componentData.m_Prefab == entity4 && entity4 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.SkySonic;
				}
				else if (componentData.m_Prefab == entity5 && entity5 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Gepard;
				}
				else if (componentData.m_Prefab == entity6 && entity6 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Gepard;
					if (entity5 != Entity.Null)
					{
						componentData.m_Prefab = entity5;
						EntityManager.SetComponentData(entity25, componentData);
						if (!EntityManager.HasComponent<Updated>(entity25))
						{
							EntityManager.AddComponent<Updated>(entity25);
						}
						WarLog.Info("GEPARD PREFAB MIGRATION v0.1.1.24: entity=" + Label(entity25) + " legacy='gepardws2' -> 'gepardnewws2' transform/gameplay preserved.");
					}
				}
				else if (componentData.m_Prefab == entity7 && entity7 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Patriot;
				}
				else if (componentData.m_Prefab == entity8 && entity8 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Pantsir;
				}
				else if (componentData.m_Prefab == entity9 && entity9 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Thaad;
				}
				else if (componentData.m_Prefab == entity10 && entity10 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Cram;
				}
				else if (componentData.m_Prefab == entity11 && entity11 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Msam;
				}
				else if (componentData.m_Prefab == entity12 && entity12 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Zu23;
				}
				else if (componentData.m_Prefab == entity13 && entity13 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Shika;
				}
				else if (componentData.m_Prefab == entity14 && entity14 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Pgz09;
				}
				else if (componentData.m_Prefab == entity15 && entity15 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Skyranger30;
				}
				else if (componentData.m_Prefab == entity16 && entity16 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Type93;
				}
				else if (componentData.m_Prefab == entity17 && entity17 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.IronDome;
				}
				else if (componentData.m_Prefab == entity18 && entity18 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Avenger;
				}
				else if (componentData.m_Prefab == entity19 && entity19 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Nasams3;
				}
				else if (componentData.m_Prefab == entity20 && entity20 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.IrisTSlm;
				}
				else if (componentData.m_Prefab == entity21 && entity21 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Barak8;
				}
				else if (componentData.m_Prefab == entity22 && entity22 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.K30Biho;
				}
				else if (componentData.m_Prefab == entity23 && entity23 != Entity.Null)
				{
					nativeDefensePlacementKind = NativeDefensePlacementKind.Tunguska;
				}
				else
				{
					if (!(componentData.m_Prefab == entity24) || !(entity24 != Entity.Null))
					{
						continue;
					}
					nativeDefensePlacementKind = NativeDefensePlacementKind.SkyKnight;
				}
				if (EntityManager.HasComponent<WarDefenseIdentity>(entity25))
				{
					nativeDefensePlacementKind = DefenseRuntimeRules.RecoveryKind(nativeDefensePlacementKind, EntityManager.GetComponentData<WarDefenseIdentity>(entity25).ProfileId.ToString());
				}
				else if (EntityManager.HasComponent<WarNativePlacedDefense>(entity25))
				{
					NativeDefensePlacementKind kind = EntityManager.GetComponentData<WarNativePlacedDefense>(entity25).Kind;
					nativeDefensePlacementKind = DefenseRuntimeRules.RecoveryKind(nativeDefensePlacementKind, ProfileIdForKind(kind));
				}
				Entity entity26;
				if (nativeDefensePlacementKind == NativeDefensePlacementKind.Radar && componentData.m_Prefab == entity)
				{
					entity26 = entity2;
				}
				else
				{
					entity26 = ((nativeDefensePlacementKind == NativeDefensePlacementKind.SkySonic && componentData.m_Prefab == entity9) ? entity4 : Entity.Null);
				}
				if (entity26 != Entity.Null && entity26 != componentData.m_Prefab)
				{
					componentData.m_Prefab = entity26;
					EntityManager.SetComponentData(entity25, componentData);
					if (!EntityManager.HasComponent<Updated>(entity25))
					{
						EntityManager.AddComponent<Updated>(entity25);
					}
				}
				num2++;
				bool flag2 = HasAnyDefenseComponent(entity25);
				if (flag2 || !(NativeDefensePlacementBridge.ExpectedPrefab != Entity.Null) || !(componentData.m_Prefab == NativeDefensePlacementBridge.ExpectedPrefab))
				{
					Game.Objects.Transform componentData2 = EntityManager.GetComponentData<Game.Objects.Transform>(entity25);
					if (flag2 ? RepairRecoveredMetadata(entity25, componentData2.m_Position, nativeDefensePlacementKind) : AttachPlacedDefense(entity25, componentData2.m_Position, nativeDefensePlacementKind, chargePurchase: false))
					{
						num++;
						WarLog.Info("NATIVE DEFENSE LOAD RECOVERY v0.0.26.1: kind=" + nativeDefensePlacementKind.ToString() + " entity=" + Label(entity25) + " pos=" + Format(componentData2.m_Position) + " mode=" + (flag2 ? "metadata-reconcile" : "full-reattach") + " charged=no pass=" + _recoveryPass + ".");
					}
				}
			}
			_recoveryEntities = null;
			_recoveryPrefabProbe = 0;
			_nextRecoveryScan = now + 1.25f;
			int num3 = DefenseLogisticsService.ReconcileAssignedManpower(EntityManager);
			_stableRecoveryPasses = ((num == 0) ? (_stableRecoveryPasses + 1) : 0);
			if (num2 > 0 && (_recoveryPass == 1 || num > 0))
			{
				DefenseTopologyRevision.MarkChanged();
				UiTelemetryRevision.MarkDefense();
			}
			float num4 = ((_recoveryFoundationReadyAt >= 0f) ? (now - _recoveryFoundationReadyAt) : 0f);
			bool flag3 = flag && num4 >= 10f && _stableRecoveryPasses >= 3;
			bool flag4 = num4 >= 30f;
			if ((num > 0 || _recoveryPass == 1) | flag3 | flag4)
			{
				WarLog.Info("NATIVE DEFENSE RECOVERY PASS v0.1.1.2: recognized=" + num2 + " recovered=" + num + " assignedManpower=" + num3 + " pass=" + _recoveryPass + " elapsed=" + num4.ToString("0.0") + "s complete=" + ((flag3 | flag4) ? "yes" : "no") + ".");
			}
			if (flag3 | flag4)
			{
				_loadRecoveryComplete = true;
				_nextRecoveryScan = float.MaxValue;
				WarLog.Info("NATIVE DEFENSE RECOVERY COMPLETE v0.1.1.2: city=" + Label(_recoveryCity) + " recognized=" + num2 + " passes=" + _recoveryPass + " assignedManpower=" + num3 + ". No further full-map recovery scans will run for this city.");
			}
		}

		private bool RepairRecoveredMetadata(Entity e, float3 position, NativeDefensePlacementKind kind)
		{
			bool flag = false;
			if (!EntityManager.HasComponent<DefensePosition>(e))
			{
				EntityManager.AddComponent<DefensePosition>(e);
				flag = true;
			}
			EntityManager.SetComponentData(e, new DefensePosition
			{
				Value = position
			});
			if (!EntityManager.HasComponent<WarNativePlacedDefense>(e))
			{
				EntityManager.AddComponent<WarNativePlacedDefense>(e);
				flag = true;
			}
			EntityManager.SetComponentData(e, new WarNativePlacedDefense
			{
				Kind = kind
			});
			if (kind == NativeDefensePlacementKind.Cram && EntityManager.HasComponent<WarCramInstallation>(e))
			{
				float num = ((WeaponRegistry.TryGet("cram_20mm", out var profile) && profile != null) ? profile.Range : 1486f);
				WarCramInstallation componentData = EntityManager.GetComponentData<WarCramInstallation>(e);
				if (math.abs(componentData.GunRange - num) > 0.01f)
				{
					componentData.GunRange = num;
					EntityManager.SetComponentData(e, componentData);
					flag = true;
				}
			}
			if (!EntityManager.HasComponent<WarDefenseIdentity>(e) || !EntityManager.HasComponent<WarDefenseLogistics>(e))
			{
				if (!DefenseLogisticsService.TryAttachRecoveredDefense(EntityManager, e, ProfileIdForKind(kind)))
				{
					return false;
				}
				flag = true;
			}
			if (kind != NativeDefensePlacementKind.Radar && kind != NativeDefensePlacementKind.Trml4d)
			{
				bool flag2 = EntityManager.HasComponent<WarDefenseCrewExperience>(e);
				DefenseCrewExperienceService.Ensure(EntityManager, e);
				SyncCrewLifetimeFromWeaponCounters(e, kind);
				if (!flag2)
				{
					flag = true;
				}
			}
			if (EntityManager.HasComponent<WarDefenseIdentity>(e))
			{
				string text = EntityManager.GetComponentData<WarDefenseIdentity>(e).CustomName.ToString().Trim();
				if (!string.IsNullOrEmpty(text))
				{
					EntityManager.SetName(e, text);
				}
			}
			if (flag)
			{
				DefenseTopologyRevision.MarkChanged();
				UiTelemetryRevision.MarkDefense();
			}
			return flag;
		}

		private void SyncCrewLifetimeFromWeaponCounters(Entity e, NativeDefensePlacementKind kind)
		{
			if (!(e == Entity.Null) && EntityManager.Exists(e) && kind != NativeDefensePlacementKind.Radar && kind != NativeDefensePlacementKind.Trml4d)
			{
				int kills = 0;
				int hits = 0;
				int missiles = 0;
				int gunBursts = 0;
				int gunRounds = 0;
				if (EntityManager.HasComponent<WarGepardInstallation>(e))
				{
					WarGepardInstallation componentData = EntityManager.GetComponentData<WarGepardInstallation>(e);
					kills = componentData.ConfirmedKills;
					hits = componentData.ConfirmedHits;
					gunBursts = componentData.BurstsFired;
					gunRounds = componentData.BurstsFired * 10;
				}
				else if (EntityManager.HasComponent<WarPatriotInstallation>(e))
				{
					WarPatriotInstallation componentData2 = EntityManager.GetComponentData<WarPatriotInstallation>(e);
					kills = componentData2.ConfirmedKills;
					hits = componentData2.ConfirmedHits;
					missiles = componentData2.MissilesFired;
				}
				else if (EntityManager.HasComponent<WarPantsirInstallation>(e))
				{
					WarPantsirInstallation componentData3 = EntityManager.GetComponentData<WarPantsirInstallation>(e);
					kills = componentData3.ConfirmedKills;
					hits = componentData3.ConfirmedHits;
					missiles = componentData3.MissilesFired;
					gunBursts = componentData3.GunBurstsFired;
					gunRounds = componentData3.GunBurstsFired * 10;
				}
				else if (EntityManager.HasComponent<WarThaadInstallation>(e))
				{
					WarThaadInstallation componentData4 = EntityManager.GetComponentData<WarThaadInstallation>(e);
					kills = componentData4.ConfirmedKills;
					hits = componentData4.ConfirmedHits;
					missiles = componentData4.MissilesFired;
				}
				else if (EntityManager.HasComponent<WarCramInstallation>(e))
				{
					WarCramInstallation componentData5 = EntityManager.GetComponentData<WarCramInstallation>(e);
					kills = componentData5.ConfirmedKills;
					hits = componentData5.ConfirmedHits;
					gunBursts = componentData5.GunBurstsFired;
					gunRounds = componentData5.GunBurstsFired * 12;
				}
				else if (EntityManager.HasComponent<WarMsamInstallation>(e))
				{
					WarMsamInstallation componentData6 = EntityManager.GetComponentData<WarMsamInstallation>(e);
					kills = componentData6.ConfirmedKills;
					hits = componentData6.ConfirmedHits;
					missiles = componentData6.MissilesFired;
				}
				DefenseCrewExperienceService.ImportLifetimeMinimums(EntityManager, e, kills, hits, missiles, gunBursts, gunRounds);
			}
		}

		private static string ProfileIdForKind(NativeDefensePlacementKind kind)
		{
			return kind switch
			{
				NativeDefensePlacementKind.Radar => "early_warning_radar", 
				NativeDefensePlacementKind.Gepard => "gepard", 
				NativeDefensePlacementKind.Patriot => "patriot", 
				NativeDefensePlacementKind.Pantsir => "pantsir", 
				NativeDefensePlacementKind.Cram => "cram", 
				NativeDefensePlacementKind.Msam => "msam", 
				NativeDefensePlacementKind.Zu23 => "zu23", 
				NativeDefensePlacementKind.Shika => "shika", 
				NativeDefensePlacementKind.Pgz09 => "pgz09", 
				NativeDefensePlacementKind.Skyranger30 => "skyranger30", 
				NativeDefensePlacementKind.Type93 => "type93", 
				NativeDefensePlacementKind.IronDome => "iron_dome", 
				NativeDefensePlacementKind.Avenger => "avenger", 
				NativeDefensePlacementKind.Nasams3 => "nasams3", 
				NativeDefensePlacementKind.IrisTSlm => "iris_t_slm", 
				NativeDefensePlacementKind.Barak8 => "barak8", 
				NativeDefensePlacementKind.SampTNg => "samp_t_ng", 
				NativeDefensePlacementKind.SkySonic => "skysonic", 
				NativeDefensePlacementKind.Trml4d => "trml4d", 
				NativeDefensePlacementKind.K30Biho => "k30_biho", 
				NativeDefensePlacementKind.Tunguska => "tunguska", 
				NativeDefensePlacementKind.SkyKnight => "skyknight", 
				_ => "thaad", 
			};
		}

		private static string Label(Entity e)
		{
			return e.Index + ":" + e.Version;
		}

		private static string Format(float3 p)
		{
			return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
		}

		[Preserve]
		public NativeDefensePlacementIntegrationSystem()
		{
		}
	}
}
