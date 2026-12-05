using System;
using System.Runtime.CompilerServices;
using Game.Citizens;
using Game.Common;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Conflict;
using WarSkylinesII.Core;
using WarSkylinesII.Stats;
using WarSkylinesII.UI;

namespace WarSkylinesII.Integration
{
	[CompilerGenerated]
	public sealed class WarMediaIntegrationSystem : SystemBase
	{
		private readonly System.Random _random = new System.Random();

		private EntityQuery _events;

		private EntityQuery _citizens;

		private CitySystem _citySystem;

		private int _currentWave;

		private string _currentPackage = string.Empty;

		private bool _citizenInterceptPosted;

		private bool _citizenImpactPosted;

		private bool _wsiiInterceptPosted;

		private bool _wsiiEscapePosted;

		private bool _wsiiImpactPosted;

		private float _lastUtilityChirpAt = -999f;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_events = GetEntityQuery(ComponentType.ReadOnly<WarEvent>());
			_citizens = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[1] { ComponentType.ReadOnly<Citizen>() },
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			WarLog.Info("PUBLIC MESSAGING READY v0.0.28.2: optional CustomChirps discovery deferred until a loaded-city event; radio integration remains removed.");
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (_events.IsEmptyIgnoreFilter)
			{
				return;
			}
			Entity city = _citySystem.City;
			if (city == Entity.Null || !EntityManager.Exists(city))
			{
				return;
			}
			int language = (EntityManager.HasComponent<WarSavePreferences>(city) ? EntityManager.GetComponentData<WarSavePreferences>(city).UiLanguage : 0);
			using NativeArray<Entity> nativeArray = _events.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					WarEvent componentData = EntityManager.GetComponentData<WarEvent>(entity);
					if (componentData.Type == WarEventType.WaveStarted)
					{
						BeginWave((componentData.Wave > 0) ? componentData.Wave : componentData.SubjectId, AttackWaveSystem.ActivePackageId, language, city);
					}
				}
			}
			for (int j = 0; j < nativeArray.Length; j++)
			{
				Entity entity2 = nativeArray[j];
				if (!EntityManager.Exists(entity2))
				{
					continue;
				}
				WarEvent componentData2 = EntityManager.GetComponentData<WarEvent>(entity2);
				if (componentData2.Type == WarEventType.ResupplyCompleted)
				{
					float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
					if (realtimeSinceStartup - _lastUtilityChirpAt >= 8f && WarChirpCatalog.TryPost(language, WarChirpKind.ResupplyCompleted, city))
					{
						_lastUtilityChirpAt = realtimeSinceStartup;
					}
				}
				else
				{
					if (_currentWave <= 0 || (componentData2.Wave > 0 && componentData2.Wave != _currentWave))
					{
						continue;
					}
					if (componentData2.Type == WarEventType.ThreatDestroyed && !_citizenInterceptPosted)
					{
						_citizenInterceptPosted = PostCitizen(language, CitizenChirpKind.InterceptionSeen, city);
					}
					if (componentData2.Type == WarEventType.ThreatDestroyed && !_wsiiInterceptPosted)
					{
						_wsiiInterceptPosted = WarChirpCatalog.TryPost(language, WarChirpKind.InterceptConfirmed, city);
					}
					else if (componentData2.Type == WarEventType.ThreatEscaped && !_wsiiEscapePosted)
					{
						_wsiiEscapePosted = WarChirpCatalog.TryPost(language, WarChirpKind.ThreatEscaped, city);
					}
					else if (componentData2.Type == WarEventType.StrategicHit)
					{
						if (!_citizenImpactPosted)
						{
							_citizenImpactPosted = PostCitizen(language, CitizenChirpKind.StrategicImpact, city);
						}
						if (!_wsiiImpactPosted)
						{
							_wsiiImpactPosted = WarChirpCatalog.TryPost(language, WarChirpKind.InfrastructureHit, city);
						}
					}
				}
			}
			for (int k = 0; k < nativeArray.Length; k++)
			{
				Entity entity3 = nativeArray[k];
				if (!EntityManager.Exists(entity3))
				{
					continue;
				}
				WarEvent componentData3 = EntityManager.GetComponentData<WarEvent>(entity3);
				if (componentData3.Type == WarEventType.WaveEnded)
				{
					int num = ((componentData3.Wave > 0) ? componentData3.Wave : componentData3.SubjectId);
					if (_currentWave <= 0 || num == _currentWave)
					{
						EndWave(language, city);
					}
				}
			}
		}

		private void BeginWave(int wave, string packageId, int language, Entity city)
		{
			_currentWave = wave;
			_currentPackage = packageId ?? string.Empty;
			_citizenInterceptPosted = false;
			_citizenImpactPosted = false;
			_wsiiInterceptPosted = false;
			_wsiiEscapePosted = false;
			_wsiiImpactPosted = false;
			NationalGuardChirpKind kind = NationalGuardChirpKind.CombinedStrike;
			WarChirpKind kind2 = WarChirpKind.AirRaid;
			if (string.Equals(_currentPackage, "minor_incursion", StringComparison.OrdinalIgnoreCase))
			{
				kind = NationalGuardChirpKind.MinorIntrusion;
			}
			else if (string.Equals(_currentPackage, "drone_raid", StringComparison.OrdinalIgnoreCase))
			{
				kind = NationalGuardChirpKind.DroneRaid;
				kind2 = WarChirpKind.DroneRaid;
			}
			else if (string.Equals(_currentPackage, "missile_strike", StringComparison.OrdinalIgnoreCase))
			{
				kind = NationalGuardChirpKind.MissileStrike;
				kind2 = (AttackWaveSystem.ThaadHypersonicReserveActive ? WarChirpKind.HypersonicWarning : WarChirpKind.BallisticWarning);
			}
			else if (string.Equals(_currentPackage, "air_strike", StringComparison.OrdinalIgnoreCase))
			{
				kind = NationalGuardChirpKind.AirStrike;
				kind2 = WarChirpKind.AirRaid;
			}
			WarChirpCatalog.TryPost(language, kind2, city);
			CustomChirpsBridge.TryPostNationalGuard(WarPublicMessagingCatalog.NationalGuard(language, kind), city);
			PostCitizen(language, CitizenChirpKind.AttackStarted, city);
		}

		private void EndWave(int language, Entity city)
		{
			int lastWaveDefenseRating = WarStatisticsSystem.LastWaveDefenseRating;
			int lastWaveStrategicHits = WarStatisticsSystem.LastWaveStrategicHits;
			CitizenChirpKind kind;
			NationalGuardChirpKind kind2;
			if (lastWaveDefenseRating >= 80 && lastWaveStrategicHits == 0)
			{
				kind = CitizenChirpKind.AftermathGood;
				kind2 = NationalGuardChirpKind.AllClear;
			}
			else if (lastWaveDefenseRating >= 45 && lastWaveStrategicHits <= 1)
			{
				kind = CitizenChirpKind.AftermathFair;
				kind2 = NationalGuardChirpKind.AftermathCaution;
			}
			else
			{
				kind = CitizenChirpKind.AftermathBad;
				kind2 = NationalGuardChirpKind.AftermathSevere;
			}
			PostCitizen(language, kind, city);
			int lastWaveExpected = WarStatisticsSystem.LastWaveExpected;
			int lastWaveDestroyed = WarStatisticsSystem.LastWaveDestroyed;
			if (lastWaveExpected > 0 && CustomChirpsBridge.IsAvailable && !_citizens.IsEmptyIgnoreFilter)
			{
				int ratePercent = (int)math.round(math.clamp((float)lastWaveDestroyed / (float)lastWaveExpected, 0f, 1f) * 100f);
				Entity entity = SelectCitizen();
				if (entity != Entity.Null)
				{
					CustomChirpsBridge.TryPostCitizen(WarPublicMessagingCatalog.CitizenInterceptionPerformance(language, ratePercent), entity, city);
				}
			}
			CustomChirpsBridge.TryPostNationalGuard(WarPublicMessagingCatalog.NationalGuard(language, kind2), city);
			_currentWave = 0;
			_currentPackage = string.Empty;
		}

		private bool PostCitizen(int language, CitizenChirpKind kind, Entity city)
		{
			if (!CustomChirpsBridge.IsAvailable || _citizens.IsEmptyIgnoreFilter)
			{
				return false;
			}
			Entity entity = SelectCitizen();
			string text = ((_random.Next(2) == 0) ? WarPublicMessagingCatalog.Citizen(language, kind) : WarPublicMessagingCatalog.CitizenAlternative(language, kind));
			if (entity != Entity.Null)
			{
				return CustomChirpsBridge.TryPostCitizen(text, entity, city);
			}
			return false;
		}

		private Entity SelectCitizen()
		{
			using (NativeArray<ArchetypeChunk> nativeArray = _citizens.ToArchetypeChunkArray(Allocator.Temp))
			{
				if (nativeArray.Length == 0)
				{
					return Entity.Null;
				}
				EntityTypeHandle entityTypeHandle = GetEntityTypeHandle();
				int num = _random.Next(nativeArray.Length);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					ArchetypeChunk archetypeChunk = nativeArray[(num + i) % nativeArray.Length];
					if (archetypeChunk.Count > 0)
					{
						NativeArray<Entity> nativeArray2 = archetypeChunk.GetNativeArray(entityTypeHandle);
						return nativeArray2[_random.Next(nativeArray2.Length)];
					}
				}
			}
			return Entity.Null;
		}

		[Preserve]
		public WarMediaIntegrationSystem()
		{
		}
	}
}
