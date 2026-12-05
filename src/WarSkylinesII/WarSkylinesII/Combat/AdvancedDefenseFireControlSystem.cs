using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Conflict;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Stats;
using WarSkylinesII.Targeting;
using WarSkylinesII.Threats;
using WarSkylinesII.UI;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.Combat
{
	[CompilerGenerated]
	public sealed class AdvancedDefenseFireControlSystem : SystemBase
	{
		private struct TargetSolution
		{
			public Entity Entity;

			public WarThreat Threat;

			public ThreatPosition Position;

			public ThreatMotion Motion;

			public RadarContact Contact;

			public float Distance;
		}

		private struct EngagementReservation
		{
			public int Count;

			public float YoungestAge;
		}

		private const float FollowupReservationSeconds = 0.9f;

		private const int MaxLiveInterceptorsPerThreat = 2;

		private EntityQuery _pantsirs;

		private EntityQuery _thaads;

		private EntityQuery _crams;

		private EntityQuery _msams;

		private EntityQuery _threats;

		private EntityQuery _advancedMissiles;

		private EntityQuery _patriotMissiles;

		private static int s_nextPantsirGunId = 500001;

		private static int s_nextCramGunId = 700001;

		private readonly Dictionary<int, float3> _pantsirAimDirections = new Dictionary<int, float3>();

		private readonly Dictionary<int, float3> _cramAimDirections = new Dictionary<int, float3>();

		private readonly Dictionary<int, EngagementReservation> _missileReservations = new Dictionary<int, EngagementReservation>(32);

		private const float PantsirTraverseDegreesPerSecond = 70f;

		private const float CramTraverseDegreesPerSecond = 115f;

		private const float PantsirAlignmentToleranceDegrees = 1.35f;

		private const float CramAlignmentToleranceDegrees = 1f;

		private const float PantsirSpreadMrad = 4f;

		private const float CramSpreadMrad = 2.5f;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_pantsirs = GetEntityQuery(ComponentType.ReadWrite<WarPantsirInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_thaads = GetEntityQuery(ComponentType.ReadWrite<WarThaadInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_crams = GetEntityQuery(ComponentType.ReadWrite<WarCramInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_msams = GetEntityQuery(ComponentType.ReadWrite<WarMsamInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_threats = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>(), ComponentType.ReadOnly<RadarContact>());
			_advancedMissiles = GetEntityQuery(ComponentType.ReadOnly<WarAdvancedSamMissile>());
			_patriotMissiles = GetEntityQuery(ComponentType.ReadOnly<WarPatriotMissile>());
			WarAudioService.Initialize();
			WarLog.Info("ADVANCED DEFENSE FIRE CONTROL READY v0.1.1.4: Pantsir 70deg/s + 4.0mrad, C-RAM 115deg/s + 2.5mrad physical dispersion; realistic-size gun contact envelopes replace the former 10-16m packet radius.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			using (WarPerformanceProbe.Measure("AdvancedFireControl"))
			{
				if (_pantsirs.IsEmptyIgnoreFilter && _thaads.IsEmptyIgnoreFilter && _crams.IsEmptyIgnoreFilter && _msams.IsEmptyIgnoreFilter)
				{
					return;
				}
				float num = World.Time.DeltaTime;
				if (num <= 0f)
				{
					return;
				}
				if (num > 0.2f)
				{
					num = 0.2f;
				}
				if (_threats.IsEmptyIgnoreFilter)
				{
					return;
				}
				Dictionary<int, EngagementReservation> reservedTargets = BuildMissileReservations();
				using NativeArray<Entity> threats = _threats.ToEntityArray(Allocator.Temp);
				ProcessCrams(threats, num);
				ProcessPantsirs(threats, num, reservedTargets);
				ProcessMsams(threats, num, reservedTargets);
				ProcessThaads(threats, num, reservedTargets);
			}
		}

		private Dictionary<int, EngagementReservation> BuildMissileReservations()
		{
			Dictionary<int, EngagementReservation> dictionary = _missileReservations;
			dictionary.Clear();
			if (!_advancedMissiles.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarAdvancedSamMissile> nativeArray = _advancedMissiles.ToComponentDataArray<WarAdvancedSamMissile>(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					WarAdvancedSamMissile warAdvancedSamMissile = nativeArray[i];
					if (warAdvancedSamMissile.GuidanceLost == 0 && warAdvancedSamMissile.TargetRuntimeId > 0)
					{
						RecordReservation(dictionary, warAdvancedSamMissile.TargetRuntimeId, math.max(0f, warAdvancedSamMissile.EngagementAge));
					}
				}
			}
			if (!_patriotMissiles.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarPatriotMissile> nativeArray2 = _patriotMissiles.ToComponentDataArray<WarPatriotMissile>(Allocator.Temp);
				for (int j = 0; j < nativeArray2.Length; j++)
				{
					WarPatriotMissile warPatriotMissile = nativeArray2[j];
					if (warPatriotMissile.GuidanceLost == 0 && warPatriotMissile.TargetRuntimeId > 0)
					{
						RecordReservation(dictionary, warPatriotMissile.TargetRuntimeId, math.max(0f, warPatriotMissile.EngagementAge));
					}
				}
			}
			return dictionary;
		}

		private static void RecordReservation(Dictionary<int, EngagementReservation> reservations, int runtimeId, float age)
		{
			if (reservations != null && runtimeId > 0)
			{
				if (!reservations.TryGetValue(runtimeId, out var value))
				{
					value.Count = 1;
					value.YoungestAge = age;
				}
				else
				{
					value.Count++;
					value.YoungestAge = math.min(value.YoungestAge, age);
				}
				reservations[runtimeId] = value;
			}
		}

		private static void RecordNewLaunch(Dictionary<int, EngagementReservation> reservations, int runtimeId)
		{
			RecordReservation(reservations, runtimeId, 0f);
		}

		private void ProcessCrams(NativeArray<Entity> threats, float dt)
		{
			if (_crams.IsEmptyIgnoreFilter)
			{
				return;
			}
			float localTrackRange = ((DefenseRegistry.TryGet("cram", out var profile) && profile != null) ? profile.TrackRange : 6500f);
			using NativeArray<Entity> nativeArray = _crams.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity) || !DefenseLogisticsService.IsOperational(EntityManager, entity) || !StrategicDamageService.IsCombatOperational(EntityManager, entity))
				{
					continue;
				}
				WarCramInstallation componentData = EntityManager.GetComponentData<WarCramInstallation>(entity);
				DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
				componentData.GunCooldownRemaining = math.max(0f, componentData.GunCooldownRemaining - dt);
				componentData.AudioCooldownRemaining = math.max(0f, componentData.AudioCooldownRemaining - dt);
				TargetSolution target = FindBestTarget(entity, threats, componentData2.Value, "cram_20mm", componentData.GunRange, 35f, allowLocalRadar: true, localTrackRange, -componentData.RuntimeId, null, hypersonicOnly: false, allowFollowup: false);
				componentData.Target = target.Entity;
				componentData.TargetRuntimeId = ((!(target.Entity == Entity.Null)) ? target.Threat.RuntimeId : 0);
				componentData.State = ((!(target.Entity == Entity.Null)) ? AdvancedDefenseState.Tracking : AdvancedDefenseState.Idle);
				float3 float5 = componentData2.Value + new float3(0f, 3.5f, 0f);
				float3 float6 = ((target.Entity == Entity.Null) ? new float3(0f, 0f, 1f) : SolveInterceptDirection(float5, target.Position.Value, target.Motion.Velocity, 1150f));
				if (!_cramAimDirections.TryGetValue(componentData.RuntimeId, out var value))
				{
					value = new float3(0f, 0f, 1f);
				}
				if (target.Entity != Entity.Null)
				{
					value = WeaponAccuracyUtility.RotateToward(value, float6, 115f, dt);
				}
				_cramAimDirections[componentData.RuntimeId] = value;
				float num = ((target.Entity == Entity.Null) ? 180f : WeaponAccuracyUtility.AngleDegrees(value, float6));
				if (componentData.GunAmmo >= 12 && target.Entity != Entity.Null && componentData.GunCooldownRemaining <= 0f && num <= 1f)
				{
					SpawnCramGun(entity, componentData, target, float5, value);
					componentData.GunAmmo -= 12;
					if (componentData.GunAmmo < 12)
					{
						componentData.GunAmmo = 0;
						UiTelemetryRevision.MarkDefense();
					}
					componentData.GunBurstsFired++;
					DefenseStatisticsLedger.RecordGunRounds(12);
					DefenseCrewExperienceService.RecordGunBurst(EntityManager, entity, 12);
					componentData.GunCooldownRemaining = componentData.GunCooldownSeconds;
					componentData.State = AdvancedDefenseState.Firing;
					if (componentData.AudioCooldownRemaining <= 0f)
					{
						WarAudioService.Play3D(WarAudioCue.CramFire, new Vector3(float5.x, float5.y, float5.z), 0.92f, 55f, 9500f);
						componentData.AudioCooldownRemaining = 3.05f;
					}
				}
				if (componentData.GunAmmo <= 0)
				{
					componentData.State = AdvancedDefenseState.OutOfAmmo;
				}
				EntityManager.SetComponentData(entity, componentData);
			}
		}

		private void ProcessPantsirs(NativeArray<Entity> threats, float dt, Dictionary<int, EngagementReservation> reservedTargets)
		{
			if (_pantsirs.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _pantsirs.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity) || !DefenseLogisticsService.IsOperational(EntityManager, entity) || !StrategicDamageService.IsCombatOperational(EntityManager, entity))
				{
					continue;
				}
				string text = "pantsir";
				if (EntityManager.HasComponent<WarDefenseIdentity>(entity))
				{
					string text2 = EntityManager.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString();
					if (!string.IsNullOrEmpty(text2))
					{
						text = text2;
					}
				}
				if (!DefenseRegistry.TryGet(text, out var profile) || profile == null || profile.WeaponIds == null)
				{
					continue;
				}
				WeaponProfile profile2 = null;
				WeaponProfile weaponProfile = null;
				string text3 = string.Empty;
				string weaponId = string.Empty;
				for (int j = 0; j < profile.WeaponIds.Length; j++)
				{
					if (WeaponRegistry.TryGet(profile.WeaponIds[j], out var profile3) && profile3 != null)
					{
						if (weaponProfile == null && profile3.Kind == WeaponKind.Gun)
						{
							weaponProfile = profile3;
							weaponId = profile3.Id;
						}
						else if (profile2 == null && (profile3.Kind == WeaponKind.SurfaceToAirMissile || profile3.Kind == WeaponKind.AntiBallisticMissile))
						{
							profile2 = profile3;
							text3 = profile3.Id;
						}
					}
				}
				if (profile2 == null || weaponProfile == null)
				{
					continue;
				}
				int num = ((text == "pantsir") ? WarRuntimeSettings.PantsirUpgrade : 0);
				if (num > 0)
				{
					text3 = ((num == 2) ? "pantsir_s3_sam" : "pantsir_s2_sam");
					WeaponRegistry.TryGet(text3, out profile2);
				}
				string text4 = ((!string.IsNullOrEmpty(profile.DisplayName)) ? profile.DisplayName : "Hybrid Air Defense");
				float num2 = ((profile.TrackRange > 0f) ? profile.TrackRange : math.max(profile2.Range, weaponProfile.Range));
				WarPantsirInstallation componentData = EntityManager.GetComponentData<WarPantsirInstallation>(entity);
				DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
				componentData.MissileRange = profile2.Range;
				componentData.GunRange = weaponProfile.Range * ((num == 2) ? 1.15f : 1f);
				num2 *= 1f + (float)num * 0.2f;
				componentData.MissileCooldownSeconds = ((profile2.CooldownSeconds > 0f) ? profile2.CooldownSeconds : 0.32f);
				componentData.GunCooldownSeconds = DefenseRuntimeRules.GunInterval(weaponProfile);
				componentData.MissileCooldownRemaining = math.max(0f, componentData.MissileCooldownRemaining - dt);
				componentData.GunCooldownRemaining = math.max(0f, componentData.GunCooldownRemaining - dt);
				TargetSolution targetSolution = SelectMissileTarget(entity, threats, componentData2.Value, text3, componentData.MissileRange, profile2.MinimumRange, allowLocalRadar: true, num2, -componentData.RuntimeId, reservedTargets, hypersonicOnly: false);
				TargetSolution targetSolution2 = FindBestTarget(entity, threats, componentData2.Value, weaponId, componentData.GunRange, weaponProfile.MinimumRange, allowLocalRadar: true, num2, -componentData.RuntimeId, null, hypersonicOnly: false, allowFollowup: false);
				TargetSolution targetSolution3 = ((targetSolution2.Entity != Entity.Null) ? targetSolution2 : targetSolution);
				componentData.Target = targetSolution3.Entity;
				componentData.TargetRuntimeId = ((!(targetSolution3.Entity == Entity.Null)) ? targetSolution3.Threat.RuntimeId : 0);
				componentData.State = ((!(targetSolution3.Entity == Entity.Null)) ? AdvancedDefenseState.Tracking : AdvancedDefenseState.Idle);
				if (targetSolution.Entity != Entity.Null && componentData.MissileAmmo > 0 && componentData.MissileCooldownRemaining <= 0f)
				{
					float3 float5 = componentData2.Value + new float3(0f, 3.6f, 0f);
					float y = ((profile2.ProjectileSpeed > 0f) ? profile2.ProjectileSpeed : 1100f);
					float3 initialDirection = math.normalizesafe(targetSolution.Position.Value + targetSolution.Motion.Velocity * math.clamp(targetSolution.Distance / math.max(1f, y), 0f, 1.5f) - float5, new float3(0f, 1f, 0f));
					if (AdvancedSamLaunchService.Launch(EntityManager, entity, componentData.RuntimeId, AdvancedSamOwnerKind.Pantsir, text3, targetSolution.Entity, targetSolution.Threat, float5, initialDirection) != Entity.Null)
					{
						componentData.MissileAmmo--;
						if (componentData.MissileAmmo <= 0)
						{
							UiTelemetryRevision.MarkDefense();
						}
						componentData.MissilesFired++;
						DefenseStatisticsLedger.RecordMissileLaunch();
						DefenseCrewExperienceService.RecordMissileLaunch(EntityManager, entity);
						componentData.MissileCooldownRemaining = componentData.MissileCooldownSeconds;
						componentData.State = AdvancedDefenseState.Firing;
						RecordNewLaunch(reservedTargets, targetSolution.Threat.RuntimeId);
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						WarAudioService.Play3D(WarAudioCue.HawkLaunch, new Vector3(float5.x, float5.y, float5.z), 0.78f, 75f, 9000f);
						WarLog.Info(text4.ToUpperInvariant() + " SAM LAUNCH v0.1.1.40: #" + componentData.RuntimeId + " weapon=" + text3 + " -> " + targetSolution.Threat.Class.ToString() + " #" + targetSolution.Threat.RuntimeId + " ammoAfter=" + componentData.MissileAmmo + " handoff=open-target.");
					}
				}
				float projectileSpeed = ((weaponProfile.ProjectileSpeed > 0f) ? weaponProfile.ProjectileSpeed : 1000f);
				float degreesPerSecond = ((weaponProfile.TraverseSpeedDegreesPerSecond > 0f) ? weaponProfile.TraverseSpeedDegreesPerSecond : 70f);
				float3 float6 = componentData2.Value + new float3(0f, 3.1f, 0f);
				float3 float7 = ((targetSolution2.Entity == Entity.Null) ? new float3(0f, 0f, 1f) : SolveInterceptDirection(float6, targetSolution2.Position.Value, targetSolution2.Motion.Velocity, projectileSpeed));
				if (!_pantsirAimDirections.TryGetValue(componentData.RuntimeId, out var value))
				{
					value = new float3(0f, 0f, 1f);
				}
				if (targetSolution2.Entity != Entity.Null)
				{
					value = WeaponAccuracyUtility.RotateToward(value, float7, degreesPerSecond, dt);
				}
				_pantsirAimDirections[componentData.RuntimeId] = value;
				float num3 = ((targetSolution2.Entity == Entity.Null) ? 180f : WeaponAccuracyUtility.AngleDegrees(value, float7));
				int num4 = DefenseRuntimeRules.GunPacket(componentData.GunAmmo, (weaponProfile.RoundsPerPacket > 0) ? weaponProfile.RoundsPerPacket : 10);
				if (targetSolution2.Entity != Entity.Null && num4 > 0 && componentData.GunCooldownRemaining <= 0f && num3 <= 1.35f)
				{
					SpawnPantsirGun(entity, componentData, targetSolution2, float6, value, weaponProfile, text4, num4);
					componentData.GunAmmo -= num4;
					if (componentData.GunAmmo <= 0 && componentData.MissileAmmo <= 0)
					{
						UiTelemetryRevision.MarkDefense();
					}
					componentData.GunBurstsFired++;
					DefenseStatisticsLedger.RecordGunRounds(num4);
					DefenseCrewExperienceService.RecordGunBurst(EntityManager, entity, num4);
					componentData.GunCooldownRemaining = componentData.GunCooldownSeconds;
					componentData.State = AdvancedDefenseState.Firing;
				}
				if (componentData.MissileAmmo <= 0 && componentData.GunAmmo <= 0)
				{
					componentData.State = AdvancedDefenseState.OutOfAmmo;
				}
				EntityManager.SetComponentData(entity, componentData);
			}
		}

		private void ProcessMsams(NativeArray<Entity> threats, float dt, Dictionary<int, EngagementReservation> reservedTargets)
		{
			if (_msams.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _msams.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity) || !DefenseLogisticsService.IsOperational(EntityManager, entity) || !StrategicDamageService.IsCombatOperational(EntityManager, entity))
				{
					continue;
				}
				string id = "msam";
				if (EntityManager.HasComponent<WarDefenseIdentity>(entity))
				{
					string text = EntityManager.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString();
					if (!string.IsNullOrEmpty(text))
					{
						id = text;
					}
				}
				if (!DefenseRegistry.TryGet(id, out var profile) || profile == null || profile.WeaponIds == null || profile.WeaponIds.Length == 0)
				{
					continue;
				}
				string text2 = profile.WeaponIds[0];
				if (!WeaponRegistry.TryGet(text2, out var profile2) || profile2 == null)
				{
					continue;
				}
				string text3 = ((!string.IsNullOrEmpty(profile.DisplayName)) ? profile.DisplayName : "M-SAM");
				float localTrackRange = ((profile.TrackRange > 0f) ? profile.TrackRange : profile2.Range);
				WarMsamInstallation componentData = EntityManager.GetComponentData<WarMsamInstallation>(entity);
				DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
				componentData.CooldownSeconds = ((profile2.CooldownSeconds > 0f) ? profile2.CooldownSeconds : 0.34f);
				componentData.CooldownRemaining = math.max(0f, componentData.CooldownRemaining - dt);
				TargetSolution targetSolution = SelectMissileTarget(entity, threats, componentData2.Value, text2, componentData.EngagementRange, profile2.MinimumRange, allowLocalRadar: true, localTrackRange, -componentData.RuntimeId, reservedTargets, hypersonicOnly: false);
				componentData.Target = targetSolution.Entity;
				componentData.TargetRuntimeId = ((!(targetSolution.Entity == Entity.Null)) ? targetSolution.Threat.RuntimeId : 0);
				componentData.State = ((!(targetSolution.Entity == Entity.Null)) ? AdvancedDefenseState.Tracking : AdvancedDefenseState.Idle);
				if (componentData.MissileAmmo <= 0)
				{
					componentData.State = AdvancedDefenseState.OutOfAmmo;
					EntityManager.SetComponentData(entity, componentData);
					continue;
				}
				if (targetSolution.Entity != Entity.Null && componentData.CooldownRemaining <= 0f)
				{
					float3 float5 = componentData2.Value + new float3(0f, 4.2f, 0f);
					float y = ((profile2.ProjectileSpeed > 0f) ? profile2.ProjectileSpeed : 1400f);
					float num = math.clamp(targetSolution.Distance / math.max(1f, y), 0f, 1.4f);
					float3 float6 = targetSolution.Position.Value + targetSolution.Motion.Velocity * num;
					float3 x = float6 - float5;
					x.y = 0f;
					x = math.normalizesafe(x, new float3(0f, 0f, 1f));
					float3 initialDirection = ((profile2.FlightProfile == MissileFlightProfile.Direct) ? math.normalizesafe(float6 - float5, new float3(0f, 0.2f, 1f)) : math.normalizesafe(x * 0.58f + new float3(0f, 0.82f, 0f), new float3(0f, 1f, 0f)));
					if (AdvancedSamLaunchService.Launch(EntityManager, entity, componentData.RuntimeId, AdvancedSamOwnerKind.Msam, text2, targetSolution.Entity, targetSolution.Threat, float5, initialDirection) != Entity.Null)
					{
						componentData.MissileAmmo--;
						if (componentData.MissileAmmo <= 0)
						{
							UiTelemetryRevision.MarkDefense();
						}
						componentData.MissilesFired++;
						DefenseStatisticsLedger.RecordMissileLaunch();
						DefenseCrewExperienceService.RecordMissileLaunch(EntityManager, entity);
						componentData.CooldownRemaining = componentData.CooldownSeconds;
						componentData.State = AdvancedDefenseState.Firing;
						RecordNewLaunch(reservedTargets, targetSolution.Threat.RuntimeId);
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						WarAudioService.Play3D(WarAudioCue.PatriotLaunch, new Vector3(float5.x, float5.y, float5.z), 0.82f, 75f, 9000f);
						WarLog.Info(text3.ToUpperInvariant() + " LAUNCH v0.1.1.12: #" + componentData.RuntimeId + " -> " + targetSolution.Threat.Class.ToString() + " #" + targetSolution.Threat.RuntimeId + " ammoAfter=" + componentData.MissileAmmo + " speed=" + y.ToString("0") + "m/s seeker=" + profile2.Seeker.ToString() + " handoff=open-target.");
					}
				}
				EntityManager.SetComponentData(entity, componentData);
			}
		}

		private void ProcessThaads(NativeArray<Entity> threats, float dt, Dictionary<int, EngagementReservation> reservedTargets)
		{
			if (_thaads.IsEmptyIgnoreFilter)
			{
				return;
			}
			bool thaadHypersonicReserveActive = AttackWaveSystem.ThaadHypersonicReserveActive;
			using NativeArray<Entity> nativeArray = _thaads.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity) || !DefenseLogisticsService.IsOperational(EntityManager, entity) || !StrategicDamageService.IsCombatOperational(EntityManager, entity))
				{
					continue;
				}
				WarThaadInstallation componentData = EntityManager.GetComponentData<WarThaadInstallation>(entity);
				DefensePosition componentData2 = EntityManager.GetComponentData<DefensePosition>(entity);
				componentData.CooldownSeconds = 0.28f;
				componentData.CooldownRemaining = math.max(0f, componentData.CooldownRemaining - dt);
				TargetSolution targetSolution = SelectMissileTarget(entity, threats, componentData2.Value, "thaad_abm", componentData.EngagementRange, 180f, allowLocalRadar: false, 0f, 0, reservedTargets, thaadHypersonicReserveActive);
				componentData.Target = targetSolution.Entity;
				componentData.TargetRuntimeId = ((!(targetSolution.Entity == Entity.Null)) ? targetSolution.Threat.RuntimeId : 0);
				componentData.State = ((!(targetSolution.Entity == Entity.Null)) ? AdvancedDefenseState.Tracking : AdvancedDefenseState.Idle);
				if (componentData.MissileAmmo <= 0)
				{
					componentData.State = AdvancedDefenseState.OutOfAmmo;
					EntityManager.SetComponentData(entity, componentData);
					continue;
				}
				if (targetSolution.Entity != Entity.Null && componentData.CooldownRemaining <= 0f)
				{
					float3 float5 = componentData2.Value + new float3(0f, 5.3f, 0f);
					float num = math.clamp(targetSolution.Distance / 1800f, 0f, 1f);
					float3 float6 = math.normalizesafe(targetSolution.Position.Value + targetSolution.Motion.Velocity * num - float5, new float3(0f, 0.25f, 1f));
					float3 initialDirection = math.normalizesafe(float6 + new float3(0f, 0.1f, 0f), float6);
					if (AdvancedSamLaunchService.Launch(EntityManager, entity, componentData.RuntimeId, AdvancedSamOwnerKind.Thaad, "thaad_abm", targetSolution.Entity, targetSolution.Threat, float5, initialDirection) != Entity.Null)
					{
						componentData.MissileAmmo--;
						if (componentData.MissileAmmo <= 0)
						{
							UiTelemetryRevision.MarkDefense();
						}
						componentData.MissilesFired++;
						DefenseStatisticsLedger.RecordMissileLaunch();
						DefenseCrewExperienceService.RecordMissileLaunch(EntityManager, entity);
						componentData.CooldownRemaining = componentData.CooldownSeconds;
						componentData.State = AdvancedDefenseState.Firing;
						RecordNewLaunch(reservedTargets, targetSolution.Threat.RuntimeId);
						componentData.Target = Entity.Null;
						componentData.TargetRuntimeId = 0;
						WarAudioService.Play3D(WarAudioCue.PatriotLaunch, new Vector3(float5.x, float5.y, float5.z), 1f, 100f, 14000f);
						WarLog.Info("THAAD LAUNCH v0.0.26.1: #" + componentData.RuntimeId + " -> " + targetSolution.Threat.Class.ToString() + " #" + targetSolution.Threat.RuntimeId + " priority=" + EngagementPolicy.GetPriority("thaad_abm", targetSolution.Threat) + " ammoAfter=" + componentData.MissileAmmo + " speed=1800m/s handoff=open-target.");
					}
				}
				EntityManager.SetComponentData(entity, componentData);
			}
		}

		private TargetSolution SelectMissileTarget(Entity owner, NativeArray<Entity> threats, float3 defender, string weaponId, float maxRange, float minRange, bool allowLocalRadar, float localTrackRange, int localRadarId, Dictionary<int, EngagementReservation> reservations, bool hypersonicOnly)
		{
			TargetSolution result = FindBestTarget(owner, threats, defender, weaponId, maxRange, minRange, allowLocalRadar, localTrackRange, localRadarId, reservations, hypersonicOnly, allowFollowup: false);
			if (result.Entity == Entity.Null)
			{
				result = FindBestTarget(owner, threats, defender, weaponId, maxRange, minRange, allowLocalRadar, localTrackRange, localRadarId, reservations, hypersonicOnly, allowFollowup: true);
			}
			return result;
		}

		private TargetSolution FindBestTarget(Entity owner, NativeArray<Entity> threats, float3 defender, string weaponId, float maxRange, float minRange, bool allowLocalRadar, float localTrackRange, int localRadarId, Dictionary<int, EngagementReservation> reservedTargets, bool hypersonicOnly, bool allowFollowup)
		{
			TargetSolution result = default;
			float currentDistance = 0f;
			for (int i = 0; i < threats.Length; i++)
			{
				Entity entity = threats[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
				if (componentData.State != ThreatFlightState.Ingress || !EngagementPolicy.CanEngage(weaponId, componentData) || !DefenseTargetPolicy.Allows(EntityManager, owner, componentData.Class) || (hypersonicOnly && componentData.Class != ThreatClass.Hypersonic) || (reservedTargets != null && reservedTargets.TryGetValue(componentData.RuntimeId, out var value) && value.Count > 0 && (!allowFollowup || value.Count >= 2 || value.YoungestAge < 0.9f)))
				{
					continue;
				}
				ThreatPosition componentData2 = EntityManager.GetComponentData<ThreatPosition>(entity);
				float num = math.distance(defender, componentData2.Value);
				if (num > maxRange || num < minRange)
				{
					continue;
				}
				RadarContact componentData3 = EntityManager.GetComponentData<RadarContact>(entity);
				if ((int)componentData3.State < 2 && (!(weaponId == "thaad_abm") || componentData.Class != ThreatClass.Hypersonic || (int)componentData3.State < 1 || !(componentData3.TrackQuality >= 0.45f)))
				{
					if (!allowLocalRadar || !DefenseRuntimeRules.LocalTrack(num, localTrackRange))
					{
						continue;
					}
					float num2 = 1f - math.saturate(num / math.max(1f, localTrackRange));
					componentData3.State = RadarContactState.Tracked;
					componentData3.RadarRuntimeId = localRadarId;
					componentData3.Distance = num;
					componentData3.TrackQuality = math.saturate(0.52f + num2 * 0.43f);
					componentData3.SecondsObserved = 1f;
				}
				if (!(result.Entity != Entity.Null) || EngagementPolicy.IsHigherPriority(weaponId, componentData, num, componentData3.TrackQuality, result.Threat, currentDistance, result.Contact.TrackQuality))
				{
					result.Entity = entity;
					result.Threat = componentData;
					result.Position = componentData2;
					result.Motion = EntityManager.GetComponentData<ThreatMotion>(entity);
					result.Contact = componentData3;
					result.Distance = num;
					currentDistance = num;
				}
			}
			return result;
		}

		private void SpawnPantsirGun(Entity owner, WarPantsirInstallation p, TargetSolution target, float3 muzzle, float3 direction, WeaponProfile weapon, string label, int packet)
		{
			int num = s_nextPantsirGunId++;
			float spreadMrad = ((weapon != null && weapon.DispersionMrad > 0f) ? weapon.DispersionMrad : 4f);
			float num2 = ((weapon != null && weapon.ProjectileSpeed > 0f) ? weapon.ProjectileSpeed : 1440f);
			direction = WeaponAccuracyUtility.ApplyGunSpread(direction, spreadMrad, num);
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarGunProjectile>(entity);
			EntityManager.SetName(entity, "WSII " + label + " Gun Burst #" + num);
			EntityManager.SetComponentData(entity, new WarGunProjectile
			{
				RuntimeId = num,
				OwnerRuntimeId = p.RuntimeId,
				TargetRuntimeId = target.Threat.RuntimeId,
				OwnerKind = GunOwnerKind.Pantsir,
				Owner = owner,
				Target = target.Entity,
				Position = muzzle,
				PreviousPosition = muzzle,
				Velocity = direction * num2,
				Damage = 1f,
				HitRadius = ((target.Threat.Class == ThreatClass.Aircraft) ? 6f : ((target.Threat.Class == ThreatClass.Drone) ? 2.6f : 2.1f)),
				LifeRemaining = math.max(1.5f, p.GunRange / num2 + 0.5f),
				DistanceTravelled = 0f,
				MaxTravelDistance = p.GunRange,
				AirburstMode = 0
			});
			WarEventBus.Publish(EntityManager, new WarEvent
			{
				Type = WarEventType.WeaponFired,
				SubjectId = p.RuntimeId,
				RelatedId = target.Threat.RuntimeId,
				Position = muzzle,
				Value = num2,
				Wave = 0
			});
			WarLog.Info(label.ToUpperInvariant() + " GUN FIRE: #" + p.RuntimeId + " burst #" + num + " -> " + target.Threat.Class.ToString() + " #" + target.Threat.RuntimeId + " ammoAfter=" + (p.GunAmmo - packet) + ".");
		}

		private void SpawnCramGun(Entity owner, WarCramInstallation c, TargetSolution target, float3 muzzle, float3 direction)
		{
			int num = s_nextCramGunId++;
			direction = WeaponAccuracyUtility.ApplyGunSpread(direction, 2.5f, num);
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarGunProjectile>(entity);
			EntityManager.SetName(entity, "WSII C-RAM 20mm Packet #" + num);
			float hitRadius;
			if (target.Threat.Class == ThreatClass.Aircraft)
			{
				hitRadius = 5.5f;
			}
			else
			{
				hitRadius = ((target.Threat.Class == ThreatClass.Drone) ? 2.4f : 2f);
			}
			EntityManager.SetComponentData(entity, new WarGunProjectile
			{
				RuntimeId = num,
				OwnerRuntimeId = c.RuntimeId,
				TargetRuntimeId = target.Threat.RuntimeId,
				OwnerKind = GunOwnerKind.Cram,
				Owner = owner,
				Target = target.Entity,
				Position = muzzle,
				PreviousPosition = muzzle,
				Velocity = direction * 1150f,
				Damage = 1f,
				HitRadius = hitRadius,
				LifeRemaining = math.max(1.2f, c.GunRange / 1150f + 0.35f),
				DistanceTravelled = 0f,
				MaxTravelDistance = c.GunRange,
				AirburstMode = 2
			});
			WarEventBus.Publish(EntityManager, new WarEvent
			{
				Type = WarEventType.WeaponFired,
				SubjectId = c.RuntimeId,
				RelatedId = target.Threat.RuntimeId,
				Position = muzzle,
				Value = 1150f,
				Wave = target.Threat.WaveNumber
			});
		}

		private static float3 SolveInterceptDirection(float3 shooter, float3 target, float3 targetVelocity, float projectileSpeed)
		{
			float3 x = target - shooter;
			float num = math.lengthsq(targetVelocity) - projectileSpeed * projectileSpeed;
			float num2 = 2f * math.dot(x, targetVelocity);
			float num3 = math.lengthsq(x);
			float num4 = 0f;
			if (math.abs(num) < 0.001f)
			{
				if (math.abs(num2) > 0.001f)
				{
					num4 = (0f - num3) / num2;
				}
			}
			else
			{
				float num5 = num2 * num2 - 4f * num * num3;
				if (num5 >= 0f)
				{
					float num6 = math.sqrt(num5);
					float num7 = (0f - num2 - num6) / (2f * num);
					float num8 = (0f - num2 + num6) / (2f * num);
					if (num7 > 0f && num8 > 0f)
					{
						num4 = math.min(num7, num8);
					}
					else if (num7 > 0f)
					{
						num4 = num7;
					}
					else if (num8 > 0f)
					{
						num4 = num8;
					}
				}
			}
			return math.normalizesafe(((num4 > 0f) ? (target + targetVelocity * num4) : target) - shooter, math.normalizesafe(x, new float3(0f, 0f, 1f)));
		}

		[Preserve]
		public AdvancedDefenseFireControlSystem()
		{
		}
	}
}
