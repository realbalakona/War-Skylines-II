using System.Threading;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using WarSkylinesII.Combat;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.GroundIntegration;
using WarSkylinesII.UI;

namespace WarSkylinesII.Targeting
{
	internal static class StrategicDamageService
	{
		private static int s_revision;

		public static int Revision => s_revision;

		public static string LastDamageSummary { get; internal set; } = "None";

		public static string LastRepairSummary { get; internal set; } = "None";

		internal static void MarkChanged()
		{
			Interlocked.Increment(ref s_revision);
			UiTelemetryRevision.MarkAlerts();
			UiTelemetryRevision.MarkDefense();
		}

		public static bool HasDamage(EntityManager em, Entity entity)
		{
			if (entity != Entity.Null && em.Exists(entity))
			{
				return em.HasComponent<WarStrategicDamage>(entity);
			}
			return false;
		}

		public static StrategicDamageState GetState(EntityManager em, Entity entity)
		{
			if (!HasDamage(em, entity))
			{
				return StrategicDamageState.Operational;
			}
			return em.GetComponentData<WarStrategicDamage>(entity).State;
		}

		public static float GetIntegrity(EntityManager em, Entity entity)
		{
			if (!HasDamage(em, entity))
			{
				return 100f;
			}
			return math.clamp(em.GetComponentData<WarStrategicDamage>(entity).Integrity, 0f, 100f);
		}

		public static bool IsCombatOperational(EntityManager em, Entity entity)
		{
			StrategicDamageState state = GetState(em, entity);
			if (state != StrategicDamageState.Operational)
			{
				return state == StrategicDamageState.Damaged;
			}
			return true;
		}

		public static bool IsRadarOperational(EntityManager em, Entity entity)
		{
			return IsCombatOperational(em, entity);
		}

		public static float RadarRangeMultiplier(EntityManager em, Entity entity)
		{
			switch (GetState(em, entity))
			{
			case StrategicDamageState.Damaged:
				return 0.72f;
			case StrategicDamageState.Critical:
			case StrategicDamageState.Destroyed:
				return 0f;
			default:
				return 1f;
			}
		}

		public static StrategicDamageState ApplyImpact(EntityManager em, Entity target, NativeImpactKind kind)
		{
			bool transitionedToDestroyed;
			return ApplyImpact(em, target, kind, out transitionedToDestroyed);
		}

		public static StrategicDamageState ApplyImpact(EntityManager em, Entity target, NativeImpactKind kind, out bool transitionedToDestroyed)
		{
			transitionedToDestroyed = false;
			if (target == Entity.Null || !em.Exists(target))
			{
				return StrategicDamageState.Operational;
			}
			if (!StrategicTargetingSystem.TryGetCachedTargetName(target, out var name))
			{
				name = InferDefenseName(em, target);
			}
			if (string.IsNullOrEmpty(name))
			{
				name = "Strategic Asset #" + target.Index;
			}
			StrategicAssetCategory strategicAssetCategory = Classify(em, target, name);
			float num = BaseDamage(kind) * CategoryDamageMultiplier(strategicAssetCategory, kind);
			WarStrategicDamage componentData;
			if (em.HasComponent<WarStrategicDamage>(target))
			{
				componentData = em.GetComponentData<WarStrategicDamage>(target);
			}
			else
			{
				componentData = new WarStrategicDamage
				{
					Integrity = 100f,
					State = StrategicDamageState.Operational,
					Category = strategicAssetCategory,
					HitCount = 0,
					RepairDelayHours = 0,
					LastProcessedHourKey = 0L,
					Name = new FixedString64Bytes(ToFixed(name))
				};
				em.AddComponent<WarStrategicDamage>(target);
			}
			StrategicDamageState state = componentData.State;
			float num2 = math.clamp(componentData.Integrity, 0f, 100f);
			componentData.Integrity = math.max(0f, num2 - num);
			componentData.State = StateFromIntegrity(componentData.Integrity);
			transitionedToDestroyed = state != StrategicDamageState.Destroyed && componentData.State == StrategicDamageState.Destroyed;
			componentData.Category = strategicAssetCategory;
			componentData.HitCount++;
			componentData.RepairDelayHours = RepairDelay(kind, componentData.State);
			componentData.Name = new FixedString64Bytes(ToFixed(name));
			em.SetComponentData(target, componentData);
			MarkChanged();
			if (transitionedToDestroyed)
			{
				StrategicTargetingSystem.InvalidateTarget(target);
			}
			if ((strategicAssetCategory == StrategicAssetCategory.AirDefense || strategicAssetCategory == StrategicAssetCategory.Radar) && em.HasComponent<WarDefenseLogistics>(target))
			{
				int num3 = math.max(0, em.GetComponentData<WarDefenseLogistics>(target).CrewAssigned);
				if (num3 > 0)
				{
					float num4 = math.clamp((num2 - componentData.Integrity) / 100f, 0f, 1f);
					int num5 = (int)math.floor((float)num3 * num4 * kind switch
					{
						NativeImpactKind.DroneStrike => 0.38f, 
						NativeImpactKind.AircraftCrash => 0.52f, 
						NativeImpactKind.BallisticStrike => 0.62f, 
						NativeImpactKind.HypersonicStrike => 0.72f, 
						_ => 0.24f, 
					} + 0.35f);
					if (transitionedToDestroyed && num5 == 0)
					{
						num5 = 1;
					}
					num5 = math.min(num3, num5);
					if (num5 > 0)
					{
						WarCasualtyLedger.AddMilitary(num5);
						WarLog.Info("MILITARY CASUALTIES v0.0.25.7: target='" + name + "' impact=" + kind.ToString() + " casualties=" + num5 + " crew=" + num3 + " integrityLoss=" + (num2 - componentData.Integrity).ToString("0.0") + "%.");
					}
				}
			}
			LastDamageSummary = name + " " + num2.ToString("0") + "% -> " + componentData.Integrity.ToString("0") + "% (" + componentData.State.ToString() + ")";
			WarLog.Info("STRATEGIC DAMAGE v0.0.24.1: target='" + name + "' category=" + strategicAssetCategory.ToString() + " impact=" + kind.ToString() + " damage=" + num.ToString("0.0") + " integrity=" + num2.ToString("0.0") + "->" + componentData.Integrity.ToString("0.0") + " state=" + componentData.State.ToString() + " hits=" + componentData.HitCount + " repairDelay=" + componentData.RepairDelayHours + "h.");
			return componentData.State;
		}

		internal static StrategicDamageState StateFromIntegrity(float integrity)
		{
			if (integrity >= 95f)
			{
				return StrategicDamageState.Operational;
			}
			if (integrity >= 60f)
			{
				return StrategicDamageState.Damaged;
			}
			if (integrity >= 25f)
			{
				return StrategicDamageState.Critical;
			}
			return StrategicDamageState.Destroyed;
		}

		internal static float RepairPerHour(StrategicDamageState state)
		{
			return state switch
			{
				StrategicDamageState.Destroyed => 1.5f, 
				StrategicDamageState.Critical => 3f, 
				StrategicDamageState.Damaged => 5f, 
				_ => 0f, 
			};
		}

		private static int RepairDelay(NativeImpactKind kind, StrategicDamageState state)
		{
			int num = state switch
			{
				StrategicDamageState.Critical => 3, 
				StrategicDamageState.Destroyed => 5, 
				_ => 2, 
			};
			switch (kind)
			{
			case NativeImpactKind.HypersonicStrike:
				num += 2;
				break;
			case NativeImpactKind.BallisticStrike:
				num++;
				break;
			}
			return num;
		}

		private static float BaseDamage(NativeImpactKind kind)
		{
			switch (kind)
			{
			case NativeImpactKind.DroneDebris:
			{
				float original = 8f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.DroneStrike:
			{
				float original = 28f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.BallisticDebris:
			{
				float original = 12f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.HypersonicDebris:
			{
				float original = 15f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.BallisticStrike:
			{
				float original = 55f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.HypersonicStrike:
			{
				float original = 82f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.AircraftCrash:
			{
				float original = 45f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.RocketStrike:
			{
				float original = 16f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.InterceptorStrike:
			{
				float original = 6f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.AircraftGunStrike:
			{
				float original = 10f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.GroundShell:
			{
				float original = 30f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			case NativeImpactKind.GroundAutocannon:
			{
				float original = 8f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			default:
			{
				float original = 10f;
				return GroundInvasionSystem.GroundTargetNativeDriver.GroundWeaponNativeDriver.Damage(kind, original);
			}
			}
		}

		private static float CategoryDamageMultiplier(StrategicAssetCategory category, NativeImpactKind kind)
		{
			switch (category)
			{
			case StrategicAssetCategory.AirDefense:
				return 1.12f;
			case StrategicAssetCategory.Power:
				if (kind == NativeImpactKind.DroneStrike || kind == NativeImpactKind.RocketStrike || kind == NativeImpactKind.AircraftGunStrike)
				{
					return 1.1f;
				}
				break;
			}
			if (category == StrategicAssetCategory.Radar)
			{
				return 1.05f;
			}
			return 1f;
		}

		private static StrategicAssetCategory Classify(EntityManager em, Entity target, string name)
		{
			if (em.HasComponent<WarDefenseIdentity>(target) && DefenseRegistry.TryGet(em.GetComponentData<WarDefenseIdentity>(target).ProfileId.ToString(), out var profile) && profile != null)
			{
				if (profile.Type != DefenseProfileType.Radar)
				{
					return StrategicAssetCategory.AirDefense;
				}
				return StrategicAssetCategory.Radar;
			}
			if (em.HasComponent<WarGepardInstallation>(target) || em.HasComponent<WarPatriotInstallation>(target) || em.HasComponent<WarPantsirInstallation>(target) || em.HasComponent<WarThaadInstallation>(target) || em.HasComponent<WarCramInstallation>(target) || em.HasComponent<WarMsamInstallation>(target))
			{
				return StrategicAssetCategory.AirDefense;
			}
			if (em.HasComponent<WarRadarBuildingTag>(target) || em.HasComponent<WarRadarInstallation>(target))
			{
				return StrategicAssetCategory.Radar;
			}
			string text = (name ?? string.Empty).ToLowerInvariant();
			if (text.Contains("an/fps-132") || text.Contains("radar"))
			{
				return StrategicAssetCategory.Radar;
			}
			if (text.Contains("radio telescope") || text.Contains("telecom"))
			{
				return StrategicAssetCategory.Communications;
			}
			if (text.Contains("power") || text.Contains("transformer") || text.Contains("battery") || text.Contains("generator") || text.Contains("solar") || text.Contains("wind") || text.Contains("nuclear") || text.Contains("coal") || text.Contains("dam"))
			{
				return StrategicAssetCategory.Power;
			}
			if (text.Contains("water") || text.Contains("sewage") || text.Contains("sewer") || text.Contains("wastewater") || text.Contains("reservoir") || text.Contains("pump"))
			{
				return StrategicAssetCategory.Water;
			}
			if (text.Contains("hospital") || text.Contains("medical") || text.Contains("clinic"))
			{
				return StrategicAssetCategory.Medical;
			}
			if (text.Contains("fire station") || text.Contains("firehouse") || text.Contains("fire headquarters"))
			{
				return StrategicAssetCategory.FireService;
			}
			if (text.Contains("police"))
			{
				return StrategicAssetCategory.Police;
			}
			if (text.Contains("airport") || text.Contains("harbor") || text.Contains("port") || text.Contains("rail") || text.Contains("train"))
			{
				return StrategicAssetCategory.Transport;
			}
			if (text.Contains("city hall") || text.Contains("bank"))
			{
				return StrategicAssetCategory.Government;
			}
			return StrategicAssetCategory.Other;
		}

		private static string InferDefenseName(EntityManager em, Entity target)
		{
			if (em.HasComponent<WarDefenseIdentity>(target))
			{
				WarDefenseIdentity componentData = em.GetComponentData<WarDefenseIdentity>(target);
				if (componentData.CustomName.Length > 0)
				{
					return componentData.CustomName.ToString();
				}
				if (DefenseRegistry.TryGet(componentData.ProfileId.ToString(), out var profile) && profile != null && !string.IsNullOrEmpty(profile.DisplayName))
				{
					return profile.DisplayName + " #" + target.Index;
				}
			}
			if (em.HasComponent<WarGepardInstallation>(target))
			{
				return "Gepard #" + em.GetComponentData<WarGepardInstallation>(target).RuntimeId;
			}
			if (em.HasComponent<WarPatriotInstallation>(target))
			{
				return "Patriot #" + em.GetComponentData<WarPatriotInstallation>(target).RuntimeId;
			}
			if (em.HasComponent<WarPantsirInstallation>(target))
			{
				return "Pantsir #" + em.GetComponentData<WarPantsirInstallation>(target).RuntimeId;
			}
			if (em.HasComponent<WarThaadInstallation>(target))
			{
				return "THAAD #" + em.GetComponentData<WarThaadInstallation>(target).RuntimeId;
			}
			if (em.HasComponent<WarCramInstallation>(target))
			{
				return "C-RAM #" + em.GetComponentData<WarCramInstallation>(target).RuntimeId;
			}
			if (em.HasComponent<WarMsamInstallation>(target))
			{
				return "M-SAM #" + em.GetComponentData<WarMsamInstallation>(target).RuntimeId;
			}
			if (em.HasComponent<WarRadarInstallation>(target))
			{
				return "AN/FPS-132 Radar";
			}
			return string.Empty;
		}

		private static string ToFixed(string value)
		{
			string text = (string.IsNullOrEmpty(value) ? "Strategic Asset" : value);
			if (text.Length > 56)
			{
				return text.Substring(0, 56);
			}
			return text;
		}
	}
}
