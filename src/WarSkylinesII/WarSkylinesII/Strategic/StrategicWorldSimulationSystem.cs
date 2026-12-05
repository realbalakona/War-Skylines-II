using System;
using System.Runtime.CompilerServices;
using Game.Simulation;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine.Scripting;
using WarSkylinesII.Conflict;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Threats;
using WarSkylinesII.UI;

namespace WarSkylinesII.Strategic
{
	[CompilerGenerated]
	public sealed class StrategicWorldSimulationSystem : SystemBase
	{
		private EntityQuery _requests;

		private EntityQuery _warStateQuery;

		private EntityQuery _defenseQuery;

		private CitySystem _citySystem;

		private TimeSystem _timeSystem;

		private bool _announced;

		private int _nextAttackId = 1;

		public static long CurrentMinuteKey { get; private set; }

		public static bool HasActiveAttack { get; private set; }

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_requests = GetEntityQuery(ComponentType.ReadOnly<WarStrategicAttackRequest>());
			_warStateQuery = GetEntityQuery(ComponentType.ReadWrite<WarState>());
			_defenseQuery = GetEntityQuery(ComponentType.ReadOnly<WarDefenseIdentity>(), ComponentType.ReadOnly<WarDefenseLogistics>());
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			_timeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
		}

		[Preserve]
		protected override void OnUpdate()
		{
			if (!_announced)
			{
				_announced = true;
				WarLog.Info("STRATEGIC WORLD TRANSIT READY v0.1.1.40: automatic campaign attacks can travel on the world map before handoff to the existing local AttackWaveSystem.");
			}
			CurrentMinuteKey = GetCurrentMinuteKey();
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				HasActiveAttack = false;
				ConsumeRequestsDirectly();
				return;
			}
			EnsureRuntimeComponent(entity);
			EnsureSupportComponents(entity);
			StrategicWorldRuntimeState runtime = EntityManager.GetComponentData<StrategicWorldRuntimeState>(entity);
			StrategicWorldRuntimeAuxState aux = EntityManager.GetComponentData<StrategicWorldRuntimeAuxState>(entity);
			HasActiveAttack = runtime.Active != 0;
			if (runtime.AttackId >= _nextAttackId)
			{
				_nextAttackId = runtime.AttackId + 1;
			}
			ConsumeStrategicRequests(entity, ref runtime, ref aux);
			if (runtime.Active != 0)
			{
				if (aux.LocalDelivered == 0)
				{
					HoldWarStateActive();
				}
				WarSavePreferences warSavePreferences = (EntityManager.HasComponent<WarSavePreferences>(entity) ? EntityManager.GetComponentData<WarSavePreferences>(entity) : WarSavePreferences.CreateDefault());
				bool flag = warSavePreferences.StrategicWorldEnabled != 0 && warSavePreferences.StrategicSetupCompleted != 0;
				if (aux.LocalDelivered == 0)
				{
					if (!flag || CurrentMinuteKey <= 0 || CurrentMinuteKey >= runtime.ArrivalMinuteKey)
					{
						DeliverToLocalWave(entity, ref runtime, ref aux, flag ? "arrival" : "strategic-world-disabled");
					}
				}
				else if (!flag || CurrentMinuteKey <= 0 || CurrentMinuteKey >= aux.DisplayUntilMinuteKey)
				{
					runtime.Active = 0;
					aux.LocalDelivered = 0;
					aux.DisplayUntilMinuteKey = 0L;
					aux.AlliedAssistanceActive = 0;
					UiTelemetryRevision.MarkAttack();
				}
			}
			UpdatePassiveStrategicLog(entity, runtime.Active != 0);
			HasActiveAttack = runtime.Active != 0;
			EntityManager.SetComponentData(entity, runtime);
			EntityManager.SetComponentData(entity, aux);
		}

		private void EnsureRuntimeComponent(Entity city)
		{
			if (!EntityManager.HasComponent<StrategicWorldRuntimeState>(city))
			{
				EntityManager.AddComponentData<StrategicWorldRuntimeState>(city, default);
			}
		}

		private void EnsureSupportComponents(Entity city)
		{
			StrategicEventLogService.Ensure(EntityManager, city);
			if (!EntityManager.HasComponent<StrategicWorldRuntimeAuxState>(city))
			{
				EntityManager.AddComponentData<StrategicWorldRuntimeAuxState>(city, default);
			}
		}

		private void ConsumeStrategicRequests(Entity city, ref StrategicWorldRuntimeState runtime, ref StrategicWorldRuntimeAuxState aux)
		{
			if (_requests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _requests.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarStrategicAttackRequest componentData = EntityManager.GetComponentData<WarStrategicAttackRequest>(entity);
				string text = componentData.PackageId.ToString();
				WarSavePreferences prefs = (EntityManager.HasComponent<WarSavePreferences>(city) ? EntityManager.GetComponentData<WarSavePreferences>(city) : WarSavePreferences.CreateDefault());
				if (EntityManager.HasComponent<WarSavePreferences>(city))
				{
					StoryCoalitionService.Tick(EntityManager, city, prefs, CurrentMinuteKey);
					prefs = EntityManager.GetComponentData<WarSavePreferences>(city);
				}
				bool flag = prefs.StrategicWorldEnabled != 0 && prefs.StrategicSetupCompleted != 0 && prefs.StrategicEnemyNationCode != 0;
				if (runtime.Active != 0 || DiplomaticAgreements.BlocksAllAttacks(EntityManager, city, in prefs, CurrentMinuteKey))
				{
					continue;
				}
				if (!flag || CurrentMinuteKey <= 0)
				{
					if (CanAcceptLocalWave())
					{
						CreateLocalRequest(text, componentData.Anchor, componentData.Direction);
						EntityManager.DestroyEntity(entity);
					}
					continue;
				}
				if (!AttackPackageRegistry.TryGet(text, out var profile) || profile == null)
				{
					WarLog.Warn("STRATEGIC ATTACK REFUSED v0.1.1.26: unknown package='" + text + "'.");
					EntityManager.DestroyEntity(entity);
					continue;
				}
				runtime.Drones = 0;
				runtime.Aircraft = 0;
				runtime.CruiseMissiles = 0;
				runtime.BallisticMissiles = 0;
				runtime.Hypersonics = 0;
				int num = 1;
				if (!_warStateQuery.IsEmptyIgnoreFilter)
				{
					WarState componentData2 = EntityManager.GetComponentData<WarState>(_warStateQuery.GetSingletonEntity());
					num = AttackWaveSystem.PreviewGroupCount(profile, componentData2.Intensity, componentData2.WaveNumber + 1);
				}
				CountComposition(profile, num, ref runtime);
				int num2 = CampaignAttackOriginRules.Select(prefs.StrategicEnemyNationCode, prefs.StrategicHomeNationCode, StoryCoalitionService.EnemyCodes(EntityManager, city), prefs.GeopoliticsMode == 0 && StoryCoalitionService.HasAlignment(EntityManager, city), prefs.GeopoliticsMode == 0 && StoryCoalitionService.IsNeutral(EntityManager, city), _nextAttackId, (int code) => DiplomaticAgreements.BlocksAttacksFrom(EntityManager, city, in prefs, code, CurrentMinuteKey));
				if (num2 != 0)
				{
					ResolveComponentTravelMinutes(profile, num2, prefs.StrategicCityLatitude, prefs.StrategicCityLongitude, CurrentMinuteKey, ref runtime);
					int travelMinutes = runtime.TravelMinutes;
					runtime.Active = 1;
					runtime.AttackId = _nextAttackId++;
					runtime.PackageId = new FixedString64Bytes(profile.Id);
					runtime.PackageDisplay = new FixedString64Bytes(profile.DisplayName ?? profile.Id);
					runtime.OriginNationCode = num2;
					runtime.LaunchMinuteKey = CurrentMinuteKey;
					runtime.ArrivalMinuteKey = CurrentMinuteKey + travelMinutes;
					runtime.TravelMinutes = travelMinutes;
					runtime.Anchor = componentData.Anchor;
					runtime.Direction = componentData.Direction;
					aux = default;
					AssessAlliedSupport(city, prefs, ref runtime, ref aux, num);
					HoldWarStateActive();
					HasActiveAttack = true;
					StrategicEventLogService.Add(EntityManager, city, CurrentMinuteKey, "HOSTILE", (profile.DisplayName ?? profile.Id) + " launched from " + NationRegistry.UnpackCode(runtime.OriginNationCode) + ".");
					if (aux.AlliedAssistanceActive != 0)
					{
						StrategicEventLogService.Add(EntityManager, city, CurrentMinuteKey, "ALLIED", "National interceptors committed against the incoming air package before city arrival.");
					}
					string text2 = NationRegistry.UnpackCode(prefs.StrategicHomeNationCode);
					string text3 = NationRegistry.UnpackCode(runtime.OriginNationCode);
					string text4 = CountryName(text2);
					string text5 = CountryName(text3);
					GeopoliticsNewsService.Add(EntityManager, city, CurrentMinuteKey, "WATCH", "attack_wave", "Attack wave launched toward " + text4, text5 + "-origin " + (profile.DisplayName ?? profile.Id) + " is moving toward " + text4 + ". Strategic tracking and interception are active.", text3 + "|" + text2);
					GeopoliticsRelationshipService.Apply(EntityManager, city, text3, text2, -3, -1, 5, -2, CurrentMinuteKey, markInteraction: false);
					UiTelemetryRevision.MarkAttack();
					WarLog.Info("STRATEGIC ATTACK LAUNCHED v0.1.1.40: attack=" + runtime.AttackId + " package='" + profile.DisplayName + "' origin=" + NationRegistry.UnpackCode(runtime.OriginNationCode) + " travel=" + travelMinutes + " in-game minutes forecastGroups=" + num + " composition[drones=" + runtime.Drones + ",aircraft=" + runtime.Aircraft + ",cruise=" + runtime.CruiseMissiles + ",ballistic=" + runtime.BallisticMissiles + ",hypersonic=" + runtime.Hypersonics + "] target=(" + runtime.TargetLatitude.ToString("0.000") + "," + runtime.TargetLongitude.ToString("0.000") + ") transit[drones=" + runtime.DroneDistanceKm.ToString("0") + "km@" + runtime.DroneSpeedKmh.ToString("0") + "km/h=" + runtime.DroneTravelMinutes + "m,aircraft=" + runtime.AircraftDistanceKm.ToString("0") + "km@" + runtime.AircraftSpeedKmh.ToString("0") + "km/h=" + runtime.AircraftTravelMinutes + "m,cruise=" + runtime.CruiseDistanceKm.ToString("0") + "km@" + runtime.CruiseSpeedKmh.ToString("0") + "km/h=" + runtime.CruiseTravelMinutes + "m,ballistic=" + runtime.BallisticDistanceKm.ToString("0") + "km@" + runtime.BallisticSpeedKmh.ToString("0") + "km/h=" + runtime.BallisticTravelMinutes + "m,hypersonic=" + runtime.HypersonicDistanceKm.ToString("0") + "km@" + runtime.HypersonicSpeedKmh.ToString("0") + "km/h=" + runtime.HypersonicTravelMinutes + "m].");
					EntityManager.DestroyEntity(entity);
				}
			}
		}

		private void ConsumeRequestsDirectly()
		{
			if (_requests.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _requests.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity))
				{
					WarStrategicAttackRequest componentData = EntityManager.GetComponentData<WarStrategicAttackRequest>(entity);
					CreateLocalRequest(componentData.PackageId.ToString(), componentData.Anchor, componentData.Direction);
					EntityManager.DestroyEntity(entity);
				}
			}
		}

		private void DeliverToLocalWave(Entity city, ref StrategicWorldRuntimeState runtime, ref StrategicWorldRuntimeAuxState aux, string reason)
		{
			if (runtime.Active != 0 && aux.LocalDelivered == 0 && CanAcceptLocalWave())
			{
				string packageId = runtime.PackageId.ToString();
				CreateLocalRequest(packageId, runtime.Anchor, runtime.Direction, aux);
				long num = ((CurrentMinuteKey > runtime.LaunchMinuteKey) ? (CurrentMinuteKey - runtime.LaunchMinuteKey) : 0);
				WarLog.Info("STRATEGIC ATTACK ARRIVAL v0.1.1.40: attack=" + runtime.AttackId + " package='" + runtime.PackageDisplay.ToString() + "' reason=" + reason + " elapsed=" + num + "/" + runtime.TravelMinutes + " in-game minutes; package handed to an available local battlespace, World Map tail remains visible.");
				StrategicEventLogService.Add(EntityManager, city, CurrentMinuteKey, "HOSTILE", runtime.PackageDisplay.ToString() + " reached the city battlespace.");
				string text = NationRegistry.UnpackCode((EntityManager.HasComponent<WarSavePreferences>(city) ? EntityManager.GetComponentData<WarSavePreferences>(city) : WarSavePreferences.CreateDefault()).StrategicHomeNationCode);
				string text2 = NationRegistry.UnpackCode(runtime.OriginNationCode);
				GeopoliticsNewsService.Add(EntityManager, city, CurrentMinuteKey, "MAJOR", "strike_arrival", CountryName(text) + " is under attack", runtime.PackageDisplay.ToString() + " has reached the area following its approach from " + CountryName(text2) + ".", text2 + "|" + text);
				GeopoliticsRelationshipService.Apply(EntityManager, city, text2, text, -2, 0, 3, -1, CurrentMinuteKey, markInteraction: false);
				aux.LocalDelivered = 1;
				aux.DisplayUntilMinuteKey = ((reason == "arrival") ? (CurrentMinuteKey + 18) : CurrentMinuteKey);
				UiTelemetryRevision.MarkAttack();
			}
		}

		private static bool CanAcceptLocalWave()
		{
			return string.IsNullOrEmpty(AttackWaveSystem.ActivePackageId);
		}

		private static string CountryName(string id)
		{
			if (!GeopoliticsBaseline.TryGetCountry(id, out var data))
			{
				if (!string.IsNullOrEmpty(id))
				{
					return id;
				}
				return "the country";
			}
			return data.Name;
		}

		private void CreateLocalRequest(string packageId, float3 anchor, float3 direction)
		{
			CreateLocalRequest(packageId, anchor, direction, default);
		}

		private void CreateLocalRequest(string packageId, float3 anchor, float3 direction, StrategicWorldRuntimeAuxState aux)
		{
			if (!string.IsNullOrEmpty(packageId))
			{
				Entity entity = EntityManager.CreateEntity();
				EntityManager.AddComponent<WarAttackPackageRequest>(entity);
				EntityManager.SetComponentData(entity, new WarAttackPackageRequest
				{
					PackageId = new FixedString64Bytes(packageId),
					Anchor = anchor,
					Direction = direction
				});
				if (aux.AlliedAssistanceActive != 0)
				{
					EntityManager.AddComponentData(entity, new WarAttackStrategicModifiers
					{
						DroneAttrition = aux.DroneAttrition,
						AircraftAttrition = aux.AircraftAttrition,
						CruiseAttrition = aux.CruiseAttrition,
						BallisticAttrition = aux.BallisticAttrition,
						HypersonicAttrition = aux.HypersonicAttrition
					});
				}
			}
		}

		private void HoldWarStateActive()
		{
			if (!_warStateQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _warStateQuery.GetSingletonEntity();
				WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
				if (componentData.ActiveAttack == 0)
				{
					componentData.ActiveAttack = 1;
					EntityManager.SetComponentData(singletonEntity, componentData);
				}
			}
		}

		private void AssessAlliedSupport(Entity city, WarSavePreferences prefs, ref StrategicWorldRuntimeState runtime, ref StrategicWorldRuntimeAuxState aux, int forecastGroups)
		{
			aux.AlliedAssistanceActive = 0;
			int num = CampaignDiplomacy.SupportingNation(EntityManager, city, prefs, CurrentMinuteKey);
			if (num == 0)
			{
				double num2 = double.MaxValue;
				int[] array = StoryCoalitionService.AllyCodes(EntityManager, city);
				foreach (int num3 in array)
				{
					if (num3 != prefs.StrategicHomeNationCode && num3 != runtime.OriginNationCode)
					{
						StrategicGeoPoint strategicGeoPoint = StrategicNationLaunchRegistry.ResolveAircraftPosition(num3, CurrentMinuteKey);
						double num4 = StrategicNationLaunchRegistry.DistanceKm(strategicGeoPoint.Latitude, strategicGeoPoint.Longitude, prefs.StrategicCityLatitude, prefs.StrategicCityLongitude);
						if (num4 < num2 && num4 <= 2500.0)
						{
							num2 = num4;
							num = num3;
						}
					}
				}
			}
			if ((prefs.StrategicCityState != 0 || prefs.StrategicHomeNationCode == 0) && num == 0)
			{
				return;
			}
			float num5 = math.max(1f, forecastGroups);
			float num6 = (float)runtime.Drones / num5;
			float num7 = (float)runtime.Aircraft / num5;
			float num8 = (float)runtime.CruiseMissiles / num5;
			float num9 = (float)runtime.BallisticMissiles / num5;
			float num10 = (float)runtime.Hypersonics / num5;
			float num11 = num6 + num7 * 2.2f + num8 * 2.5f + num9 * 4f + num10 * 6f;
			if (num11 <= 0f)
			{
				return;
			}
			float num12 = EvaluateOperationalDefenseStrength();
			float num13 = StableSupportRoll(runtime.AttackId, prefs.StrategicHomeNationCode);
			float x = num12 / math.max(1f, num11);
			float t = 1f - math.saturate(x);
			float num14 = num6 + num7 * 2.2f + num8 * 1.25f;
			if (!(num14 <= 0f))
			{
				float num15 = math.min(0.98f, math.lerp(0.56f, 0.94f, t) + ((num != 0) ? 0.15f : 0f));
				if (!(math.frac(num13 * 7.17f + 0.21f) > num15))
				{
					float num16 = math.lerp(0.52f, 1f, t);
					aux.AlliedAssistanceActive = 1;
					aux.DroneAttrition = math.lerp(0.045f, 0.16f, num13) * num16;
					aux.AircraftAttrition = math.lerp(0.055f, 0.19f, math.frac(num13 * 1.73f + 0.17f)) * num16;
					aux.CruiseAttrition = math.lerp(0.025f, 0.1f, math.frac(num13 * 2.11f + 0.31f)) * num16;
					aux.BallisticAttrition = math.lerp(0.005f, 0.035f, math.frac(num13 * 2.67f + 0.43f)) * num16;
					aux.HypersonicAttrition = math.lerp(0.0025f, 0.018f, math.frac(num13 * 3.19f + 0.59f)) * num16;
					StrategicGeoPoint strategicGeoPoint2 = StrategicNationLaunchRegistry.ResolveAircraftPosition((num != 0) ? num : prefs.StrategicHomeNationCode, CurrentMinuteKey + 17);
					aux.InterceptorLatitude = strategicGeoPoint2.Latitude;
					aux.InterceptorLongitude = strategicGeoPoint2.Longitude;
					WarLog.Info("NATIONAL AIR INTERCEPTION v0.1.1.28: home=" + NationRegistry.UnpackCode(prefs.StrategicHomeNationCode) + " incomingStrength=" + num11.ToString("0.0") + " airThreat=" + num14.ToString("0.0") + " operationalDefenseStrength=" + num12.ToString("0.0") + " responseChance=" + (num15 * 100f).ToString("0") + "% source=(" + aux.InterceptorLatitude.ToString("0.000") + "," + aux.InterceptorLongitude.ToString("0.000") + ") attrition[drones=" + (aux.DroneAttrition * 100f).ToString("0.0") + "%,aircraft=" + (aux.AircraftAttrition * 100f).ToString("0.0") + "%,cruise=" + (aux.CruiseAttrition * 100f).ToString("0.0") + "%,ballistic=" + (aux.BallisticAttrition * 100f).ToString("0.0") + "%,hypersonic=" + (aux.HypersonicAttrition * 100f).ToString("0.0") + "%].");
				}
			}
		}

		private float EvaluateOperationalDefenseStrength()
		{
			if (_defenseQuery.IsEmptyIgnoreFilter)
			{
				return 0f;
			}
			float num = 0f;
			using NativeArray<Entity> nativeArray = _defenseQuery.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!EntityManager.Exists(entity))
				{
					continue;
				}
				WarDefenseIdentity componentData = EntityManager.GetComponentData<WarDefenseIdentity>(entity);
				WarDefenseLogistics componentData2 = EntityManager.GetComponentData<WarDefenseLogistics>(entity);
				if (DefenseRegistry.TryGet(componentData.ProfileId.ToString(), out var profile) && profile != null && componentData2.Status != DefenseLogisticsStatus.Disabled)
				{
					float y = ((componentData2.CrewRequired <= 0) ? 1f : math.saturate((float)componentData2.CrewAssigned / (float)math.max(1, componentData2.CrewRequired)));
					float num2;
					if (componentData2.Status != DefenseLogisticsStatus.Operational)
					{
						num2 = ((componentData2.Status == DefenseLogisticsStatus.Resupplying) ? 0.65f : 0.4f);
					}
					else
					{
						num2 = 1f;
					}
					float num3;
					if (profile.Type == DefenseProfileType.Hybrid)
					{
						num3 = 1.5f;
					}
					else if (profile.Type == DefenseProfileType.Missile)
					{
						num3 = 1.3f;
					}
					else
					{
						num3 = ((profile.Type == DefenseProfileType.Gun) ? 0.75f : 0.55f);
					}
					float num4 = 1f;
					if (EntityManager.HasComponent<WarDefenseCrewExperience>(entity))
					{
						num4 += (float)math.clamp(EntityManager.GetComponentData<WarDefenseCrewExperience>(entity).Level - 1, 0, 4) * 0.05f;
					}
					num += (1f + (float)math.max(0, profile.Tier) * 1.35f) * num3 * num2 * math.max(0.25f, y) * num4;
				}
			}
			return num;
		}

		private static float StableSupportRoll(int attackId, int homeNationCode)
		{
			int num = (attackId * -1640531535) ^ homeNationCode;
			uint num2 = ((uint)num ^ ((uint)num >> 16)) * 2146121005;
			int num3 = (int)(num2 ^ (num2 >> 15)) * -2073254261;
			return (float)(((uint)num3 ^ ((uint)num3 >> 16)) & 0xFFFFFF) / 16777216f;
		}

		private void UpdatePassiveStrategicLog(Entity city, bool attackActive)
		{
			if (((CurrentMinuteKey <= 0) | attackActive) || !EntityManager.HasComponent<WarSavePreferences>(city))
			{
				return;
			}
			WarSavePreferences componentData = EntityManager.GetComponentData<WarSavePreferences>(city);
			if (componentData.StrategicWorldEnabled == 0 || componentData.StrategicSetupCompleted == 0)
			{
				return;
			}
			Entity entity = StrategicEventLogService.Ensure(EntityManager, city);
			StrategicEventLogState componentData2 = EntityManager.GetComponentData<StrategicEventLogState>(entity);
			if (componentData2.LastPassiveMinuteKey <= 0)
			{
				componentData2.LastPassiveMinuteKey = CurrentMinuteKey;
				EntityManager.SetComponentData(entity, componentData2);
			}
			else if (CurrentMinuteKey - componentData2.LastPassiveMinuteKey >= 180)
			{
				componentData2.LastPassiveMinuteKey = CurrentMinuteKey;
				EntityManager.SetComponentData(entity, componentData2);
				int num = (int)((CurrentMinuteKey / 180 + (long)city.Index * 17L) % 3);
				if (num == 0 && componentData.StrategicHomeNationCode != 0)
				{
					StrategicEventLogService.Add(EntityManager, city, CurrentMinuteKey, "ALLIED", "Routine allied air patrol reports sector coverage.");
				}
				else if (num == 1 && componentData.StrategicEnemyNationCode != 0)
				{
					StrategicEventLogService.Add(EntityManager, city, CurrentMinuteKey, "HOSTILE", "Hostile air or launch-site activity reported inside the campaign region.");
				}
				else
				{
					StrategicEventLogService.Add(EntityManager, city, CurrentMinuteKey, "NEUTRAL", "Neutral air traffic and regional movements updated.");
				}
			}
		}

		private long GetCurrentMinuteKey()
		{
			try
			{
				if (_timeSystem == null)
				{
					return 0L;
				}
				DateTime currentDateTime = _timeSystem.GetCurrentDateTime();
				return CampaignClock.Read(EntityManager, (_citySystem != null) ? _citySystem.City : Entity.Null, currentDateTime, _timeSystem.daysPerYear);
			}
			catch
			{
				return 0L;
			}
		}

		private static void ResolveComponentTravelMinutes(AttackPackageProfile package, int nationCode, float targetLatitude, float targetLongitude, long minuteKey, ref StrategicWorldRuntimeState runtime)
		{
			runtime.TargetLatitude = targetLatitude;
			runtime.TargetLongitude = targetLongitude;
			bool flag = StrategicNationLaunchRegistry.TryGet(nationCode, out var points);
			if (!flag)
			{
				points = new StrategicNationLaunchPoints(new StrategicGeoPoint(targetLatitude, targetLongitude), new StrategicGeoPoint(targetLatitude, targetLongitude), new StrategicGeoPoint(targetLatitude, targetLongitude));
			}
			StrategicGeoPoint strategicGeoPoint = StrategicNationLaunchRegistry.ResolveAircraftPosition(nationCode, minuteKey);
			if (!flag)
			{
				strategicGeoPoint = points.AirBase;
			}
			runtime.DroneOriginLatitude = points.DroneLaunchSite.Latitude;
			runtime.DroneOriginLongitude = points.DroneLaunchSite.Longitude;
			runtime.AircraftOriginLatitude = strategicGeoPoint.Latitude;
			runtime.AircraftOriginLongitude = strategicGeoPoint.Longitude;
			runtime.CruiseOriginLatitude = points.MissileBattery.Latitude;
			runtime.CruiseOriginLongitude = points.MissileBattery.Longitude;
			runtime.BallisticOriginLatitude = points.MissileBattery.Latitude;
			runtime.BallisticOriginLongitude = points.MissileBattery.Longitude;
			runtime.HypersonicOriginLatitude = points.MissileBattery.Latitude;
			runtime.HypersonicOriginLongitude = points.MissileBattery.Longitude;
			NavalFleet navalFleet = NavalFleetRegistry.ResolveCruise(nationCode, targetLatitude, targetLongitude, minuteKey);
			if (navalFleet != null)
			{
				NavalFleetPosition navalFleetPosition = NavalFleetRegistry.PositionAt(navalFleet, minuteKey);
				runtime.CruiseOriginLatitude = navalFleetPosition.Latitude;
				runtime.CruiseOriginLongitude = navalFleetPosition.Longitude;
			}
			NavalFleet navalFleet2 = NavalFleetRegistry.ResolveAircraft(nationCode, targetLatitude, targetLongitude, minuteKey);
			if (navalFleet2 != null)
			{
				NavalFleetPosition navalFleetPosition2 = NavalFleetRegistry.PositionAt(navalFleet2, minuteKey);
				runtime.AircraftOriginLatitude = navalFleetPosition2.Latitude;
				runtime.AircraftOriginLongitude = navalFleetPosition2.Longitude;
			}
			runtime.DroneSpeedKmh = ResolveStrategicSpeedKmh(package, ThreatClass.Drone, 250f);
			runtime.AircraftSpeedKmh = ResolveStrategicSpeedKmh(package, ThreatClass.Aircraft, 750f);
			runtime.CruiseSpeedKmh = ResolveStrategicSpeedKmh(package, ThreatClass.CruiseMissile, 1116f);
			runtime.BallisticSpeedKmh = ResolveStrategicSpeedKmh(package, ThreatClass.BallisticMissile, 4500f);
			runtime.HypersonicSpeedKmh = ResolveStrategicSpeedKmh(package, ThreatClass.Hypersonic, 9000f);
			runtime.DroneDistanceKm = ((runtime.Drones > 0) ? ((float)StrategicNationLaunchRegistry.DistanceKm(runtime.DroneOriginLatitude, runtime.DroneOriginLongitude, targetLatitude, targetLongitude)) : 0f);
			runtime.AircraftDistanceKm = ((runtime.Aircraft > 0) ? ((float)StrategicNationLaunchRegistry.DistanceKm(runtime.AircraftOriginLatitude, runtime.AircraftOriginLongitude, targetLatitude, targetLongitude)) : 0f);
			runtime.CruiseDistanceKm = ((runtime.CruiseMissiles > 0) ? ((float)StrategicNationLaunchRegistry.DistanceKm(runtime.CruiseOriginLatitude, runtime.CruiseOriginLongitude, targetLatitude, targetLongitude)) : 0f);
			runtime.BallisticDistanceKm = ((runtime.BallisticMissiles > 0) ? ((float)StrategicNationLaunchRegistry.DistanceKm(runtime.BallisticOriginLatitude, runtime.BallisticOriginLongitude, targetLatitude, targetLongitude)) : 0f);
			runtime.HypersonicDistanceKm = ((runtime.Hypersonics > 0) ? ((float)StrategicNationLaunchRegistry.DistanceKm(runtime.HypersonicOriginLatitude, runtime.HypersonicOriginLongitude, targetLatitude, targetLongitude)) : 0f);
			runtime.DroneTravelMinutes = ((runtime.Drones > 0) ? ResolveTravelMinutes(runtime.DroneDistanceKm, runtime.DroneSpeedKmh) : 0);
			runtime.AircraftTravelMinutes = ((runtime.Aircraft > 0) ? ResolveTravelMinutes(runtime.AircraftDistanceKm, runtime.AircraftSpeedKmh) : 0);
			runtime.CruiseTravelMinutes = ((runtime.CruiseMissiles > 0) ? ResolveTravelMinutes(runtime.CruiseDistanceKm, runtime.CruiseSpeedKmh) : 0);
			runtime.BallisticTravelMinutes = ((runtime.BallisticMissiles > 0) ? ResolveTravelMinutes(runtime.BallisticDistanceKm, runtime.BallisticSpeedKmh) : 0);
			runtime.HypersonicTravelMinutes = ((runtime.Hypersonics > 0) ? ResolveTravelMinutes(runtime.HypersonicDistanceKm, runtime.HypersonicSpeedKmh) : 0);
			runtime.TravelMinutes = math.max(runtime.DroneTravelMinutes, math.max(runtime.AircraftTravelMinutes, math.max(runtime.CruiseTravelMinutes, math.max(runtime.BallisticTravelMinutes, runtime.HypersonicTravelMinutes))));
			if (runtime.TravelMinutes <= 0)
			{
				runtime.TravelMinutes = 1;
			}
		}

		private static int ResolveTravelMinutes(float distanceKm, float speedKmh)
		{
			if (speedKmh <= 0.1f)
			{
				return 1;
			}
			double a = Math.Max(0.0, distanceKm) / (double)speedKmh * 60.0;
			return Math.Max(1, (int)Math.Ceiling(a));
		}

		private static float ResolveStrategicSpeedKmh(AttackPackageProfile package, ThreatClass threatClass, float fallbackKmh)
		{
			if (package == null || package.Entries == null)
			{
				return fallbackKmh;
			}
			double num = 0.0;
			int num2 = 0;
			for (int i = 0; i < package.Entries.Length; i++)
			{
				AttackPackageEntry attackPackageEntry = package.Entries[i];
				if (attackPackageEntry == null || attackPackageEntry.Count <= 0 || string.IsNullOrEmpty(attackPackageEntry.ThreatProfileId) || !ThreatRegistry.TryGet(attackPackageEntry.ThreatProfileId, out var profile) || profile == null || profile.Class != threatClass)
				{
					continue;
				}
				int num3 = WarRuntimeSettings.ScaleThreatCount(attackPackageEntry.Count);
				if (num3 > 0)
				{
					float num4 = profile.StrategicCruiseSpeedKmh;
					if (num4 <= 0f)
					{
						num4 = ((threatClass != ThreatClass.Drone || !(profile.CruiseSpeed > 0f)) ? fallbackKmh : math.clamp(profile.CruiseSpeed * 3.6f, 120f, 650f));
					}
					num += (double)(num4 * (float)num3);
					num2 += num3;
				}
			}
			if (num2 <= 0)
			{
				return fallbackKmh;
			}
			return (float)(num / (double)num2);
		}

		private static void CountComposition(AttackPackageProfile package, int groupCount, ref StrategicWorldRuntimeState runtime)
		{
			int drones = 0;
			int aircraft = 0;
			int cruise = 0;
			int ballistic = 0;
			int hypersonic = 0;
			CountComposition(package, ref drones, ref aircraft, ref cruise, ref ballistic, ref hypersonic);
			int num = math.clamp(groupCount, 1, 4);
			runtime.Drones = drones * num;
			runtime.Aircraft = aircraft * num;
			runtime.CruiseMissiles = cruise * num;
			runtime.BallisticMissiles = ballistic * num;
			runtime.Hypersonics = hypersonic * num;
		}

		private static void CountComposition(AttackPackageProfile package, ref int drones, ref int aircraft, ref int cruise, ref int ballistic, ref int hypersonic)
		{
			if (package == null || package.Entries == null)
			{
				return;
			}
			for (int i = 0; i < package.Entries.Length; i++)
			{
				AttackPackageEntry attackPackageEntry = package.Entries[i];
				if (attackPackageEntry != null && attackPackageEntry.Count > 0 && !string.IsNullOrEmpty(attackPackageEntry.ThreatProfileId) && ThreatRegistry.TryGet(attackPackageEntry.ThreatProfileId, out var profile) && profile != null)
				{
					int num = WarRuntimeSettings.ScaleThreatCount(attackPackageEntry.Count);
					switch (profile.Class)
					{
					case ThreatClass.Drone:
						drones += num;
						break;
					case ThreatClass.Aircraft:
						aircraft += num;
						break;
					case ThreatClass.CruiseMissile:
						cruise += num;
						break;
					case ThreatClass.BallisticMissile:
						ballistic += num;
						break;
					case ThreatClass.Hypersonic:
						hypersonic += num;
						break;
					}
				}
			}
		}

		[Preserve]
		public StrategicWorldSimulationSystem()
		{
		}
	}
}
