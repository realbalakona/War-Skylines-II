using Game;
using Game.Modding;
using Game.Simulation;
using WarSkylinesII.Combat;
using WarSkylinesII.Conflict;
using WarSkylinesII.Core;
using WarSkylinesII.Debug;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.GroundIntegration;
using WarSkylinesII.Integration;
using WarSkylinesII.Stats;
using WarSkylinesII.Strategic;
using WarSkylinesII.Targeting;
using WarSkylinesII.Threats;
using WarSkylinesII.UI;
using WarSkylinesII.Visuals;

namespace WarSkylinesII
{
	public sealed class Mod : IMod
	{
		public void OnLoad(UpdateSystem updateSystem)
		{
			WarLog.Initialize();
			WarLog.Info("War Skylines II v0.0.31.0 WORLD CONFLICT / DIPLOMACY / NEW DEFENSES loading - no war state, native upkeep entity, CustomChirps discovery or frontend UI is activated before a city exists.");
			updateSystem.UpdateAt<WarBootstrapSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<WarSimulationClockSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<WarFactoryProductionSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<ShahedFlightSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<MissileThreatFlightSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<RadarBuildingIntegrationSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<NativeDefensePlacementIntegrationSystem>(SystemUpdatePhase.UIUpdate);
			updateSystem.UpdateAfter<NativeDefenseRelocationSystem, NativeDefensePlacementIntegrationSystem>(SystemUpdatePhase.UIUpdate);
			updateSystem.UpdateAfter<DefenseCrewLifecycleSystem, NativeDefenseRelocationSystem>(SystemUpdatePhase.UIUpdate);
			updateSystem.UpdateAt<RadarTrackingSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<DefenseLogisticsSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<GepardFireControlSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<PatriotFireControlSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<AdvancedDefenseFireControlSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<AircraftCountermeasureSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<A10FlightSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<GunProjectileSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<PatriotMissileSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<AdvancedSamMissileSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<A10RocketSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<ShahedCrashSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<A10CrashSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<MissileDebrisSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<ShahedImpactEffectsSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<NativeImpactConsequencesSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAfter<CivilianCasualtyFinalizeSystem, NativeImpactConsequencesSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<StrategicDamageRepairSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<StrategicTargetingSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<WarDirectorSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAfter<StrategicWorldSimulationSystem, WarDirectorSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAfter<GeopoliticsSimulationSystem, StrategicWorldSimulationSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAfter<AttackWaveSystem, GeopoliticsSimulationSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAfter<GroundInvasionSystem, AttackWaveSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<WarStatisticsSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAfter<WarMediaIntegrationSystem, WarStatisticsSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<DefenseRatingSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAfter<WarEventAccountingSystem, WarMediaIntegrationSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<WarDebugSystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<ShahedVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<A10VisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<MissileThreatVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<ThreatEngineAudioSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<RadarDebugVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<GepardDebugVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<PatriotVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<AdvancedDefenseVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<DestroyedDefenseVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<GunTracerVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<GunImpactFlashVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<GepardMuzzleFlashVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<PatriotMissileVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<AdvancedSamMissileVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<PantsirMuzzleFlashVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<A10AttackVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<ShahedCrashVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<A10CrashVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<AircraftFlareVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<AircraftChaffVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAt<GroundImpactVisualSystem>(SystemUpdatePhase.CompleteRendering);
			updateSystem.UpdateAfter<WarEconomySystem, BudgetApplySystem>(SystemUpdatePhase.GameSimulation);
			updateSystem.UpdateAt<WarDebugUISystem>(SystemUpdatePhase.UIUpdate);
			updateSystem.UpdateAt<GroundInvasionUISystem>(SystemUpdatePhase.UIUpdate);
			updateSystem.UpdateAt<GroundDefensePlacementTool>(SystemUpdatePhase.ToolUpdate);
			BundledPrefabRegistration.Start();
		}

		public void OnDispose()
		{
			BundledPrefabRegistration.Stop();
			WarLog.Info("War Skylines II disposed.");
			WarLog.Shutdown();
		}
	}
}
