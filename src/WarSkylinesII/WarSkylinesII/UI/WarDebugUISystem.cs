using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Colossal.UI.Binding;
using Game;
using Game.Buildings;
using Game.City;
using Game.Common;
using Game.Events;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Game.UI;
using Game.UI.InGame;
using Game.Vehicles;
using GroundInvasion;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;
using WarSkylinesII.Combat;
using WarSkylinesII.Conflict;
using WarSkylinesII.Core;
using WarSkylinesII.Defense;
using WarSkylinesII.Economy;
using WarSkylinesII.GroundIntegration;
using WarSkylinesII.Integration;
using WarSkylinesII.Stats;
using WarSkylinesII.Strategic;
using WarSkylinesII.Targeting;
using WarSkylinesII.Threats;
using WarSkylinesII.Visuals;

namespace WarSkylinesII.UI
{
	[CompilerGenerated]
	public sealed class WarDebugUISystem : UISystemBase
	{
		internal static class EconomySettlementPreferencesBridge
		{
			public static bool Ready(WarDebugUISystem ui, Entity city)
			{
				if (ui != null && ui._preferencesApplied)
				{
					return ui._preferenceCity == city;
				}
				return false;
			}
		}

		internal static class GroundATUiDriver
		{
			public static int Bit(string id)
			{
				if (!string.Equals((id ?? "").Trim(), "m1134_atgm", StringComparison.OrdinalIgnoreCase))
				{
					return 0;
				}
				return 134217728;
			}

			public static int Prerequisite(string id)
			{
				if (Bit(id) == 0)
				{
					return 0;
				}
				return 67108864;
			}
		}

		private const string Group = "WarSkylinesII";

		private GetterValueBinding<string> _binding;

		private GetterValueBinding<string> _radarStaticBinding;

		private GetterValueBinding<string> _radarFrameBinding;

		private GetterValueBinding<string> _radarSummaryBinding;

		private GetterValueBinding<string> _quickAlertsBinding;

		private GetterValueBinding<string> _quickDefenseBinding;

		private GetterValueBinding<string> _quickAttackBinding;

		private GetterValueBinding<string> _launcherBinding;

		private GetterValueBinding<string> _strategicWorldPulseBinding;

		private GetterValueBinding<string> _geopoliticsBinding;

		private GetterValueBinding<string> _uiLifecycleBinding;

		private readonly WarRoomEscapeGuard _warRoomEscapeGuard = new WarRoomEscapeGuard();

		private GetterValueBinding<int> _warRoomEscapeBinding;

		private readonly WarRoomHotkey _warRoomHotkey = new WarRoomHotkey();

		private GetterValueBinding<int> _warRoomToggleBinding;

		private GetterValueBinding<string> _warRoomHotkeyBinding;

		private GetterValueBinding<string> _liveTelemetryBinding;

		private EntityQuery _threatQuery;

		private EntityQuery _radarQuery;

		private EntityQuery _gepardQuery;

		private EntityQuery _patriotQuery;

		private EntityQuery _pantsirQuery;

		private EntityQuery _thaadQuery;

		private EntityQuery _cramQuery;

		private EntityQuery _msamQuery;

		private EntityQuery _patriotMissileQuery;

		private EntityQuery _advancedSamMissileQuery;

		private EntityQuery _directorQuery;

		private EntityQuery _logisticsQuery;

		private EntityQuery _nativeAircraftQuery;

		private EntityQuery _burnedVehicleDebugQuery;

		private EntityQuery _statsQuery;

		private EntityQuery _strategicDamageUiQuery;

		private CitySystem _citySystem;

		private ToolSystem _toolSystem;

		private SelectedInfoUISystem _selectedInfoUiSystem;

		private EndFrameBarrier _endFrameBarrier;

		private Entity _preferenceCity = Entity.Null;

		private bool _preferencesApplied;

		private bool _gameplayUiActive;

		private float _gameplayCityMissingSince = -1f;

		private float _nextGameplayCityGapWarning;

		private const float GameplayCityMissingGraceSeconds = 5f;

		private bool _uiReadyPublished;

		private int _uiRecoveryEpoch;

		private bool _pendingUiRecovery;

		private Entity _uiSessionCity = Entity.Null;

		private int _uiSessionId;

		private int _uiStateRevision;

		private int _uiResyncAck;

		private int _radarRefreshMode = 1;

		private int _activeUiPage;

		private int _quickPanelMask;

		private string _settingsJson = "{\"ready\":false}";

		private GetterValueBinding<string> _settingsBinding;

		private string _json = "{\"version\":\"0.0.31.0\",\"savePreferencesReady\":false,\"uiRecoveryEpoch\":0,\"uiSessionId\":0,\"uiStateRevision\":0,\"uiResyncAck\":0}";

		private string _radarStaticJson = "{\"seq\":0,\"activeRadars\":0,\"assets\":[]}";

		private string _radarFrameJson = "{\"tracks\":[],\"targets\":[],\"civilians\":[]}";

		private string _radarSummaryJson = "{\"activeRadars\":0,\"hostile\":0,\"unknown\":0,\"civilian\":0,\"targets\":0,\"assets\":0}";

		private string _quickAlertsJson = "{}";

		private string _quickDefenseJson = "{}";

		private string _quickAttackJson = "{}";

		private string _launcherJson = "{}";

		private string _uiLifecycleJson = "{\"active\":false,\"epoch\":0,\"sessionId\":0}";

		private string _liveTelemetryJson = "{}";

		private float _nextLiveTelemetryRefresh;

		private int _lastLiveAttackRevision = int.MinValue;

		private int _lastLiveDefenseRevision = int.MinValue;

		private int _lastLivePersistenceRevision = int.MinValue;

		private long _lastLiveMinuteKey = long.MinValue;

		private bool _liveTelemetryDirty = true;

		private string _strategicWorldPulseJson = "{\"minuteKey\":0,\"clock\":\"\"}";

		private int _geoInteractionSequence;

		private string _geoInteractionTarget = "";

		private string _geoInteractionResult = "";

		private bool _geoInteractionSuccess;

		private string _geopoliticsJson = "{\"ready\":false,\"countries\":[],\"conflicts\":[],\"storyPhases\":[],\"news\":[]}";

		private int _lastGeopoliticsRuntimeRevision = int.MinValue;

		private long _nextGeopoliticsAvailabilityMinute = long.MaxValue;

		private bool _settingsStateDirty;

		private float _nextRefresh;

		private float _nextRadarFrameRefresh;

		private float _nextCivilianRegistryRefresh;

		private bool _debugPanelOpen;

		private int _radarStaticSeq;

		private int _lastDefenseTopologyRevision = int.MinValue;

		private bool _radarRegistryBootstrapped;

		private readonly List<Entity> _radarThreatEntities = new List<Entity>(128);

		private readonly List<Entity> _radarThreatRemove = new List<Entity>(32);

		private readonly Dictionary<Entity, string> _radarTrackLabels = new Dictionary<Entity, string>();

		private readonly Dictionary<Entity, string> _radarTrackClasses = new Dictionary<Entity, string>();

		private readonly List<Entity> _civilianRadarEntities = new List<Entity>(64);

		private readonly Dictionary<Entity, string> _civilianRadarLabels = new Dictionary<Entity, string>();

		private readonly Dictionary<Entity, string> _civilianRadarClasses = new Dictionary<Entity, string>();

		private readonly StringBuilder _mainJsonBuilder = new StringBuilder(7168);

		private readonly StringBuilder _radarStaticBuilder = new StringBuilder(2048);

		private readonly StringBuilder _radarTracksBuilder = new StringBuilder(4096);

		private readonly StringBuilder _radarTargetsBuilder = new StringBuilder(2048);

		private readonly StringBuilder _radarCiviliansBuilder = new StringBuilder(2048);

		private readonly StringBuilder _radarFrameBuilder = new StringBuilder(8192);

		private readonly StringBuilder _liveTelemetryBuilder = new StringBuilder(6144);

		private string _lastLauncherSignature = string.Empty;

		private string _lastRadarSummarySignature = string.Empty;

		private string _lastQuickAttackPayload = string.Empty;

		private int _lastAlertsRevision = int.MinValue;

		private int _lastDefenseRevision = int.MinValue;

		private int _lastAttackRevision = int.MinValue;

		private long _lastQuickAttackObservedMinuteKey = long.MinValue;

		private long _lastStrategicWorldMinuteKey = long.MinValue;

		private int _lastWorldMapAttackRevision = int.MinValue;

		private int _lastLauncherRevision = int.MinValue;

		private int _lastPersistenceRevision = int.MinValue;

		private bool _warRoomOpen;

		private bool _radarCivilianFilterEnabled;

		private int _radarOperationalCount;

		private int _radarEquipmentCount;

		private int _radarAssetCount;

		private readonly List<float3> _radarPositions = new List<float3>();

		private readonly List<float> _radarRanges = new List<float>();

		private string _radarAssetsJson = "[]";

		private string _radarTracksJson = "[]";

		private string _radarTargetsJson = "[]";

		private string _radarCivilianTracksJson = "[]";

		private string _strategicDamageSitesJson = "[]";

		private string _unarmedDefenseSitesJson = "[]";

		private string _defenseUnitStatsJson = "[]";

		private string _selectedDefenseJson = "{}";

		private float _nextStrategicDamageUiRefresh;

		private float3 _radarSiteCenter = float3.zero;

		private float3 _mapCenter = float3.zero;

		private float _radarDisplayRange = 7250f;

		private float _nominalRadarRange;

		private float _effectiveRadarRange;

		private string _lastAction = "v0.0.28.2 MENU PERFORMANCE HOTFIX ready: WSII remains dormant until a city is loaded.";

		private int _lastSpawnId;

		private int _lastRadarId;

		private int _lastGepardId;

		private int _lastPatriotId;

		private int _lastPantsirId;

		private int _lastThaadId;

		private long _lastPersistedMilitaryFunds = long.MinValue;

		private long _lastPersistedCivilianCasualties = long.MinValue;

		private long _lastPersistedMilitaryCasualties = long.MinValue;

		private int _debugDirectionSequence;

		private int _debugTargetSequence;

		private const int DebugClearThreatsMask = 1;

		private const int DebugClearBurnedVehiclesMask = 2;

		private const int DebugClearRadarsMask = 4;

		private const int DebugClearGepardsMask = 8;

		private const int DebugClearPatriotsMask = 16;

		private const int DebugClearPantsirsMask = 32;

		private const int DebugClearThaadsMask = 64;

		private int _pendingDebugClearMask;

		private Entity _lastNativeFocusedEntity = Entity.Null;

		private float _lastNativeFocusAt = -100f;

		private Entity _lastToolSelectedEntity = Entity.Null;

		private Entity _lastNativeUiSelectedEntity = Entity.Null;

		private Entity _lastResolvedSelectedDefense = Entity.Null;

		private Entity _lastSelectedDefenseAudioEntity = Entity.Null;

		private float _nextNativeSelectionPoll;

		private bool _nativeSelectionReaderProbed;

		private object _nativeSelectionSystem;

		private FieldInfo _nativeSelectionEntityField;

		private PropertyInfo _nativeSelectionEntityProperty;

		private bool _initialSetupPending;

		private string _localFlagPath = "";

		private string _localFlagUri = "";

		private const int AcquisitionAllMask = 268435455;

		private GetterValueBinding<string> _worldNewsBinding;

		private string _worldNewsJson = "{\"ready\":false,\"reports\":[]}";

		private int _worldNewsResponseId;

		private int _worldNewsRevision = int.MinValue;

		private int _worldNewsGeoRevision = int.MinValue;

		private int _worldNewsRequestedId;

		private int _worldNewsOpenedId;

		private long _worldNewsNextAvailabilityMinute = long.MaxValue;

		private Entity _worldNewsCity = Entity.Null;

		private string _worldNewsError = "";

		private readonly WorldNewsPauseController _worldNewsPause = new WorldNewsPauseController();

		private SimulationSystem _worldNewsSimulation;

		private long ResearchMinute => StrategicWorldSimulationSystem.CurrentMinuteKey;

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			_threatQuery = GetEntityQuery(ComponentType.ReadOnly<WarThreat>(), ComponentType.ReadOnly<ThreatPosition>(), ComponentType.ReadOnly<ThreatMotion>(), ComponentType.ReadOnly<RadarContact>());
			_radarQuery = GetEntityQuery(ComponentType.ReadOnly<WarRadarInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_gepardQuery = GetEntityQuery(ComponentType.ReadOnly<WarGepardInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_patriotQuery = GetEntityQuery(ComponentType.ReadOnly<WarPatriotInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_pantsirQuery = GetEntityQuery(ComponentType.ReadOnly<WarPantsirInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_thaadQuery = GetEntityQuery(ComponentType.ReadOnly<WarThaadInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_cramQuery = GetEntityQuery(ComponentType.ReadOnly<WarCramInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_msamQuery = GetEntityQuery(ComponentType.ReadOnly<WarMsamInstallation>(), ComponentType.ReadOnly<DefensePosition>());
			_patriotMissileQuery = GetEntityQuery(ComponentType.ReadOnly<WarPatriotMissile>());
			_advancedSamMissileQuery = GetEntityQuery(ComponentType.ReadOnly<WarAdvancedSamMissile>());
			_directorQuery = GetEntityQuery(ComponentType.ReadWrite<WarState>(), ComponentType.ReadWrite<WarDirectorControl>(), ComponentType.ReadWrite<WarLogisticsState>(), ComponentType.ReadWrite<WarEconomyState>());
			_logisticsQuery = GetEntityQuery(ComponentType.ReadWrite<WarDefenseLogistics>(), ComponentType.ReadOnly<WarDefenseIdentity>());
			_nativeAircraftQuery = GetEntityQuery(ComponentType.ReadOnly<Aircraft>(), ComponentType.ReadOnly<Game.Objects.Transform>(), ComponentType.ReadOnly<PrefabRef>(), ComponentType.Exclude<Deleted>(), ComponentType.Exclude<Destroyed>(), ComponentType.Exclude<Unspawned>());
			_burnedVehicleDebugQuery = GetEntityQuery(new EntityQueryDesc
			{
				All = new ComponentType[1] { ComponentType.ReadOnly<Car>() },
				None = new ComponentType[2]
				{
					ComponentType.ReadOnly<Deleted>(),
					ComponentType.ReadOnly<Temp>()
				}
			});
			_statsQuery = GetEntityQuery(ComponentType.ReadOnly<WarStatistics>());
			_strategicDamageUiQuery = GetEntityQuery(ComponentType.ReadOnly<WarStrategicDamage>());
			_citySystem = World.GetOrCreateSystemManaged<CitySystem>();
			_toolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
			_selectedInfoUiSystem = World.GetOrCreateSystemManaged<SelectedInfoUISystem>();
			_endFrameBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
			_settingsBinding = new GetterValueBinding<string>("WarSkylinesII", "SettingsState", () => _settingsJson);
			AddBinding(_settingsBinding);
			_warRoomEscapeBinding = new GetterValueBinding<int>("WarSkylinesII", "WarRoomEscape", () => _warRoomEscapeGuard.EscapeCount);
			AddBinding(_warRoomEscapeBinding);
			_warRoomToggleBinding = new GetterValueBinding<int>("WarSkylinesII", "WarRoomToggle", () => _warRoomHotkey.ToggleCount);
			AddBinding(_warRoomToggleBinding);
			_warRoomHotkeyBinding = new GetterValueBinding<string>("WarSkylinesII", "WarRoomHotkey", () => _warRoomHotkey.Label);
			AddBinding(_warRoomHotkeyBinding);
			_binding = new GetterValueBinding<string>("WarSkylinesII", "DebugState", () => _json);
			_radarStaticBinding = new GetterValueBinding<string>("WarSkylinesII", "RadarStaticState", () => _radarStaticJson);
			_radarFrameBinding = new GetterValueBinding<string>("WarSkylinesII", "RadarFrame", () => _radarFrameJson);
			_radarSummaryBinding = new GetterValueBinding<string>("WarSkylinesII", "RadarSummaryState", () => _radarSummaryJson);
			_quickAlertsBinding = new GetterValueBinding<string>("WarSkylinesII", "QuickAlertsState", () => _quickAlertsJson);
			_quickDefenseBinding = new GetterValueBinding<string>("WarSkylinesII", "QuickDefenseState", () => _quickDefenseJson);
			_quickAttackBinding = new GetterValueBinding<string>("WarSkylinesII", "QuickAttackState", () => _quickAttackJson);
			_launcherBinding = new GetterValueBinding<string>("WarSkylinesII", "LauncherState", () => _launcherJson);
			_strategicWorldPulseBinding = new GetterValueBinding<string>("WarSkylinesII", "StrategicWorldPulse", () => _strategicWorldPulseJson);
			_geopoliticsBinding = new GetterValueBinding<string>("WarSkylinesII", "GeopoliticsState", () => _geopoliticsJson);
			_uiLifecycleBinding = new GetterValueBinding<string>("WarSkylinesII", "UiLifecycleState", () => _uiLifecycleJson);
			_liveTelemetryBinding = new GetterValueBinding<string>("WarSkylinesII", "LiveTelemetryState", () => _liveTelemetryJson);
			AddBinding(_binding);
			AddBinding(_radarStaticBinding);
			AddBinding(_radarFrameBinding);
			AddBinding(_radarSummaryBinding);
			AddBinding(_quickAlertsBinding);
			AddBinding(_quickDefenseBinding);
			AddBinding(_quickAttackBinding);
			AddBinding(_launcherBinding);
			AddBinding(_strategicWorldPulseBinding);
			AddBinding(_geopoliticsBinding);
			InitializeWorldNews();
			AddBinding(_uiLifecycleBinding);
			AddBinding(_liveTelemetryBinding);
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnShahedCamera", (int _) =>
			{
				SpawnShahedAtCamera(ShahedVariant.Shahed136);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnShahedEdge", (int _) =>
			{
				SpawnShahedAtMapEdge(ShahedVariant.Shahed136);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnShahed136Camera", (int _) =>
			{
				SpawnShahedAtCamera(ShahedVariant.Shahed136);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnShahed136Edge", (int _) =>
			{
				SpawnShahedAtMapEdge(ShahedVariant.Shahed136);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnShahed238Camera", (int _) =>
			{
				SpawnShahedAtCamera(ShahedVariant.Shahed238);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnShahed238Edge", (int _) =>
			{
				SpawnShahedAtMapEdge(ShahedVariant.Shahed238);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnA10Camera", (int _) =>
			{
				SpawnA10AtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnA10Edge", (int _) =>
			{
				SpawnA10AtMapEdge();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnGlideBombEdge", (int _) =>
			{
				SpawnMissileThreat(hypersonic: false, mapEdge: true, cruise: false, glide: true);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnCruiseEdge", (int _) =>
			{
				SpawnMissileThreat(hypersonic: false, mapEdge: true, cruise: true);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnBallisticCamera", (int _) =>
			{
				SpawnMissileThreat(hypersonic: false, mapEdge: false);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnBallisticEdge", (int _) =>
			{
				SpawnMissileThreat(hypersonic: false, mapEdge: true);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnHypersonicCamera", (int _) =>
			{
				SpawnMissileThreat(hypersonic: true, mapEdge: false);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnHypersonicEdge", (int _) =>
			{
				SpawnMissileThreat(hypersonic: true, mapEdge: true);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnMissileDebris", (int _) =>
			{
				SpawnDebugMissileDebris();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnDroneDebris", (int _) =>
			{
				SpawnDebugDroneDebris();
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "DebugWipeAcquisitions", (string value) =>
			{
				WipeAcquisitionsDebug(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugClearThreats", (int _) =>
			{
				QueueDebugClear(1, "threats");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugClearBurnedVehicles", (int _) =>
			{
				QueueDebugClear(2, "burned / accident vehicles");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnRadarCamera", (int _) =>
			{
				SpawnRadarAtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugClearRadars", (int _) =>
			{
				QueueDebugClear(4, "radars");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnGepardCamera", (int _) =>
			{
				SpawnGepardAtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugClearGepards", (int _) =>
			{
				QueueDebugClear(8, "Gepards");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnPatriotCamera", (int _) =>
			{
				SpawnPatriotAtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugClearPatriots", (int _) =>
			{
				QueueDebugClear(16, "Patriots");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnPantsirCamera", (int _) =>
			{
				SpawnPantsirAtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugClearPantsirs", (int _) =>
			{
				QueueDebugClear(32, "Pantsirs");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnThaadCamera", (int _) =>
			{
				SpawnThaadAtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugClearThaads", (int _) =>
			{
				QueueDebugClear(64, "THAADs");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnCramCamera", (int _) =>
			{
				SpawnCramAtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSpawnMsamCamera", (int _) =>
			{
				SpawnMsamAtCamera();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseTrml4d", (int _) =>
			{
				PlaceAcquiredDefense("trml4d");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseRadar", (int _) =>
			{
				PlaceAcquiredDefense("radar");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseGepard", (int _) =>
			{
				PlaceAcquiredDefense("gepard");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefensePatriot", (int _) =>
			{
				PlaceAcquiredDefense("patriot");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefensePantsir", (int _) =>
			{
				PlaceAcquiredDefense("pantsir");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseThaad", (int _) =>
			{
				PlaceAcquiredDefense("thaad");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseCram", (int _) =>
			{
				PlaceAcquiredDefense("cram");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseMsam", (int _) =>
			{
				PlaceAcquiredDefense("msam");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseZu23", (int _) =>
			{
				PlaceAcquiredDefense("zu23");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseShika", (int _) =>
			{
				PlaceAcquiredDefense("shika");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefensePgz09", (int _) =>
			{
				PlaceAcquiredDefense("pgz09");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseSkyranger30", (int _) =>
			{
				PlaceAcquiredDefense("skyranger30");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseType93", (int _) =>
			{
				PlaceAcquiredDefense("type93");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseIronDome", (int _) =>
			{
				PlaceAcquiredDefense("iron_dome");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseAvenger", (int _) =>
			{
				PlaceAcquiredDefense("avenger");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseNasams3", (int _) =>
			{
				PlaceAcquiredDefense("nasams3");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseIrisTSlm", (int _) =>
			{
				PlaceAcquiredDefense("iris_t_slm");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseBarak8", (int _) =>
			{
				PlaceAcquiredDefense("barak8");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseSampTNg", (int _) =>
			{
				PlaceAcquiredDefense("samp_t_ng");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseSkySonic", (int _) =>
			{
				PlaceAcquiredDefense("skysonic");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseK30Biho", (int _) =>
			{
				PlaceAcquiredDefense("k30_biho");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseTunguska", (int _) =>
			{
				PlaceAcquiredDefense("tunguska");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseSkyKnight", (int _) =>
			{
				PlaceAcquiredDefense("skyknight");
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "AcquireCommand", AcquireCommand));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "AcquireDefense", (string value) =>
			{
				AcquireDefense(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseStationaryTOW", (int _) =>
			{
				PlaceAcquiredDefense("stationary_tow");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PlaceDefenseM1167TOW", (int _) =>
			{
				PlaceAcquiredDefense("m1167_tow");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugWaveDroneRaid", (int _) =>
			{
				LaunchAttackPackage("drone_raid");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugWaveAirStrike", (int _) =>
			{
				LaunchAttackPackage("air_strike");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugWaveMissileStrike", (int _) =>
			{
				LaunchAttackPackage("missile_strike");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugWaveCombinedStrike", (int _) =>
			{
				LaunchAttackPackage("combined_strike");
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugToggleWarDirector", (int _) =>
			{
				ToggleWarDirector();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugSetWarAnchor", (int _) =>
			{
				SetWarDirectorAnchor();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugEscalateWar", (int _) =>
			{
				EscalateWarDirector();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugToggleAutoResupply", (int _) =>
			{
				ToggleAutoResupply();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugResupplyAll", (int _) =>
			{
				RequestResupplyAll();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "ResupplyAll", (int _) =>
			{
				RequestResupplyAll();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugGrantLogistics", (int _) =>
			{
				GrantMilitaryFundsDebug();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "DebugGrantMilitaryFunds", (int _) =>
			{
				GrantMilitaryFundsDebug();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetEconomyMode", (int value) =>
			{
				SetEconomyMode(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "TransferMilitaryFunds", (int value) =>
			{
				TransferMilitaryFunds(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetMilitaryTaxAllocation", (int value) =>
			{
				SetMilitaryTaxAllocation(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "ReportVanillaTaxRevenue", (string value) =>
			{
				ReportVanillaTaxRevenue(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "ReportVanillaCityTreasury", (string value) =>
			{
				ReportVanillaCityTreasury(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "ReportFrontendError", (string value) =>
			{
				ReportFrontendError(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "ReportVanillaMonthKey", (int value) =>
			{
				ReportVanillaMonthKey(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "FocusRadarSelection", (string value) =>
			{
				FocusRadarSelection(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "FocusStrategicAsset", (string value) =>
			{
				FocusRadarSelection(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetWarRoomOpen", (int value) =>
			{
				SetWarRoomOpen(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "RequestUiBootstrap", (int _) =>
			{
				RequestUiBootstrap();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "RequestUiResync", (int value) =>
			{
				RequestUiResync(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "ForceUiRecovery", (int _) =>
			{
				ForceUiRecovery();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetDebugPanelOpen", (int value) =>
			{
				SetDebugPanelOpen(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetRadarCivilianFilter", (int value) =>
			{
				SetRadarCivilianFilter(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetUiWindowPosition", (string value) =>
			{
				SetUiWindowPosition(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "ResetUiWindowPosition", (int _) =>
			{
				ResetUiWindowPosition();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetUiActivePage", (int value) =>
			{
				SetUiActivePage(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetRadarFilterMask", (int value) =>
			{
				SetRadarFilterMask(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetRadarCenterMode", (int value) =>
			{
				SetRadarCenterMode(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetFollowRadarSelection", (int value) =>
			{
				SetFollowRadarSelection(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetShowNoRadarWarning", (int value) =>
			{
				SetShowNoRadarWarning(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetRadarRefreshMode", (int value) =>
			{
				SetRadarRefreshMode(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetAutoResupplyEnabled", (int value) =>
			{
				SetAutoResupplyEnabled(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetWarDirectorEnabled", (int value) =>
			{
				SetWarDirectorEnabled(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetCombatEffectsQuality", (int value) =>
			{
				SetCombatEffectsQuality(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetSmokeQuality", (int value) =>
			{
				SetSmokeQuality(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetCountermeasureQuality", (int value) =>
			{
				SetCountermeasureQuality(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetAttackDirectionMask", (int value) =>
			{
				SetAttackDirectionMask(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetThreatScalePercent", (int value) =>
			{
				SetThreatScalePercent(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetResearchTimePercent", (int value) =>
			{
				SetResearchTimePercent(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetDifficulty", (int value) =>
			{
				SetDifficulty(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetEscalationMultiplierPercent", (int value) =>
			{
				SetEscalationMultiplierPercent(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetLowAmmoWarningPercent", (int value) =>
			{
				SetLowAmmoWarningPercent(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetDefenseTargets", SetDefenseTargets));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "RenameDefenseUnit", (string value) =>
			{
				RenameDefenseUnit(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "ResupplyDefenseUnit", (string value) =>
			{
				ResupplyDefenseUnit(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetSirenSelection", (int value) =>
			{
				SetSirenSelection(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetSirenVolumePercent", (int value) =>
			{
				SetSirenVolumePercent(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetCityDamageEnabled", (int value) =>
			{
				SetCityDamageEnabled(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetResupplyCostPercent", (int value) =>
			{
				SetResupplyCostPercent(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetUiScalePercent", (int value) =>
			{
				SetUiScalePercent(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetTabletUiFramesEnabled", (int value) =>
			{
				SetTabletUiFramesEnabled(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "PlayUiSound", (string value) =>
			{
				PlayUiSound(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetUiLanguage", (int value) =>
			{
				SetUiLanguage(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetStrategicWorldEnabled", (int value) =>
			{
				SetStrategicWorldEnabled(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetStrategicWorldLayerMask", (int value) =>
			{
				SetStrategicWorldLayerMask(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetStrategicWorldPanelMask", (int value) =>
			{
				SetStrategicWorldPanelMask(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetGeopoliticsMode", (int value) =>
			{
				SetGeopoliticsMode(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "GeopoliticsInteraction", (string value) =>
			{
				HandleGeopoliticsInteraction(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetStrategicWorldViewMode", (int value) =>
			{
				SetStrategicWorldViewMode(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "CompleteStrategicWorldSetup", (string value) =>
			{
				CompleteStrategicWorldSetup(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "ResetStrategicWorldSetup", (int _) =>
			{
				ResetStrategicWorldSetup();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SendCustomChirpTest", (int _) =>
			{
				SendCustomChirpTest();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SendNationalGuardTest", (int _) =>
			{
				SendNationalGuardTest();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "BrowseLocalFlag", (int _) =>
			{
				LocalFlagPicker.Open(_uiSessionId);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetLocalFlagPath", SetLocalFlagPath));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "ApplyExperiencePreset", ApplyExperiencePreset));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetStartingFunds", SetStartingFunds));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetAudioLevel", SetAudioLevel));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "PreviewSiren", (int _) =>
			{
				WarSirenService.PreviewSelected();
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "StopSirenPreview", (int _) =>
			{
				WarSirenService.StopPreview();
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "CompleteInitialSetup", (string value) =>
			{
				CompleteInitialSetup(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetInitialSetupGeometry", (string value) =>
			{
				SetInitialSetupGeometry(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetLauncherPosition", (string value) =>
			{
				SetLauncherPosition(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "SetQuickPanelMask", (int value) =>
			{
				SetQuickPanelMask(value);
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetQuickPanelGeometry", (string value) =>
			{
				SetQuickPanelGeometry(value);
			}));
			AddBinding(new TriggerBinding<int>("WarSkylinesII", "ResetSavePreferences", (int _) =>
			{
				ResetSavePreferences();
			}));
			PublishInactiveUiState();
			WarLog.Info("DEBUG UI READY: War Skylines II v0.0.31.0 / v0.1.1.40 loaded in dormant frontend mode; session-scoped UI resync is enabled. Log=" + WarLog.LogPath);
		}

		private void PublishInactiveUiState()
		{
			_json = "{\"version\":\"0.0.31.0\",\"savePreferencesReady\":false,\"uiRecoveryEpoch\":" + _uiRecoveryEpoch + ",\"uiSessionId\":" + _uiSessionId + ",\"uiStateRevision\":" + _uiStateRevision + ",\"uiResyncAck\":" + _uiResyncAck + "}";
			_radarStaticJson = "{\"seq\":0,\"activeRadars\":0,\"assets\":[]}";
			_radarFrameJson = "{\"tracks\":[],\"targets\":[],\"civilians\":[]}";
			_radarSummaryJson = "{\"activeRadars\":0,\"hostile\":0,\"unknown\":0,\"civilian\":0,\"targets\":0,\"assets\":0}";
			_quickAlertsJson = "{}";
			_quickDefenseJson = "{}";
			_quickAttackJson = "{}";
			_launcherJson = "{}";
			_strategicWorldPulseJson = "{\"minuteKey\":0,\"clock\":\"\"}";
			_geoInteractionSequence = 0;
			_geoInteractionTarget = "";
			_geoInteractionResult = "";
			_geoInteractionSuccess = false;
			_geopoliticsJson = "{\"ready\":false,\"countries\":[],\"conflicts\":[],\"storyPhases\":[],\"news\":[]}";
			_lastGeopoliticsRuntimeRevision = int.MinValue;
			_uiLifecycleJson = "{\"active\":false,\"epoch\":" + _uiRecoveryEpoch + ",\"sessionId\":" + _uiSessionId + "}";
			_lastStrategicWorldMinuteKey = long.MinValue;
			_lastWorldMapAttackRevision = int.MinValue;
			_uiReadyPublished = false;
			if (_binding != null)
			{
				_binding.Update();
			}
			if (_radarStaticBinding != null)
			{
				_radarStaticBinding.Update();
			}
			if (_radarFrameBinding != null)
			{
				_radarFrameBinding.Update();
			}
			if (_radarSummaryBinding != null)
			{
				_radarSummaryBinding.Update();
			}
			if (_quickAlertsBinding != null)
			{
				_quickAlertsBinding.Update();
			}
			if (_quickDefenseBinding != null)
			{
				_quickDefenseBinding.Update();
			}
			if (_quickAttackBinding != null)
			{
				_quickAttackBinding.Update();
			}
			if (_launcherBinding != null)
			{
				_launcherBinding.Update();
			}
			if (_strategicWorldPulseBinding != null)
			{
				_strategicWorldPulseBinding.Update();
			}
			if (_geopoliticsBinding != null)
			{
				_geopoliticsBinding.Update();
			}
			if (_uiLifecycleBinding != null)
			{
				_uiLifecycleBinding.Update();
			}
		}

		[Preserve]
		protected override void OnUpdate()
		{
			// Fix60: Esc closes the War Room instead of opening the pause menu.
			if (_warRoomEscapeGuard.Update(_warRoomOpen && _gameplayUiActive))
			{
				_warRoomEscapeBinding.Update();
			}
			// Fix61: War Room hotkey.
			if (_warRoomHotkey.Update(_gameplayUiActive))
			{
				_warRoomToggleBinding.Update();
				_warRoomHotkeyBinding.Update();
			}
			using (WarPerformanceProbe.Measure("UIBackend"))
			{
				float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
				Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
				if (!(entity != Entity.Null) || !EntityManager.Exists(entity))
				{
					if (_gameplayUiActive)
					{
						if (_gameplayCityMissingSince < 0f)
						{
							_gameplayCityMissingSince = realtimeSinceStartup;
							WarLog.Warn("UI CITY BINDING GAP v0.1.1.28: CitySystem temporarily has no valid city; holding the last published WSII UI state for up to " + 5f.ToString("0") + "s.");
						}
						float num = realtimeSinceStartup - _gameplayCityMissingSince;
						if (num < 5f)
						{
							base.OnUpdate();
							return;
						}
						if (realtimeSinceStartup >= _nextGameplayCityGapWarning)
						{
							_nextGameplayCityGapWarning = realtimeSinceStartup + 10f;
							WarLog.Warn("UI CITY BINDING LOST v0.1.1.28: no valid city for " + num.ToString("0.0") + "s; now publishing inactive gameplay UI state.");
						}
						_gameplayUiActive = false;
						_preferencesApplied = false;
						_preferenceCity = Entity.Null;
						_uiSessionCity = Entity.Null;
						_warRoomOpen = false;
						_debugPanelOpen = false;
						PublishInactiveUiState();
					}
					else
					{
						_gameplayCityMissingSince = -1f;
					}
					base.OnUpdate();
					return;
				}
				_gameplayCityMissingSince = -1f;
				if (_uiSessionCity != entity)
				{
					BeginUiSession(entity);
				}
				ReadAudioPreferences(entity).Apply();
				WarSirenService.UpdateVolume();
				LocalFlagPicker.Result result;
				while (LocalFlagPicker.TryTake(out result))
				{
					if (result.Session == _uiSessionId)
					{
						SetLocalFlagPath(result.Path);
					}
				}
				UpdateAcquisitionResearch(entity);
				if (!_gameplayUiActive)
				{
					_gameplayUiActive = true;
					_uiReadyPublished = false;
					_nextRefresh = 0f;
					_nextRadarFrameRefresh = 0f;
					_nextCivilianRegistryRefresh = 0f;
					_nextLiveTelemetryRefresh = 0f;
					_lastLiveAttackRevision = int.MinValue;
					_lastLiveDefenseRevision = int.MinValue;
					_lastLivePersistenceRevision = int.MinValue;
					_lastLiveMinuteKey = long.MinValue;
					_liveTelemetryDirty = true;
					PublishUiLifecycle(active: true, bumpRecoveryEpoch: false);
					EnsureSavePreferencesApplied();
					RefreshJson();
				}
				float realtimeSinceStartup2 = UnityEngine.Time.realtimeSinceStartup;
				EnsureSavePreferencesApplied();
				if (_pendingUiRecovery)
				{
					_pendingUiRecovery = false;
					ForceUiRecovery();
				}
				if (!_uiReadyPublished && TryGetSavePreferences(out var _, out var _))
				{
					RefreshJson();
					RefreshLauncherBinding();
					_uiReadyPublished = true;
					WarLog.Info("UI BOOTSTRAP READY v0.1.1.38: DebugState published after save preferences became available; launcher can mount without periodic idle polling.");
				}
				RevealStrategicEnemyIfNeeded(entity);
				ProcessPendingDebugClears();
				TickWorldNews(entity);
				int persistence = UiTelemetryRevision.Persistence;
				if (persistence != _lastPersistenceRevision)
				{
					_lastPersistenceRevision = persistence;
					PersistMilitaryFundsIfChanged();
					PersistCasualtyLedgerIfChanged();
					DefenseStatisticsLedger.Persist(EntityManager, entity);
				}
				if (realtimeSinceStartup2 >= _nextNativeSelectionPoll)
				{
					_nextNativeSelectionPoll = realtimeSinceStartup2 + 0.1f;
					Entity entity2 = ((_toolSystem != null) ? _toolSystem.selected : Entity.Null);
					Entity entity3 = ReadNativeSelectedInfoEntity(out var selectedPosition, out var haveSelectedPosition);
					Entity entity4 = Entity.Null;
					string text = "none";
					if (entity3 != Entity.Null)
					{
						entity4 = ResolveSelectedDefenseEntity(entity3, selectedPosition, haveSelectedPosition);
						text = "SelectedInfoUI";
					}
					if (entity4 == Entity.Null && entity2 != Entity.Null)
					{
						bool haveFallbackPosition = haveSelectedPosition && (entity3 == Entity.Null || entity3 == entity2);
						entity4 = ResolveSelectedDefenseEntity(entity2, selectedPosition, haveFallbackPosition);
						text = "ToolSystem";
					}
					bool flag = entity2 != _lastToolSelectedEntity || entity3 != _lastNativeUiSelectedEntity;
					if (flag || entity4 != _lastResolvedSelectedDefense)
					{
						_lastToolSelectedEntity = entity2;
						_lastNativeUiSelectedEntity = entity3;
						_lastResolvedSelectedDefense = entity4;
						_nextStrategicDamageUiRefresh = 0f;
						if (flag)
						{
							string text2 = (haveSelectedPosition ? ("(" + selectedPosition.x.ToString("0.0", CultureInfo.InvariantCulture) + "," + selectedPosition.y.ToString("0.0", CultureInfo.InvariantCulture) + "," + selectedPosition.z.ToString("0.0", CultureInfo.InvariantCulture) + ")") : "none");
							WarLog.Info("AA STATIC SELECTION RAW v0.1.1.6: tool=" + FormatEntityForLog(entity2) + " ui=" + FormatEntityForLog(entity3) + " uiPos=" + text2 + ".");
						}
						if (entity4 != Entity.Null)
						{
							if (entity4 != _lastSelectedDefenseAudioEntity)
							{
								_lastSelectedDefenseAudioEntity = entity4;
								WarAudioService.Play2D(WarAudioCue.AASelection, 0.528f);
								WarLog.Info("AA STATIC SELECTION RESOLVED v0.1.1.6: source=" + text + " entity=" + entity4.Index + ":" + entity4.Version + ".");
							}
						}
						else
						{
							_lastSelectedDefenseAudioEntity = Entity.Null;
						}
						UiTelemetryRevision.MarkDefense();
						_liveTelemetryDirty = true;
						_nextLiveTelemetryRefresh = 0f;
						RefreshJson();
					}
				}
				bool flag2 = !_warRoomOpen && !_debugPanelOpen;
				if ((_warRoomOpen && (_activeUiPage == 0 || _activeUiPage == 6)) || (flag2 && (_quickPanelMask & 1) != 0))
				{
					float num2;
					if (_radarRefreshMode <= 0)
					{
						num2 = 0.5f;
					}
					else
					{
						num2 = ((_radarRefreshMode == 1) ? 0.25f : 0.125f);
					}
					if (_warRoomOpen && _activeUiPage == 6 && num2 < 0.25f)
					{
						num2 = 0.25f;
					}
					if (realtimeSinceStartup2 >= _nextRadarFrameRefresh)
					{
						_nextRadarFrameRefresh = realtimeSinceStartup2 + num2;
						RefreshRadarPipeline(realtimeSinceStartup2);
					}
				}
				if (_initialSetupPending)
				{
					PublishStrategicWorldPulse(StrategicWorldSimulationSystem.CurrentMinuteKey);
				}
				if (_warRoomOpen && _activeUiPage == 6)
				{
					long currentMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
					if (currentMinuteKey != _lastStrategicWorldMinuteKey)
					{
						_lastStrategicWorldMinuteKey = currentMinuteKey;
						PublishStrategicWorldPulse(currentMinuteKey);
					}
					int attack = UiTelemetryRevision.Attack;
					if (attack != _lastWorldMapAttackRevision)
					{
						_lastWorldMapAttackRevision = attack;
						RefreshJson();
					}
					Entity entity5 = ((_citySystem != null) ? _citySystem.City : Entity.Null);
					if (((entity5 != Entity.Null && EntityManager.Exists(entity5) && EntityManager.HasComponent<WarSavePreferences>(entity5)) ? EntityManager.GetComponentData<WarSavePreferences>(entity5).GeopoliticsRevision : 0) != _lastGeopoliticsRuntimeRevision || StrategicWorldSimulationSystem.CurrentMinuteKey >= _nextGeopoliticsAvailabilityMinute)
					{
						RefreshGeopoliticsBinding();
					}
				}
				if (flag2)
				{
					int alerts = UiTelemetryRevision.Alerts;
					if ((_quickPanelMask & 2) != 0 && alerts != _lastAlertsRevision)
					{
						_lastAlertsRevision = alerts;
						RefreshQuickAlertsBinding();
					}
					int defense = UiTelemetryRevision.Defense;
					if ((_quickPanelMask & 4) != 0 && defense != _lastDefenseRevision)
					{
						_lastDefenseRevision = defense;
						RefreshQuickDefenseBinding();
					}
					int attack2 = UiTelemetryRevision.Attack;
					if ((_quickPanelMask & 8) != 0)
					{
						long currentMinuteKey2 = StrategicWorldSimulationSystem.CurrentMinuteKey;
						if (attack2 != _lastAttackRevision || currentMinuteKey2 != _lastQuickAttackObservedMinuteKey)
						{
							_lastAttackRevision = attack2;
							_lastQuickAttackObservedMinuteKey = currentMinuteKey2;
							RefreshQuickAttackBinding();
						}
					}
				}
				int launcher = UiTelemetryRevision.Launcher;
				if (launcher != _lastLauncherRevision)
				{
					_lastLauncherRevision = launcher;
					RefreshLauncherBinding();
					if (_warRoomOpen && _activeUiPage == 7)
					{
						RefreshJson();
					}
				}
				int attack3 = UiTelemetryRevision.Attack;
				int defense2 = UiTelemetryRevision.Defense;
				int persistence2 = UiTelemetryRevision.Persistence;
				long currentMinuteKey3 = StrategicWorldSimulationSystem.CurrentMinuteKey;
				bool num3 = attack3 != _lastLiveAttackRevision || defense2 != _lastLiveDefenseRevision || persistence2 != _lastLivePersistenceRevision;
				bool flag3 = currentMinuteKey3 != _lastLiveMinuteKey;
				if (num3 | flag3)
				{
					_lastLiveAttackRevision = attack3;
					_lastLiveDefenseRevision = defense2;
					_lastLivePersistenceRevision = persistence2;
					_lastLiveMinuteKey = currentMinuteKey3;
					_liveTelemetryDirty = true;
				}
				bool num4 = _warRoomOpen && realtimeSinceStartup2 >= _nextLiveTelemetryRefresh;
				bool flag4 = !_warRoomOpen && _liveTelemetryDirty && realtimeSinceStartup2 >= _nextLiveTelemetryRefresh;
				bool flag5 = !_warRoomOpen && _lastResolvedSelectedDefense != Entity.Null && realtimeSinceStartup2 >= _nextLiveTelemetryRefresh;
				if (num4 | flag4 | flag5)
				{
					bool refreshHeavy = (_liveTelemetryDirty || _activeUiPage == 1) | flag5;
					_nextLiveTelemetryRefresh = realtimeSinceStartup2 + ((_activeUiPage == 1) ? 0.35f : (_warRoomOpen ? 0.5f : (flag5 ? 0.5f : 0.25f)));
					RefreshLiveTelemetryBinding(refreshHeavy);
					_liveTelemetryDirty = false;
				}
				bool flag6 = _debugPanelOpen || (_warRoomOpen && _activeUiPage != 6 && _activeUiPage != 7);
				if (_settingsStateDirty || (flag6 && realtimeSinceStartup2 >= _nextRefresh))
				{
					_settingsStateDirty = false;
					_nextRefresh = realtimeSinceStartup2 + (_debugPanelOpen ? 0.75f : 1f);
					RefreshJson();
				}
				base.OnUpdate();
			}
		}

		private Vector3 ResolveAllowedDebugDirection(Vector3 fallback)
		{
			int num = WarRuntimeSettings.AttackDirectionMask & 0xF;
			Vector3 result = new Vector3(fallback.x, 0f, fallback.z);
			if (result.sqrMagnitude < 0.001f)
			{
				result = Vector3.forward;
			}
			result.Normalize();
			if (num == 0)
			{
				return result;
			}
			int num2 = Mathf.Abs(_debugDirectionSequence++);
			int num3 = (((num & 1) != 0) ? 1 : 0) + (((num & 2) != 0) ? 1 : 0) + (((num & 4) != 0) ? 1 : 0) + (((num & 8) != 0) ? 1 : 0);
			int num4 = num2 % num3;
			int num5 = 0;
			return (((num & 1) != 0 && num4-- == 0) ? 1 : (((num & 2) != 0 && num4-- == 0) ? 2 : (((num & 4) == 0 || num4-- != 0) ? 8 : 4))) switch
			{
				1 => new Vector3(0f, 0f, -1f), 
				2 => new Vector3(1f, 0f, 0f), 
				4 => new Vector3(0f, 0f, 1f), 
				_ => new Vector3(-1f, 0f, 0f), 
			};
		}

		private void SpawnShahedAtCamera(ShahedVariant variant)
		{
			if (!CameraController.TryGet(out var cameraController) || cameraController == null)
			{
				_lastAction = "Spawn refused: game camera is not ready.";
				WarLog.Warn("DEBUG SPAWN REFUSED: game camera is not ready.");
				RefreshJson();
				return;
			}
			Camera main = Camera.main;
			Vector3 vector = ((main != null) ? main.transform.forward : cameraController.transform.forward);
			Vector3 fallback = new Vector3(vector.x, 0f, vector.z);
			if (fallback.sqrMagnitude < 0.001f)
			{
				fallback = Vector3.forward;
			}
			fallback.Normalize();
			fallback = ResolveAllowedDebugDirection(fallback);
			Vector3 pivot = cameraController.pivot;
			Vector3 vector2 = pivot - fallback * 1600f + Vector3.up * 260f;
			float num = pivot.y + 220f;
			if (vector2.y < num)
			{
				vector2.y = num;
			}
			Vector3 value = vector2 + fallback * 4500f;
			value.y = vector2.y;
			Entity entity = ShahedSpawnService.Spawn(EntityManager, ToFloat3(vector2), ToFloat3(value), variant, pivot.y);
			string profileId = ((variant == ShahedVariant.Shahed238) ? "shahed238" : "shahed136");
			ThreatSpawnRouter.TryAssignStrategicTarget(EntityManager, entity, profileId, ToFloat3(pivot), 0, ++_debugTargetSequence, forceSelection: true);
			RememberThreatSpawn(entity, "Spawned " + ShahedSpawnService.GetDisplayName(variant) + " near the active camera.");
		}

		private void SpawnShahedAtMapEdge(ShahedVariant variant)
		{
			Vector3 vector = Vector3.zero;
			Vector3 fallback = Vector3.forward;
			if (CameraController.TryGet(out var cameraController) && cameraController != null)
			{
				vector = cameraController.pivot;
				Camera main = Camera.main;
				Vector3 vector2 = ((main != null) ? main.transform.forward : cameraController.transform.forward);
				fallback = new Vector3(vector2.x, 0f, vector2.z);
				if (fallback.sqrMagnitude < 0.001f)
				{
					fallback = Vector3.forward;
				}
				fallback.Normalize();
			}
			fallback = ResolveAllowedDebugDirection(fallback);
			float y = vector.y + 220f;
			Vector3 value = vector - fallback * 4200f;
			Vector3 value2 = vector + fallback * 4200f;
			value.y = y;
			value2.y = y;
			Entity entity = ShahedSpawnService.Spawn(EntityManager, ToFloat3(value), ToFloat3(value2), variant, vector.y);
			string profileId = ((variant == ShahedVariant.Shahed238) ? "shahed238" : "shahed136");
			ThreatSpawnRouter.TryAssignStrategicTarget(EntityManager, entity, profileId, ToFloat3(vector), 0, ++_debugTargetSequence, forceSelection: true);
			RememberThreatSpawn(entity, "Spawned " + ShahedSpawnService.GetDisplayName(variant) + " on a long map-crossing debug route.");
		}

		private void SpawnA10AtCamera()
		{
			if (!CameraController.TryGet(out var cameraController) || cameraController == null)
			{
				_lastAction = "A-10 spawn refused: game camera is not ready.";
				WarLog.Warn("A10 DEBUG SPAWN REFUSED: game camera is not ready.");
				RefreshJson();
				return;
			}
			Camera main = Camera.main;
			Vector3 vector = ((main != null) ? main.transform.forward : cameraController.transform.forward);
			Vector3 fallback = new Vector3(vector.x, 0f, vector.z);
			if (fallback.sqrMagnitude < 0.001f)
			{
				fallback = Vector3.forward;
			}
			fallback.Normalize();
			fallback = ResolveAllowedDebugDirection(fallback);
			Vector3 pivot = cameraController.pivot;
			Vector3 value = pivot - fallback * 1450f + Vector3.up * 420f;
			Vector3 value2 = pivot + fallback * 5200f + Vector3.up * 420f;
			Vector3 value3 = pivot;
			Entity entity = A10SpawnService.Spawn(EntityManager, ToFloat3(value), ToFloat3(value3), ToFloat3(value2), pivot.y);
			bool flag = ThreatSpawnRouter.TryAssignClosestA10Target(EntityManager, entity, ToFloat3(value), Entity.Null);
			RememberThreatSpawn(entity, flag ? "Spawned A-10 pursuing its closest high-value/AA target." : "Spawned A-10 on a camera-crossing fallback flight path.");
		}

		private void SpawnA10AtMapEdge()
		{
			Vector3 vector = Vector3.zero;
			Vector3 fallback = Vector3.forward;
			if (CameraController.TryGet(out var cameraController) && cameraController != null)
			{
				vector = cameraController.pivot;
				Camera main = Camera.main;
				Vector3 vector2 = ((main != null) ? main.transform.forward : cameraController.transform.forward);
				fallback = new Vector3(vector2.x, 0f, vector2.z);
				if (fallback.sqrMagnitude < 0.001f)
				{
					fallback = Vector3.forward;
				}
				fallback.Normalize();
			}
			fallback = ResolveAllowedDebugDirection(fallback);
			Vector3 value = vector - fallback * 6000f + Vector3.up * 520f;
			Vector3 value2 = vector + fallback * 6000f + Vector3.up * 520f;
			Vector3 value3 = vector;
			Entity entity = A10SpawnService.Spawn(EntityManager, ToFloat3(value), ToFloat3(value3), ToFloat3(value2), vector.y);
			bool flag = ThreatSpawnRouter.TryAssignClosestA10Target(EntityManager, entity, ToFloat3(value), Entity.Null);
			RememberThreatSpawn(entity, flag ? "Spawned map-edge A-10 pursuing its closest high-value/AA target." : "Spawned A-10 on a long map-crossing fallback flight path.");
		}

		private void SpawnMissileThreat(bool hypersonic, bool mapEdge, bool cruise = false, bool glide = false)
		{
			if (!CameraController.TryGet(out var cameraController) || cameraController == null)
			{
				_lastAction = "Missile threat spawn refused: game camera is not ready.";
				WarLog.Warn("MISSILE THREAT DEBUG SPAWN REFUSED: game camera is not ready.");
				RefreshJson();
				return;
			}
			Vector3 pivot = cameraController.pivot;
			Camera main = Camera.main;
			Vector3 vector = ((main != null) ? main.transform.forward : cameraController.transform.forward);
			Vector3 fallback = new Vector3(vector.x, 0f, vector.z);
			if (fallback.sqrMagnitude < 0.001f)
			{
				fallback = Vector3.forward;
			}
			fallback.Normalize();
			fallback = ResolveAllowedDebugDirection(fallback);
			float num = (mapEdge ? 7200f : 3400f);
			float num2;
			if (glide)
			{
				num2 = 2200f;
			}
			else if (cruise)
			{
				num2 = 150f;
			}
			else
			{
				num2 = (hypersonic ? 900f : 1250f);
			}
			Vector3 value = pivot - fallback * num + Vector3.up * num2;
			Vector3 value2 = pivot + fallback * (mapEdge ? 350f : 180f);
			Entity entity;
			if (glide)
			{
				entity = MissileThreatSpawnService.SpawnGlideBomb(EntityManager, ToFloat3(value), ToFloat3(value2));
			}
			else if (cruise)
			{
				entity = MissileThreatSpawnService.SpawnCruise(EntityManager, ToFloat3(value), ToFloat3(value2));
			}
			else
			{
				entity = (hypersonic ? MissileThreatSpawnService.SpawnHypersonic(EntityManager, ToFloat3(value), ToFloat3(value2)) : MissileThreatSpawnService.SpawnBallistic(EntityManager, ToFloat3(value), ToFloat3(value2)));
			}
			EntityManager entityManager = EntityManager;
			Entity spawned = entity;
			string profileId;
			if (glide)
			{
				profileId = "glide_bomb";
			}
			else if (cruise)
			{
				profileId = "cruise_missile";
			}
			else
			{
				profileId = (hypersonic ? "hypersonic_missile" : "ballistic_missile");
			}
			ThreatSpawnRouter.TryAssignStrategicTarget(entityManager, spawned, profileId, ToFloat3(pivot), 0, ++_debugTargetSequence, forceSelection: true);
			WarDebugUISystem warDebugUISystem = this;
			Entity entity2 = entity;
			string text;
			if (glide)
			{
				text = "FAB-500 UMPK Glide Bomb";
			}
			else if (cruise)
			{
				text = "Cruise Missile";
			}
			else
			{
				text = (hypersonic ? "Hypersonic Missile" : "Ballistic Missile");
			}
			warDebugUISystem.RememberThreatSpawn(entity2, "Spawned " + text + (mapEdge ? " from map edge." : " on a camera-route."));
		}

		private bool TryGetDebugDebrisLaunch(out Vector3 start, out Vector3 direction, out float ground)
		{
			start = Vector3.zero;
			direction = Vector3.forward;
			ground = 0f;
			if (!CameraController.TryGet(out var cameraController) || cameraController == null)
			{
				_lastAction = "Debris spawn refused: game camera is not ready.";
				WarLog.Warn("DEBUG DEBRIS SPAWN REFUSED v0.1.1.11: game camera is not ready.");
				RefreshJson();
				return false;
			}
			Camera main = Camera.main;
			Vector3 vector = ((main != null) ? main.transform.position : cameraController.transform.position);
			direction = ((main != null) ? main.transform.forward : cameraController.transform.forward);
			if (direction.sqrMagnitude < 0.001f)
			{
				direction = Vector3.forward;
			}
			direction.Normalize();
			if (direction.y > -0.12f)
			{
				direction.y = -0.12f;
				direction.Normalize();
			}
			start = vector + direction * 12f;
			ground = cameraController.pivot.y;
			TerrainHeightResolver.TrySample(ToFloat3(start), out ground);
			return true;
		}

		private void SpawnDebugMissileDebris()
		{
			if (!TryGetDebugDebrisLaunch(out var start, out var direction, out var ground))
			{
				return;
			}
			Vector3 value = start + direction * 900f;
			float height = ground;
			TerrainHeightResolver.TrySample(ToFloat3(value), out height);
			value.y = height + 0.35f;
			Entity entity = MissileThreatSpawnService.SpawnBallistic(EntityManager, ToFloat3(start), ToFloat3(value));
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				_lastAction = "Missile debris debug spawn failed.";
				WarLog.Warn("DEBUG MISSILE DEBRIS SPAWN FAILED v0.1.1.11.");
				RefreshJson();
				return;
			}
			MissileThreatLifecycle.ArmInterceptedDebris(EntityManager, entity, 0, ToFloat3(start), "DEBUG");
			if (EntityManager.HasComponent<ThreatMotion>(entity))
			{
				ThreatMotion componentData = EntityManager.GetComponentData<ThreatMotion>(entity);
				Vector3 value2 = direction * 230f + Vector3.down * 20f;
				componentData.Velocity = ToFloat3(value2);
				componentData.Speed = math.length(componentData.Velocity);
				EntityManager.SetComponentData(entity, componentData);
			}
			RememberThreatSpawn(entity, "Shot physical missile debris forward from the camera.");
			WarLog.Info("DEBUG ACTION v0.1.1.11: ballistic debris launched directly forward from camera; normal physical impact/damage pipeline armed.");
		}

		private void SpawnDebugDroneDebris()
		{
			if (!TryGetDebugDebrisLaunch(out var start, out var direction, out var ground))
			{
				return;
			}
			Vector3 value = start + direction * 1400f;
			Entity entity = ShahedSpawnService.Spawn(EntityManager, ToFloat3(start), ToFloat3(value), ShahedVariant.Shahed136, ground);
			if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<WarThreat>(entity) || !EntityManager.HasComponent<ThreatMotion>(entity))
			{
				_lastAction = "Drone debris debug spawn failed.";
				WarLog.Warn("DEBUG DRONE DEBRIS SPAWN FAILED v0.1.1.11.");
				RefreshJson();
				return;
			}
			WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
			ThreatMotion componentData2 = EntityManager.GetComponentData<ThreatMotion>(entity);
			componentData.State = ThreatFlightState.Terminal;
			componentData.Durability = 0f;
			float3 x = (componentData2.Velocity = ToFloat3(direction * 125f + Vector3.down * 10f));
			componentData2.Speed = math.length(x);
			EntityManager.SetComponentData(entity, componentData);
			EntityManager.SetComponentData(entity, componentData2);
			quaternion rotation = quaternion.LookRotationSafe(math.normalizesafe(x, new float3(0f, -1f, 0f)), new float3(0f, 1f, 0f));
			ShahedCrashState componentData3 = new ShahedCrashState
			{
				Rotation = rotation,
				AngularVelocityDegrees = new float3(118f, -54f, 265f),
				GroundHeight = ground,
				SecondsSinceHit = 0f,
				SecondsSinceImpact = 0f,
				KillerRuntimeId = 0,
				Impacted = 0
			};
			if (EntityManager.HasComponent<ShahedCrashState>(entity))
			{
				EntityManager.SetComponentData(entity, componentData3);
			}
			else
			{
				EntityManager.AddComponentData(entity, componentData3);
			}
			RememberThreatSpawn(entity, "Shot burning drone debris forward from the camera.");
			WarLog.Info("DEBUG ACTION v0.1.1.11: Shahed debris launched directly forward from camera; normal physical impact/damage pipeline armed.");
		}

		private void WipeAcquisitionsDebug(string confirmation)
		{
			Entity city;
			WarSavePreferences preferences;
			if (!string.Equals((confirmation ?? string.Empty).Trim(), "CONFIRM", StringComparison.Ordinal))
			{
				_lastAction = "Acquisition wipe refused: confirmation required.";
				WarLog.Warn("DEBUG ACQUISITION WIPE REFUSED v0.1.1.9: confirmation token missing.");
				RefreshJson();
			}
			else if (TryGetSavePreferences(out city, out preferences))
			{
				int num = preferences.AcquisitionMask & 0x7FFFFFFF;
				preferences.AcquisitionMask = 0;
				if (preferences.GroundResearchBit != 0)
				{
					preferences.GroundResearchBit = 0;
					preferences.DefenseResearchDue = 0L;
				}
				preferences.GroundResearchMask = 0;
				SavePreferences(preferences);
				UiTelemetryRevision.MarkDefense();
				UiTelemetryRevision.MarkLauncher();
				_lastAction = "Acquisition progress wiped. Existing deployed defenses were not removed.";
				WarLog.Warn("DEBUG ACQUISITION WIPE CONFIRMED v0.1.1.9: city=" + city.Index + ":" + city.Version + " previousMask=" + num + " newMask=0. Existing deployed defenses retained.");
				RefreshJson();
			}
		}

		private void LaunchAttackPackage(string packageId)
		{
			if (!CameraController.TryGet(out var cameraController) || cameraController == null)
			{
				_lastAction = "Attack package refused: game camera is not ready.";
				WarLog.Warn("ATTACK PACKAGE DEBUG REFUSED: game camera is not ready.");
				RefreshJson();
				return;
			}
			Camera main = Camera.main;
			Vector3 vector = ((main != null) ? main.transform.forward : cameraController.transform.forward);
			Vector3 fallback = new Vector3(vector.x, 0f, vector.z);
			if (fallback.sqrMagnitude < 0.001f)
			{
				fallback = Vector3.forward;
			}
			fallback.Normalize();
			fallback = ResolveAllowedDebugDirection(fallback);
			Entity entity = EntityManager.CreateEntity();
			EntityManager.AddComponent<WarAttackPackageRequest>(entity);
			EntityManager.SetComponentData(entity, new WarAttackPackageRequest
			{
				PackageId = new FixedString64Bytes(packageId),
				Anchor = ToFloat3(cameraController.pivot),
				Direction = ToFloat3(fallback)
			});
			string text = ((AttackPackageRegistry.TryGet(packageId, out var profile) && profile != null) ? profile.DisplayName : packageId);
			_lastAction = "Queued attack package: " + text + ".";
			WarLog.Info("DEBUG ACTION: queued attack package '" + packageId + "' around camera pivot.");
			RefreshJson();
		}

		private void ToggleWarDirector()
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				_lastAction = "War Director state is not ready.";
				RefreshJson();
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
			WarDirectorControl componentData2 = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
			componentData2.Enabled = ((componentData2.Enabled == 0) ? ((byte)1) : ((byte)0));
			if (componentData2.Enabled != 0)
			{
				if (TryGetDirectorAnchor(out var anchor, out var direction))
				{
					componentData2.Anchor = anchor;
					componentData2.Direction = direction;
				}
				componentData2.NextAttackSeconds = 0f;
				componentData2.NextAttackHourKey = 0L;
			}
			EntityManager.SetComponentData(singletonEntity, componentData2);
			CaptureGameplayPreferences();
			_lastAction = "Automatic War Director " + ((componentData2.Enabled != 0) ? "enabled" : "disabled") + ".";
			WarLog.Info("DEBUG ACTION: " + _lastAction + " intensity=" + componentData.Intensity.ToString("0.00") + ".");
			RefreshJson();
		}

		private void SetWarDirectorAnchor()
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				_lastAction = "War Director state is not ready.";
				RefreshJson();
				return;
			}
			if (!TryGetDirectorAnchor(out var anchor, out var direction))
			{
				_lastAction = "War anchor update refused: game camera is not ready.";
				RefreshJson();
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarDirectorControl componentData = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
			componentData.Anchor = anchor;
			componentData.Direction = direction;
			EntityManager.SetComponentData(singletonEntity, componentData);
			CaptureGameplayPreferences();
			_lastAction = "War Director anchor updated to camera pivot.";
			WarLog.Info("DEBUG ACTION: " + _lastAction);
			RefreshJson();
		}

		private void EscalateWarDirector()
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				_lastAction = "War Director state is not ready.";
				RefreshJson();
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
			componentData.Intensity = math.saturate(componentData.Intensity + 0.22f);
			EntityManager.SetComponentData(singletonEntity, componentData);
			_lastAction = "War intensity increased to " + componentData.Intensity.ToString("0.00") + ".";
			WarLog.Info("DEBUG ACTION: " + _lastAction);
			RefreshJson();
		}

		private void ToggleAutoResupply()
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				_lastAction = "Logistics state is not ready.";
				RefreshJson();
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
			WarLogisticsState componentData2 = EntityManager.GetComponentData<WarLogisticsState>(singletonEntity);
			componentData2.AutoResupplyEnabled = ((componentData2.AutoResupplyEnabled == 0) ? ((byte)1) : ((byte)0));
			EntityManager.SetComponentData(singletonEntity, componentData2);
			CaptureGameplayPreferences();
			_lastAction = "Auto-resupply " + ((componentData2.AutoResupplyEnabled != 0) ? "enabled" : "disabled") + ".";
			WarLog.Info("DEBUG ACTION: " + _lastAction + " funds=" + componentData.MilitaryFunds + ".");
			RefreshJson();
		}

		private void RequestResupplyAll()
		{
			GroundInvasionSystem.GroundATAmmoNativeDriver.RequestAll(this);
			int num = 0;
			if (!_logisticsQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _logisticsQuery.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					if (DefenseLogisticsService.RequestResupply(EntityManager, nativeArray[i]))
					{
						num++;
					}
				}
			}
			_lastAction = ((num == 0) ? "No logistics-enabled defenses to resupply." : ("Manual resupply requested for " + num + " defense installation" + ((num == 1) ? "." : "s.")));
			WarLog.Info("DEBUG ACTION: " + _lastAction);
			RefreshJson();
		}

		private void GrantMilitaryFundsDebug()
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				_lastAction = "Economy state is not ready.";
				RefreshJson();
				return;
			}
			_directorQuery.GetSingletonEntity();
			long num = WarEconomyService.CreditMilitaryFunds(EntityManager, 100000L, "debug");
			_lastAction = "Debug grant: +100,000 Military Funds.";
			WarLog.Info("DEBUG MILITARY FUNDS: +100000 militaryFundsAfter=" + num + ".");
			RefreshJson();
		}

		private void SetEconomyMode(int value)
		{
			WarEconomyMode warEconomyMode = ((value > 0) ? ((value == 1) ? WarEconomyMode.Independent : WarEconomyMode.Unlimited) : WarEconomyMode.Integrated);
			if (!WarEconomyService.SetMode(EntityManager, warEconomyMode))
			{
				_lastAction = "Economy mode change refused: state not ready.";
				RefreshJson();
				return;
			}
			CaptureGameplayPreferences();
			_lastAction = "War economy mode set to " + warEconomyMode.ToString() + ((warEconomyMode == WarEconomyMode.Integrated) ? " (recommended)." : ".");
			WarLog.Info("WAR ECONOMY MODE: " + warEconomyMode.ToString() + ".");
			RefreshJson();
		}

		private void TransferMilitaryFunds(int signedAmount)
		{
			if (signedAmount == 0)
			{
				return;
			}
			if (!WarEconomyService.TryGet(EntityManager, out var state, out var economy))
			{
				_lastAction = "Funds transfer unavailable: military economy is not ready.";
				RefreshJson();
				return;
			}
			if (economy.Mode == WarEconomyMode.Unlimited)
			{
				_lastAction = "Funds transfer is unnecessary in Unlimited economy mode.";
				RefreshJson();
				return;
			}
			long num = ((signedAmount < 0) ? (-signedAmount) : signedAmount);
			if (num <= 0)
			{
				return;
			}
			if (!CityTreasuryBridge.EnsureReady(World))
			{
				_lastAction = "Funds transfer unavailable: city treasury bridge is not ready.";
				RefreshJson();
				return;
			}
			if (!CityTreasuryBridge.TryRead(World, out var amount))
			{
				_lastAction = "Funds transfer unavailable: city treasury could not be read.";
				RefreshJson();
				return;
			}
			if (signedAmount > 0)
			{
				if (amount < num)
				{
					_lastAction = "Deposit refused: city treasury has insufficient funds.";
					RefreshJson();
					return;
				}
				if (!CityTreasuryBridge.TryAdd(World, -num))
				{
					_lastAction = "Deposit failed: city treasury write was refused.";
					RefreshJson();
					return;
				}
				long num2 = WarEconomyService.CreditMilitaryFunds(EntityManager, num, "manual-city-deposit");
				if (WarEconomyService.TryGet(EntityManager, out state, out economy))
				{
					economy.LastObservedCityTreasury = amount - num;
					economy.CityTreasuryBridgeReady = 1;
					WarEconomyService.TrySet(EntityManager, state, economy);
				}
				_lastAction = "Deposited " + num + " from city treasury into Military Funds.";
				WarLog.Info("MILITARY MANUAL TRANSFER v0.0.27.1: direction=deposit amount=" + num + " cityTreasuryAfter=" + (amount - num) + " militaryFundsAfter=" + num2 + ".");
			}
			else
			{
				if (!WarEconomyService.TrySpendMilitaryFunds(EntityManager, num, "manual-city-withdrawal", out var fundsAfter))
				{
					_lastAction = "Withdrawal refused: insufficient Military Funds.";
					RefreshJson();
					return;
				}
				if (!CityTreasuryBridge.TryAdd(World, num))
				{
					WarEconomyService.CreditMilitaryFunds(EntityManager, num, "manual-withdrawal-rollback");
					_lastAction = "Withdrawal failed: city treasury write was refused; Military Funds were restored.";
					RefreshJson();
					return;
				}
				if (WarEconomyService.TryGet(EntityManager, out state, out economy))
				{
					economy.LastObservedCityTreasury = amount + num;
					economy.CityTreasuryBridgeReady = 1;
					WarEconomyService.TrySet(EntityManager, state, economy);
				}
				_lastAction = "Withdrew " + num + " from Military Funds into city treasury.";
				WarLog.Info("MILITARY MANUAL TRANSFER v0.0.27.1: direction=withdraw amount=" + num + " cityTreasuryAfter=" + (amount + num) + " militaryFundsAfter=" + fundsAfter + ".");
			}
			PersistMilitaryFundsIfChanged();
			RefreshJson();
		}

		private void SetMilitaryTaxAllocation(int value)
		{
			int num = math.clamp(value, 0, 100);
			if (!WarEconomyService.TryGet(EntityManager, out var _, out var economy) || math.clamp((int)math.round(economy.MilitaryTaxAllocationPercent), 0, 100) != num)
			{
				if (!WarEconomyService.SetTaxAllocationPercent(EntityManager, num))
				{
					_lastAction = "Military tax allocation change refused: state not ready.";
					RefreshJson();
					return;
				}
				CaptureGameplayPreferences();
				_lastAction = "Military Tax Allocation set to " + num + "% of vanilla Taxes.";
				WarLog.Info("MILITARY TAX ALLOCATION: " + num + "% of vanilla Taxes earmarked for Military Funds in Integrated mode.");
				RefreshJson();
			}
		}

		private bool TryGetSavePreferences(out Entity city, out WarSavePreferences preferences)
		{
			city = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			preferences = WarSavePreferences.CreateDefault();
			if (city == Entity.Null || !EntityManager.Exists(city))
			{
				return false;
			}
			if (!EntityManager.HasComponent<WarSavePreferences>(city))
			{
				preferences = CreatePreferencesFromCurrentState();
				EntityManager.AddComponentData(city, preferences);
				WarLog.Info("SAVE PREFERENCES READY v0.0.27.1: created serializable per-city preference component on city=" + city.Index + ":" + city.Version + ".");
			}
			else
			{
				preferences = EntityManager.GetComponentData<WarSavePreferences>(city);
			}
			return true;
		}

		private WarSavePreferences CreatePreferencesFromCurrentState()
		{
			WarSavePreferences result = WarSavePreferences.CreateDefault();
			result.CivilianCasualties = WarCasualtyLedger.CivilianCasualties;
			result.MilitaryCasualties = WarCasualtyLedger.MilitaryCasualties;
			if (!_directorQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarDirectorControl componentData = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
				WarLogisticsState componentData2 = EntityManager.GetComponentData<WarLogisticsState>(singletonEntity);
				WarEconomyState componentData3 = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
				result.AutoResupplyEnabled = componentData2.AutoResupplyEnabled;
				result.WarDirectorEnabled = 1;
				result.WarDirectorAnchorX = componentData.Anchor.x;
				result.WarDirectorAnchorY = componentData.Anchor.y;
				result.WarDirectorAnchorZ = componentData.Anchor.z;
				result.WarDirectorDirectionX = componentData.Direction.x;
				result.WarDirectorDirectionY = componentData.Direction.y;
				result.WarDirectorDirectionZ = componentData.Direction.z;
				result.EconomyMode = (int)componentData3.Mode;
				result.MilitaryTaxAllocationPercent = componentData3.MilitaryTaxAllocationPercent;
				result.MilitaryFunds = EntityManager.GetComponentData<WarState>(singletonEntity).MilitaryFunds;
			}
			return result;
		}

		private void EnsureSavePreferencesApplied()
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if ((_preferencesApplied && entity != Entity.Null && entity == _preferenceCity) || !TryGetSavePreferences(out var city, out var preferences))
			{
				return;
			}
			if (city != _preferenceCity)
			{
				_preferenceCity = city;
				_preferencesApplied = false;
				_uiReadyPublished = false;
				RadarUiTrackRegistry.Clear();
				BootstrapThreatActivityForCity();
				_radarRegistryBootstrapped = false;
				_radarStaticSeq = 0;
				_lastDefenseTopologyRevision = int.MinValue;
				_radarTrackLabels.Clear();
				_radarTrackClasses.Clear();
				_civilianRadarEntities.Clear();
				_civilianRadarLabels.Clear();
				_civilianRadarClasses.Clear();
				_nextCivilianRegistryRefresh = 0f;
				_nextRadarFrameRefresh = 0f;
				_lastAlertsRevision = int.MinValue;
				_lastDefenseRevision = int.MinValue;
				_lastAttackRevision = int.MinValue;
				_lastQuickAttackObservedMinuteKey = long.MinValue;
				_lastLauncherRevision = int.MinValue;
				_lastPersistenceRevision = int.MinValue;
				_lastLauncherSignature = string.Empty;
				_lastRadarSummarySignature = string.Empty;
				_lastQuickAttackPayload = string.Empty;
				_radarStaticJson = "{\"seq\":0,\"activeRadars\":0,\"assets\":[]}";
				_radarFrameJson = "{\"tracks\":[],\"targets\":[],\"civilians\":[]}";
				_radarSummaryJson = "{\"activeRadars\":0,\"hostile\":0,\"unknown\":0,\"civilian\":0,\"targets\":0,\"assets\":0}";
			}
			_radarRefreshMode = math.clamp(preferences.RadarRefreshMode, 0, 2);
			_activeUiPage = ((preferences.ActivePage < 6) ? math.clamp(preferences.ActivePage, 0, 5) : 0);
			_quickPanelMask = preferences.QuickPanelMask & 0x3F;
			_radarCivilianFilterEnabled = (preferences.RadarFilterMask & 4) != 0;
			WarRuntimeSettings.CombatEffectsQuality = math.clamp(preferences.CombatEffectsQuality, 0, 3);
			WarRuntimeSettings.SmokeQuality = math.clamp(preferences.SmokeQuality, 0, 3);
			WarRuntimeSettings.CountermeasureQuality = math.clamp(preferences.CountermeasureQuality, 0, 3);
			WarRuntimeSettings.AttackDirectionMask = ((preferences.AttackDirectionMask == 0) ? 15 : (preferences.AttackDirectionMask & 0xF));
			WarRuntimeSettings.ThreatScale = math.clamp(preferences.ThreatScale, 0.25f, 3f);
			WarRuntimeSettings.Difficulty = math.clamp(preferences.Difficulty, 0, 2);
			WarRuntimeSettings.EscalationMultiplier = math.clamp((float)preferences.EscalationMultiplierPercent / 100f, 0.5f, 2f);
			WarRuntimeSettings.LowAmmoWarningRatio = math.clamp((float)preferences.LowAmmoWarningPercent / 100f, 0.05f, 0.75f);
			WarRuntimeSettings.SirenSelection = math.max(0, preferences.SirenSelection);
			WarRuntimeSettings.SirenVolume = math.clamp((float)preferences.SirenVolumePercent / 100f, 0f, 1f);
			WarRuntimeSettings.CityDamageEnabled = preferences.CityDamageEnabled != 0;
			WarRuntimeSettings.ApplyCommandResearch(preferences.CommandResearchMask);
			DiplomaticAgreements.RefreshBenefits(EntityManager, city, StrategicWorldSimulationSystem.CurrentMinuteKey);
			WarRuntimeSettings.ResupplyCostMultiplier = math.clamp((float)preferences.ResupplyCostPercent / 100f, 0.25f, 2f);
			WarRuntimeSettings.UiScalePercent = preferences.UiScalePercent;
			if (!_preferencesApplied && !_directorQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarDirectorControl componentData = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
				WarLogisticsState componentData2 = EntityManager.GetComponentData<WarLogisticsState>(singletonEntity);
				WarEconomyState componentData3 = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
				WarState componentData4 = EntityManager.GetComponentData<WarState>(singletonEntity);
				componentData.Enabled = ((preferences.WarDirectorEnabled != 0) ? ((byte)1) : ((byte)0));
				componentData.Anchor = new float3(preferences.WarDirectorAnchorX, preferences.WarDirectorAnchorY, preferences.WarDirectorAnchorZ);
				componentData.Direction = new float3(preferences.WarDirectorDirectionX, preferences.WarDirectorDirectionY, preferences.WarDirectorDirectionZ);
				if (math.lengthsq(componentData.Direction) < 0.001f)
				{
					componentData.Direction = new float3(0f, 0f, 1f);
				}
				componentData2.AutoResupplyEnabled = ((preferences.AutoResupplyEnabled != 0) ? ((byte)1) : ((byte)0));
				componentData3.Mode = ((preferences.EconomyMode > 0) ? ((preferences.EconomyMode == 1) ? WarEconomyMode.Independent : WarEconomyMode.Unlimited) : WarEconomyMode.Integrated);
				componentData3.MilitaryTaxAllocationPercent = math.clamp(preferences.MilitaryTaxAllocationPercent, 0f, 100f);
				if (preferences.MilitaryFunds >= 0)
				{
					componentData4.MilitaryFunds = preferences.MilitaryFunds;
					_lastPersistedMilitaryFunds = componentData4.MilitaryFunds;
				}
				else
				{
					preferences.MilitaryFunds = componentData4.MilitaryFunds;
					SavePreferences(preferences);
					_lastPersistedMilitaryFunds = componentData4.MilitaryFunds;
				}
				WarCasualtyLedger.Restore(preferences.CivilianCasualties, preferences.MilitaryCasualties);
				_lastPersistedCivilianCasualties = WarCasualtyLedger.CivilianCasualties;
				_lastPersistedMilitaryCasualties = WarCasualtyLedger.MilitaryCasualties;
				EntityManager.SetComponentData(singletonEntity, componentData4);
				EntityManager.SetComponentData(singletonEntity, componentData);
				EntityManager.SetComponentData(singletonEntity, componentData2);
				EntityManager.SetComponentData(singletonEntity, componentData3);
				WarEconomySystem.RequestRefresh();
				_preferencesApplied = true;
				WarLog.Info("SAVE PREFERENCES RESTORED v0.0.27.1: city=" + city.Index + ":" + city.Version + " page=" + preferences.ActivePage + " radarFilters=" + preferences.RadarFilterMask + " refresh=" + preferences.RadarRefreshMode + ".");
			}
		}

		private void PublishSettings(WarSavePreferences p)
		{
			_initialSetupPending = p.InitialSetupCompleted == 0;
			StringBuilder stringBuilder = new StringBuilder(1600);
			stringBuilder.Append("{\"ready\":true,\"uiSessionId\":").Append(_uiSessionId);
			stringBuilder.Append(",\"savePreferencesReady\":true,\"uiResyncAck\":").Append(_uiResyncAck);
			stringBuilder.Append(",\"initialSetupCompleted\":").Append((p.InitialSetupCompleted != 0) ? "true" : "false");
			WarAudioPreferences warAudioPreferences = ReadAudioPreferences(_citySystem.City);
			stringBuilder.Append(",\"audioMaster\":").Append(warAudioPreferences.Master).Append(",\"audioCombat\":")
				.Append(warAudioPreferences.Combat)
				.Append(",\"audioInterface\":")
				.Append(warAudioPreferences.Interface)
				.Append(",\"audioEngines\":")
				.Append(warAudioPreferences.Engines);
			stringBuilder.Append(",\"startingFunds\":").Append(p.MilitaryFunds);
			string value = (CityStateDiplomacy.DisplayName = PlayerCityName());
			stringBuilder.Append(',');
			AppendString(stringBuilder, "playerCityName", value);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "customFlagUri", ReadLocalFlag(_citySystem.City));
			stringBuilder.Append(',');
			AppendString(stringBuilder, "customFlagPath", _localFlagPath);
			stringBuilder.Append(",\"uiActivePage\":").Append(_activeUiPage);
			stringBuilder.Append(",\"quickPanelMask\":").Append(p.QuickPanelMask);
			stringBuilder.Append(",\"strategicSetupCompleted\":").Append((p.StrategicSetupCompleted != 0) ? "true" : "false");
			stringBuilder.Append(',');
			AppendString(stringBuilder, "saveScopeKey", _uiSessionCity.Index + ":" + _uiSessionCity.Version);
			stringBuilder.Append(",\"researchTimePercent\":").Append(p.ResearchTimePercent);
			stringBuilder.Append(",\"geopoliticsMode\":").Append(p.GeopoliticsMode);
			stringBuilder.Append(",\"radarFilterMask\":").Append(p.RadarFilterMask);
			stringBuilder.Append(",\"radarCenterMode\":").Append(p.RadarCenterMode);
			stringBuilder.Append(",\"radarRefreshMode\":").Append(p.RadarRefreshMode);
			stringBuilder.Append(",\"combatEffectsQuality\":").Append(p.CombatEffectsQuality);
			stringBuilder.Append(",\"smokeQuality\":").Append(p.SmokeQuality);
			stringBuilder.Append(",\"countermeasureQuality\":").Append(p.CountermeasureQuality);
			stringBuilder.Append(",\"attackDirectionMask\":").Append(p.AttackDirectionMask);
			stringBuilder.Append(",\"difficulty\":").Append(p.Difficulty);
			stringBuilder.Append(",\"escalationMultiplierPercent\":").Append(p.EscalationMultiplierPercent);
			stringBuilder.Append(",\"lowAmmoWarningPercent\":").Append(p.LowAmmoWarningPercent);
			stringBuilder.Append(",\"sirenSelection\":").Append(p.SirenSelection);
			stringBuilder.Append(",\"sirenVolumePercent\":").Append(p.SirenVolumePercent);
			stringBuilder.Append(",\"resupplyCostPercent\":").Append(p.ResupplyCostPercent);
			stringBuilder.Append(",\"uiScalePercent\":").Append(p.UiScalePercent);
			stringBuilder.Append(",\"uiLanguage\":").Append(p.UiLanguage);
			stringBuilder.Append(",\"autoDirector\":").Append((p.WarDirectorEnabled != 0) ? "true" : "false");
			stringBuilder.Append(",\"cityDamageEnabled\":").Append((p.CityDamageEnabled != 0) ? "true" : "false");
			stringBuilder.Append(",\"strategicWorldEnabled\":").Append((p.StrategicWorldEnabled != 0) ? "true" : "false");
			stringBuilder.Append(",\"followRadarSelection\":").Append((p.FollowRadarSelection != 0) ? "true" : "false");
			stringBuilder.Append(",\"showNoRadarWarning\":").Append((p.ShowNoRadarWarning != 0) ? "true" : "false");
			stringBuilder.Append(",\"tabletUiFramesEnabled\":").Append((p.TabletUiFramesEnabled != 0) ? "true" : "false");
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "threatScale", p.ThreatScale);
			stringBuilder.Append(',');
			StringBuilder sb = stringBuilder;
			string value2;
			if (p.EconomyMode != 0)
			{
				value2 = ((p.EconomyMode == 1) ? "Independent" : "Unlimited");
			}
			else
			{
				value2 = "Integrated";
			}
			AppendString(sb, "economyMode", value2);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "sirenOptions", WarSirenService.GetOptionsJson());
			stringBuilder.Append('}');
			string text = stringBuilder.ToString();
			if (!(text == _settingsJson))
			{
				_settingsJson = text;
				if (_settingsBinding != null)
				{
					_settingsBinding.Update();
				}
			}
		}

		private void SavePreferences(WarSavePreferences preferences)
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (!(entity == Entity.Null) && EntityManager.Exists(entity))
			{
				preferences.SchemaVersion = 25;
				if (EntityManager.HasComponent<WarSavePreferences>(entity))
				{
					EntityManager.SetComponentData(entity, preferences);
				}
				else
				{
					EntityManager.AddComponentData(entity, preferences);
				}
				_preferenceCity = entity;
				_settingsStateDirty = true;
				PublishSettings(preferences);
			}
		}

		private void CaptureGameplayPreferences()
		{
			if (TryGetSavePreferences(out var _, out var preferences) && !_directorQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarDirectorControl componentData = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
				WarLogisticsState componentData2 = EntityManager.GetComponentData<WarLogisticsState>(singletonEntity);
				WarEconomyState componentData3 = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
				WarState componentData4 = EntityManager.GetComponentData<WarState>(singletonEntity);
				preferences.AutoResupplyEnabled = componentData2.AutoResupplyEnabled;
				preferences.WarDirectorEnabled = componentData.Enabled;
				preferences.WarDirectorAnchorX = componentData.Anchor.x;
				preferences.WarDirectorAnchorY = componentData.Anchor.y;
				preferences.WarDirectorAnchorZ = componentData.Anchor.z;
				preferences.WarDirectorDirectionX = componentData.Direction.x;
				preferences.WarDirectorDirectionY = componentData.Direction.y;
				preferences.WarDirectorDirectionZ = componentData.Direction.z;
				preferences.EconomyMode = (int)componentData3.Mode;
				preferences.MilitaryTaxAllocationPercent = componentData3.MilitaryTaxAllocationPercent;
				preferences.MilitaryFunds = componentData4.MilitaryFunds;
				_lastPersistedMilitaryFunds = componentData4.MilitaryFunds;
				SavePreferences(preferences);
			}
		}

		private void PersistMilitaryFundsIfChanged()
		{
			if (!_directorQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
				if (componentData.MilitaryFunds != _lastPersistedMilitaryFunds && TryGetSavePreferences(out var _, out var preferences))
				{
					preferences.MilitaryFunds = componentData.MilitaryFunds;
					SavePreferences(preferences);
					_lastPersistedMilitaryFunds = componentData.MilitaryFunds;
				}
			}
		}

		private void PersistCasualtyLedgerIfChanged()
		{
			long civilianCasualties = WarCasualtyLedger.CivilianCasualties;
			long militaryCasualties = WarCasualtyLedger.MilitaryCasualties;
			if ((civilianCasualties != _lastPersistedCivilianCasualties || militaryCasualties != _lastPersistedMilitaryCasualties) && TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.CivilianCasualties = civilianCasualties;
				preferences.MilitaryCasualties = militaryCasualties;
				SavePreferences(preferences);
				_lastPersistedCivilianCasualties = civilianCasualties;
				_lastPersistedMilitaryCasualties = militaryCasualties;
			}
		}

		private void SetUiWindowPosition(string value)
		{
			string[] array = (string.IsNullOrEmpty(value) ? new string[0] : value.Split('|'));
			if (array.Length >= 2 && float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.WindowX = math.max(0f, result);
				preferences.WindowY = math.max(0f, result2);
				SavePreferences(preferences);
			}
		}

		private void ResetUiWindowPosition()
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.WindowX = -1f;
				preferences.WindowY = 58f;
				SavePreferences(preferences);
			}
		}

		private void SetUiActivePage(int value)
		{
			int num = _activeUiPage;
			int num2 = ((value != 7) ? math.clamp(value, 0, 6) : 0);
			int num3 = ((num2 != 6) ? num2 : 0);
			_activeUiPage = num2;
			bool flag = TryGetSavePreferences(out var _, out var preferences);
			if ((flag && num == num2 && preferences.ActivePage == num3) || (!flag && num == num2))
			{
				return;
			}
			if (_activeUiPage == 6)
			{
				_lastStrategicWorldMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
				_lastWorldMapAttackRevision = UiTelemetryRevision.Attack;
				PublishStrategicWorldPulse(_lastStrategicWorldMinuteKey);
				RefreshGeopoliticsBinding();
			}
			else if (num == 6)
			{
				_lastStrategicWorldMinuteKey = long.MinValue;
			}
			if (!flag)
			{
				WarLog.Warn("UI PAGE TRANSITION v0.1.1.32: " + num + " -> " + num2 + " applied to runtime while save preferences were temporarily unavailable; persistence deferred.");
				return;
			}
			preferences.ActivePage = num3;
			WarLog.Info("UI PAGE TRANSITION v0.1.1.32: " + num + " -> " + num2 + " persisted=" + num3 + ".");
			if (_activeUiPage == 0)
			{
				_nextCivilianRegistryRefresh = 0f;
				_nextRadarFrameRefresh = 0f;
			}
			else if (_activeUiPage == 1)
			{
				StrategicDamageRepairSystem.RequestDestroyedRecordPrune();
				_lastToolSelectedEntity = Entity.Null;
				_lastNativeUiSelectedEntity = Entity.Null;
				_lastResolvedSelectedDefense = Entity.Null;
				_nextNativeSelectionPoll = 0f;
				_nextStrategicDamageUiRefresh = 0f;
			}
			SavePreferences(preferences);
			RefreshJson();
		}

		private void SetRadarFilterMask(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.RadarFilterMask = value & 0x3F;
				_radarCivilianFilterEnabled = (preferences.RadarFilterMask & 4) != 0;
				if (_radarCivilianFilterEnabled)
				{
					_nextCivilianRegistryRefresh = 0f;
				}
				else
				{
					_radarCivilianTracksJson = "[]";
					_civilianRadarEntities.Clear();
					_civilianRadarLabels.Clear();
					_civilianRadarClasses.Clear();
				}
				_nextRadarFrameRefresh = 0f;
				SavePreferences(preferences);
			}
		}

		private void SetRadarCenterMode(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.RadarCenterMode = ((value == 1) ? 1 : 0);
				SavePreferences(preferences);
			}
		}

		private void SetFollowRadarSelection(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.FollowRadarSelection = ((value != 0) ? ((byte)1) : ((byte)0));
				SavePreferences(preferences);
			}
		}

		private void SetShowNoRadarWarning(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.ShowNoRadarWarning = ((value != 0) ? ((byte)1) : ((byte)0));
				SavePreferences(preferences);
			}
		}

		private void SetRadarRefreshMode(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.RadarRefreshMode = math.clamp(value, 0, 2);
				_radarRefreshMode = preferences.RadarRefreshMode;
				_nextRadarFrameRefresh = 0f;
				SavePreferences(preferences);
			}
		}

		private void SetStrategicWorldEnabled(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				byte b = ((value != 0) ? ((byte)1) : ((byte)0));
				if (preferences.StrategicWorldEnabled != b)
				{
					preferences.StrategicWorldEnabled = b;
					SavePreferences(preferences);
					_lastAction = ((b != 0) ? "Strategic World enabled." : "Strategic World disabled.");
					WarLog.Info("STRATEGIC WORLD v0.1.1.29: " + ((b != 0) ? "enabled" : "disabled") + ".");
					RefreshJson();
				}
			}
		}

		private void SetStrategicWorldLayerMask(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.StrategicWorldLayerMask = value & 0x7FFF;
				SavePreferences(preferences);
				UiTelemetryRevision.MarkPersistence();
				RefreshJson();
			}
		}

		private void SetStrategicWorldPanelMask(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.StrategicWorldPanelMask = value & 0xF;
				SavePreferences(preferences);
				UiTelemetryRevision.MarkPersistence();
				RefreshJson();
			}
		}

		private void SetGeopoliticsMode(int value)
		{
			if (TryGetSavePreferences(out var city, out var preferences))
			{
				byte b = ((value == 1) ? ((byte)1) : ((byte)0));
				if (preferences.GeopoliticsMode != b)
				{
					preferences.GeopoliticsMode = b;
					SavePreferences(preferences);
					StoryCoalitionService.Tick(EntityManager, city, preferences, StrategicWorldSimulationSystem.CurrentMinuteKey);
					DiplomaticAgreements.Tick(EntityManager, city, StrategicWorldSimulationSystem.CurrentMinuteKey);
					RefreshGeopoliticsBinding();
					WarLog.Info("GEOPOLITICS MODE: " + ((b == 0) ? "Story" : "Dynamic") + ".");
				}
			}
		}

		private void HandleGeopoliticsInteraction(string value)
		{
			string[] array = (string.IsNullOrWhiteSpace(value) ? new string[0] : value.Split('|'));
			if (array.Length < 2)
			{
				return;
			}
			string text = array[0].Trim().ToLowerInvariant();
			string text2 = array[1].Trim().ToUpperInvariant();
			if (TryGetSavePreferences(out var city, out var preferences) && preferences.StrategicSetupCompleted != 0)
			{
				string text3 = CityStateDiplomacy.Home(in preferences);
				bool flag = NationDiplomacyAI.Propose(EntityManager, city, StrategicWorldSimulationSystem.CurrentMinuteKey, text3, text2, text, out var result);
				if (flag)
				{
					_lastAction = result;
					OpenWorldNews(EntityManager.GetComponentData<WarSavePreferences>(city).GeopoliticsSequence);
					WarLog.Info("GEOPOLITICS INTERACTION v0.1.1.40: action='" + text + "' home=" + text3 + " target=" + text2 + " result='" + result + "'.");
				}
				else
				{
					_lastAction = result;
					WarLog.Warn("GEOPOLITICS INTERACTION REFUSED v0.1.1.40: action='" + text + "' home=" + text3 + " target=" + text2 + " reason='" + result + "'.");
				}
				_geoInteractionSequence++;
				_geoInteractionTarget = text2;
				_geoInteractionResult = result;
				_geoInteractionSuccess = flag;
				RefreshGeopoliticsBinding();
			}
		}

		private void SetStrategicWorldViewMode(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				byte b = (byte)math.clamp(value, 0, 2);
				if (preferences.StrategicWorldViewMode != b)
				{
					preferences.StrategicWorldViewMode = b;
					SavePreferences(preferences);
					RefreshGeopoliticsBinding();
				}
			}
		}

		private void CompleteStrategicWorldSetup(string value)
		{
			string[] array = (string.IsNullOrWhiteSpace(value) ? new string[0] : value.Split('|'));
			if (array.Length < 7 || !float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || !int.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) || !int.TryParse(array[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result4) || !int.TryParse(array[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result5) || !int.TryParse(array[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result6) || !int.TryParse(array[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result7) || !TryGetSavePreferences(out var city, out var preferences))
			{
				return;
			}
			result = math.clamp(result, -90f, 90f);
			result2 = math.clamp(result2, -180f, 180f);
			bool flag = result5 != 0;
			if (flag)
			{
				result4 = 0;
			}
			string text = NationRegistry.UnpackCode(result4);
			if (!flag && (result4 == 0 || !NationRegistry.TryGet(text, out var profile) || !NationRegistry.IsStrategicActor(text)))
			{
				_lastAction = "Strategic setup refused: select a sovereign political nation or City State.";
				RefreshJson();
				return;
			}
			if (result6 != 1 && result6 != 2)
			{
				result6 = 2;
			}
			int num = 0;
			if (result6 == 1)
			{
				string id = NationRegistry.UnpackCode(result7);
				if (result7 == 0 || !NationRegistry.TryGet(id, out profile) || !NationRegistry.IsStrategicActor(id) || result7 == result4)
				{
					_lastAction = "Strategic setup refused: select a valid sovereign enemy nation different from your political nation.";
					RefreshJson();
					return;
				}
				num = result7;
			}
			else
			{
				int seed = (city.Index * 397) ^ (city.Version * 31) ^ (int)(result * 1000f) ^ Environment.TickCount;
				num = ((preferences.GeopoliticsMode != 0) ? RegionalAdversarySelection.Choose(result, result2, text, flag, seed) : 0);
			}
			StoryCoalitionService.Reset(EntityManager, city);
			if (EntityManager.HasComponent<WarDiplomaticCampaign>(city))
			{
				EntityManager.RemoveComponent<WarDiplomaticCampaign>(city);
			}
			if (EntityManager.HasComponent<WarStoryInvitation>(city))
			{
				EntityManager.RemoveComponent<WarStoryInvitation>(city);
			}
			if (EntityManager.HasComponent<WarCityStateAlignment>(city))
			{
				EntityManager.RemoveComponent<WarCityStateAlignment>(city);
			}
			preferences.StrategicWorldEnabled = 1;
			preferences.StrategicSetupCompleted = 1;
			preferences.StrategicCityLatitude = result;
			preferences.StrategicCityLongitude = result2;
			preferences.StrategicGeographicNationCode = result3;
			preferences.StrategicHomeNationCode = result4;
			preferences.StrategicCityState = (flag ? ((byte)1) : ((byte)0));
			preferences.StrategicEnemySelectionMode = (byte)result6;
			preferences.StrategicEnemyNationCode = num;
			preferences.StrategicEnemyRevealed = ((result6 == 1) ? ((byte)1) : ((byte)0));
			long currentMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
			preferences.StrategicWorldEpochMinute = ((currentMinuteKey > 0) ? currentMinuteKey : 1);
			SavePreferences(preferences);
			WorldNewsService.SupersedeAlignmentRequests(EntityManager, city);
			ref string reference = ref _lastAction;
			string text2;
			if (result6 != 2)
			{
				text2 = "Strategic World configured.";
			}
			else
			{
				text2 = ((preferences.GeopoliticsMode == 0) ? "Strategic World configured. Choose a side in the nearby Story conflict through World News." : "Strategic World configured. Hostile nation remains unidentified.");
			}
			reference = text2;
			WarLog.Info("STRATEGIC WORLD SETUP v0.1.1.18: cityLat=" + result.ToString("0.000", CultureInfo.InvariantCulture) + " cityLon=" + result2.ToString("0.000", CultureInfo.InvariantCulture) + " geographic=" + NationRegistry.UnpackCode(result3) + " home=" + (flag ? "CITY_STATE" : NationRegistry.UnpackCode(result4)) + " enemyMode=" + ((result6 == 2) ? "random-hidden" : "manual") + ".");
			RefreshJson();
			RefreshGeopoliticsBinding();
		}

		private void ResetStrategicWorldSetup()
		{
			if (TryGetSavePreferences(out var city, out var preferences))
			{
				StoryCoalitionService.Reset(EntityManager, city);
				if (EntityManager.HasComponent<WarDiplomaticCampaign>(city))
				{
					EntityManager.RemoveComponent<WarDiplomaticCampaign>(city);
				}
				if (EntityManager.HasComponent<WarStoryInvitation>(city))
				{
					EntityManager.RemoveComponent<WarStoryInvitation>(city);
				}
				if (EntityManager.HasComponent<WarCityStateAlignment>(city))
				{
					EntityManager.RemoveComponent<WarCityStateAlignment>(city);
				}
				preferences.StrategicSetupCompleted = 0;
				preferences.StrategicCityLatitude = 0f;
				preferences.StrategicCityLongitude = 0f;
				preferences.StrategicGeographicNationCode = 0;
				preferences.StrategicHomeNationCode = 0;
				preferences.StrategicCityState = 0;
				preferences.StrategicEnemySelectionMode = 0;
				preferences.StrategicEnemyNationCode = 0;
				preferences.StrategicEnemyRevealed = 0;
				preferences.StrategicWorldEpochMinute = 0L;
				preferences.StrategicWorldViewMode = 0;
				preferences.GeopoliticsInitialized = 0;
				preferences.GeopoliticsLastStoryPhaseOrder = (EntityManager.HasComponent<WarStoryCalendarState>(city) ? EntityManager.GetComponentData<WarStoryCalendarState>(city).LastEventOrder : 0);
				preferences.GeopoliticsLastDynamicNewsMinute = 0L;
				preferences.GeopoliticsLastCivilianCasualties = 0L;
				preferences.GeopoliticsPendingCivilianCasualties = 0L;
				preferences.GeopoliticsSequence = 0;
				preferences.GeopoliticsRevision = 0;
				preferences.GeopoliticsLastBaselineEventMinute = 0L;
				preferences.GeopoliticsRelationshipRevision = 0;
				preferences.GeopoliticsNewsEntries = default;
				preferences.GeopoliticsRelationshipEntries = default(FixedString512Bytes);
				SavePreferences(preferences);
				WorldNewsService.SupersedeAlignmentRequests(EntityManager, city);
				_lastAction = "Strategic World setup cleared.";
				WarLog.Info("STRATEGIC WORLD SETUP v0.1.1.18: cleared for current city.");
				RefreshJson();
				RefreshGeopoliticsBinding();
			}
		}

		private void RevealStrategicEnemyIfNeeded(Entity city)
		{
			if ((!string.IsNullOrEmpty(AttackWaveSystem.ActivePackageId) || StrategicWorldSimulationSystem.HasActiveAttack) && !(city == Entity.Null) && EntityManager.Exists(city) && EntityManager.HasComponent<WarSavePreferences>(city))
			{
				WarSavePreferences componentData = EntityManager.GetComponentData<WarSavePreferences>(city);
				if (componentData.StrategicWorldEnabled != 0 && componentData.StrategicSetupCompleted != 0 && componentData.StrategicEnemySelectionMode == 2 && componentData.StrategicEnemyRevealed == 0 && componentData.StrategicEnemyNationCode != 0)
				{
					componentData.StrategicEnemyRevealed = 1;
					EntityManager.SetComponentData(city, componentData);
					UiTelemetryRevision.MarkPersistence();
					string text = NationRegistry.UnpackCode(componentData.StrategicEnemyNationCode);
					string text2 = ((NationRegistry.TryGet(text, out var profile) && profile != null) ? profile.DisplayName : text);
					WarLog.Info("STRATEGIC ENEMY IDENTIFIED v0.1.1.18: nation='" + text2 + "' id=" + text + " at first hostile attack.");
					RefreshJson();
				}
			}
		}

		private void SetAutoResupplyEnabled(int value)
		{
			if (!_directorQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarLogisticsState componentData = EntityManager.GetComponentData<WarLogisticsState>(singletonEntity);
				componentData.AutoResupplyEnabled = ((value != 0) ? ((byte)1) : ((byte)0));
				EntityManager.SetComponentData(singletonEntity, componentData);
				CaptureGameplayPreferences();
				RefreshJson();
			}
		}

		private void SetWarDirectorEnabled(int value)
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarDirectorControl componentData = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
			bool flag = value != 0;
			componentData.Enabled = (flag ? ((byte)1) : ((byte)0));
			if (flag)
			{
				if (math.lengthsq(componentData.Anchor) < 0.001f && TryGetDirectorAnchor(out var anchor, out var direction))
				{
					componentData.Anchor = anchor;
					componentData.Direction = direction;
				}
				componentData.NextAttackSeconds = 0f;
				componentData.NextAttackHourKey = 0L;
			}
			EntityManager.SetComponentData(singletonEntity, componentData);
			CaptureGameplayPreferences();
			RefreshJson();
		}

		private void SetCombatEffectsQuality(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.CombatEffectsQuality = math.clamp(value, 0, 3);
				WarRuntimeSettings.CombatEffectsQuality = preferences.CombatEffectsQuality;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetSmokeQuality(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.SmokeQuality = math.clamp(value, 0, 3);
				WarRuntimeSettings.SmokeQuality = preferences.SmokeQuality;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetCountermeasureQuality(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.CountermeasureQuality = math.clamp(value, 0, 3);
				WarRuntimeSettings.CountermeasureQuality = preferences.CountermeasureQuality;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetAttackDirectionMask(int value)
		{
			int num = value & 0xF;
			if (num == 0)
			{
				num = 15;
			}
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.AttackDirectionMask = num;
				WarRuntimeSettings.AttackDirectionMask = num;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetThreatScalePercent(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.ThreatScale = math.clamp((float)value / 100f, 0.25f, 3f);
				WarRuntimeSettings.ThreatScale = preferences.ThreatScale;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetResearchTimePercent(int value)
		{
			if (TryGetSavePreferences(out var city, out var preferences))
			{
				int researchTimePercent = preferences.ResearchTimePercent;
				int num = math.clamp(value, 0, 200);
				long researchMinute = ResearchMinute;
				if (preferences.DefenseResearchBit != 0 || preferences.GroundResearchBit != 0)
				{
					preferences.DefenseResearchDue = AcquisitionResearchRules.RetimedDue(preferences.DefenseResearchDue, researchMinute, researchTimePercent, num);
				}
				if (preferences.CommandResearchPending != 0)
				{
					preferences.CommandResearchDue = AcquisitionResearchRules.RetimedDue(preferences.CommandResearchDue, researchMinute, researchTimePercent, num);
				}
				preferences.ResearchTimePercent = num;
				SavePreferences(preferences);
				UpdateAcquisitionResearch(city);
				RefreshJson();
			}
		}

		private void SetDifficulty(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.Difficulty = math.clamp(value, 0, 2);
				WarRuntimeSettings.Difficulty = preferences.Difficulty;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetEscalationMultiplierPercent(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.EscalationMultiplierPercent = math.clamp(value, 50, 200);
				WarRuntimeSettings.EscalationMultiplier = (float)preferences.EscalationMultiplierPercent / 100f;
				SavePreferences(preferences);
				RefreshJson();
				WarLog.Info("ESCALATION MULTIPLIER v0.1.1.1: " + WarRuntimeSettings.EscalationMultiplier.ToString("0.00", CultureInfo.InvariantCulture) + "x.");
			}
		}

		private void SetLowAmmoWarningPercent(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.LowAmmoWarningPercent = math.clamp(value, 5, 75);
				WarRuntimeSettings.LowAmmoWarningRatio = (float)preferences.LowAmmoWarningPercent / 100f;
				SavePreferences(preferences);
				_nextStrategicDamageUiRefresh = 0f;
				UiTelemetryRevision.MarkDefense();
				RefreshJson();
			}
		}

		private void SetDefenseTargets(string value)
		{
			string[] array = (value ?? "").Split('|');
			if (array.Length != 3 || !int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2) || !int.TryParse(array[2], out var result3))
			{
				return;
			}
			Entity entity = new Entity
			{
				Index = result,
				Version = result2
			};
			if (!EntityManager.Exists(entity) || !EntityManager.HasComponent<WarDefenseIdentity>(entity))
			{
				return;
			}
			int num = DefenseTargetPolicy.Supported(EntityManager.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString());
			if (num != 0)
			{
				if (!EntityManager.HasComponent<WarDefenseTargetFilter>(entity))
				{
					EntityManager.AddComponent<WarDefenseTargetFilter>(entity);
				}
				EntityManager.SetComponentData(entity, new WarDefenseTargetFilter
				{
					DisabledMask = (byte)(num & ~result3)
				});
				UiTelemetryRevision.MarkDefense();
				_nextStrategicDamageUiRefresh = 0f;
				RefreshJson();
			}
		}

		private void RenameDefenseUnit(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return;
			}
			int num = value.IndexOf('|');
			int num2 = ((num >= 0) ? value.IndexOf('|', num + 1) : (-1));
			if (num <= 0 || num2 <= num || !int.TryParse(value.Substring(0, num), out var result) || !int.TryParse(value.Substring(num + 1, num2 - num - 1), out var result2))
			{
				return;
			}
			string text = value.Substring(num2 + 1).Replace("|", " ").Trim();
			if (text.Length > 48)
			{
				text = text.Substring(0, 48).Trim();
			}
			Entity entity = new Entity
			{
				Index = result,
				Version = result2
			};
			if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<WarDefenseIdentity>(entity))
			{
				return;
			}
			WarDefenseIdentity componentData = EntityManager.GetComponentData<WarDefenseIdentity>(entity);
			componentData.CustomName = new FixedString64Bytes(text ?? string.Empty);
			EntityManager.SetComponentData(entity, componentData);
			if (!string.IsNullOrEmpty(text))
			{
				EntityManager.SetName(entity, text);
				if (_toolSystem != null)
				{
					Entity selected = _toolSystem.selected;
					if (selected != Entity.Null && EntityManager.Exists(selected) && ResolveSelectedDefenseEntity(selected) == entity)
					{
						EntityManager.SetName(selected, text);
					}
				}
			}
			UiTelemetryRevision.MarkDefense();
			_nextStrategicDamageUiRefresh = 0f;
			RefreshJson();
		}

		private void ResupplyDefenseUnit(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return;
			}
			string[] array = value.Split('|');
			if (array.Length >= 2 && int.TryParse(array[0], out var result) && int.TryParse(array[1], out var result2))
			{
				Entity entity = new Entity
				{
					Index = result,
					Version = result2
				};
				if (!(entity == Entity.Null) && EntityManager.Exists(entity) && DefenseLogisticsService.RequestResupply(EntityManager, entity))
				{
					UiTelemetryRevision.MarkDefense();
					RefreshJson();
					WarLog.Info("DEFENSE MANUAL RESUPPLY REQUESTED: entity=" + result + ":" + result2 + ".");
				}
			}
		}

		private void SetSirenSelection(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				int upperBound = math.max(0, WarSirenService.OptionCount);
				preferences.SirenSelection = math.clamp(value, 0, upperBound);
				WarRuntimeSettings.SirenSelection = preferences.SirenSelection;
				if (preferences.SirenSelection == 0)
				{
					WarSirenService.Stop();
				}
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetSirenVolumePercent(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.SirenVolumePercent = math.clamp(value, 0, 100);
				WarRuntimeSettings.SirenVolume = (float)preferences.SirenVolumePercent / 100f;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetCityDamageEnabled(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.CityDamageEnabled = ((value != 0) ? ((byte)1) : ((byte)0));
				WarRuntimeSettings.CityDamageEnabled = preferences.CityDamageEnabled != 0;
				SavePreferences(preferences);
				RefreshJson();
				WarLog.Info("CITY DAMAGE SETTING v0.0.25.8: " + (WarRuntimeSettings.CityDamageEnabled ? "ENABLED - city infrastructure remains targetable." : "DISABLED - strategic attacks focus on air-defense installations."));
			}
		}

		private void SetResupplyCostPercent(int value)
		{
			if (TryGetSavePreferences(out var city, out var preferences))
			{
				preferences.ResupplyCostPercent = math.clamp(value, 25, 200);
				WarRuntimeSettings.ApplyCommandResearch(preferences.CommandResearchMask);
				DiplomaticAgreements.RefreshBenefits(EntityManager, city, StrategicWorldSimulationSystem.CurrentMinuteKey);
				WarRuntimeSettings.ResupplyCostMultiplier = (float)preferences.ResupplyCostPercent / 100f;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetUiScalePercent(int value)
		{
			int uiScalePercent = ((value == 50 || value == 75 || value == 125 || value == 150) ? value : 100);
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.UiScalePercent = uiScalePercent;
				WarRuntimeSettings.UiScalePercent = uiScalePercent;
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SetTabletUiFramesEnabled(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.TabletUiFramesEnabled = ((value != 0) ? ((byte)1) : ((byte)0));
				SavePreferences(preferences);
				RefreshJson();
				WarLog.Info("TABLET UI FRAMES v0.1.1.40: " + ((preferences.TabletUiFramesEnabled != 0) ? "enabled" : "disabled") + " for current save.");
			}
		}

		private void PlayUiSound(string cue)
		{
			WarUiAudioService.Play(cue);
		}

		private void SetUiLanguage(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.UiLanguage = math.clamp(value, 0, 12);
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void SendCustomChirpTest()
		{
			if (TryGetSavePreferences(out var city, out var preferences))
			{
				bool flag = WarChirpCatalog.TryPost(preferences.UiLanguage, WarChirpKind.Test, city);
				_lastAction = (flag ? "Translated Custom Chirps test sent." : "Custom Chirps is not detected; nothing was sent.");
				RefreshJson();
			}
		}

		private void SendNationalGuardTest()
		{
			if (TryGetSavePreferences(out var city, out var preferences))
			{
				bool flag = CustomChirpsBridge.TryPostNationalGuard(WarPublicMessagingCatalog.NationalGuard(preferences.UiLanguage, NationalGuardChirpKind.Test), city);
				_lastAction = (flag ? "Translated National Guard CustomChirps test sent." : "CustomChirps is not detected; nothing was sent.");
				RefreshJson();
			}
		}

		private string ReadLocalFlag(Entity city)
		{
			string text = (EntityManager.HasComponent<WarLocalFlag>(city) ? EntityManager.GetComponentData<WarLocalFlag>(city).Path.ToString() : "");
			if (text == _localFlagPath)
			{
				return _localFlagUri;
			}
			_localFlagPath = text;
			_localFlagUri = "";
			try
			{
				string text2 = Path.GetExtension(text).ToLowerInvariant();
				if ((text2 != ".png" && text2 != ".jpg" && text2 != ".jpeg") || !File.Exists(text))
				{
					return "";
				}
				if (new FileInfo(text).Length > 1048576)
				{
					return "";
				}
				byte[] array = File.ReadAllBytes(text);
				if (array.Length < 8 || ((array[0] != 137 || array[1] != 80) && (array[0] != byte.MaxValue || array[1] != 216)))
				{
					return "";
				}
				_localFlagUri = "data:image/" + ((text2 == ".png") ? "png" : "jpeg") + ";base64," + Convert.ToBase64String(array);
			}
			catch
			{
			}
			return _localFlagUri;
		}

		private void SetLocalFlagPath(string value)
		{
			if (!TryGetSavePreferences(out var city, out var _))
			{
				return;
			}
			string text = (value ?? "").Trim().Trim('"');
			if (Encoding.UTF8.GetByteCount(text) <= 490 && !text.StartsWith("\\\\") && (text.Length <= 0 || Path.IsPathRooted(text)))
			{
				if (!EntityManager.HasComponent<WarLocalFlag>(city))
				{
					EntityManager.AddComponent<WarLocalFlag>(city);
				}
				EntityManager.SetComponentData(city, new WarLocalFlag
				{
					Path = new FixedString512Bytes(text)
				});
				_localFlagPath = "#refresh";
				ref string reference = ref _lastAction;
				string text2;
				if (text.Length != 0)
				{
					text2 = ((ReadLocalFlag(city).Length > 0) ? "Local flag loaded." : "Flag unavailable. Use a local PNG or JPG under 1 MB.");
				}
				else
				{
					text2 = "Independent flag cleared.";
				}
				reference = text2;
				RefreshJson();
			}
		}

		private WarAudioPreferences ReadAudioPreferences(Entity city)
		{
			if (!EntityManager.Exists(city) || !EntityManager.HasComponent<WarAudioPreferences>(city))
			{
				return WarAudioPreferences.Default;
			}
			return EntityManager.GetComponentData<WarAudioPreferences>(city);
		}

		private void SetAudioLevel(string value)
		{
			string[] array = (value ?? "").Split('|');
			if (array.Length == 2 && int.TryParse(array[1], out var result) && TryGetSavePreferences(out var city, out var preferences))
			{
				WarAudioPreferences componentData = ReadAudioPreferences(city);
				result = WarAudioPreferences.Clamp(result);
				switch (array[0])
				{
				default:
					return;
				case "master":
					componentData.Master = result;
					break;
				case "combat":
					componentData.Combat = result;
					break;
				case "interface":
					componentData.Interface = result;
					break;
				case "engines":
					componentData.Engines = result;
					break;
				}
				if (!EntityManager.HasComponent<WarAudioPreferences>(city))
				{
					EntityManager.AddComponent<WarAudioPreferences>(city);
				}
				EntityManager.SetComponentData(city, componentData);
				componentData.Apply();
				UiTelemetryRevision.MarkPersistence();
				PublishSettings(preferences);
			}
		}

		private void SetStartingFunds(int value)
		{
			if ((value == 0 || value == 25000 || value == 50000 || value == 75000 || value == 100000 || value == 250000 || value == 500000 || value == 1000000) && TryGetSavePreferences(out var _, out var preferences) && preferences.InitialSetupCompleted == 0)
			{
				preferences.MilitaryFunds = value;
				_lastPersistedMilitaryFunds = value;
				if (!_directorQuery.IsEmptyIgnoreFilter)
				{
					Entity singletonEntity = _directorQuery.GetSingletonEntity();
					WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
					componentData.MilitaryFunds = value;
					EntityManager.SetComponentData(singletonEntity, componentData);
				}
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private string PlayerCityName()
		{
			try
			{
				string cityName = World.GetOrCreateSystemManaged<CityConfigurationSystem>().cityName;
				return string.IsNullOrWhiteSpace(cityName) ? "Independent city-state" : cityName;
			}
			catch
			{
				return "Independent city-state";
			}
		}

		private void ApplyExperiencePreset(int preset)
		{
			if (preset >= 0 && preset <= 2)
			{
				SetWarDirectorEnabled(1);
				SetDifficulty(1);
				SetThreatScalePercent(100);
				SetResupplyCostPercent(100);
				SetEconomyMode(0);
				SetResearchTimePercent(100);
				SetEscalationMultiplierPercent(100);
				SetCityDamageEnabled((preset != 2) ? 1 : 0);
				SetStrategicWorldEnabled((preset != 2) ? 1 : 0);
				SetGeopoliticsMode((preset == 1) ? 1 : 0);
				RefreshJson();
			}
		}

		private void CompleteInitialSetup(string value)
		{
			string[] array = (string.IsNullOrEmpty(value) ? new string[0] : value.Split('|'));
			if (array.Length < 5 || !int.TryParse(array[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || !int.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) || !int.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) || !int.TryParse(array[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result4) || !int.TryParse(array[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result5) || !TryGetSavePreferences(out var city, out var preferences))
			{
				return;
			}
			preferences.Difficulty = math.clamp(result, 0, 2);
			preferences.ThreatScale = math.clamp((float)result2 / 100f, 0.25f, 3f);
			preferences.ResupplyCostPercent = math.clamp(result3, 25, 200);
			preferences.EconomyMode = math.clamp(result4, 0, 2);
			preferences.UiScalePercent = ((result5 == 50 || result5 == 75 || result5 == 125 || result5 == 150) ? result5 : 100);
			if (preferences.StrategicWorldEnabled == 0 || preferences.StrategicSetupCompleted != 0)
			{
				preferences.InitialSetupCompleted = 1;
				WarRuntimeSettings.Difficulty = preferences.Difficulty;
				WarRuntimeSettings.ThreatScale = preferences.ThreatScale;
				WarRuntimeSettings.ApplyCommandResearch(preferences.CommandResearchMask);
				DiplomaticAgreements.RefreshBenefits(EntityManager, city, StrategicWorldSimulationSystem.CurrentMinuteKey);
				WarRuntimeSettings.ResupplyCostMultiplier = (float)preferences.ResupplyCostPercent / 100f;
				WarRuntimeSettings.UiScalePercent = preferences.UiScalePercent;
				if (!_directorQuery.IsEmptyIgnoreFilter)
				{
					Entity singletonEntity = _directorQuery.GetSingletonEntity();
					WarEconomyState componentData = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
					componentData.Mode = ((preferences.EconomyMode != 0) ? ((preferences.EconomyMode == 1) ? WarEconomyMode.Independent : WarEconomyMode.Unlimited) : WarEconomyMode.Integrated);
					EntityManager.SetComponentData(singletonEntity, componentData);
				}
				SavePreferences(preferences);
				WarEconomySystem.RequestRefresh();
				RefreshJson();
				WarLog.Info("INITIAL CITY SETUP COMPLETE v0.0.28.1-hotfix: language=" + preferences.UiLanguage + " difficulty=" + preferences.Difficulty + " threatScale=" + preferences.ThreatScale.ToString("0.00", CultureInfo.InvariantCulture) + " resupply=" + preferences.ResupplyCostPercent + "% economy=" + preferences.EconomyMode + " uiScale=" + preferences.UiScalePercent + "%.");
			}
		}

		private void SetInitialSetupGeometry(string value)
		{
			string[] array = (string.IsNullOrEmpty(value) ? new string[0] : value.Split('|'));
			if (array.Length >= 4 && float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3) && float.TryParse(array[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var result4) && TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.InitialSetupX = math.max(0f, result);
				preferences.InitialSetupY = math.max(0f, result2);
				preferences.InitialSetupW = math.clamp(result3, 420f, 900f);
				preferences.InitialSetupH = math.clamp(result4, 440f, 850f);
				SavePreferences(preferences);
			}
		}

		private void SetLauncherPosition(string value)
		{
			string[] array = (string.IsNullOrEmpty(value) ? new string[0] : value.Split('|'));
			if (array.Length >= 2 && float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && TryGetSavePreferences(out var _, out var preferences))
			{
				preferences.LauncherX = math.max(0f, result);
				preferences.LauncherY = math.max(0f, result2);
				SavePreferences(preferences);
			}
		}

		private void SetQuickPanelMask(int value)
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				int num = preferences.QuickPanelMask & 0x3F;
				preferences.QuickPanelMask = value & 0x3F;
				_quickPanelMask = preferences.QuickPanelMask;
				if (num != _quickPanelMask)
				{
					WarLog.Info("QUICK PANEL MASK v0.1.1.36: " + num + " -> " + _quickPanelMask + ".");
				}
				if ((_quickPanelMask & 1) != 0)
				{
					_nextRadarFrameRefresh = 0f;
				}
				_lastAlertsRevision = int.MinValue;
				_lastDefenseRevision = int.MinValue;
				_lastAttackRevision = int.MinValue;
				_lastQuickAttackObservedMinuteKey = long.MinValue;
				_lastLauncherRevision = int.MinValue;
				SavePreferences(preferences);
				if ((_quickPanelMask & 2) != 0)
				{
					_lastAlertsRevision = UiTelemetryRevision.Alerts;
					RefreshQuickAlertsBinding();
				}
				if ((_quickPanelMask & 4) != 0)
				{
					_lastDefenseRevision = UiTelemetryRevision.Defense;
					RefreshQuickDefenseBinding();
				}
				if ((_quickPanelMask & 8) != 0)
				{
					_lastAttackRevision = UiTelemetryRevision.Attack;
					RefreshQuickAttackBinding();
				}
				_lastLauncherRevision = UiTelemetryRevision.Launcher;
				RefreshLauncherBinding();
				RefreshJson();
			}
		}

		private void SetQuickPanelGeometry(string value)
		{
			string[] array = (string.IsNullOrEmpty(value) ? new string[0] : value.Split('|'));
			if (array.Length < 5 || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) || !float.TryParse(array[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3) || !float.TryParse(array[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var result4))
			{
				return;
			}
			result = math.max(0f, result);
			result2 = math.max(0f, result2);
			result3 = math.clamp(result3, 150f, 760f);
			result4 = math.clamp(result4, 78f, 640f);
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				switch ((array[0] ?? string.Empty).Trim().ToLowerInvariant())
				{
				default:
					return;
				case "radar":
					preferences.QuickRadarX = result;
					preferences.QuickRadarY = result2;
					preferences.QuickRadarW = result3;
					preferences.QuickRadarH = result4;
					break;
				case "alerts":
					preferences.QuickAlertsX = result;
					preferences.QuickAlertsY = result2;
					preferences.QuickAlertsW = result3;
					preferences.QuickAlertsH = result4;
					break;
				case "defense":
					preferences.QuickDefenseX = result;
					preferences.QuickDefenseY = result2;
					preferences.QuickDefenseW = result3;
					preferences.QuickDefenseH = result4;
					break;
				case "attack":
					preferences.QuickAttackX = result;
					preferences.QuickAttackY = result2;
					preferences.QuickAttackW = result3;
					preferences.QuickAttackH = result4;
					break;
				case "upkeep":
					preferences.QuickUpkeepX = result;
					preferences.QuickUpkeepY = result2;
					preferences.QuickUpkeepW = result3;
					preferences.QuickUpkeepH = result4;
					break;
				}
				SavePreferences(preferences);
				RefreshJson();
			}
		}

		private void ResetSavePreferences()
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				return;
			}
			int acquisitionMask = (EntityManager.HasComponent<WarSavePreferences>(entity) ? (EntityManager.GetComponentData<WarSavePreferences>(entity).AcquisitionMask & 0x7FFFFFFF) : 0);
			int groundResearchMask = (EntityManager.HasComponent<WarSavePreferences>(entity) ? EntityManager.GetComponentData<WarSavePreferences>(entity).GroundResearchMask : 0);
			WarSavePreferences preferences = WarSavePreferences.CreateDefault();
			if (preferences.StrategicWorldEnabled == 0 || preferences.StrategicSetupCompleted != 0)
			{
				preferences.InitialSetupCompleted = 1;
				preferences.AcquisitionMask = acquisitionMask;
				preferences.GroundResearchMask = groundResearchMask;
				preferences.CivilianCasualties = WarCasualtyLedger.CivilianCasualties;
				preferences.MilitaryCasualties = WarCasualtyLedger.MilitaryCasualties;
				if (!_directorQuery.IsEmptyIgnoreFilter)
				{
					Entity singletonEntity = _directorQuery.GetSingletonEntity();
					preferences.MilitaryFunds = EntityManager.GetComponentData<WarState>(singletonEntity).MilitaryFunds;
				}
				SavePreferences(preferences);
				_preferencesApplied = false;
				EnsureSavePreferencesApplied();
				_nextCivilianRegistryRefresh = 0f;
				_nextRadarFrameRefresh = 0f;
				RefreshJson();
			}
		}

		private void ReportVanillaTaxRevenue(string value)
		{
			if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				VanillaBudgetTelemetry.ReportTaxes(result);
			}
		}

		private void ReportVanillaCityTreasury(string value)
		{
			if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				VanillaBudgetTelemetry.ReportHudTreasury(result);
			}
		}

		private void ReportVanillaMonthKey(int value)
		{
			VanillaBudgetTelemetry.ReportMonthKey(value);
		}

		private void FocusRadarSelection(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return;
			}
			string[] array = value.Split('|');
			Entity entity = Entity.Null;
			bool flag = false;
			float result4;
			float result5;
			float result6;
			if (array.Length >= 6)
			{
				if (!int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2) || !int.TryParse(array[2], out var result3) || !float.TryParse(array[3], NumberStyles.Float, CultureInfo.InvariantCulture, out result4) || !float.TryParse(array[4], NumberStyles.Float, CultureInfo.InvariantCulture, out result5) || !float.TryParse(array[5], NumberStyles.Float, CultureInfo.InvariantCulture, out result6))
				{
					return;
				}
				entity = new Entity
				{
					Index = result,
					Version = result2
				};
				flag = result3 != 0;
			}
			else if (array.Length < 3 || !float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out result4) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result5) || !float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out result6))
			{
				return;
			}
			if (entity != Entity.Null && EntityManager.Exists(entity))
			{
				if (EntityManager.HasComponent<ThreatPosition>(entity))
				{
					float3 value2 = EntityManager.GetComponentData<ThreatPosition>(entity).Value;
					result4 = value2.x;
					result5 = value2.y;
					result6 = value2.z;
				}
				else if (EntityManager.HasComponent<Game.Objects.Transform>(entity))
				{
					float3 position = EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position;
					result4 = position.x;
					result5 = position.y;
					result6 = position.z;
				}
				else if (EntityManager.HasComponent<DefensePosition>(entity))
				{
					float3 value3 = EntityManager.GetComponentData<DefensePosition>(entity).Value;
					result4 = value3.x;
					result5 = value3.y;
					result6 = value3.z;
				}
				if (flag)
				{
					float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
					if (entity != _lastNativeFocusedEntity || realtimeSinceStartup - _lastNativeFocusAt > 2f)
					{
						_lastNativeFocusedEntity = entity;
						_lastNativeFocusAt = realtimeSinceStartup;
						TryNativeEntityFocus(entity);
					}
				}
			}
			if (CameraController.TryGet(out var cameraController) && !(cameraController == null))
			{
				cameraController.pivot = new Vector3(result4, result5, result6);
			}
		}

		private bool TryNativeEntityFocus(Entity entity)
		{
			string[] array = new string[3] { "Game.UI.InGame.SelectedInfoUISystem", "Game.UI.InGame.InfoUISystem", "Game.UI.InGame.SelectionUISystem" };
			string[] array2 = new string[5] { "Focus", "FocusEntity", "Select", "SelectEntity", "SetSelectedEntity" };
			for (int i = 0; i < array.Length; i++)
			{
				Type type = typeof(UISystemBase).Assembly.GetType(array[i], throwOnError: false) ?? typeof(CameraController).Assembly.GetType(array[i], throwOnError: false);
				if (type == null)
				{
					continue;
				}
				object managedSystemByType = GetManagedSystemByType(type);
				if (managedSystemByType == null)
				{
					continue;
				}
				for (int j = 0; j < array2.Length; j++)
				{
					MethodInfo method = type.GetMethod(array2[j], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(Entity) }, null);
					if (!(method == null))
					{
						try
						{
							method.Invoke(managedSystemByType, new object[1] { entity });
							WarLog.Info("NATIVE ENTITY FOCUS v0.0.25.8: entity=" + entity.Index + ":" + entity.Version + " via " + type.FullName + "." + method.Name + ".");
							return true;
						}
						catch
						{
						}
					}
				}
			}
			return false;
		}

		private object GetManagedSystemByType(Type systemType)
		{
			if (systemType == null)
			{
				return null;
			}
			MethodInfo[] methods = World.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if ((methodInfo.Name != "GetExistingSystemManaged" && methodInfo.Name != "GetOrCreateSystemManaged") || methodInfo.IsGenericMethodDefinition)
				{
					continue;
				}
				ParameterInfo[] parameters = methodInfo.GetParameters();
				if (parameters.Length == 1 && !(parameters[0].ParameterType != typeof(Type)))
				{
					try
					{
						return methodInfo.Invoke(World, new object[1] { systemType });
					}
					catch
					{
					}
				}
			}
			methods = World.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo2 in methods)
			{
				if (!(methodInfo2.Name != "GetOrCreateSystemManaged") && methodInfo2.IsGenericMethodDefinition && methodInfo2.GetParameters().Length == 0)
				{
					try
					{
						return methodInfo2.MakeGenericMethod(systemType).Invoke(World, null);
					}
					catch
					{
					}
				}
			}
			return null;
		}

		private void ReportFrontendError(string value)
		{
			string text = (string.IsNullOrWhiteSpace(value) ? "Unknown frontend error." : value.Trim());
			if (text.Length > 1800)
			{
				text = text.Substring(0, 1800);
			}
			WarLog.Error("FRONTEND UI ERROR v0.1.1.35: " + text);
		}

		private void BeginUiSession(Entity city)
		{
			_uiSessionCity = city;
			_uiSessionId = ((_uiSessionId == int.MaxValue) ? 1 : (_uiSessionId + 1));
			_uiStateRevision = 0;
			_uiResyncAck = 0;
			_uiReadyPublished = false;
			_settingsJson = "{\"ready\":false}";
			if (_settingsBinding != null)
			{
				_settingsBinding.Update();
			}
			_preferencesApplied = false;
			_nextRefresh = 0f;
			_nextRadarFrameRefresh = 0f;
			PublishUiLifecycle(active: true, bumpRecoveryEpoch: false);
			WarLog.Info("UI SESSION BEGIN v0.1.1.38: session=" + _uiSessionId + " city=" + city.Index + ":" + city.Version + ". Cached frontend state from earlier saves is now invalid.");
		}

		private void RequestUiBootstrap()
		{
			RequestUiResync(0);
		}

		private void RequestUiResync(int nonce)
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (!(entity == Entity.Null) && EntityManager.Exists(entity))
			{
				if (_uiSessionCity != entity)
				{
					BeginUiSession(entity);
				}
				EnsureSavePreferencesApplied();
				if (TryGetSavePreferences(out var _, out var preferences))
				{
					_uiResyncAck = math.max(0, nonce);
					PublishSettings(preferences);
					RefreshJson();
					RefreshLauncherBinding();
					RefreshLiveTelemetryBinding(refreshHeavy: true);
					_uiReadyPublished = true;
					_nextRefresh = UnityEngine.Time.realtimeSinceStartup + 1f;
					PublishUiLifecycle(active: true, bumpRecoveryEpoch: false);
					WarLog.Info("UI RESYNC ACK v0.1.1.38: session=" + _uiSessionId + " nonce=" + _uiResyncAck + " revision=" + _uiStateRevision + "; DebugState/launcher/live telemetry republished without remounting the React root.");
				}
			}
		}

		private void PublishUiLifecycle(bool active, bool bumpRecoveryEpoch)
		{
			if (bumpRecoveryEpoch)
			{
				_uiRecoveryEpoch++;
			}
			string text = "{\"active\":" + (active ? "true" : "false") + ",\"epoch\":" + _uiRecoveryEpoch + ",\"sessionId\":" + _uiSessionId + "}";
			if (!(text == _uiLifecycleJson) || bumpRecoveryEpoch)
			{
				_uiLifecycleJson = text;
				if (_uiLifecycleBinding != null)
				{
					_uiLifecycleBinding.Update();
				}
			}
		}

		private void ForceUiRecovery()
		{
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				_pendingUiRecovery = true;
				WarLog.Warn("UI ERROR RECOVERY QUEUED v0.1.1.38: no valid city is bound on this frame; hard recovery will execute on the next valid city frame.");
				return;
			}
			_pendingUiRecovery = false;
			_warRoomOpen = false;
			_debugPanelOpen = false;
			_activeUiPage = 0;
			_nextRefresh = 0f;
			_nextRadarFrameRefresh = 0f;
			EnsureSavePreferencesApplied();
			if (TryGetSavePreferences(out var _, out var preferences) && preferences.ActivePage != 0)
			{
				preferences.ActivePage = 0;
				SavePreferences(preferences);
			}
			_uiRecoveryEpoch++;
			_uiResyncAck = 0;
			RefreshJson();
			RefreshLauncherBinding();
			_uiReadyPublished = true;
			_nextRefresh = UnityEngine.Time.realtimeSinceStartup + 1f;
			PublishUiLifecycle(active: true, bumpRecoveryEpoch: false);
			WarLog.Warn("UI HARD RECOVERY v0.1.1.38: session=" + _uiSessionId + " recoveryEpoch=" + _uiRecoveryEpoch + "; bindings republished and frontend root remounted after an error; campaign state untouched.");
		}

		[Preserve]
		protected override void OnGamePreload(Colossal.Serialization.Entities.Purpose purpose, GameMode mode)
		{
			_warRoomEscapeGuard.Release();
			base.OnGamePreload(purpose, mode);
		}

		[Preserve]
		protected override void OnDestroy()
		{
			_warRoomEscapeGuard.Release();
			base.OnDestroy();
		}

		private void SetWarRoomOpen(int value)
		{
			bool flag = value != 0;
			if (_warRoomOpen == flag)
			{
				return;
			}
			_warRoomOpen = flag;
			if (flag)
			{
				_nextRadarFrameRefresh = 0f;
				RefreshRadarPipeline(UnityEngine.Time.realtimeSinceStartup);
				RefreshJson();
				if (_activeUiPage == 6)
				{
					RefreshGeopoliticsBinding();
				}
				return;
			}
			_lastLauncherRevision = UiTelemetryRevision.Launcher;
			RefreshLauncherBinding();
			if ((_quickPanelMask & 1) != 0)
			{
				_nextRadarFrameRefresh = 0f;
			}
			if ((_quickPanelMask & 2) != 0)
			{
				_lastAlertsRevision = UiTelemetryRevision.Alerts;
				RefreshQuickAlertsBinding();
			}
			if ((_quickPanelMask & 4) != 0)
			{
				_lastDefenseRevision = UiTelemetryRevision.Defense;
				RefreshQuickDefenseBinding();
			}
			if ((_quickPanelMask & 8) != 0)
			{
				_lastAttackRevision = UiTelemetryRevision.Attack;
				RefreshQuickAttackBinding();
			}
		}

		private void SetDebugPanelOpen(int value)
		{
			bool flag = value != 0;
			if (_debugPanelOpen == flag)
			{
				return;
			}
			_debugPanelOpen = flag;
			if (flag)
			{
				_nextRefresh = 0f;
				RefreshJson();
			}
			else if (!_warRoomOpen)
			{
				_lastLauncherRevision = UiTelemetryRevision.Launcher;
				RefreshLauncherBinding();
				if ((_quickPanelMask & 1) != 0)
				{
					_nextRadarFrameRefresh = 0f;
				}
				if ((_quickPanelMask & 2) != 0)
				{
					_lastAlertsRevision = UiTelemetryRevision.Alerts;
					RefreshQuickAlertsBinding();
				}
				if ((_quickPanelMask & 4) != 0)
				{
					_lastDefenseRevision = UiTelemetryRevision.Defense;
					RefreshQuickDefenseBinding();
				}
				if ((_quickPanelMask & 8) != 0)
				{
					_lastAttackRevision = UiTelemetryRevision.Attack;
					RefreshQuickAttackBinding();
				}
			}
		}

		private void SetRadarCivilianFilter(int value)
		{
			bool flag = value != 0;
			if (_radarCivilianFilterEnabled != flag)
			{
				_radarCivilianFilterEnabled = flag;
				if (flag)
				{
					_nextCivilianRegistryRefresh = 0f;
				}
				else
				{
					_radarCivilianTracksJson = "[]";
					_civilianRadarEntities.Clear();
					_civilianRadarLabels.Clear();
					_civilianRadarClasses.Clear();
				}
				_nextRadarFrameRefresh = 0f;
			}
		}

		private static bool TryGetDirectorAnchor(out float3 anchor, out float3 direction)
		{
			anchor = float3.zero;
			direction = new float3(0f, 0f, 1f);
			if (!CameraController.TryGet(out var cameraController) || cameraController == null)
			{
				return false;
			}
			Camera main = Camera.main;
			Vector3 vector = ((main != null) ? main.transform.forward : cameraController.transform.forward);
			Vector3 value = new Vector3(vector.x, 0f, vector.z);
			if (value.sqrMagnitude < 0.001f)
			{
				value = Vector3.forward;
			}
			value.Normalize();
			anchor = ToFloat3(cameraController.pivot);
			direction = ToFloat3(value);
			return true;
		}

		private static int AcquisitionBitForId(string id)
		{
			int num = GroundPlayerArmorCatalog.Bit(id);
			if (num != 0)
			{
				return num;
			}
			int num2 = GroundATUiDriver.Bit(id);
			if (num2 != 0)
			{
				return num2;
			}
			return (id ?? string.Empty).Trim().ToLowerInvariant() switch
			{
				"radar" => 1, 
				"gepard" => 2, 
				"cram" => 4, 
				"pantsir" => 8, 
				"patriot" => 16, 
				"msam" => 32, 
				"thaad" => 64, 
				"zu23" => 128, 
				"shika" => 256, 
				"pgz09" => 512, 
				"skyranger30" => 1024, 
				"type93" => 2048, 
				"iron_dome" => 4096, 
				"avenger" => 8192, 
				"nasams3" => 16384, 
				"iris_t_slm" => 32768, 
				"barak8" => 65536, 
				"samp_t_ng" => 131072, 
				"skysonic" => 262144, 
				"k30_biho" => 524288, 
				"tunguska" => 1048576, 
				"skyknight" => 2097152, 
				"pantsir_s2" => 4194304, 
				"pantsir_s3" => 8388608, 
				"trml4d" => 16777216, 
				"stationary_tow" => 33554432, 
				"m1167_tow" => 67108864, 
				_ => 0, 
			};
		}

		private static int AcquisitionPrerequisiteMaskForId(string id)
		{
			int num = GroundPlayerArmorCatalog.Prerequisite(id);
			if (num != 0)
			{
				return num;
			}
			int num2 = GroundATUiDriver.Prerequisite(id);
			if (num2 != 0)
			{
				return num2;
			}
			return (id ?? string.Empty).Trim().ToLowerInvariant() switch
			{
				"shika" => 128, 
				"gepard" => 384, 
				"pgz09" => 386, 
				"cram" => 898, 
				"skyranger30" => 898, 
				"pantsir" => 386, 
				"type93" => 8192, 
				"patriot" => 8192, 
				"msam" => 8208, 
				"thaad" => 8240, 
				"iron_dome" => 10240, 
				"nasams3" => 14336, 
				"iris_t_slm" => 30720, 
				"barak8" => 63488, 
				"samp_t_ng" => 129024, 
				"skysonic" => 8304, 
				"k30_biho" => 386, 
				"tunguska" => 524674, 
				"skyknight" => 14336, 
				"pantsir_s2" => 8, 
				"pantsir_s3" => 4194304, 
				"trml4d" => 1, 
				"m1167_tow" => 33554432, 
				_ => 0, 
			};
		}

		private static string AcquisitionProfileIdForUiId(string id)
		{
			string text = (id ?? string.Empty).Trim().ToLowerInvariant();
			if (!(text == "radar"))
			{
				return text;
			}
			return "early_warning_radar";
		}

		private static long AcquisitionCostForId(string id, int difficulty)
		{
			if (id == "pantsir_s2" || id == "pantsir_s3")
			{
				return (long)((double)((id == "pantsir_s2") ? 180000 : 300000) * ((difficulty <= 0) ? 0.5 : ((difficulty >= 2) ? 1.0 : 0.75)));
			}
			if (!DefenseRegistry.TryGet(AcquisitionProfileIdForUiId(id), out var profile) || profile == null || profile.AcquisitionCostHard <= 0)
			{
				return 0L;
			}
			double num;
			if (difficulty <= 0)
			{
				num = 0.5;
			}
			else
			{
				num = ((difficulty >= 2) ? 1.0 : 0.75);
			}
			return Math.Max(0L, (long)Math.Round((double)profile.AcquisitionCostHard * num, MidpointRounding.AwayFromZero));
		}

		private static int DefenseResearchHours(string id)
		{
			return AcquisitionResearchRules.Hours(id);
		}

		private void UpdateAcquisitionResearch(Entity city)
		{
			if (EntityManager.HasComponent<WarSavePreferences>(city))
			{
				WarSavePreferences p = EntityManager.GetComponentData<WarSavePreferences>(city);
				bool flag = AcquisitionResearchRules.Advance(ref p, ResearchMinute);
				GroundResearch.CityMask = p.GroundResearchMask;
				WarRuntimeSettings.PantsirUpgrade = (((p.AcquisitionMask & 0x800000) != 0) ? 2 : (((p.AcquisitionMask & 0x400000) != 0) ? 1 : 0));
				if (flag)
				{
					EntityManager.SetComponentData(city, p);
					WarRuntimeSettings.ApplyCommandResearch(p.CommandResearchMask);
					WarEconomySystem.RequestRefresh();
					UiTelemetryRevision.MarkDefense();
					UiTelemetryRevision.MarkPersistence();
					_lastAction = "Research completed. New capabilities are available.";
					_nextRefresh = 0f;
				}
			}
		}

		private void AcquireCommand(string request)
		{
			string[] array = (request ?? "").Split('|');
			if (array.Length != 2 || !int.TryParse(array[1], out var result) || result != _uiSessionId || !CommandResearchCatalog.TryGet(array[0], out var bit, out var prerequisite, out var cost, out var hours) || !TryGetSavePreferences(out var city, out var preferences) || _directorQuery.IsEmptyIgnoreFilter || preferences.CommandResearchPending != 0 || ResearchMinute <= 0 || (preferences.CommandResearchMask & bit) != 0 || (prerequisite != 0 && (preferences.CommandResearchMask & prerequisite) != prerequisite))
			{
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
			WarEconomyState componentData2 = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
			if (componentData2.Mode != WarEconomyMode.Unlimited && componentData.MilitaryFunds < cost)
			{
				_lastAction = "Insufficient funds for command research.";
				RefreshJson();
				return;
			}
			if (componentData2.Mode != WarEconomyMode.Unlimited)
			{
				componentData.MilitaryFunds -= cost;
			}
			preferences.PendingCommandBit = (preferences.PendingCommandBit & ~GroundResearch.CommandBits) | (bit & GroundResearch.CommandBits);
			preferences.CommandResearchDue = ResearchMinute + AcquisitionResearchRules.Minutes(hours, preferences.ResearchTimePercent);
			preferences.MilitaryFunds = componentData.MilitaryFunds;
			_lastPersistedMilitaryFunds = componentData.MilitaryFunds;
			EntityManager.SetComponentData(singletonEntity, componentData);
			SavePreferences(preferences);
			WarRuntimeSettings.ApplyCommandResearch(preferences.CommandResearchMask);
			WarEconomySystem.RequestRefresh();
			_lastAction = "Command research started.";
			UpdateAcquisitionResearch(city);
			RefreshJson();
		}

		// Fix57: BMP-3, Bradley, battalions and batteries are researched into GroundResearchMask (spare bits, see WarSavePreferences).
		private bool AcquireGroundResearch(string text)
		{
			GroundResearchEntry entry = GroundResearch.Find(text);
			if (entry == null)
			{
				return false;
			}
			if (!TryGetSavePreferences(out var city, out var preferences) || _directorQuery.IsEmptyIgnoreFilter)
			{
				return true;
			}
			long cost = GroundResearch.Cost(entry, preferences.Difficulty);
			if ((preferences.CommandResearchMask & 1) != 0)
			{
				cost = (long)Math.Ceiling((double)cost * 0.97);
			}
			if (preferences.DefenseResearchBit != 0 || preferences.GroundResearchBit != 0 || ResearchMinute <= 0)
			{
				_lastAction = "A defense research project is already running, or the city clock is not ready.";
				RefreshJson();
				return true;
			}
			int acquisitionMask = preferences.AcquisitionMask & int.MaxValue;
			if ((preferences.GroundResearchMask & entry.Bit) != 0)
			{
				_lastAction = "Already researched: " + entry.Name;
				RefreshJson();
				return true;
			}
			if (!GroundResearch.PrerequisitesMet(entry, acquisitionMask, preferences.GroundResearchMask))
			{
				_lastAction = "Research " + GroundResearch.Requirement(entry) + " first.";
				WarLog.Warn("GROUND RESEARCH BLOCKED Fix57: id='" + text + "' reason=prerequisite mask=" + acquisitionMask + " ground=" + preferences.GroundResearchMask + ".");
				RefreshJson();
				return true;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
			bool unlimited = EntityManager.GetComponentData<WarEconomyState>(singletonEntity).Mode == WarEconomyMode.Unlimited;
			if (!unlimited && componentData.MilitaryFunds < cost)
			{
				_lastAction = "Insufficient military funds for " + entry.Name + " research.";
				RefreshJson();
				return true;
			}
			if (!unlimited)
			{
				componentData.MilitaryFunds -= cost;
			}
			preferences.GroundResearchBit = entry.Bit;
			preferences.DefenseResearchDue = ResearchMinute + AcquisitionResearchRules.Minutes(entry.Hours, preferences.ResearchTimePercent);
			preferences.MilitaryFunds = componentData.MilitaryFunds;
			_lastPersistedMilitaryFunds = componentData.MilitaryFunds;
			EntityManager.SetComponentData(singletonEntity, componentData);
			SavePreferences(preferences);
			WarEconomySystem.RequestRefresh();
			UiTelemetryRevision.MarkDefense();
			UiTelemetryRevision.MarkLauncher();
			_lastAction = "Research started for " + entry.Name + ".";
			UpdateAcquisitionResearch(city);
			WarLog.Info("GROUND RESEARCH ORDERED Fix57: id='" + text + "' cost=" + (unlimited ? 0 : cost) + " ground=" + preferences.GroundResearchMask + " militaryFundsAfter=" + componentData.MilitaryFunds + ".");
			RefreshJson();
			return true;
		}

		private void AcquireDefense(string rawId)
		{
			string text = (rawId ?? string.Empty).Trim().ToLowerInvariant();
			if (AcquireGroundResearch(text))
			{
				return;
			}
			int num = AcquisitionBitForId(text);
			if (num == 0)
			{
				_lastAction = "Unknown defense acquisition: " + text;
				RefreshJson();
			}
			else
			{
				if (!TryGetSavePreferences(out var city, out var preferences) || _directorQuery.IsEmptyIgnoreFilter)
				{
					return;
				}
				long num2 = AcquisitionCostForId(text, preferences.Difficulty);
				if ((preferences.CommandResearchMask & 1) != 0)
				{
					num2 = (long)Math.Ceiling((double)num2 * 0.97);
				}
				if (num2 <= 0)
				{
					_lastAction = "Unknown defense acquisition cost: " + text;
					RefreshJson();
					return;
				}
				if (preferences.DefenseResearchBit != 0 || preferences.GroundResearchBit != 0 || ResearchMinute <= 0)
				{
					_lastAction = "A defense research project is already running, or the city clock is not ready.";
					RefreshJson();
					return;
				}
				preferences.AcquisitionMask &= int.MaxValue;
				if ((preferences.AcquisitionMask & num) != 0)
				{
					_lastAction = "Defense acquisition already owned: " + text;
					RefreshJson();
					return;
				}
				int num3 = AcquisitionPrerequisiteMaskForId(text);
				if ((preferences.AcquisitionMask & num3) != num3)
				{
					_lastAction = "Defense acquisition prerequisites not met: " + text;
					WarLog.Warn("DEFENSE ACQUISITION BLOCKED v0.1.1.9: id='" + text + "' reason=prerequisite mask=" + preferences.AcquisitionMask + " required=" + num3 + ".");
					RefreshJson();
					return;
				}
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
				bool flag = EntityManager.GetComponentData<WarEconomyState>(singletonEntity).Mode == WarEconomyMode.Unlimited;
				if (!flag && componentData.MilitaryFunds < num2)
				{
					_lastAction = "Insufficient military funds for " + text + " acquisition.";
					RefreshJson();
					return;
				}
				if (!flag)
				{
					componentData.MilitaryFunds -= num2;
				}
				preferences.DefenseResearchBit = num;
				preferences.DefenseResearchDue = ResearchMinute + AcquisitionResearchRules.Minutes(DefenseResearchHours(text), preferences.ResearchTimePercent);
				preferences.MilitaryFunds = componentData.MilitaryFunds;
				_lastPersistedMilitaryFunds = componentData.MilitaryFunds;
				EntityManager.SetComponentData(singletonEntity, componentData);
				SavePreferences(preferences);
				WarEconomySystem.RequestRefresh();
				UiTelemetryRevision.MarkDefense();
				UiTelemetryRevision.MarkLauncher();
				_lastAction = "Research started for " + text + " for " + (flag ? "Unlimited economy" : num2.ToString(CultureInfo.InvariantCulture)) + ".";
				UpdateAcquisitionResearch(city);
				WarLog.Info("DEFENSE RESEARCH ORDERED: id='" + text + "' cost=" + (flag ? 0 : num2) + " mask=" + preferences.AcquisitionMask + " militaryFundsAfter=" + componentData.MilitaryFunds + ".");
				RefreshJson();
			}
		}

		private void PlaceAcquiredDefense(string id)
		{
			if (!TryGetSavePreferences(out var _, out var preferences))
			{
				return;
			}
			int num = AcquisitionBitForId(id);
			if (num == 0 || (preferences.AcquisitionMask & num) == 0)
			{
				_lastAction = "Acquire this defense before placing it: " + id;
				WarLog.Warn("DEFENSE PLACEMENT BLOCKED v0.1.1.9: id='" + id + "' reason=not-acquired mask=" + preferences.AcquisitionMask + ".");
				RefreshJson();
				return;
			}
			string text = (id ?? string.Empty).Trim().ToLowerInvariant();
			if (text == null)
			{
				return;
			}
			switch (text.Length)
			{
			case 9:
				switch (text[1])
				{
				case '1':
					if (text == "m1167_tow")
					{
						World.GetOrCreateSystemManaged<GroundInvasionSystem>().RequestDefense(2);
					}
					break;
				case 'r':
					if (text == "iron_dome")
					{
						SpawnIronDomeAtCamera();
					}
					break;
				case 'a':
					if (text == "samp_t_ng")
					{
						SpawnSampTNgAtCamera();
					}
					break;
				case 'k':
					if (text == "skyknight")
					{
						SpawnSkyKnightAtCamera();
					}
					break;
				}
				break;
			case 5:
				switch (text[0])
				{
				case 'r':
					if (text == "radar")
					{
						SpawnRadarAtCamera();
					}
					break;
				case 't':
					if (text == "thaad")
					{
						SpawnThaadAtCamera();
					}
					break;
				case 's':
					if (text == "shika")
					{
						SpawnShikaAtCamera();
					}
					break;
				case 'p':
					if (text == "pgz09")
					{
						SpawnPgz09AtCamera();
					}
					break;
				case 'q':
					break;
				}
				break;
			case 6:
				switch (text[1])
				{
				case 'r':
					if (text == "trml4d")
					{
						BeginProfileDefensePlacement("trml4d", "trml4dws2", NativeDefensePlacementKind.Trml4d, "TRML-4D");
					}
					break;
				case 'e':
					if (text == "gepard")
					{
						SpawnGepardAtCamera();
					}
					break;
				case 'y':
					if (text == "type93")
					{
						SpawnType93AtCamera();
					}
					break;
				case 'a':
					if (text == "barak8")
					{
						SpawnBarak8AtCamera();
					}
					break;
				}
				break;
			case 4:
				switch (text[0])
				{
				case 'c':
					if (text == "cram")
					{
						SpawnCramAtCamera();
					}
					break;
				case 'm':
					if (text == "msam")
					{
						SpawnMsamAtCamera();
					}
					break;
				case 'z':
					if (text == "zu23")
					{
						SpawnZu23AtCamera();
					}
					break;
				}
				break;
			case 7:
				switch (text[2])
				{
				case 'n':
					if (text == "pantsir")
					{
						SpawnPantsirAtCamera();
					}
					break;
				case 't':
					if (text == "patriot")
					{
						SpawnPatriotAtCamera();
					}
					break;
				case 'e':
					if (text == "avenger")
					{
						SpawnAvengerAtCamera();
					}
					break;
				case 's':
					if (text == "nasams3")
					{
						SpawnNasams3AtCamera();
					}
					break;
				}
				break;
			case 8:
				switch (text[0])
				{
				case 's':
					if (text == "skysonic")
					{
						SpawnSkySonicAtCamera();
					}
					break;
				case 'k':
					if (text == "k30_biho")
					{
						SpawnK30BihoAtCamera();
					}
					break;
				case 't':
					if (text == "tunguska")
					{
						SpawnTunguskaAtCamera();
					}
					break;
				}
				break;
			case 14:
				if (text == "stationary_tow")
				{
					World.GetOrCreateSystemManaged<GroundInvasionSystem>().RequestDefense(1);
				}
				break;
			case 11:
				if (text == "skyranger30")
				{
					SpawnSkyranger30AtCamera();
				}
				break;
			case 10:
				if (text == "iris_t_slm")
				{
					SpawnIrisTSlmAtCamera();
				}
				break;
			case 12:
			case 13:
				break;
			}
		}

		private void BeginProfileDefensePlacement(string profileId, string fallbackPrefabName, NativeDefensePlacementKind kind, string fallbackLabel)
		{
			string prefabName = fallbackPrefabName;
			string displayName = fallbackLabel;
			if (DefenseRegistry.TryGet(profileId, out var profile) && profile != null)
			{
				if (profile.Model != null && !string.IsNullOrEmpty(profile.Model.PrefabName))
				{
					prefabName = profile.Model.PrefabName;
				}
				if (!string.IsNullOrEmpty(profile.DisplayName))
				{
					displayName = profile.DisplayName;
				}
			}
			BeginDefensePlacement(profileId, prefabName, kind, displayName);
		}

		private void SpawnRadarAtCamera()
		{
			BeginProfileDefensePlacement("early_warning_radar", "giraffeambws2", NativeDefensePlacementKind.Radar, "Giraffe AMB");
		}

		private void SpawnGepardAtCamera()
		{
			BeginProfileDefensePlacement("gepard", "gepardnewws2", NativeDefensePlacementKind.Gepard, "Gepard");
		}

		private void SpawnPatriotAtCamera()
		{
			BeginProfileDefensePlacement("patriot", "patriotm901ws2", NativeDefensePlacementKind.Patriot, "Patriot M901");
		}

		private void SpawnPantsirAtCamera()
		{
			BeginProfileDefensePlacement("pantsir", "96K6Pantsir", NativeDefensePlacementKind.Pantsir, "96K6 Pantsir");
		}

		private void SpawnThaadAtCamera()
		{
			BeginProfileDefensePlacement("thaad", "thaadws2", NativeDefensePlacementKind.Thaad, "THAAD");
		}

		private void SpawnCramAtCamera()
		{
			BeginProfileDefensePlacement("cram", "cramws2", NativeDefensePlacementKind.Cram, "Phalanx C-RAM");
		}

		private void SpawnMsamAtCamera()
		{
			BeginProfileDefensePlacement("msam", "msamws2", NativeDefensePlacementKind.Msam, "M-SAM");
		}

		private void SpawnZu23AtCamera()
		{
			BeginProfileDefensePlacement("zu23", "zu23ws2", NativeDefensePlacementKind.Zu23, "ZU-23-2");
		}

		private void SpawnShikaAtCamera()
		{
			BeginProfileDefensePlacement("shika", "shikaws2", NativeDefensePlacementKind.Shika, "Shika");
		}

		private void SpawnPgz09AtCamera()
		{
			BeginProfileDefensePlacement("pgz09", "pgz90ws2", NativeDefensePlacementKind.Pgz09, "PGZ-09");
		}

		private void SpawnSkyranger30AtCamera()
		{
			BeginProfileDefensePlacement("skyranger30", "skyranger30ws2", NativeDefensePlacementKind.Skyranger30, "Skyranger 30");
		}

		private void SpawnType93AtCamera()
		{
			BeginProfileDefensePlacement("type93", "type93ws2", NativeDefensePlacementKind.Type93, "Type 93");
		}

		private void SpawnIronDomeAtCamera()
		{
			BeginProfileDefensePlacement("iron_dome", "irondomews2", NativeDefensePlacementKind.IronDome, "Iron Dome");
		}

		private void SpawnAvengerAtCamera()
		{
			BeginProfileDefensePlacement("avenger", "avengerws2", NativeDefensePlacementKind.Avenger, "AN/TWQ-1 Avenger");
		}

		private void SpawnNasams3AtCamera()
		{
			BeginProfileDefensePlacement("nasams3", "nasams3ws2", NativeDefensePlacementKind.Nasams3, "NASAMS 3");
		}

		private void SpawnIrisTSlmAtCamera()
		{
			BeginProfileDefensePlacement("iris_t_slm", "iristslmws2", NativeDefensePlacementKind.IrisTSlm, "IRIS-T SLM");
		}

		private void SpawnBarak8AtCamera()
		{
			BeginProfileDefensePlacement("barak8", "barak8ws2", NativeDefensePlacementKind.Barak8, "Barak-8");
		}

		private void SpawnSampTNgAtCamera()
		{
			BeginProfileDefensePlacement("samp_t_ng", "msamws2", NativeDefensePlacementKind.SampTNg, "SAMP/T NG");
		}

		private void SpawnSkySonicAtCamera()
		{
			BeginProfileDefensePlacement("skysonic", "skysonicws2", NativeDefensePlacementKind.SkySonic, "SkySonic");
		}

		private void SpawnK30BihoAtCamera()
		{
			BeginProfileDefensePlacement("k30_biho", "k30bihows2", NativeDefensePlacementKind.K30Biho, "K30 Biho");
		}

		private void SpawnTunguskaAtCamera()
		{
			BeginProfileDefensePlacement("tunguska", "2k22tunguskaws2", NativeDefensePlacementKind.Tunguska, "2K22 Tunguska");
		}

		private void SpawnSkyKnightAtCamera()
		{
			BeginProfileDefensePlacement("skyknight", "skyknightws2", NativeDefensePlacementKind.SkyKnight, "HALCON SkyKnight");
		}

		private void BeginDefensePlacement(string profileId, string prefabName, NativeDefensePlacementKind kind, string displayName)
		{
			if (!DefenseLogisticsService.CanPurchase(EntityManager, profileId, out var reason))
			{
				_lastAction = displayName + " placement unavailable: " + reason + ".";
				WarLog.Warn("DEFENSE PLACEMENT PREFLIGHT REFUSED v0.0.25.8: profile='" + profileId + "' reason=" + reason + ". Native placement tool was not activated.");
				RefreshJson();
				return;
			}
			if (NativeDefensePlacementBridge.Begin(World, EntityManager, prefabName, kind, out var detail))
			{
				_lastAction = "Native placement active for " + displayName + ". Place/rotate it with the normal CS2 object tool.";
				WarLog.Info("DEBUG ACTION: native placement selected for " + displayName + "; placement preview and rotation are CS2-owned.");
			}
			else
			{
				_lastAction = displayName + " placement tool failed: " + detail + ".";
				WarLog.Warn("DEBUG ACTION: native placement failed for " + displayName + ": " + detail + ".");
			}
			RefreshJson();
		}

		private void QueueDebugClear(int mask, string label)
		{
			_pendingDebugClearMask |= mask;
			_lastAction = "Queued safe clear for " + label + ".";
			WarLog.Info("DEBUG CLEAR QUEUED v0.1.1.16: " + label + "; all structural changes will play back through the CS2 EndFrameBarrier.");
			RefreshJson();
		}

		private void ProcessPendingDebugClears()
		{
			int num = _pendingDebugClearMask;
			if (num == 0)
			{
				return;
			}
			_pendingDebugClearMask = 0;
			if (_endFrameBarrier == null)
			{
				_lastAction = "Clear action unavailable: EndFrameBarrier is not ready.";
				WarLog.Warn("DEBUG CLEAR ABORTED v0.1.1.16: EndFrameBarrier unavailable; no entities were changed.");
				RefreshJson();
				return;
			}
			EntityCommandBuffer ecb = _endFrameBarrier.CreateCommandBuffer();
			if ((num & 1) != 0)
			{
				ClearThreats(ecb);
			}
			if ((num & 2) != 0)
			{
				ClearBurnedVehiclesAcrossMap(ecb);
			}
			if ((num & 4) != 0)
			{
				ClearRadars(ecb);
			}
			if ((num & 8) != 0)
			{
				ClearGepards(ecb);
			}
			if ((num & 0x10) != 0)
			{
				ClearPatriots(ecb);
			}
			if ((num & 0x20) != 0)
			{
				ClearPantsirs(ecb);
			}
			if ((num & 0x40) != 0)
			{
				ClearThaads(ecb);
			}
		}

		private void ClearBurnedVehiclesAcrossMap(EntityCommandBuffer ecb)
		{
			if (_burnedVehicleDebugQuery.IsEmptyIgnoreFilter)
			{
				_lastAction = "No vehicles available for burned-wreck cleanup.";
				RefreshJson();
				return;
			}
			int num = 0;
			using (NativeArray<Entity> nativeArray = _burnedVehicleDebugQuery.ToEntityArray(Allocator.Temp))
			{
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity) && (EntityManager.HasComponent<OnFire>(entity) || EntityManager.HasComponent<InvolvedInAccident>(entity) || EntityManager.HasComponent<Destroyed>(entity)) && !EntityManager.HasComponent<Deleted>(entity))
					{
						ecb.AddComponent<Deleted>(entity);
						num++;
					}
				}
			}
			_lastAction = ((num == 0) ? "No burned/accident vehicle wrecks found across the map." : ("Queued removal of " + num + " burned/accident vehicle wreck" + ((num == 1) ? "." : "s across the map.")));
			WarLog.Info("DEBUG ACTION v0.1.1.16: burned vehicle cleanup queued=" + num + " through EndFrameBarrier criteria=OnFire|InvolvedInAccident|Destroyed.");
			RefreshJson();
		}

		private void RememberShahedSpawn(Entity entity, string action)
		{
			RememberThreatSpawn(entity, action);
		}

		private void RememberThreatSpawn(Entity entity, string action)
		{
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				_lastAction = "Threat spawn failed. Check WarSkylinesII.log.";
				RefreshJson();
				return;
			}
			WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
			_lastSpawnId = componentData.RuntimeId;
			_lastAction = action;
			WarLog.Info("DEBUG ACTION: " + action + " RuntimeId=#" + componentData.RuntimeId + ".");
			RefreshJson();
		}

		private void ClearThreats(EntityCommandBuffer ecb)
		{
			int num = QueueDestroyQueryEntities(_threatQuery, ecb);
			RadarUiTrackRegistry.Clear();
			UiTelemetryRevision.ResetThreatActivity();
			_lastAction = ((num == 0) ? "No active threats to clear." : ("Queued " + num + " active threat" + ((num == 1) ? " for safe removal." : "s for safe removal.")));
			WarLog.Info("DEBUG ACTION v0.1.1.16: " + _lastAction + " EndFrameBarrier=DestroyEntity.");
			RefreshJson();
		}

		private void ClearRadars(EntityCommandBuffer ecb)
		{
			int num = 0;
			if (!_radarQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _radarQuery.ToEntityArray(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity) && !EntityManager.HasComponent<WarRadarBuildingTag>(entity) && !EntityManager.HasComponent<Deleted>(entity))
					{
						ecb.AddComponent<Deleted>(entity);
						num++;
					}
				}
			}
			if (num > 0)
			{
				DefenseTopologyRevision.MarkChanged();
				UiTelemetryRevision.MarkDefense();
			}
			_lastAction = ((num == 0) ? "No removable WSII radars to clear. Placed AN/FPS-132 buildings are retained." : ("Queued " + num + " WSII radar" + ((num == 1) ? " for native removal." : "s for native removal.")));
			WarLog.Info("DEBUG ACTION v0.1.1.16: " + _lastAction + " EndFrameBarrier=Deleted.");
			RefreshJson();
		}

		private void ClearGepards(EntityCommandBuffer ecb)
		{
			int num = MarkDefenseDeletedByProfile(_gepardQuery, "gepard", ecb);
			_lastAction = ((num == 0) ? "No active Gepards to clear." : ("Queued " + num + " active Gepard" + ((num == 1) ? " for native removal." : "s for native removal.")));
			WarLog.Info("DEBUG ACTION v0.1.1.16: " + _lastAction + " EndFrameBarrier=Deleted.");
			RefreshJson();
		}

		private int MarkDefenseDeletedByProfile(EntityQuery query, string profileId, EntityCommandBuffer ecb)
		{
			if (query.IsEmptyIgnoreFilter)
			{
				return 0;
			}
			int num = 0;
			using (NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp))
			{
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity) && (!EntityManager.HasComponent<WarDefenseIdentity>(entity) || string.Equals(EntityManager.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString(), profileId, StringComparison.OrdinalIgnoreCase)))
					{
						ecb.AddComponent<Deleted>(entity);
						num++;
					}
				}
			}
			if (num > 0)
			{
				DefenseTopologyRevision.MarkChanged();
				UiTelemetryRevision.MarkDefense();
			}
			return num;
		}

		private void ClearPatriots(EntityCommandBuffer ecb)
		{
			int num = MarkDefenseDeletedByProfile(_patriotQuery, "patriot", ecb);
			int num2 = QueueDestroyQueryEntities(_patriotMissileQuery, ecb);
			if (num == 0 && num2 == 0)
			{
				_lastAction = "No active Patriots or interceptors to clear.";
			}
			else
			{
				_lastAction = "Queued " + num + " Patriot" + ((num == 1) ? "" : "s") + " for native removal and " + num2 + " active interceptor" + ((num2 == 1) ? " for removal." : "s for removal.");
			}
			WarLog.Info("DEBUG ACTION v0.1.1.16: " + _lastAction + " EndFrameBarrier active.");
			RefreshJson();
		}

		private void ClearPantsirs(EntityCommandBuffer ecb)
		{
			int num = MarkDefenseDeletedByProfile(_pantsirQuery, "pantsir", ecb);
			_lastAction = ((num == 0) ? "No active Pantsirs to clear." : ("Queued " + num + " active Pantsir" + ((num == 1) ? " for native removal." : "s for native removal.")));
			WarLog.Info("DEBUG ACTION v0.1.1.16: " + _lastAction + " EndFrameBarrier=Deleted.");
			RefreshJson();
		}

		private void ClearThaads(EntityCommandBuffer ecb)
		{
			int num = MarkDefenseDeletedByProfile(_thaadQuery, "thaad", ecb);
			_lastAction = ((num == 0) ? "No active THAADs to clear." : ("Queued " + num + " THAAD installation" + ((num == 1) ? " for native removal." : "s for native removal.")));
			WarLog.Info("DEBUG ACTION v0.1.1.16: " + _lastAction + " EndFrameBarrier=Deleted.");
			RefreshJson();
		}

		private int QueueDestroyQueryEntities(EntityQuery query, EntityCommandBuffer ecb)
		{
			if (query.IsEmptyIgnoreFilter)
			{
				return 0;
			}
			int num = 0;
			using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				Entity entity = nativeArray[i];
				if (!(entity == Entity.Null) && EntityManager.Exists(entity))
				{
					ecb.DestroyEntity(entity);
					num++;
				}
			}
			return num;
		}

		private void ReleaseCrewForQuery(EntityQuery query)
		{
			if (query.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				DefenseLogisticsService.ReleaseCrew(EntityManager, nativeArray[i]);
			}
		}

		private void RefreshGeopoliticsBinding()
		{
			if (!TryGetSavePreferences(out var city, out var preferences) || city == Entity.Null || !EntityManager.Exists(city) || preferences.StrategicSetupCompleted == 0)
			{
				_geopoliticsJson = "{\"ready\":false,\"countries\":[],\"conflicts\":[],\"storyPhases\":[],\"news\":[]}";
				_lastGeopoliticsRuntimeRevision = int.MinValue;
				_nextGeopoliticsAvailabilityMinute = long.MaxValue;
				if (_geopoliticsBinding != null)
				{
					_geopoliticsBinding.Update();
				}
				return;
			}
			GeopoliticsPersistence.MigrateLegacy(EntityManager, city);
			preferences = EntityManager.GetComponentData<WarSavePreferences>(city);
			GeopoliticsRuntimeState runtime = GeopoliticsPersistence.LoadRuntime(preferences);
			bool runtimeReady = runtime.Initialized != 0 || runtime.Revision > 0 || runtime.NewsEntries.Length > 0;
			_geopoliticsJson = GeopoliticsUiProjection.Build(EntityManager, city, preferences, runtime, runtimeReady, StrategicWorldSimulationSystem.CurrentMinuteKey, _geoInteractionSequence, _geoInteractionTarget, _geoInteractionResult, _geoInteractionSuccess);
			_lastGeopoliticsRuntimeRevision = preferences.GeopoliticsRevision;
			_nextGeopoliticsAvailabilityMinute = DiplomaticAgreements.NextAvailabilityChange(preferences, StrategicWorldSimulationSystem.CurrentMinuteKey);
			if (_geopoliticsBinding != null)
			{
				_geopoliticsBinding.Update();
			}
		}

		private void PublishStrategicWorldPulse(long minuteKey)
		{
			string text = string.Empty;
			if (minuteKey > 0)
			{
				try
				{
					text = new DateTime(minuteKey * 600000000).ToString("dd MMM yyyy  HH:mm", CultureInfo.InvariantCulture).ToUpperInvariant();
				}
				catch
				{
					text = string.Empty;
				}
			}
			string text2 = text.Replace("\\", "\\\\").Replace("\"", "\\\"");
			string text3 = "{\"minuteKey\":" + minuteKey + ",\"clock\":\"" + text2 + "\"}";
			if (!(text3 == _strategicWorldPulseJson))
			{
				_strategicWorldPulseJson = text3;
				if (_strategicWorldPulseBinding != null)
				{
					_strategicWorldPulseBinding.Update();
				}
			}
		}

		private void RefreshJson()
		{
			if (TryGetSavePreferences(out var _, out var preferences))
			{
				PublishSettings(preferences);
			}
			_uiStateRevision = ((_uiStateRevision == int.MaxValue) ? 1 : (_uiStateRevision + 1));
			int num = ((!_threatQuery.IsEmptyIgnoreFilter) ? _threatQuery.CalculateEntityCount() : 0);
			int num2 = ((!_radarQuery.IsEmptyIgnoreFilter) ? _radarQuery.CalculateEntityCount() : 0);
			int num3 = ((!_gepardQuery.IsEmptyIgnoreFilter) ? _gepardQuery.CalculateEntityCount() : 0);
			int num4 = ((!_patriotQuery.IsEmptyIgnoreFilter) ? _patriotQuery.CalculateEntityCount() : 0);
			int num5 = ((!_pantsirQuery.IsEmptyIgnoreFilter) ? _pantsirQuery.CalculateEntityCount() : 0);
			int num6 = ((!_thaadQuery.IsEmptyIgnoreFilter) ? _thaadQuery.CalculateEntityCount() : 0);
			int num7 = ((!_cramQuery.IsEmptyIgnoreFilter) ? _cramQuery.CalculateEntityCount() : 0);
			int num8 = ((!_msamQuery.IsEmptyIgnoreFilter) ? _msamQuery.CalculateEntityCount() : 0);
			bool flag = false;
			float value = 0f;
			string value2 = "Tension";
			float num9 = 0f;
			bool flag2 = false;
			int value3 = 0;
			int num10 = 0;
			string value4 = "BuildUp";
			_ = float3.zero;
			new float3(0f, 0f, 1f);
			long value5 = 0L;
			int value6 = 0;
			int value7 = 0;
			bool flag3 = false;
			int value8 = 0;
			int value9 = 0;
			long num11 = 0L;
			float num12 = 0f;
			long value10 = 0L;
			WarEconomyMode warEconomyMode = WarEconomyMode.Integrated;
			float value11 = 10f;
			bool flag4 = false;
			long value12 = 0L;
			long value13 = 0L;
			long value14 = 0L;
			long value15 = 0L;
			long value16 = 0L;
			int num13 = 0;
			bool flag5 = false;
			bool flag6 = false;
			long value17 = 0L;
			if (!_directorQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
				WarDirectorControl componentData2 = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
				flag = componentData2.Enabled != 0;
				value = componentData2.NextAttackSeconds;
				value2 = componentData.Phase.ToString();
				num9 = componentData.Intensity;
				flag2 = componentData.ActiveAttack != 0;
				value3 = componentData2.AutomaticWavesQueued;
				try
				{
					Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
					if (entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<Population>(entity))
					{
						num10 = math.max(0, EntityManager.GetComponentData<Population>(entity).m_Population);
					}
				}
				catch
				{
					num10 = 0;
				}
				if (num10 < 1000)
				{
					value4 = "BuildUp";
				}
				else
				{
					value4 = ((num10 < 2500) ? "MinorIncursions" : "FullConflict");
				}
				WarLogisticsState componentData3 = EntityManager.GetComponentData<WarLogisticsState>(singletonEntity);
				value5 = componentData.MilitaryFunds;
				value6 = componentData.TotalManpower + WarRuntimeSettings.CommandManpowerBonus;
				value7 = componentData.AssignedManpower;
				flag3 = componentData3.AutoResupplyEnabled != 0;
				value8 = componentData3.ActiveResupplies;
				value9 = componentData3.CompletedResupplies;
				value10 = componentData3.LastWaveReward;
				WarEconomyState componentData4 = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
				warEconomyMode = componentData4.Mode;
				value11 = componentData4.MilitaryTaxAllocationPercent;
				flag4 = componentData4.CityTreasuryBridgeReady != 0;
				value12 = componentData4.LastObservedCityTreasury;
				value13 = componentData4.LastObservedTaxRevenue;
				value14 = componentData4.CurrentMonthlyMilitaryTaxAllocation;
				value15 = componentData4.LastMilitaryTaxTransfer;
				value16 = componentData4.TotalMilitaryTaxAllocated;
				num13 = componentData4.NativeMilitaryUpkeepMonthly;
				flag5 = componentData4.NativeUpkeepBridgeReady != 0;
				flag6 = componentData4.TaxTelemetryReady != 0;
				value17 = componentData4.NationalDefenseSupportLastAward;
			}
			if (!_logisticsQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarDefenseLogistics> nativeArray = _logisticsQuery.ToComponentDataArray<WarDefenseLogistics>(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					WarDefenseLogistics warDefenseLogistics = nativeArray[i];
					if (warDefenseLogistics.ResupplyRemainingSeconds > num12)
					{
						num12 = warDefenseLogistics.ResupplyRemainingSeconds;
					}
					if (warDefenseLogistics.Purchased != 0 && warDefenseLogistics.ResupplyCost > 0)
					{
						long num14 = WarRuntimeSettings.ApplyResupplyCost(warDefenseLogistics.ResupplyCost);
						num11 = ((num11 <= long.MaxValue - num14) ? (num11 + num14) : long.MaxValue);
					}
				}
			}
			int value18 = num3 + num4 + num5 + num6 + num7 + num8;
			int num15 = 0;
			int num16 = 0;
			int num17 = 0;
			int num18 = 0;
			int num19 = 0;
			int num20 = 0;
			int num21 = 0;
			int num22 = 0;
			int num23 = 0;
			int num24 = 0;
			int num25 = 0;
			int num26 = 0;
			int num27 = 0;
			int num28 = 0;
			int num29 = 0;
			int num30 = 0;
			int num31 = 0;
			int num32 = 0;
			int num33 = 0;
			int num34 = 0;
			int num35 = 0;
			int num36 = 0;
			int num37 = 0;
			int num38 = 0;
			if (num2 > 0)
			{
				using NativeArray<WarRadarInstallation> nativeArray2 = _radarQuery.ToComponentDataArray<WarRadarInstallation>(Allocator.Temp);
				for (int j = 0; j < nativeArray2.Length; j++)
				{
					if (nativeArray2[j].State == RadarState.Online)
					{
						num18++;
					}
				}
			}
			if (num3 > 0)
			{
				using NativeArray<Entity> nativeArray3 = _gepardQuery.ToEntityArray(Allocator.Temp);
				for (int k = 0; k < nativeArray3.Length; k++)
				{
					Entity entity2 = nativeArray3[k];
					WarGepardInstallation componentData5 = EntityManager.GetComponentData<WarGepardInstallation>(entity2);
					num19 += math.max(0, componentData5.Ammo);
					num20 += math.max(0, componentData5.MagazineCapacity);
					num21 += math.max(0, componentData5.ConfirmedHits);
					switch (EntityManager.HasComponent<WarDefenseLogistics>(entity2) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity2).Status : DefenseLogisticsStatus.Operational)
					{
					case DefenseLogisticsStatus.Resupplying:
						num16++;
						break;
					default:
						if (componentData5.State != DefenseCombatState.Disabled && componentData5.Ammo > 0)
						{
							num15++;
							break;
						}
						goto case DefenseLogisticsStatus.CrewShortage;
					case DefenseLogisticsStatus.CrewShortage:
					case DefenseLogisticsStatus.Disabled:
						num17++;
						break;
					}
				}
			}
			if (num4 > 0)
			{
				using NativeArray<Entity> nativeArray4 = _patriotQuery.ToEntityArray(Allocator.Temp);
				for (int l = 0; l < nativeArray4.Length; l++)
				{
					Entity entity3 = nativeArray4[l];
					WarPatriotInstallation componentData6 = EntityManager.GetComponentData<WarPatriotInstallation>(entity3);
					num22 += math.max(0, componentData6.Ammo);
					num23 += math.max(0, componentData6.MagazineCapacity);
					num24 += math.max(0, componentData6.ConfirmedHits);
					switch (EntityManager.HasComponent<WarDefenseLogistics>(entity3) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity3).Status : DefenseLogisticsStatus.Operational)
					{
					case DefenseLogisticsStatus.Resupplying:
						num16++;
						break;
					default:
						if (componentData6.State != PatriotState.Empty && componentData6.Ammo > 0)
						{
							num15++;
							break;
						}
						goto case DefenseLogisticsStatus.CrewShortage;
					case DefenseLogisticsStatus.CrewShortage:
					case DefenseLogisticsStatus.Disabled:
						num17++;
						break;
					}
				}
			}
			if (num5 > 0)
			{
				using NativeArray<Entity> nativeArray5 = _pantsirQuery.ToEntityArray(Allocator.Temp);
				for (int m = 0; m < nativeArray5.Length; m++)
				{
					Entity entity4 = nativeArray5[m];
					WarPantsirInstallation componentData7 = EntityManager.GetComponentData<WarPantsirInstallation>(entity4);
					num25 += math.max(0, componentData7.MissileAmmo);
					num26 += math.max(0, componentData7.MissileCapacity);
					num27 += math.max(0, componentData7.GunAmmo);
					num28 += math.max(0, componentData7.GunCapacity);
					num29 += math.max(0, componentData7.ConfirmedHits);
					switch (EntityManager.HasComponent<WarDefenseLogistics>(entity4) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity4).Status : DefenseLogisticsStatus.Operational)
					{
					case DefenseLogisticsStatus.Resupplying:
						num16++;
						continue;
					default:
						if (componentData7.State != AdvancedDefenseState.Disabled && (componentData7.MissileAmmo > 0 || componentData7.GunAmmo > 0))
						{
							break;
						}
						goto case DefenseLogisticsStatus.CrewShortage;
					case DefenseLogisticsStatus.CrewShortage:
					case DefenseLogisticsStatus.Disabled:
						num17++;
						continue;
					}
					num15++;
				}
			}
			if (num6 > 0)
			{
				using NativeArray<Entity> nativeArray6 = _thaadQuery.ToEntityArray(Allocator.Temp);
				for (int n = 0; n < nativeArray6.Length; n++)
				{
					Entity entity5 = nativeArray6[n];
					WarThaadInstallation componentData8 = EntityManager.GetComponentData<WarThaadInstallation>(entity5);
					num30 += math.max(0, componentData8.MissileAmmo);
					num31 += math.max(0, componentData8.MissileCapacity);
					num32 += math.max(0, componentData8.ConfirmedHits);
					switch (EntityManager.HasComponent<WarDefenseLogistics>(entity5) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity5).Status : DefenseLogisticsStatus.Operational)
					{
					case DefenseLogisticsStatus.Resupplying:
						num16++;
						break;
					default:
						if (componentData8.State != AdvancedDefenseState.Disabled && componentData8.MissileAmmo > 0)
						{
							num15++;
							break;
						}
						goto case DefenseLogisticsStatus.CrewShortage;
					case DefenseLogisticsStatus.CrewShortage:
					case DefenseLogisticsStatus.Disabled:
						num17++;
						break;
					}
				}
			}
			if (num7 > 0)
			{
				using NativeArray<Entity> nativeArray7 = _cramQuery.ToEntityArray(Allocator.Temp);
				for (int num39 = 0; num39 < nativeArray7.Length; num39++)
				{
					Entity entity6 = nativeArray7[num39];
					WarCramInstallation componentData9 = EntityManager.GetComponentData<WarCramInstallation>(entity6);
					num33 += math.max(0, componentData9.GunAmmo);
					num34 += math.max(0, componentData9.GunCapacity);
					num35 += math.max(0, componentData9.ConfirmedHits);
					switch (EntityManager.HasComponent<WarDefenseLogistics>(entity6) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity6).Status : DefenseLogisticsStatus.Operational)
					{
					case DefenseLogisticsStatus.Resupplying:
						num16++;
						break;
					default:
						if (componentData9.State != AdvancedDefenseState.Disabled && componentData9.GunAmmo > 0)
						{
							num15++;
							break;
						}
						goto case DefenseLogisticsStatus.CrewShortage;
					case DefenseLogisticsStatus.CrewShortage:
					case DefenseLogisticsStatus.Disabled:
						num17++;
						break;
					}
				}
			}
			if (num8 > 0)
			{
				using NativeArray<Entity> nativeArray8 = _msamQuery.ToEntityArray(Allocator.Temp);
				for (int num40 = 0; num40 < nativeArray8.Length; num40++)
				{
					Entity entity7 = nativeArray8[num40];
					WarMsamInstallation componentData10 = EntityManager.GetComponentData<WarMsamInstallation>(entity7);
					num36 += math.max(0, componentData10.MissileAmmo);
					num37 += math.max(0, componentData10.MissileCapacity);
					num38 += math.max(0, componentData10.ConfirmedHits);
					switch (EntityManager.HasComponent<WarDefenseLogistics>(entity7) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity7).Status : DefenseLogisticsStatus.Operational)
					{
					case DefenseLogisticsStatus.Resupplying:
						num16++;
						break;
					default:
						if (componentData10.State != AdvancedDefenseState.Disabled && componentData10.MissileAmmo > 0)
						{
							num15++;
							break;
						}
						goto case DefenseLogisticsStatus.CrewShortage;
					case DefenseLogisticsStatus.CrewShortage:
					case DefenseLogisticsStatus.Disabled:
						num17++;
						break;
					}
				}
			}
			float value19 = ((WarStatisticsSystem.LastWaveExpected > 0) ? math.clamp((float)WarStatisticsSystem.LastWaveDestroyed / (float)WarStatisticsSystem.LastWaveExpected * 100f, 0f, 100f) : 0f);
			int num41 = 0;
			int num42 = 0;
			int value20 = 0;
			if (!_statsQuery.IsEmptyIgnoreFilter)
			{
				WarStatistics componentData11 = EntityManager.GetComponentData<WarStatistics>(_statsQuery.GetSingletonEntity());
				num41 = math.max(0, componentData11.AllTimeDestroyed);
				num42 = math.max(0, componentData11.AllTimeEscaped);
				value20 = math.max(0, componentData11.AllTimeStrategicHits);
			}
			int num43 = num41 + num42;
			float value21 = ((num43 > 0) ? math.clamp((float)num41 / (float)num43 * 100f, 0f, 100f) : 0f);
			int value22 = 0;
			string value23 = "None";
			string value24 = "None";
			float value25 = 0f;
			float value26 = 0f;
			float value27 = 0f;
			float value28 = 0f;
			float3 float5 = float3.zero;
			RadarContact radarContact = default;
			if (num > 0)
			{
				using NativeArray<Entity> nativeArray9 = _threatQuery.ToEntityArray(Allocator.Temp);
				if (nativeArray9.Length > 0)
				{
					Entity entity8 = nativeArray9[0];
					WarThreat componentData12 = EntityManager.GetComponentData<WarThreat>(entity8);
					ThreatPosition componentData13 = EntityManager.GetComponentData<ThreatPosition>(entity8);
					ThreatMotion componentData14 = EntityManager.GetComponentData<ThreatMotion>(entity8);
					radarContact = EntityManager.GetComponentData<RadarContact>(entity8);
					value22 = componentData12.RuntimeId;
					string text = componentData12.ProfileId.ToString();
					if (!string.IsNullOrEmpty(text) && ThreatRegistry.TryGet(text, out var profile) && profile != null)
					{
						value24 = profile.DisplayName + " #" + value22;
					}
					else
					{
						value24 = ((componentData12.Kind != ThreatKind.Shahed || !EntityManager.HasComponent<ShahedThreat>(entity8)) ? (componentData12.Kind.ToString() + " #" + value22) : (ShahedSpawnService.GetDisplayName(EntityManager.GetComponentData<ShahedThreat>(entity8).Variant) + " #" + value22));
					}
					value23 = componentData12.State.ToString();
					value25 = componentData12.RadarSignature;
					value26 = componentData12.Durability;
					value27 = componentData14.Speed;
					value28 = componentData14.DistanceRemaining;
					float5 = componentData13.Value;
				}
			}
			int value29 = 0;
			string value30 = "None";
			int value31 = 0;
			int value32 = 0;
			int value33 = 0;
			int value34 = 0;
			if (num3 > 0)
			{
				using NativeArray<Entity> nativeArray10 = _gepardQuery.ToEntityArray(Allocator.Temp);
				if (nativeArray10.Length > 0)
				{
					WarGepardInstallation componentData15 = EntityManager.GetComponentData<WarGepardInstallation>(nativeArray10[0]);
					value29 = componentData15.RuntimeId;
					value30 = componentData15.State.ToString();
					value31 = componentData15.Ammo;
					value32 = componentData15.TargetRuntimeId;
					value33 = componentData15.BurstsFired;
					value34 = componentData15.ConfirmedHits;
				}
			}
			int value35 = 0;
			string value36 = "None";
			int value37 = 0;
			int value38 = 0;
			int value39 = 0;
			int value40 = 0;
			if (num4 > 0)
			{
				using NativeArray<Entity> nativeArray11 = _patriotQuery.ToEntityArray(Allocator.Temp);
				if (nativeArray11.Length > 0)
				{
					WarPatriotInstallation componentData16 = EntityManager.GetComponentData<WarPatriotInstallation>(nativeArray11[0]);
					value35 = componentData16.RuntimeId;
					value36 = componentData16.State.ToString();
					value37 = componentData16.Ammo;
					value38 = componentData16.TargetRuntimeId;
					value39 = componentData16.MissilesFired;
					value40 = componentData16.ConfirmedHits;
				}
			}
			string value41 = "None";
			int value42 = 0;
			int value43 = 0;
			int value44 = 0;
			int value45 = 0;
			int value46 = 0;
			int value47 = 0;
			if (num5 > 0)
			{
				using NativeArray<Entity> nativeArray12 = _pantsirQuery.ToEntityArray(Allocator.Temp);
				if (nativeArray12.Length > 0)
				{
					WarPantsirInstallation componentData17 = EntityManager.GetComponentData<WarPantsirInstallation>(nativeArray12[0]);
					value41 = componentData17.State.ToString();
					value42 = componentData17.MissileAmmo;
					value43 = componentData17.GunAmmo;
					value44 = componentData17.TargetRuntimeId;
					value45 = componentData17.MissilesFired;
					value46 = componentData17.GunBurstsFired;
					value47 = componentData17.ConfirmedHits;
				}
			}
			string value48 = "None";
			int value49 = 0;
			int value50 = 0;
			int value51 = 0;
			int value52 = 0;
			if (num6 > 0)
			{
				using NativeArray<Entity> nativeArray13 = _thaadQuery.ToEntityArray(Allocator.Temp);
				if (nativeArray13.Length > 0)
				{
					WarThaadInstallation componentData18 = EntityManager.GetComponentData<WarThaadInstallation>(nativeArray13[0]);
					value48 = componentData18.State.ToString();
					value49 = componentData18.MissileAmmo;
					value50 = componentData18.TargetRuntimeId;
					value51 = componentData18.MissilesFired;
					value52 = componentData18.ConfirmedHits;
				}
			}
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			int value53 = _radarOperationalCount;
			int value54 = _radarEquipmentCount;
			float value55 = _nominalRadarRange;
			float value56 = _effectiveRadarRange;
			string value57 = _radarAssetsJson;
			string value58 = "[]";
			string value59 = "[]";
			string value60 = "[]";
			float3 float6 = _radarSiteCenter;
			float3 float7 = _mapCenter;
			float value61 = _radarDisplayRange;
			bool flag7 = TryGetSavePreferences(out var city2, out var preferences2);
			if (flag7)
			{
				_uiReadyPublished = true;
			}
			StrategicWorldRuntimeState strategicWorldRuntimeState = default;
			bool flag8 = flag7 && city2 != Entity.Null && EntityManager.Exists(city2) && EntityManager.HasComponent<StrategicWorldRuntimeState>(city2);
			if (flag8)
			{
				strategicWorldRuntimeState = EntityManager.GetComponentData<StrategicWorldRuntimeState>(city2);
			}
			StrategicWorldRuntimeAuxState strategicWorldRuntimeAuxState = default;
			bool flag9 = flag7 && city2 != Entity.Null && EntityManager.Exists(city2) && EntityManager.HasComponent<StrategicWorldRuntimeAuxState>(city2);
			if (flag9)
			{
				strategicWorldRuntimeAuxState = EntityManager.GetComponentData<StrategicWorldRuntimeAuxState>(city2);
			}
			StrategicEventLogState strategicEventLogState = default;
			Entity entity9 = ((flag7 && city2 != Entity.Null && EntityManager.Exists(city2)) ? StrategicEventLogService.Find(EntityManager, city2) : Entity.Null);
			bool flag10 = entity9 != Entity.Null;
			if (flag10)
			{
				strategicEventLogState = EntityManager.GetComponentData<StrategicEventLogState>(entity9);
			}
			long currentMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
			string value62 = string.Empty;
			if (_warRoomOpen && _activeUiPage == 6 && currentMinuteKey > 0)
			{
				try
				{
					value62 = new DateTime(currentMinuteKey * 600000000).ToString("dd MMM yyyy  HH:mm", CultureInfo.InvariantCulture).ToUpperInvariant();
				}
				catch
				{
					value62 = string.Empty;
				}
			}
			if (flag7 && preferences2.StrategicSetupCompleted != 0 && preferences2.StrategicWorldEpochMinute <= 0 && currentMinuteKey > 0)
			{
				preferences2.StrategicWorldEpochMinute = currentMinuteKey;
				SavePreferences(preferences2);
			}
			long num44 = ((flag8 && strategicWorldRuntimeState.Active != 0 && strategicWorldRuntimeState.ArrivalMinuteKey > currentMinuteKey) ? (strategicWorldRuntimeState.ArrivalMinuteKey - currentMinuteKey) : 0);
			float value63 = ((flag8 && strategicWorldRuntimeState.Active != 0 && strategicWorldRuntimeState.TravelMinutes > 0) ? math.saturate((float)(strategicWorldRuntimeState.TravelMinutes - num44) / (float)strategicWorldRuntimeState.TravelMinutes) : 0f);
			if (realtimeSinceStartup >= _nextStrategicDamageUiRefresh)
			{
				_nextStrategicDamageUiRefresh = realtimeSinceStartup + 1.5f;
				_strategicDamageSitesJson = BuildStrategicDamageSitesJson();
				_unarmedDefenseSitesJson = BuildUnarmedDefenseSitesJson();
				_defenseUnitStatsJson = BuildDefenseUnitStatsJson(out _selectedDefenseJson);
			}
			string value64 = _strategicDamageSitesJson;
			string value65 = _unarmedDefenseSitesJson;
			string value66 = _defenseUnitStatsJson;
			string value67 = _selectedDefenseJson;
			string waveHistoryJson = WarStatisticsSystem.GetWaveHistoryJson();
			StringBuilder stringBuilder = _mainJsonBuilder;
			stringBuilder.Clear();
			stringBuilder.Append('{');
			AppendString(stringBuilder, "version", "0.0.31.0");
			stringBuilder.Append(',');
			stringBuilder.Append("\"customChirpsAvailable\":").Append(CustomChirpsBridge.IsAvailable ? "true" : "false").Append(',');
			stringBuilder.Append("\"savePreferencesReady\":").Append(flag7 ? "true" : "false").Append(',');
			stringBuilder.Append("\"uiRecoveryEpoch\":").Append(_uiRecoveryEpoch).Append(',');
			stringBuilder.Append("\"uiSessionId\":").Append(_uiSessionId).Append(',');
			stringBuilder.Append("\"uiStateRevision\":").Append(_uiStateRevision).Append(',');
			stringBuilder.Append("\"uiResyncAck\":").Append(_uiResyncAck).Append(',');
			stringBuilder.Append("\"commandResearchMask\":").Append(flag7 ? (preferences2.CommandResearchMask & GroundResearch.CommandBits) : 0).Append(',');
			stringBuilder.Append("\"researchTimePercent\":").Append(flag7 ? preferences2.ResearchTimePercent : 100).Append(',');
			stringBuilder.Append("\"researchNow\":").Append(ResearchMinute).Append(',');
			stringBuilder.Append("\"defenseResearchBit\":").Append((!flag7) ? 0 : ((preferences2.DefenseResearchBit != 0) ? preferences2.DefenseResearchBit : ((preferences2.GroundResearchBit != 0) ? (GroundResearch.Pending | preferences2.GroundResearchBit) : 0))).Append(',');
			stringBuilder.Append("\"defenseResearchDue\":").Append((!flag7) ? 0 : ((preferences2.DefenseResearchBit != 0 || preferences2.GroundResearchBit != 0) ? preferences2.DefenseResearchDue : 0)).Append(',');
			stringBuilder.Append("\"groundResearchMask\":").Append(flag7 ? preferences2.GroundResearchMask : 0).Append(',');
			stringBuilder.Append("\"pendingCommandBit\":").Append(flag7 ? preferences2.CommandResearchPending : 0).Append(',');
			stringBuilder.Append("\"commandResearchDue\":").Append(flag7 ? preferences2.CommandResearchDue : 0).Append(',');
			stringBuilder.Append("\"acquisitionMask\":").Append(flag7 ? (preferences2.AcquisitionMask & 0x7FFFFFFF) : 0).Append(',');
			AppendGroundDefenseCounts(stringBuilder);
			stringBuilder.Append("\"strategicWorldEnabled\":").Append((flag7 && preferences2.StrategicWorldEnabled != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicSetupCompleted\":").Append((flag7 && preferences2.StrategicSetupCompleted != 0) ? "true" : "false").Append(',');
			AppendFloat(stringBuilder, "strategicCityLatitude", flag7 ? preferences2.StrategicCityLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicCityLongitude", flag7 ? preferences2.StrategicCityLongitude : 0f);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicGeographicNationCode\":").Append(flag7 ? preferences2.StrategicGeographicNationCode : 0).Append(',');
			stringBuilder.Append("\"strategicHomeNationCode\":").Append(flag7 ? preferences2.StrategicHomeNationCode : 0).Append(',');
			stringBuilder.Append("\"strategicCityState\":").Append((flag7 && preferences2.StrategicCityState != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicEnemySelectionMode\":").Append(flag7 ? preferences2.StrategicEnemySelectionMode : 0).Append(',');
			stringBuilder.Append("\"strategicEnemyRevealed\":").Append((flag7 && preferences2.StrategicEnemyRevealed != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicEnemyNationCode\":").Append((flag7 && (preferences2.StrategicEnemySelectionMode == 1 || preferences2.StrategicEnemyRevealed != 0)) ? preferences2.StrategicEnemyNationCode : 0).Append(',');
			stringBuilder.Append("\"strategicWorldLayerMask\":").Append(flag7 ? (preferences2.StrategicWorldLayerMask & 0x7FFF) : 30719).Append(',');
			stringBuilder.Append("\"strategicWorldPanelMask\":").Append(flag7 ? (preferences2.StrategicWorldPanelMask & 0xF) : 15).Append(',');
			stringBuilder.Append("\"strategicWorldEpochMinute\":").Append(flag7 ? preferences2.StrategicWorldEpochMinute : 0).Append(',');
			stringBuilder.Append("\"geopoliticsMode\":").Append(flag7 ? preferences2.GeopoliticsMode : 0).Append(',');
			stringBuilder.Append("\"strategicWorldViewMode\":").Append(flag7 ? preferences2.StrategicWorldViewMode : 0).Append(',');
			stringBuilder.Append("\"strategicMinuteKey\":").Append(currentMinuteKey).Append(',');
			AppendString(stringBuilder, "strategicClock", value62);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicAttackActive\":").Append((flag8 && strategicWorldRuntimeState.Active != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicAttackId\":").Append(flag8 ? strategicWorldRuntimeState.AttackId : 0).Append(',');
			AppendString(stringBuilder, "strategicAttackPackageId", flag8 ? strategicWorldRuntimeState.PackageId.ToString() : string.Empty);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "strategicAttackDisplay", flag8 ? strategicWorldRuntimeState.PackageDisplay.ToString() : string.Empty);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicAttackOriginNationCode\":").Append(flag8 ? strategicWorldRuntimeState.OriginNationCode : 0).Append(',');
			stringBuilder.Append("\"strategicAttackLaunchMinuteKey\":").Append(flag8 ? strategicWorldRuntimeState.LaunchMinuteKey : 0).Append(',');
			stringBuilder.Append("\"strategicAttackArrivalMinuteKey\":").Append(flag8 ? strategicWorldRuntimeState.ArrivalMinuteKey : 0).Append(',');
			stringBuilder.Append("\"strategicAttackTravelMinutes\":").Append(flag8 ? strategicWorldRuntimeState.TravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackDroneTravelMinutes\":").Append(flag8 ? strategicWorldRuntimeState.DroneTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackAircraftTravelMinutes\":").Append(flag8 ? strategicWorldRuntimeState.AircraftTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackCruiseTravelMinutes\":").Append(flag8 ? strategicWorldRuntimeState.CruiseTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackBallisticTravelMinutes\":").Append(flag8 ? strategicWorldRuntimeState.BallisticTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackHypersonicTravelMinutes\":").Append(flag8 ? strategicWorldRuntimeState.HypersonicTravelMinutes : 0).Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneOriginLat", flag8 ? strategicWorldRuntimeState.DroneOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneOriginLon", flag8 ? strategicWorldRuntimeState.DroneOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftOriginLat", flag8 ? strategicWorldRuntimeState.AircraftOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftOriginLon", flag8 ? strategicWorldRuntimeState.AircraftOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseOriginLat", flag8 ? strategicWorldRuntimeState.CruiseOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseOriginLon", flag8 ? strategicWorldRuntimeState.CruiseOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticOriginLat", flag8 ? strategicWorldRuntimeState.BallisticOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticOriginLon", flag8 ? strategicWorldRuntimeState.BallisticOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicOriginLat", flag8 ? strategicWorldRuntimeState.HypersonicOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicOriginLon", flag8 ? strategicWorldRuntimeState.HypersonicOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackTargetLat", flag8 ? strategicWorldRuntimeState.TargetLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackTargetLon", flag8 ? strategicWorldRuntimeState.TargetLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneDistanceKm", flag8 ? strategicWorldRuntimeState.DroneDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftDistanceKm", flag8 ? strategicWorldRuntimeState.AircraftDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseDistanceKm", flag8 ? strategicWorldRuntimeState.CruiseDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticDistanceKm", flag8 ? strategicWorldRuntimeState.BallisticDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicDistanceKm", flag8 ? strategicWorldRuntimeState.HypersonicDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneSpeedKmh", flag8 ? strategicWorldRuntimeState.DroneSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftSpeedKmh", flag8 ? strategicWorldRuntimeState.AircraftSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseSpeedKmh", flag8 ? strategicWorldRuntimeState.CruiseSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticSpeedKmh", flag8 ? strategicWorldRuntimeState.BallisticSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicSpeedKmh", flag8 ? strategicWorldRuntimeState.HypersonicSpeedKmh : 0f);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicAttackRemainingMinutes\":").Append(num44).Append(',');
			AppendFloat(stringBuilder, "strategicAttackProgress", value63);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicAttackDrones\":").Append(flag8 ? strategicWorldRuntimeState.Drones : 0).Append(',');
			stringBuilder.Append("\"strategicAttackAircraft\":").Append(flag8 ? strategicWorldRuntimeState.Aircraft : 0).Append(',');
			stringBuilder.Append("\"strategicAttackCruise\":").Append(flag8 ? strategicWorldRuntimeState.CruiseMissiles : 0).Append(',');
			stringBuilder.Append("\"strategicAttackBallistic\":").Append(flag8 ? strategicWorldRuntimeState.BallisticMissiles : 0).Append(',');
			stringBuilder.Append("\"strategicAttackHypersonic\":").Append(flag8 ? strategicWorldRuntimeState.Hypersonics : 0).Append(',');
			stringBuilder.Append("\"strategicAttackLocalDelivered\":").Append((flag9 && strategicWorldRuntimeAuxState.LocalDelivered != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicAttackTailUntilMinuteKey\":").Append(flag9 ? strategicWorldRuntimeAuxState.DisplayUntilMinuteKey : 0).Append(',');
			stringBuilder.Append("\"strategicAlliedAssistance\":").Append((flag9 && strategicWorldRuntimeAuxState.AlliedAssistanceActive != 0) ? "true" : "false").Append(',');
			AppendFloat(stringBuilder, "strategicDroneAttrition", flag9 ? strategicWorldRuntimeAuxState.DroneAttrition : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAircraftAttrition", flag9 ? strategicWorldRuntimeAuxState.AircraftAttrition : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicCruiseAttrition", flag9 ? strategicWorldRuntimeAuxState.CruiseAttrition : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicBallisticAttrition", flag9 ? strategicWorldRuntimeAuxState.BallisticAttrition : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicHypersonicAttrition", flag9 ? strategicWorldRuntimeAuxState.HypersonicAttrition : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicInterceptorLat", flag9 ? strategicWorldRuntimeAuxState.InterceptorLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicInterceptorLon", flag9 ? strategicWorldRuntimeAuxState.InterceptorLongitude : 0f);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "strategicEventLog", flag10 ? strategicEventLogState.Entries.ToString() : string.Empty);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "saveScopeKey", flag7 ? (city2.Index + ":" + city2.Version) : "none");
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "uiWindowX", preferences2.WindowX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "uiWindowY", preferences2.WindowY);
			stringBuilder.Append(',');
			stringBuilder.Append("\"uiActivePage\":").Append(_activeUiPage).Append(',');
			stringBuilder.Append("\"radarFilterMask\":").Append(preferences2.RadarFilterMask).Append(',');
			stringBuilder.Append("\"radarCenterMode\":").Append(preferences2.RadarCenterMode).Append(',');
			stringBuilder.Append("\"followRadarSelection\":").Append((preferences2.FollowRadarSelection != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"showNoRadarWarning\":").Append((preferences2.ShowNoRadarWarning != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"radarRefreshMode\":").Append(preferences2.RadarRefreshMode).Append(',');
			stringBuilder.Append("\"combatEffectsQuality\":").Append(preferences2.CombatEffectsQuality).Append(',');
			stringBuilder.Append("\"smokeQuality\":").Append(preferences2.SmokeQuality).Append(',');
			stringBuilder.Append("\"countermeasureQuality\":").Append(preferences2.CountermeasureQuality).Append(',');
			stringBuilder.Append("\"attackDirectionMask\":").Append(preferences2.AttackDirectionMask).Append(',');
			AppendFloat(stringBuilder, "threatScale", preferences2.ThreatScale);
			stringBuilder.Append(',');
			stringBuilder.Append("\"difficulty\":").Append(preferences2.Difficulty).Append(',');
			stringBuilder.Append("\"escalationMultiplierPercent\":").Append(preferences2.EscalationMultiplierPercent).Append(',');
			stringBuilder.Append("\"lowAmmoWarningPercent\":").Append(preferences2.LowAmmoWarningPercent).Append(',');
			stringBuilder.Append("\"sirenSelection\":").Append(preferences2.SirenSelection).Append(',');
			stringBuilder.Append("\"sirenVolumePercent\":").Append(preferences2.SirenVolumePercent).Append(',');
			AppendString(stringBuilder, "sirenSelectedLabel", WarSirenService.GetSelectedLabel(preferences2.SirenSelection));
			stringBuilder.Append(',');
			AppendString(stringBuilder, "sirenOptions", WarSirenService.GetOptionsJson());
			stringBuilder.Append(',');
			stringBuilder.Append("\"cityDamageEnabled\":").Append((preferences2.CityDamageEnabled != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"resupplyCostPercent\":").Append(preferences2.ResupplyCostPercent).Append(',');
			stringBuilder.Append("\"uiScalePercent\":").Append(preferences2.UiScalePercent).Append(',');
			stringBuilder.Append("\"tabletUiFramesEnabled\":").Append((preferences2.TabletUiFramesEnabled != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"uiLanguage\":").Append(preferences2.UiLanguage).Append(',');
			stringBuilder.Append("\"initialSetupCompleted\":").Append((preferences2.InitialSetupCompleted != 0) ? "true" : "false").Append(',');
			AppendFloat(stringBuilder, "initialSetupX", preferences2.InitialSetupX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "initialSetupY", preferences2.InitialSetupY);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "initialSetupW", preferences2.InitialSetupW);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "initialSetupH", preferences2.InitialSetupH);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "launcherX", preferences2.LauncherX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "launcherY", preferences2.LauncherY);
			stringBuilder.Append(',');
			stringBuilder.Append("\"quickPanelMask\":").Append(preferences2.QuickPanelMask).Append(',');
			AppendFloat(stringBuilder, "quickRadarX", preferences2.QuickRadarX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickRadarY", preferences2.QuickRadarY);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickRadarW", preferences2.QuickRadarW);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickRadarH", preferences2.QuickRadarH);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAlertsX", preferences2.QuickAlertsX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAlertsY", preferences2.QuickAlertsY);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAlertsW", preferences2.QuickAlertsW);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAlertsH", preferences2.QuickAlertsH);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickDefenseX", preferences2.QuickDefenseX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickDefenseY", preferences2.QuickDefenseY);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickDefenseW", preferences2.QuickDefenseW);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickDefenseH", preferences2.QuickDefenseH);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAttackX", preferences2.QuickAttackX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAttackY", preferences2.QuickAttackY);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAttackW", preferences2.QuickAttackW);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickAttackH", preferences2.QuickAttackH);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickUpkeepX", preferences2.QuickUpkeepX);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickUpkeepY", preferences2.QuickUpkeepY);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickUpkeepW", preferences2.QuickUpkeepW);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "quickUpkeepH", preferences2.QuickUpkeepH);
			stringBuilder.Append(',');
			stringBuilder.Append("\"activeThreats\":").Append(num).Append(',');
			stringBuilder.Append("\"activeRadars\":").Append(value53).Append(',');
			stringBuilder.Append("\"radarEquipmentTotal\":").Append(value54).Append(',');
			stringBuilder.Append("\"activeGepards\":").Append(num3).Append(',');
			stringBuilder.Append("\"activePatriots\":").Append(num4).Append(',');
			stringBuilder.Append("\"activePantsirs\":").Append(num5).Append(',');
			stringBuilder.Append("\"activeThaads\":").Append(num6).Append(',');
			stringBuilder.Append("\"activeCrams\":").Append(num7).Append(',');
			stringBuilder.Append("\"activeMsams\":").Append(num8).Append(',');
			stringBuilder.Append("\"warRoomDefenseTotal\":").Append(value18).Append(',');
			stringBuilder.Append("\"warRoomDefenseArmed\":").Append(num15).Append(',');
			stringBuilder.Append("\"warRoomDefenseResupplying\":").Append(num16).Append(',');
			stringBuilder.Append("\"warRoomDefenseUnarmed\":").Append(num17).Append(',');
			AppendFloat(stringBuilder, "warRoomInterceptRate", value19);
			stringBuilder.Append(',');
			stringBuilder.Append("\"defenseRadarTotal\":").Append(num2).Append(',');
			stringBuilder.Append("\"defenseRadarOnline\":").Append(num18).Append(',');
			stringBuilder.Append("\"defenseGepardAmmo\":").Append(num19).Append(',');
			stringBuilder.Append("\"defenseGepardCapacity\":").Append(num20).Append(',');
			stringBuilder.Append("\"defenseGepardHits\":").Append(num21).Append(',');
			stringBuilder.Append("\"defensePatriotAmmo\":").Append(num22).Append(',');
			stringBuilder.Append("\"defensePatriotCapacity\":").Append(num23).Append(',');
			stringBuilder.Append("\"defensePatriotHits\":").Append(num24).Append(',');
			stringBuilder.Append("\"defensePantsirMissileAmmo\":").Append(num25).Append(',');
			stringBuilder.Append("\"defensePantsirMissileCapacity\":").Append(num26).Append(',');
			stringBuilder.Append("\"defensePantsirGunAmmo\":").Append(num27).Append(',');
			stringBuilder.Append("\"defensePantsirGunCapacity\":").Append(num28).Append(',');
			stringBuilder.Append("\"defensePantsirHits\":").Append(num29).Append(',');
			stringBuilder.Append("\"defenseThaadAmmo\":").Append(num30).Append(',');
			stringBuilder.Append("\"defenseThaadCapacity\":").Append(num31).Append(',');
			stringBuilder.Append("\"defenseThaadHits\":").Append(num32).Append(',');
			stringBuilder.Append("\"defenseCramAmmo\":").Append(num33).Append(',');
			stringBuilder.Append("\"defenseCramCapacity\":").Append(num34).Append(',');
			stringBuilder.Append("\"defenseCramHits\":").Append(num35).Append(',');
			stringBuilder.Append("\"defenseMsamAmmo\":").Append(num36).Append(',');
			stringBuilder.Append("\"defenseMsamCapacity\":").Append(num37).Append(',');
			stringBuilder.Append("\"defenseMsamHits\":").Append(num38).Append(',');
			stringBuilder.Append("\"defenseAllTimeIntercepts\":").Append(num41).Append(',');
			stringBuilder.Append("\"defenseAllTimeEscaped\":").Append(num42).Append(',');
			stringBuilder.Append("\"defenseAllTimeStrategicHits\":").Append(value20).Append(',');
			AppendFloat(stringBuilder, "defenseAllTimeInterceptRate", value21);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "defenseLongestResupplyRemaining", num12);
			stringBuilder.Append(',');
			stringBuilder.Append("\"defenseMissilesLaunched\":").Append(DefenseStatisticsLedger.MissilesLaunched).Append(',');
			stringBuilder.Append("\"defenseGunRoundsFired\":").Append(DefenseStatisticsLedger.GunRoundsFired).Append(',');
			stringBuilder.Append("\"defenseAmmunitionSpent\":").Append(DefenseStatisticsLedger.AmmunitionSpent).Append(',');
			stringBuilder.Append("\"defenseMoneySpentOnResupply\":").Append(DefenseStatisticsLedger.MoneySpentOnResupply).Append(',');
			stringBuilder.Append("\"defenseAircraftDestroyed\":").Append(DefenseStatisticsLedger.AircraftDestroyed).Append(',');
			AppendString(stringBuilder, "defenseUnitStats", value66);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "selectedDefense", value67);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "waveHistory", waveHistoryJson);
			stringBuilder.Append(',');
			stringBuilder.Append("\"lastSpawnId\":").Append(_lastSpawnId).Append(',');
			stringBuilder.Append("\"lastRadarId\":").Append(_lastRadarId).Append(',');
			stringBuilder.Append("\"lastGepardId\":").Append(_lastGepardId).Append(',');
			stringBuilder.Append("\"lastPatriotId\":").Append(_lastPatriotId).Append(',');
			stringBuilder.Append("\"lastPantsirId\":").Append(_lastPantsirId).Append(',');
			stringBuilder.Append("\"lastThaadId\":").Append(_lastThaadId).Append(',');
			AppendString(stringBuilder, "lastAction", _lastAction);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "logPath", WarLog.DisplayPath);
			stringBuilder.Append(',');
			stringBuilder.Append("\"focusId\":").Append(value22).Append(',');
			AppendString(stringBuilder, "focusName", value24);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "focusState", value23);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "focusSpeed", value27);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "focusDistance", value28);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarSignature", value25);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "focusDurability", value26);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "contactState", radarContact.State.ToString());
			stringBuilder.Append(',');
			stringBuilder.Append("\"contactRadarId\":").Append(radarContact.RadarRuntimeId).Append(',');
			AppendFloat(stringBuilder, "contactDistance", radarContact.Distance);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "trackQuality", radarContact.TrackQuality * 100f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "nominalRadarRange", value55);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "effectiveRadarRange", value56);
			stringBuilder.Append(',');
			stringBuilder.Append("\"model136Ready\":").Append(ShahedVisualSystem.Shahed136Ready ? "true" : "false").Append(',');
			stringBuilder.Append("\"model238Ready\":").Append(ShahedVisualSystem.Shahed238Ready ? "true" : "false").Append(',');
			stringBuilder.Append("\"patriotModelReady\":").Append(PatriotVisualSystem.Ready ? "true" : "false").Append(',');
			stringBuilder.Append("\"a10ModelReady\":").Append(A10VisualSystem.ExternalA10Ready ? "true" : "false").Append(',');
			stringBuilder.Append("\"pantsirModelReady\":").Append(AdvancedDefenseVisualSystem.PantsirReady ? "true" : "false").Append(',');
			stringBuilder.Append("\"thaadModelReady\":").Append(AdvancedDefenseVisualSystem.ThaadReady ? "true" : "false").Append(',');
			stringBuilder.Append("\"hypersonicModelReady\":").Append(MissileThreatVisualSystem.ExternalHypersonicReady ? "true" : "false").Append(',');
			AppendString(stringBuilder, "activePackage", AttackWaveSystem.ActivePackageDisplay);
			stringBuilder.Append(',');
			stringBuilder.Append("\"pendingWaveSpawns\":").Append(AttackWaveSystem.PendingSpawnCount).Append(',');
			stringBuilder.Append("\"activeWaveGroup\":").Append(AttackWaveSystem.ActiveGroupIndex).Append(',');
			stringBuilder.Append("\"plannedWaveGroups\":").Append(AttackWaveSystem.PlannedGroupCount).Append(',');
			stringBuilder.Append("\"autoDirector\":").Append(flag ? "true" : "false").Append(',');
			AppendString(stringBuilder, "warPhase", value2);
			stringBuilder.Append(',');
			stringBuilder.Append("\"activeAttack\":").Append(flag2 ? "true" : "false").Append(',');
			AppendFloat(stringBuilder, "warIntensity", num9 * 100f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "directorNextAttack", value);
			stringBuilder.Append(',');
			stringBuilder.Append("\"cityPopulation\":").Append(num10).Append(',');
			AppendString(stringBuilder, "campaignStage", value4);
			stringBuilder.Append(',');
			stringBuilder.Append("\"automaticWaves\":").Append(value3).Append(',');
			stringBuilder.Append("\"strategicTargetsCached\":").Append(StrategicTargetingSystem.CachedTargetCount).Append(',');
			stringBuilder.Append("\"cityTargets\":").Append(StrategicTargetingSystem.CachedVanillaTargetCount).Append(',');
			AppendString(stringBuilder, "lastStrategicTarget", StrategicTargetingSystem.LastSelectedTargetName);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicDamagedAssets\":").Append(StrategicDamageRepairSystem.DamagedAssets).Append(',');
			stringBuilder.Append("\"strategicCriticalAssets\":").Append(StrategicDamageRepairSystem.CriticalAssets).Append(',');
			stringBuilder.Append("\"strategicDestroyedAssets\":").Append(StrategicDamageRepairSystem.DestroyedAssets).Append(',');
			stringBuilder.Append("\"strategicAssetsUnderRepair\":").Append(StrategicDamageRepairSystem.AssetsUnderRepair).Append(',');
			AppendString(stringBuilder, "strategicDamageSites", value64);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "unarmedDefenseSites", value65);
			stringBuilder.Append(',');
			stringBuilder.Append("\"cityDisruptionScore\":").Append(StrategicDamageRepairSystem.CityDisruptionScore).Append(',');
			stringBuilder.Append("\"offlinePowerAssets\":").Append(StrategicDamageRepairSystem.OfflinePowerAssets).Append(',');
			stringBuilder.Append("\"offlineWaterAssets\":").Append(StrategicDamageRepairSystem.OfflineWaterAssets).Append(',');
			stringBuilder.Append("\"offlineMedicalAssets\":").Append(StrategicDamageRepairSystem.OfflineMedicalAssets).Append(',');
			stringBuilder.Append("\"offlineEmergencyAssets\":").Append(StrategicDamageRepairSystem.OfflineEmergencyServiceAssets).Append(',');
			stringBuilder.Append("\"offlineTransportAssets\":").Append(StrategicDamageRepairSystem.OfflineTransportAssets).Append(',');
			stringBuilder.Append("\"offlineRadarAssets\":").Append(StrategicDamageRepairSystem.OfflineRadarAssets).Append(',');
			stringBuilder.Append("\"offlineAirDefenseAssets\":").Append(StrategicDamageRepairSystem.OfflineAirDefenseAssets).Append(',');
			AppendString(stringBuilder, "lastStrategicDamage", StrategicDamageService.LastDamageSummary);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "lastStrategicRepair", StrategicDamageService.LastRepairSummary);
			stringBuilder.Append(',');
			stringBuilder.Append("\"civilianCasualties\":").Append(WarCasualtyLedger.CivilianCasualties).Append(',');
			stringBuilder.Append("\"militaryCasualties\":").Append(WarCasualtyLedger.MilitaryCasualties).Append(',');
			stringBuilder.Append("\"nativeCasualties\":").Append(WarCasualtyLedger.CivilianCasualties + WarCasualtyLedger.MilitaryCasualties).Append(',');
			stringBuilder.Append("\"nativeVehicleOccupantDeaths\":").Append(NativeImpactConsequencesSystem.TotalVehicleOccupantDeaths).Append(',');
			stringBuilder.Append("\"nativePedestrianDeaths\":").Append(NativeImpactConsequencesSystem.TotalPedestrianDeaths).Append(',');
			stringBuilder.Append("\"nativeVehicleAccidents\":").Append(NativeImpactConsequencesSystem.TotalNativeVehicleAccidents).Append(',');
			stringBuilder.Append("\"nativeVehiclesAffected\":").Append(NativeImpactConsequencesSystem.TotalVehiclesAffected).Append(',');
			stringBuilder.Append("\"nativeFireRequests\":").Append(NativeImpactConsequencesSystem.TotalNativeFireRequests).Append(',');
			AppendString(stringBuilder, "lastNativeConsequence", NativeImpactConsequencesSystem.LastConsequenceSummary);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "radarAssets", value57);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "radarTracks", value58);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "radarTargets", value59);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "radarCivilianTracks", value60);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarCenterX", float6.x);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarCenterY", float6.y);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarCenterZ", float6.z);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarSiteCenterX", float6.x);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarSiteCenterY", float6.y);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarSiteCenterZ", float6.z);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "mapCenterX", float7.x);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "mapCenterY", float7.y);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "mapCenterZ", float7.z);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarDisplayRange", value61);
			stringBuilder.Append(',');
			stringBuilder.Append("\"militaryFunds\":").Append(value5).Append(',');
			AppendString(stringBuilder, "economyMode", warEconomyMode.ToString());
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "militaryTaxAllocationPercent", value11);
			stringBuilder.Append(',');
			stringBuilder.Append("\"cityTreasuryBridgeReady\":").Append(flag4 ? "true" : "false").Append(',');
			stringBuilder.Append("\"cityTreasury\":").Append(value12).Append(',');
			stringBuilder.Append("\"lastObservedTaxRevenue\":").Append(value13).Append(',');
			stringBuilder.Append("\"currentMonthlyMilitaryTaxAllocation\":").Append(value14).Append(',');
			stringBuilder.Append("\"nativeMilitaryUpkeepMonthly\":").Append(num13).Append(',');
			stringBuilder.Append("\"nativeUpkeepBridgeReady\":").Append(flag5 ? "true" : "false").Append(',');
			long value68 = ((warEconomyMode == WarEconomyMode.Integrated) ? num13 : 0);
			stringBuilder.Append("\"militaryFundsMonthlyTrend\":").Append(value68).Append(',');
			stringBuilder.Append("\"lastMilitaryTaxTransfer\":").Append(value15).Append(',');
			stringBuilder.Append("\"totalMilitaryTaxAllocated\":").Append(value16).Append(',');
			stringBuilder.Append("\"taxTelemetryReady\":").Append(flag6 ? "true" : "false").Append(',');
			stringBuilder.Append("\"nationalDefenseSupport\":").Append(value17).Append(',');
			AppendFloat(stringBuilder, "defenseSupportMultiplier", (warEconomyMode == WarEconomyMode.Independent) ? 5f : 1f);
			stringBuilder.Append(',');
			stringBuilder.Append("\"totalManpower\":").Append(value6).Append(',');
			stringBuilder.Append("\"assignedManpower\":").Append(value7).Append(',');
			stringBuilder.Append("\"autoResupply\":").Append(flag3 ? "true" : "false").Append(',');
			stringBuilder.Append("\"activeResupplies\":").Append(value8).Append(',');
			stringBuilder.Append("\"completedResupplies\":").Append(value9).Append(',');
			stringBuilder.Append("\"estimatedMonthlyResupplyCost\":").Append(num11).Append(',');
			stringBuilder.Append("\"lastWaveReward\":").Append(value10).Append(',');
			stringBuilder.Append("\"lastWave\":").Append(WarStatisticsSystem.LastWaveNumber).Append(',');
			stringBuilder.Append("\"lastWaveExpected\":").Append(WarStatisticsSystem.LastWaveExpected).Append(',');
			stringBuilder.Append("\"lastWaveDestroyed\":").Append(WarStatisticsSystem.LastWaveDestroyed).Append(',');
			stringBuilder.Append("\"lastWaveEscaped\":").Append(WarStatisticsSystem.LastWaveEscaped).Append(',');
			stringBuilder.Append("\"lastWaveStrategicHits\":").Append(WarStatisticsSystem.LastWaveStrategicHits).Append(',');
			stringBuilder.Append("\"lastDefenseRating\":").Append(WarStatisticsSystem.LastWaveDefenseRating).Append(',');
			stringBuilder.Append("\"gepardId\":").Append(value29).Append(',');
			AppendString(stringBuilder, "gepardState", value30);
			stringBuilder.Append(',');
			stringBuilder.Append("\"gepardAmmo\":").Append(value31).Append(',');
			stringBuilder.Append("\"gepardTargetId\":").Append(value32).Append(',');
			stringBuilder.Append("\"gepardBursts\":").Append(value33).Append(',');
			stringBuilder.Append("\"gepardHits\":").Append(value34).Append(',');
			stringBuilder.Append("\"patriotId\":").Append(value35).Append(',');
			AppendString(stringBuilder, "patriotState", value36);
			stringBuilder.Append(',');
			stringBuilder.Append("\"patriotAmmo\":").Append(value37).Append(',');
			stringBuilder.Append("\"patriotTargetId\":").Append(value38).Append(',');
			stringBuilder.Append("\"patriotMissiles\":").Append(value39).Append(',');
			stringBuilder.Append("\"patriotHits\":").Append(value40).Append(',');
			AppendString(stringBuilder, "pantsirState", value41);
			stringBuilder.Append(',');
			stringBuilder.Append("\"pantsirTargetId\":").Append(value44).Append(',');
			stringBuilder.Append("\"pantsirMissileAmmo\":").Append(value42).Append(',');
			stringBuilder.Append("\"pantsirGunAmmo\":").Append(value43).Append(',');
			stringBuilder.Append("\"pantsirLaunches\":").Append(value45).Append(',');
			stringBuilder.Append("\"pantsirBursts\":").Append(value46).Append(',');
			stringBuilder.Append("\"pantsirHits\":").Append(value47).Append(',');
			AppendString(stringBuilder, "thaadState", value48);
			stringBuilder.Append(',');
			stringBuilder.Append("\"thaadTargetId\":").Append(value50).Append(',');
			stringBuilder.Append("\"thaadAmmo\":").Append(value49).Append(',');
			stringBuilder.Append("\"thaadLaunches\":").Append(value51).Append(',');
			stringBuilder.Append("\"thaadHits\":").Append(value52).Append(',');
			int value69 = ((!_patriotMissileQuery.IsEmptyIgnoreFilter) ? _patriotMissileQuery.CalculateEntityCount() : 0) + ((!_advancedSamMissileQuery.IsEmptyIgnoreFilter) ? _advancedSamMissileQuery.CalculateEntityCount() : 0);
			stringBuilder.Append("\"activeInterceptors\":").Append(value69).Append(',');
			stringBuilder.Append("\"x\":").Append(UiJsonText.Number(float5.x)).Append(',');
			stringBuilder.Append("\"y\":").Append(UiJsonText.Number(float5.y)).Append(',');
			stringBuilder.Append("\"z\":").Append(UiJsonText.Number(float5.z));
			stringBuilder.Append('}');
			string text2 = stringBuilder.ToString();
			if (text2 != _json)
			{
				_json = text2;
				if (_binding != null)
				{
					_binding.Update();
				}
			}
		}

		private void BootstrapThreatActivityForCity()
		{
			UiTelemetryRevision.ResetThreatActivity();
			if (_threatQuery.IsEmptyIgnoreFilter)
			{
				return;
			}
			using (NativeArray<Entity> nativeArray = _threatQuery.ToEntityArray(Allocator.Temp))
			{
				for (int i = 0; i < nativeArray.Length; i++)
				{
					Entity entity = nativeArray[i];
					if (!(entity == Entity.Null) && EntityManager.Exists(entity) && EntityManager.HasComponent<WarThreat>(entity))
					{
						WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
						if (componentData.State != ThreatFlightState.Destroyed && componentData.State != ThreatFlightState.Escaped)
						{
							UiTelemetryRevision.RegisterExistingThreat(componentData.RuntimeId);
						}
					}
				}
			}
			UiTelemetryRevision.MarkAlerts();
		}

		private void BootstrapRadarThreatRegistryOnce()
		{
			if (_radarRegistryBootstrapped)
			{
				return;
			}
			_radarRegistryBootstrapped = true;
			if (_threatQuery.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _threatQuery.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				RadarUiTrackRegistry.Register(nativeArray[i]);
			}
		}

		private void RefreshRadarPipeline(float now)
		{
			BootstrapRadarThreatRegistryOnce();
			int revision = DefenseTopologyRevision.Revision;
			if (revision != _lastDefenseTopologyRevision || _radarStaticSeq == 0)
			{
				_lastDefenseTopologyRevision = revision;
				RefreshRadarEnvironmentSnapshot(1f);
				PublishRadarStaticState();
			}
			if (_radarCivilianFilterEnabled && now >= _nextCivilianRegistryRefresh)
			{
				_nextCivilianRegistryRefresh = now + 12f;
				RefreshCivilianRadarRegistry();
			}
			else if (!_radarCivilianFilterEnabled && _civilianRadarEntities.Count > 0)
			{
				_civilianRadarEntities.Clear();
				_civilianRadarLabels.Clear();
				_civilianRadarClasses.Clear();
			}
			if (RadarUiTrackRegistry.Count == 0 && (!_radarCivilianFilterEnabled || _civilianRadarEntities.Count == 0))
			{
				if (_radarFrameJson != "{\"tracks\":[],\"targets\":[],\"civilians\":[]}")
				{
					_radarFrameJson = "{\"tracks\":[],\"targets\":[],\"civilians\":[]}";
					if (_radarFrameBinding != null)
					{
						_radarFrameBinding.Update();
					}
				}
				string text = _radarOperationalCount + "|0|0|0|0|" + _radarAssetCount;
				if (text != _lastRadarSummarySignature)
				{
					_lastRadarSummarySignature = text;
					_radarSummaryJson = "{\"activeRadars\":" + _radarOperationalCount + ",\"hostile\":0,\"unknown\":0,\"civilian\":0,\"targets\":0,\"assets\":" + _radarAssetCount + "}";
					if (_radarSummaryBinding != null)
					{
						_radarSummaryBinding.Update();
					}
				}
			}
			else
			{
				PublishRadarFrame();
			}
		}

		private void PublishRadarStaticState()
		{
			_radarStaticSeq++;
			StringBuilder stringBuilder = _radarStaticBuilder;
			stringBuilder.Clear();
			stringBuilder.Append('{');
			stringBuilder.Append("\"seq\":").Append(_radarStaticSeq).Append(',');
			stringBuilder.Append("\"activeRadars\":").Append(_radarOperationalCount).Append(',');
			stringBuilder.Append("\"radarEquipmentTotal\":").Append(_radarEquipmentCount).Append(',');
			AppendFloat(stringBuilder, "radarSiteCenterX", _radarSiteCenter.x);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarSiteCenterY", _radarSiteCenter.y);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarSiteCenterZ", _radarSiteCenter.z);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "mapCenterX", _mapCenter.x);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "mapCenterY", _mapCenter.y);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "mapCenterZ", _mapCenter.z);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "radarDisplayRange", _radarDisplayRange);
			stringBuilder.Append(',');
			stringBuilder.Append("\"assets\":").Append(string.IsNullOrEmpty(_radarAssetsJson) ? "[]" : _radarAssetsJson);
			stringBuilder.Append('}');
			string text = stringBuilder.ToString();
			if (text != _radarStaticJson)
			{
				_radarStaticJson = text;
				if (_radarStaticBinding != null)
				{
					_radarStaticBinding.Update();
				}
			}
		}

		private void PublishRadarFrame()
		{
			RadarUiTrackRegistry.CopyTo(_radarThreatEntities);
			_radarThreatRemove.Clear();
			StringBuilder stringBuilder = _radarTracksBuilder;
			stringBuilder.Clear();
			StringBuilder stringBuilder2 = _radarTargetsBuilder;
			stringBuilder2.Clear();
			stringBuilder.Append('[');
			stringBuilder2.Append('[');
			bool flag = true;
			bool flag2 = true;
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			for (int i = 0; i < _radarThreatEntities.Count; i++)
			{
				Entity entity = _radarThreatEntities[i];
				if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<WarThreat>(entity) || !EntityManager.HasComponent<ThreatPosition>(entity) || !EntityManager.HasComponent<RadarContact>(entity))
				{
					_radarThreatRemove.Add(entity);
					continue;
				}
				WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
				if (componentData.State == ThreatFlightState.Destroyed || componentData.State == ThreatFlightState.Escaped)
				{
					_radarThreatRemove.Add(entity);
					continue;
				}
				RadarContact componentData2 = EntityManager.GetComponentData<RadarContact>(entity);
				if (_radarOperationalCount <= 0 || componentData2.State == RadarContactState.Unknown)
				{
					continue;
				}
				float3 value = EntityManager.GetComponentData<ThreatPosition>(entity).Value;
				if (!_radarTrackClasses.TryGetValue(entity, out var value2))
				{
					value2 = ThreatClassLabel(componentData.Class);
					_radarTrackClasses[entity] = value2;
				}
				if (!_radarTrackLabels.TryGetValue(entity, out var value3))
				{
					string text = componentData.ProfileId.ToString();
					value3 = value2 + " #" + componentData.RuntimeId;
					if (!string.IsNullOrEmpty(text) && ThreatRegistry.TryGet(text, out var profile) && profile != null && !string.IsNullOrEmpty(profile.DisplayName))
					{
						value3 = profile.DisplayName + " #" + componentData.RuntimeId;
					}
					_radarTrackLabels[entity] = value3;
				}
				string text2 = ((componentData.Class == ThreatClass.Aircraft && componentData2.State != RadarContactState.Classified && componentData2.State != RadarContactState.Engageable) ? "unknown" : "hostile");
				if (text2 == "unknown")
				{
					num2++;
				}
				else
				{
					num++;
				}
				if (!flag)
				{
					stringBuilder.Append(',');
				}
				flag = false;
				stringBuilder.Append('{');
				AppendString(stringBuilder, "kind", text2);
				stringBuilder.Append(',');
				AppendString(stringBuilder, "class", value2);
				stringBuilder.Append(',');
				stringBuilder.Append("\"id\":").Append(componentData.RuntimeId).Append(',');
				stringBuilder.Append("\"entityIndex\":").Append(entity.Index).Append(',');
				stringBuilder.Append("\"entityVersion\":").Append(entity.Version).Append(',');
				stringBuilder.Append("\"nativeFocus\":0,");
				AppendString(stringBuilder, "label", value3);
				stringBuilder.Append(',');
				AppendString(stringBuilder, "state", componentData2.State.ToString());
				stringBuilder.Append(',');
				AppendFloat(stringBuilder, "x", value.x);
				stringBuilder.Append(',');
				AppendFloat(stringBuilder, "y", value.y);
				stringBuilder.Append(',');
				AppendFloat(stringBuilder, "z", value.z);
				stringBuilder.Append('}');
				if (!EntityManager.HasComponent<WarStrategicTargetAssignment>(entity))
				{
					continue;
				}
				WarStrategicTargetAssignment componentData3 = EntityManager.GetComponentData<WarStrategicTargetAssignment>(entity);
				if (componentData3.Target != Entity.Null)
				{
					if (!flag2)
					{
						stringBuilder2.Append(',');
					}
					flag2 = false;
					num3++;
					stringBuilder2.Append('{');
					stringBuilder2.Append("\"threatId\":").Append(componentData.RuntimeId).Append(',');
					stringBuilder2.Append("\"entityIndex\":").Append(componentData3.Target.Index).Append(',');
					stringBuilder2.Append("\"entityVersion\":").Append(componentData3.Target.Version).Append(',');
					stringBuilder2.Append("\"nativeFocus\":1,");
					AppendString(stringBuilder2, "name", componentData3.Name.ToString());
					stringBuilder2.Append(',');
					AppendFloat(stringBuilder2, "x", componentData3.Position.x);
					stringBuilder2.Append(',');
					AppendFloat(stringBuilder2, "y", componentData3.Position.y);
					stringBuilder2.Append(',');
					AppendFloat(stringBuilder2, "z", componentData3.Position.z);
					stringBuilder2.Append('}');
				}
			}
			stringBuilder.Append(']');
			stringBuilder2.Append(']');
			for (int j = 0; j < _radarThreatRemove.Count; j++)
			{
				Entity entity2 = _radarThreatRemove[j];
				RadarUiTrackRegistry.Remove(entity2);
				_radarTrackLabels.Remove(entity2);
				_radarTrackClasses.Remove(entity2);
			}
			StringBuilder stringBuilder3 = _radarCiviliansBuilder;
			stringBuilder3.Clear();
			stringBuilder3.Append('[');
			bool flag3 = true;
			int num4 = 0;
			if (_radarCivilianFilterEnabled && _radarOperationalCount > 0)
			{
				for (int k = 0; k < _civilianRadarEntities.Count; k++)
				{
					Entity entity3 = _civilianRadarEntities[k];
					if (entity3 == Entity.Null || !EntityManager.Exists(entity3) || !EntityManager.HasComponent<Game.Objects.Transform>(entity3))
					{
						continue;
					}
					float3 position = EntityManager.GetComponentData<Game.Objects.Transform>(entity3).m_Position;
					if (WithinAnyRadar(position, _radarPositions, _radarRanges))
					{
						if (!_civilianRadarClasses.TryGetValue(entity3, out var value4))
						{
							value4 = "Passenger Plane";
						}
						if (!_civilianRadarLabels.TryGetValue(entity3, out var value5))
						{
							value5 = value4;
						}
						if (!flag3)
						{
							stringBuilder3.Append(',');
						}
						flag3 = false;
						num4++;
						stringBuilder3.Append('{');
						AppendString(stringBuilder3, "kind", "civilian");
						stringBuilder3.Append(',');
						AppendString(stringBuilder3, "class", value4);
						stringBuilder3.Append(',');
						stringBuilder3.Append("\"id\":").Append(entity3.Index).Append(',');
						stringBuilder3.Append("\"entityIndex\":").Append(entity3.Index).Append(',');
						stringBuilder3.Append("\"entityVersion\":").Append(entity3.Version).Append(',');
						stringBuilder3.Append("\"nativeFocus\":1,");
						AppendString(stringBuilder3, "label", value5);
						stringBuilder3.Append(',');
						AppendFloat(stringBuilder3, "x", position.x);
						stringBuilder3.Append(',');
						AppendFloat(stringBuilder3, "y", position.y);
						stringBuilder3.Append(',');
						AppendFloat(stringBuilder3, "z", position.z);
						stringBuilder3.Append('}');
					}
				}
			}
			stringBuilder3.Append(']');
			StringBuilder stringBuilder4 = _radarFrameBuilder;
			stringBuilder4.Clear();
			stringBuilder4.Append('{');
			stringBuilder4.Append("\"tracks\":").Append(stringBuilder.ToString()).Append(',');
			stringBuilder4.Append("\"targets\":").Append(stringBuilder2.ToString()).Append(',');
			stringBuilder4.Append("\"civilians\":").Append(stringBuilder3.ToString());
			stringBuilder4.Append('}');
			string text3 = stringBuilder4.ToString();
			if (text3 != _radarFrameJson)
			{
				_radarFrameJson = text3;
				if (_radarFrameBinding != null)
				{
					_radarFrameBinding.Update();
				}
			}
			int num5 = _radarAssetCount;
			string text4 = _radarOperationalCount + "|" + num + "|" + num2 + "|" + num4 + "|" + num3 + "|" + num5;
			if (text4 != _lastRadarSummarySignature)
			{
				_lastRadarSummarySignature = text4;
				_radarSummaryJson = "{\"activeRadars\":" + _radarOperationalCount + ",\"hostile\":" + num + ",\"unknown\":" + num2 + ",\"civilian\":" + num4 + ",\"targets\":" + num3 + ",\"assets\":" + num5 + "}";
				if (_radarSummaryBinding != null)
				{
					_radarSummaryBinding.Update();
				}
			}
		}

		private void RefreshCivilianRadarRegistry()
		{
			_civilianRadarEntities.Clear();
			_civilianRadarLabels.Clear();
			_civilianRadarClasses.Clear();
			if (_nativeAircraftQuery.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _nativeAircraftQuery.ToEntityArray(Allocator.Temp);
			using NativeArray<PrefabRef> nativeArray2 = _nativeAircraftQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
			int num = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num; i++)
			{
				Entity entity = nativeArray[i];
				if (entity == Entity.Null || !EntityManager.Exists(entity) || !EntityManager.HasComponent<Game.Objects.Transform>(entity) || !WithinAnyRadar(EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position, _radarPositions, _radarRanges))
				{
					continue;
				}
				StrategicTargetingSystem.TryGetCachedPrefabName(nativeArray2[i].m_Prefab, out var name);
				int num2;
				int num3;
				if (!EntityManager.HasComponent<Helicopter>(entity))
				{
					if (!string.IsNullOrEmpty(name))
					{
						num2 = ((name.IndexOf("helicopter", StringComparison.OrdinalIgnoreCase) >= 0) ? 1 : 0);
						if (num2 != 0)
						{
							goto IL_014c;
						}
					}
					else
					{
						num2 = 0;
					}
					if (!string.IsNullOrEmpty(name))
					{
						num3 = ((name.IndexOf("cargo", StringComparison.OrdinalIgnoreCase) >= 0) ? 1 : 0);
						goto IL_014d;
					}
				}
				else
				{
					num2 = 1;
				}
				goto IL_014c;
				IL_014c:
				num3 = 0;
				goto IL_014d;
				IL_014d:
				bool flag = (byte)num3 != 0;
				string text;
				if (num2 != 0)
				{
					text = "Helicopter";
				}
				else
				{
					text = (flag ? "Cargo Plane" : "Passenger Plane");
				}
				_civilianRadarEntities.Add(entity);
				_civilianRadarClasses[entity] = text;
				_civilianRadarLabels[entity] = ((!string.IsNullOrEmpty(name)) ? name : text);
			}
		}

		private void RefreshQuickAlertsBinding()
		{
			int activeThreatCount = UiTelemetryRevision.ActiveThreatCount;
			GetQuickDefenseReadiness(out var _, out var resupplying, out var unarmed);
			string value = string.Empty;
			if (activeThreatCount > 0)
			{
				RadarUiTrackRegistry.CopyTo(_radarThreatEntities);
				for (int i = 0; i < _radarThreatEntities.Count; i++)
				{
					Entity entity = _radarThreatEntities[i];
					if (!(entity == Entity.Null) && EntityManager.Exists(entity) && EntityManager.HasComponent<WarThreat>(entity))
					{
						WarThreat componentData = EntityManager.GetComponentData<WarThreat>(entity);
						value = ThreatClassLabel(componentData.Class) + " #" + componentData.RuntimeId;
						break;
					}
				}
			}
			StringBuilder stringBuilder = new StringBuilder(192);
			stringBuilder.Append('{');
			stringBuilder.Append("\"activeThreats\":").Append(activeThreatCount).Append(',');
			stringBuilder.Append("\"warRoomDefenseUnarmed\":").Append(unarmed).Append(',');
			stringBuilder.Append("\"warRoomDefenseResupplying\":").Append(resupplying).Append(',');
			stringBuilder.Append("\"offlineRadarAssets\":").Append(StrategicDamageRepairSystem.OfflineRadarAssets).Append(',');
			stringBuilder.Append("\"strategicCriticalAssets\":").Append(StrategicDamageRepairSystem.CriticalAssets).Append(',');
			AppendString(stringBuilder, "focusName", value);
			stringBuilder.Append('}');
			string text = stringBuilder.ToString();
			if (text != _quickAlertsJson)
			{
				_quickAlertsJson = text;
				if (_quickAlertsBinding != null)
				{
					_quickAlertsBinding.Update();
				}
			}
		}

		private void RefreshQuickDefenseBinding()
		{
			int value = _gepardQuery.CalculateEntityCount() + _patriotQuery.CalculateEntityCount() + _pantsirQuery.CalculateEntityCount() + _thaadQuery.CalculateEntityCount() + _cramQuery.CalculateEntityCount() + _msamQuery.CalculateEntityCount();
			GetQuickDefenseReadiness(out var armed, out var resupplying, out var unarmed);
			int num = 0;
			int num2 = 0;
			if (!_statsQuery.IsEmptyIgnoreFilter)
			{
				WarStatistics componentData = EntityManager.GetComponentData<WarStatistics>(_statsQuery.GetSingletonEntity());
				num = math.max(0, componentData.AllTimeDestroyed);
				num2 = math.max(0, componentData.AllTimeEscaped);
			}
			float value2 = ((num + num2 > 0) ? ((float)num / (float)(num + num2) * 100f) : 0f);
			StringBuilder stringBuilder = new StringBuilder(160);
			stringBuilder.Append('{');
			stringBuilder.Append("\"warRoomDefenseTotal\":").Append(value).Append(',');
			stringBuilder.Append("\"warRoomDefenseArmed\":").Append(armed).Append(',');
			stringBuilder.Append("\"warRoomDefenseResupplying\":").Append(resupplying).Append(',');
			stringBuilder.Append("\"warRoomDefenseUnarmed\":").Append(unarmed).Append(',');
			AppendFloat(stringBuilder, "warRoomInterceptRate", value2);
			stringBuilder.Append('}');
			string text = stringBuilder.ToString();
			if (text != _quickDefenseJson)
			{
				_quickDefenseJson = text;
				if (_quickDefenseBinding != null)
				{
					_quickDefenseBinding.Update();
				}
			}
		}

		private void GetQuickDefenseReadiness(out int armed, out int resupplying, out int unarmed)
		{
			armed = 0;
			resupplying = 0;
			unarmed = 0;
			if (_logisticsQuery.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = _logisticsQuery.ToEntityArray(Allocator.Temp);
			using NativeArray<WarDefenseLogistics> nativeArray2 = _logisticsQuery.ToComponentDataArray<WarDefenseLogistics>(Allocator.Temp);
			int num = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num; i++)
			{
				Entity entity = nativeArray[i];
				WarDefenseLogistics warDefenseLogistics = nativeArray2[i];
				if (!EntityManager.HasComponent<WarRadarInstallation>(entity))
				{
					DefenseAmmoAdapter adapter;
					DefenseAmmoSnapshot snapshot;
					if (warDefenseLogistics.Status == DefenseLogisticsStatus.Resupplying)
					{
						resupplying++;
					}
					else if (warDefenseLogistics.Status == DefenseLogisticsStatus.Disabled || warDefenseLogistics.Status == DefenseLogisticsStatus.CrewShortage)
					{
						unarmed++;
					}
					else if (entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<WarDefenseIdentity>(entity) && DefenseAmmoAdapterRegistry.TryGet(EntityManager.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString(), out adapter) && adapter != null && adapter.Read(EntityManager, entity, out snapshot) && snapshot.HasAnyCapacity && snapshot.Primary <= 0 && snapshot.Secondary <= 0)
					{
						unarmed++;
					}
					else
					{
						armed++;
					}
				}
			}
		}

		private void RefreshLiveTelemetryBinding(bool refreshHeavy)
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			if (singletonEntity == Entity.Null || !EntityManager.Exists(singletonEntity))
			{
				return;
			}
			WarState componentData = EntityManager.GetComponentData<WarState>(singletonEntity);
			WarDirectorControl componentData2 = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
			WarLogisticsState warLogisticsState = (EntityManager.HasComponent<WarLogisticsState>(singletonEntity) ? EntityManager.GetComponentData<WarLogisticsState>(singletonEntity) : default(WarLogisticsState));
			int num = 0;
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			try
			{
				if (entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<Population>(entity))
				{
					num = math.max(0, EntityManager.GetComponentData<Population>(entity).m_Population);
				}
			}
			catch
			{
				num = 0;
			}
			string value;
			if (num < 1000)
			{
				value = "BuildUp";
			}
			else
			{
				value = ((num < 2500) ? "MinorIncursions" : "FullConflict");
			}
			GetQuickDefenseReadiness(out var armed, out var resupplying, out var unarmed);
			int value2 = ((!_gepardQuery.IsEmptyIgnoreFilter) ? _gepardQuery.CalculateEntityCount() : 0) + ((!_patriotQuery.IsEmptyIgnoreFilter) ? _patriotQuery.CalculateEntityCount() : 0) + ((!_pantsirQuery.IsEmptyIgnoreFilter) ? _pantsirQuery.CalculateEntityCount() : 0) + ((!_thaadQuery.IsEmptyIgnoreFilter) ? _thaadQuery.CalculateEntityCount() : 0) + ((!_cramQuery.IsEmptyIgnoreFilter) ? _cramQuery.CalculateEntityCount() : 0) + ((!_msamQuery.IsEmptyIgnoreFilter) ? _msamQuery.CalculateEntityCount() : 0);
			int num2 = ((!_radarQuery.IsEmptyIgnoreFilter) ? _radarQuery.CalculateEntityCount() : 0);
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			int num7 = 0;
			int num8 = 0;
			int num9 = 0;
			int num10 = 0;
			int num11 = 0;
			int num12 = 0;
			int num13 = 0;
			int num14 = 0;
			int num15 = 0;
			int num16 = 0;
			int num17 = 0;
			float num18 = 0f;
			if (num2 > 0)
			{
				using NativeArray<WarRadarInstallation> nativeArray = _radarQuery.ToComponentDataArray<WarRadarInstallation>(Allocator.Temp);
				for (int i = 0; i < nativeArray.Length; i++)
				{
					if (nativeArray[i].State == RadarState.Online)
					{
						num3++;
					}
				}
			}
			if (!_gepardQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarGepardInstallation> nativeArray2 = _gepardQuery.ToComponentDataArray<WarGepardInstallation>(Allocator.Temp);
				for (int j = 0; j < nativeArray2.Length; j++)
				{
					num4 += math.max(0, nativeArray2[j].Ammo);
					num5 += math.max(0, nativeArray2[j].MagazineCapacity);
				}
			}
			if (!_patriotQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarPatriotInstallation> nativeArray3 = _patriotQuery.ToComponentDataArray<WarPatriotInstallation>(Allocator.Temp);
				for (int k = 0; k < nativeArray3.Length; k++)
				{
					num6 += math.max(0, nativeArray3[k].Ammo);
					num7 += math.max(0, nativeArray3[k].MagazineCapacity);
				}
			}
			if (!_pantsirQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarPantsirInstallation> nativeArray4 = _pantsirQuery.ToComponentDataArray<WarPantsirInstallation>(Allocator.Temp);
				for (int l = 0; l < nativeArray4.Length; l++)
				{
					num8 += math.max(0, nativeArray4[l].MissileAmmo);
					num9 += math.max(0, nativeArray4[l].MissileCapacity);
					num10 += math.max(0, nativeArray4[l].GunAmmo);
					num11 += math.max(0, nativeArray4[l].GunCapacity);
				}
			}
			if (!_thaadQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarThaadInstallation> nativeArray5 = _thaadQuery.ToComponentDataArray<WarThaadInstallation>(Allocator.Temp);
				for (int m = 0; m < nativeArray5.Length; m++)
				{
					num12 += math.max(0, nativeArray5[m].MissileAmmo);
					num13 += math.max(0, nativeArray5[m].MissileCapacity);
				}
			}
			if (!_cramQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarCramInstallation> nativeArray6 = _cramQuery.ToComponentDataArray<WarCramInstallation>(Allocator.Temp);
				for (int n = 0; n < nativeArray6.Length; n++)
				{
					num14 += math.max(0, nativeArray6[n].GunAmmo);
					num15 += math.max(0, nativeArray6[n].GunCapacity);
				}
			}
			if (!_msamQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarMsamInstallation> nativeArray7 = _msamQuery.ToComponentDataArray<WarMsamInstallation>(Allocator.Temp);
				for (int num19 = 0; num19 < nativeArray7.Length; num19++)
				{
					num16 += math.max(0, nativeArray7[num19].MissileAmmo);
					num17 += math.max(0, nativeArray7[num19].MissileCapacity);
				}
			}
			if (!_logisticsQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<WarDefenseLogistics> nativeArray8 = _logisticsQuery.ToComponentDataArray<WarDefenseLogistics>(Allocator.Temp);
				for (int num20 = 0; num20 < nativeArray8.Length; num20++)
				{
					num18 = math.max(num18, nativeArray8[num20].ResupplyRemainingSeconds);
				}
			}
			int num21 = 0;
			int num22 = 0;
			int value3 = 0;
			if (!_statsQuery.IsEmptyIgnoreFilter)
			{
				WarStatistics componentData3 = EntityManager.GetComponentData<WarStatistics>(_statsQuery.GetSingletonEntity());
				num21 = math.max(0, componentData3.AllTimeDestroyed);
				num22 = math.max(0, componentData3.AllTimeEscaped);
				value3 = math.max(0, componentData3.AllTimeStrategicHits);
			}
			int num23 = num21 + num22;
			float value4 = ((num23 > 0) ? math.clamp((float)num21 / (float)num23 * 100f, 0f, 100f) : 0f);
			float realtimeSinceStartup = UnityEngine.Time.realtimeSinceStartup;
			if (refreshHeavy && realtimeSinceStartup >= _nextStrategicDamageUiRefresh)
			{
				_nextStrategicDamageUiRefresh = realtimeSinceStartup + 0.85f;
				_strategicDamageSitesJson = BuildStrategicDamageSitesJson();
				_unarmedDefenseSitesJson = BuildUnarmedDefenseSitesJson();
				_defenseUnitStatsJson = BuildDefenseUnitStatsJson(out _selectedDefenseJson);
			}
			StrategicWorldRuntimeState strategicWorldRuntimeState = default;
			StrategicWorldRuntimeAuxState strategicWorldRuntimeAuxState = default;
			bool flag = entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<StrategicWorldRuntimeState>(entity);
			bool flag2 = entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<StrategicWorldRuntimeAuxState>(entity);
			if (flag)
			{
				strategicWorldRuntimeState = EntityManager.GetComponentData<StrategicWorldRuntimeState>(entity);
			}
			if (flag2)
			{
				strategicWorldRuntimeAuxState = EntityManager.GetComponentData<StrategicWorldRuntimeAuxState>(entity);
			}
			long currentMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
			long value5 = ((flag && strategicWorldRuntimeState.Active != 0 && strategicWorldRuntimeState.ArrivalMinuteKey > currentMinuteKey) ? (strategicWorldRuntimeState.ArrivalMinuteKey - currentMinuteKey) : 0);
			StringBuilder stringBuilder = _liveTelemetryBuilder;
			stringBuilder.Clear();
			stringBuilder.Append('{');
			AppendString(stringBuilder, "warPhase", componentData.Phase.ToString());
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "warIntensity", componentData.Intensity * 100f);
			stringBuilder.Append(',');
			stringBuilder.Append("\"activeAttack\":").Append((componentData.ActiveAttack != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"autoDirector\":").Append((componentData2.Enabled != 0) ? "true" : "false").Append(',');
			AppendFloat(stringBuilder, "directorNextAttack", componentData2.NextAttackSeconds);
			stringBuilder.Append(',');
			stringBuilder.Append("\"automaticWaves\":").Append(componentData2.AutomaticWavesQueued).Append(',');
			stringBuilder.Append("\"cityPopulation\":").Append(num).Append(',');
			AppendString(stringBuilder, "campaignStage", value);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "activePackage", AttackWaveSystem.ActivePackageDisplay);
			stringBuilder.Append(',');
			stringBuilder.Append("\"pendingWaveSpawns\":").Append(AttackWaveSystem.PendingSpawnCount).Append(',');
			stringBuilder.Append("\"activeWaveGroup\":").Append(AttackWaveSystem.ActiveGroupIndex).Append(',');
			stringBuilder.Append("\"plannedWaveGroups\":").Append(AttackWaveSystem.PlannedGroupCount).Append(',');
			stringBuilder.Append("\"activeThreats\":").Append(UiTelemetryRevision.ActiveThreatCount).Append(',');
			stringBuilder.Append("\"warRoomDefenseTotal\":").Append(value2).Append(',');
			stringBuilder.Append("\"warRoomDefenseArmed\":").Append(armed).Append(',');
			stringBuilder.Append("\"warRoomDefenseResupplying\":").Append(resupplying).Append(',');
			stringBuilder.Append("\"warRoomDefenseUnarmed\":").Append(unarmed).Append(',');
			AppendFloat(stringBuilder, "warRoomInterceptRate", value4);
			stringBuilder.Append(',');
			stringBuilder.Append("\"defenseAllTimeIntercepts\":").Append(num21).Append(',');
			stringBuilder.Append("\"defenseAllTimeEscaped\":").Append(num22).Append(',');
			stringBuilder.Append("\"defenseAllTimeStrategicHits\":").Append(value3).Append(',');
			AppendFloat(stringBuilder, "defenseAllTimeInterceptRate", value4);
			stringBuilder.Append(',');
			stringBuilder.Append("\"activeRadars\":").Append(num3).Append(',');
			stringBuilder.Append("\"defenseRadarTotal\":").Append(num2).Append(',');
			stringBuilder.Append("\"defenseRadarOnline\":").Append(num3).Append(',');
			stringBuilder.Append("\"defenseGepardAmmo\":").Append(num4).Append(',');
			stringBuilder.Append("\"defenseGepardCapacity\":").Append(num5).Append(',');
			stringBuilder.Append("\"defensePatriotAmmo\":").Append(num6).Append(',');
			stringBuilder.Append("\"defensePatriotCapacity\":").Append(num7).Append(',');
			stringBuilder.Append("\"defensePantsirMissileAmmo\":").Append(num8).Append(',');
			stringBuilder.Append("\"defensePantsirMissileCapacity\":").Append(num9).Append(',');
			stringBuilder.Append("\"defensePantsirGunAmmo\":").Append(num10).Append(',');
			stringBuilder.Append("\"defensePantsirGunCapacity\":").Append(num11).Append(',');
			stringBuilder.Append("\"defenseThaadAmmo\":").Append(num12).Append(',');
			stringBuilder.Append("\"defenseThaadCapacity\":").Append(num13).Append(',');
			stringBuilder.Append("\"defenseCramAmmo\":").Append(num14).Append(',');
			stringBuilder.Append("\"defenseCramCapacity\":").Append(num15).Append(',');
			stringBuilder.Append("\"defenseMsamAmmo\":").Append(num16).Append(',');
			stringBuilder.Append("\"defenseMsamCapacity\":").Append(num17).Append(',');
			AppendFloat(stringBuilder, "defenseLongestResupplyRemaining", num18);
			stringBuilder.Append(',');
			stringBuilder.Append("\"cityTargets\":").Append(StrategicTargetingSystem.CachedVanillaTargetCount).Append(',');
			stringBuilder.Append("\"autoResupply\":").Append((warLogisticsState.AutoResupplyEnabled != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"militaryFunds\":").Append(componentData.MilitaryFunds).Append(',');
			stringBuilder.Append("\"totalManpower\":").Append(componentData.TotalManpower + WarRuntimeSettings.CommandManpowerBonus).Append(',');
			stringBuilder.Append("\"assignedManpower\":").Append(componentData.AssignedManpower).Append(',');
			stringBuilder.Append("\"activeResupplies\":").Append(warLogisticsState.ActiveResupplies).Append(',');
			stringBuilder.Append("\"completedResupplies\":").Append(warLogisticsState.CompletedResupplies).Append(',');
			stringBuilder.Append("\"lastWaveReward\":").Append(warLogisticsState.LastWaveReward).Append(',');
			stringBuilder.Append("\"civilianCasualties\":").Append(WarCasualtyLedger.CivilianCasualties).Append(',');
			stringBuilder.Append("\"militaryCasualties\":").Append(WarCasualtyLedger.MilitaryCasualties).Append(',');
			stringBuilder.Append("\"nativeCasualties\":").Append(WarCasualtyLedger.CivilianCasualties + WarCasualtyLedger.MilitaryCasualties).Append(',');
			stringBuilder.Append("\"nativeVehicleOccupantDeaths\":").Append(NativeImpactConsequencesSystem.TotalVehicleOccupantDeaths).Append(',');
			stringBuilder.Append("\"nativePedestrianDeaths\":").Append(NativeImpactConsequencesSystem.TotalPedestrianDeaths).Append(',');
			stringBuilder.Append("\"nativeVehicleAccidents\":").Append(NativeImpactConsequencesSystem.TotalNativeVehicleAccidents).Append(',');
			stringBuilder.Append("\"nativeVehiclesAffected\":").Append(NativeImpactConsequencesSystem.TotalVehiclesAffected).Append(',');
			stringBuilder.Append("\"nativeFireRequests\":").Append(NativeImpactConsequencesSystem.TotalNativeFireRequests).Append(',');
			AppendString(stringBuilder, "lastNativeConsequence", NativeImpactConsequencesSystem.LastConsequenceSummary);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicDamagedAssets\":").Append(StrategicDamageRepairSystem.DamagedAssets).Append(',');
			stringBuilder.Append("\"strategicCriticalAssets\":").Append(StrategicDamageRepairSystem.CriticalAssets).Append(',');
			stringBuilder.Append("\"strategicDestroyedAssets\":").Append(StrategicDamageRepairSystem.DestroyedAssets).Append(',');
			stringBuilder.Append("\"strategicAssetsUnderRepair\":").Append(StrategicDamageRepairSystem.AssetsUnderRepair).Append(',');
			stringBuilder.Append("\"cityDisruptionScore\":").Append(StrategicDamageRepairSystem.CityDisruptionScore).Append(',');
			stringBuilder.Append("\"offlinePowerAssets\":").Append(StrategicDamageRepairSystem.OfflinePowerAssets).Append(',');
			stringBuilder.Append("\"offlineWaterAssets\":").Append(StrategicDamageRepairSystem.OfflineWaterAssets).Append(',');
			stringBuilder.Append("\"offlineMedicalAssets\":").Append(StrategicDamageRepairSystem.OfflineMedicalAssets).Append(',');
			stringBuilder.Append("\"offlineEmergencyAssets\":").Append(StrategicDamageRepairSystem.OfflineEmergencyServiceAssets).Append(',');
			stringBuilder.Append("\"offlineTransportAssets\":").Append(StrategicDamageRepairSystem.OfflineTransportAssets).Append(',');
			stringBuilder.Append("\"offlineRadarAssets\":").Append(StrategicDamageRepairSystem.OfflineRadarAssets).Append(',');
			stringBuilder.Append("\"offlineAirDefenseAssets\":").Append(StrategicDamageRepairSystem.OfflineAirDefenseAssets).Append(',');
			AppendString(stringBuilder, "lastStrategicDamage", StrategicDamageService.LastDamageSummary);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "lastStrategicRepair", StrategicDamageService.LastRepairSummary);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "strategicDamageSites", _strategicDamageSitesJson);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "unarmedDefenseSites", _unarmedDefenseSitesJson);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "defenseUnitStats", _defenseUnitStatsJson);
			stringBuilder.Append(',');
			AppendGroundDefenseCounts(stringBuilder);
			AppendString(stringBuilder, "selectedDefense", _selectedDefenseJson);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "waveHistory", WarStatisticsSystem.GetWaveHistoryJson());
			stringBuilder.Append(',');
			stringBuilder.Append("\"lastWave\":").Append(WarStatisticsSystem.LastWaveNumber).Append(',');
			stringBuilder.Append("\"lastWaveExpected\":").Append(WarStatisticsSystem.LastWaveExpected).Append(',');
			stringBuilder.Append("\"lastWaveDestroyed\":").Append(WarStatisticsSystem.LastWaveDestroyed).Append(',');
			stringBuilder.Append("\"lastWaveEscaped\":").Append(WarStatisticsSystem.LastWaveEscaped).Append(',');
			stringBuilder.Append("\"lastWaveStrategicHits\":").Append(WarStatisticsSystem.LastWaveStrategicHits).Append(',');
			stringBuilder.Append("\"lastDefenseRating\":").Append(WarStatisticsSystem.LastWaveDefenseRating).Append(',');
			stringBuilder.Append("\"defenseMissilesLaunched\":").Append(DefenseStatisticsLedger.MissilesLaunched).Append(',');
			stringBuilder.Append("\"defenseGunRoundsFired\":").Append(DefenseStatisticsLedger.GunRoundsFired).Append(',');
			stringBuilder.Append("\"defenseAmmunitionSpent\":").Append(DefenseStatisticsLedger.AmmunitionSpent).Append(',');
			stringBuilder.Append("\"defenseMoneySpentOnResupply\":").Append(DefenseStatisticsLedger.MoneySpentOnResupply).Append(',');
			stringBuilder.Append("\"defenseAircraftDestroyed\":").Append(DefenseStatisticsLedger.AircraftDestroyed).Append(',');
			stringBuilder.Append("\"allTimeIntercepts\":").Append(num21).Append(',');
			stringBuilder.Append("\"allTimeEscaped\":").Append(num22).Append(',');
			stringBuilder.Append("\"allTimeStrategicHits\":").Append(value3).Append(',');
			stringBuilder.Append("\"strategicMinuteKey\":").Append(currentMinuteKey).Append(',');
			stringBuilder.Append("\"strategicAttackActive\":").Append((flag && strategicWorldRuntimeState.Active != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicAttackId\":").Append(flag ? strategicWorldRuntimeState.AttackId : 0).Append(',');
			stringBuilder.Append("\"strategicAttackOriginNationCode\":").Append(flag ? strategicWorldRuntimeState.OriginNationCode : 0).Append(',');
			AppendString(stringBuilder, "strategicAttackPackageId", flag ? strategicWorldRuntimeState.PackageId.ToString() : string.Empty);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "strategicAttackDisplay", flag ? strategicWorldRuntimeState.PackageDisplay.ToString() : string.Empty);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicAttackLaunchMinuteKey\":").Append(flag ? strategicWorldRuntimeState.LaunchMinuteKey : 0).Append(',');
			stringBuilder.Append("\"strategicAttackArrivalMinuteKey\":").Append(flag ? strategicWorldRuntimeState.ArrivalMinuteKey : 0).Append(',');
			stringBuilder.Append("\"strategicAttackTravelMinutes\":").Append(flag ? strategicWorldRuntimeState.TravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackRemainingMinutes\":").Append(value5).Append(',');
			stringBuilder.Append("\"strategicAttackLocalDelivered\":").Append((flag2 && strategicWorldRuntimeAuxState.LocalDelivered != 0) ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicAttackTailUntilMinuteKey\":").Append(flag2 ? strategicWorldRuntimeAuxState.DisplayUntilMinuteKey : 0).Append(',');
			stringBuilder.Append("\"strategicAlliedAssistance\":").Append((flag2 && strategicWorldRuntimeAuxState.AlliedAssistanceActive != 0) ? "true" : "false").Append(',');
			AppendFloat(stringBuilder, "strategicInterceptorLat", flag2 ? strategicWorldRuntimeAuxState.InterceptorLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicInterceptorLon", flag2 ? strategicWorldRuntimeAuxState.InterceptorLongitude : 0f);
			stringBuilder.Append(',');
			stringBuilder.Append("\"strategicAttackDrones\":").Append(flag ? strategicWorldRuntimeState.Drones : 0).Append(',');
			stringBuilder.Append("\"strategicAttackAircraft\":").Append(flag ? strategicWorldRuntimeState.Aircraft : 0).Append(',');
			stringBuilder.Append("\"strategicAttackCruise\":").Append(flag ? strategicWorldRuntimeState.CruiseMissiles : 0).Append(',');
			stringBuilder.Append("\"strategicAttackBallistic\":").Append(flag ? strategicWorldRuntimeState.BallisticMissiles : 0).Append(',');
			stringBuilder.Append("\"strategicAttackHypersonic\":").Append(flag ? strategicWorldRuntimeState.Hypersonics : 0).Append(',');
			stringBuilder.Append("\"strategicAttackDroneTravelMinutes\":").Append(flag ? strategicWorldRuntimeState.DroneTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackAircraftTravelMinutes\":").Append(flag ? strategicWorldRuntimeState.AircraftTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackCruiseTravelMinutes\":").Append(flag ? strategicWorldRuntimeState.CruiseTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackBallisticTravelMinutes\":").Append(flag ? strategicWorldRuntimeState.BallisticTravelMinutes : 0).Append(',');
			stringBuilder.Append("\"strategicAttackHypersonicTravelMinutes\":").Append(flag ? strategicWorldRuntimeState.HypersonicTravelMinutes : 0).Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneOriginLat", flag ? strategicWorldRuntimeState.DroneOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneOriginLon", flag ? strategicWorldRuntimeState.DroneOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftOriginLat", flag ? strategicWorldRuntimeState.AircraftOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftOriginLon", flag ? strategicWorldRuntimeState.AircraftOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseOriginLat", flag ? strategicWorldRuntimeState.CruiseOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseOriginLon", flag ? strategicWorldRuntimeState.CruiseOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticOriginLat", flag ? strategicWorldRuntimeState.BallisticOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticOriginLon", flag ? strategicWorldRuntimeState.BallisticOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicOriginLat", flag ? strategicWorldRuntimeState.HypersonicOriginLatitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicOriginLon", flag ? strategicWorldRuntimeState.HypersonicOriginLongitude : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneDistanceKm", flag ? strategicWorldRuntimeState.DroneDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftDistanceKm", flag ? strategicWorldRuntimeState.AircraftDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseDistanceKm", flag ? strategicWorldRuntimeState.CruiseDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticDistanceKm", flag ? strategicWorldRuntimeState.BallisticDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicDistanceKm", flag ? strategicWorldRuntimeState.HypersonicDistanceKm : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackDroneSpeedKmh", flag ? strategicWorldRuntimeState.DroneSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackAircraftSpeedKmh", flag ? strategicWorldRuntimeState.AircraftSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackCruiseSpeedKmh", flag ? strategicWorldRuntimeState.CruiseSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackBallisticSpeedKmh", flag ? strategicWorldRuntimeState.BallisticSpeedKmh : 0f);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "strategicAttackHypersonicSpeedKmh", flag ? strategicWorldRuntimeState.HypersonicSpeedKmh : 0f);
			stringBuilder.Append('}');
			string text = stringBuilder.ToString();
			if (text != _liveTelemetryJson)
			{
				_liveTelemetryJson = text;
				if (_liveTelemetryBinding != null)
				{
					_liveTelemetryBinding.Update();
				}
			}
		}

		private void RefreshQuickAttackBinding()
		{
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			bool flag4 = false;
			float value = 0f;
			long value2 = 0L;
			string value3 = "BuildUp";
			Entity entity = ((_citySystem != null) ? _citySystem.City : Entity.Null);
			if (!_directorQuery.IsEmptyIgnoreFilter)
			{
				Entity singletonEntity = _directorQuery.GetSingletonEntity();
				WarDirectorControl componentData = EntityManager.GetComponentData<WarDirectorControl>(singletonEntity);
				WarState componentData2 = EntityManager.GetComponentData<WarState>(singletonEntity);
				flag = componentData.Enabled != 0;
				value = componentData.NextAttackSeconds;
				flag2 = componentData2.ActiveAttack != 0;
				int num = 0;
				try
				{
					if (entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<Population>(entity))
					{
						num = math.max(0, EntityManager.GetComponentData<Population>(entity).m_Population);
					}
				}
				catch
				{
				}
				if (num < 1000)
				{
					value3 = "BuildUp";
				}
				else
				{
					value3 = ((num < 2500) ? "MinorIncursions" : "FullConflict");
				}
			}
			if (entity != Entity.Null && EntityManager.Exists(entity) && EntityManager.HasComponent<StrategicWorldRuntimeState>(entity))
			{
				StrategicWorldRuntimeState componentData3 = EntityManager.GetComponentData<StrategicWorldRuntimeState>(entity);
				flag3 = componentData3.Active != 0;
				long currentMinuteKey = StrategicWorldSimulationSystem.CurrentMinuteKey;
				if (flag3 && componentData3.ArrivalMinuteKey > currentMinuteKey)
				{
					value2 = componentData3.ArrivalMinuteKey - currentMinuteKey;
				}
				if (EntityManager.HasComponent<StrategicWorldRuntimeAuxState>(entity))
				{
					flag4 = EntityManager.GetComponentData<StrategicWorldRuntimeAuxState>(entity).LocalDelivered != 0;
				}
			}
			StringBuilder stringBuilder = new StringBuilder(224);
			stringBuilder.Append('{');
			stringBuilder.Append("\"autoDirector\":").Append(flag ? "true" : "false").Append(',');
			AppendString(stringBuilder, "campaignStage", value3);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "directorNextAttack", value);
			stringBuilder.Append(',');
			stringBuilder.Append("\"activeAttack\":").Append(flag2 ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicAttackActive\":").Append(flag3 ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicAttackLocalDelivered\":").Append(flag4 ? "true" : "false").Append(',');
			stringBuilder.Append("\"strategicAttackRemainingMinutes\":").Append(value2);
			stringBuilder.Append('}');
			string text = stringBuilder.ToString();
			if (text != _lastQuickAttackPayload)
			{
				_lastQuickAttackPayload = text;
				_quickAttackJson = text;
				if (_quickAttackBinding != null)
				{
					_quickAttackBinding.Update();
				}
			}
		}

		private void RefreshLauncherBinding()
		{
			if (_directorQuery.IsEmptyIgnoreFilter)
			{
				return;
			}
			Entity singletonEntity = _directorQuery.GetSingletonEntity();
			WarEconomyState componentData = EntityManager.GetComponentData<WarEconomyState>(singletonEntity);
			WarState componentData2 = EntityManager.GetComponentData<WarState>(singletonEntity);
			long num = ((componentData.Mode == WarEconomyMode.Integrated) ? componentData.CurrentMonthlyMilitaryTaxAllocation : 0);
			int activeThreatCount = UiTelemetryRevision.ActiveThreatCount;
			int pendingSpawnCount = AttackWaveSystem.PendingSpawnCount;
			int activeGroupIndex = AttackWaveSystem.ActiveGroupIndex;
			int plannedGroupCount = AttackWaveSystem.PlannedGroupCount;
			string[] array = new string[17]
			{
				componentData2.MilitaryFunds.ToString(),
				"|",
				num.ToString(),
				"|",
				activeThreatCount.ToString(),
				"|",
				pendingSpawnCount.ToString(),
				"|",
				activeGroupIndex.ToString(),
				"|",
				plannedGroupCount.ToString(),
				"|",
				null,
				null,
				null,
				null,
				null
			};
			int phase = (int)componentData2.Phase;
			array[12] = phase.ToString();
			array[13] = "|";
			array[14] = componentData2.Intensity.ToString("0.000", CultureInfo.InvariantCulture);
			array[15] = "|";
			array[16] = componentData2.ActiveAttack.ToString();
			string text = string.Concat(array);
			if (!(text == _lastLauncherSignature))
			{
				_lastLauncherSignature = text;
				_launcherJson = "{\"militaryFunds\":" + componentData2.MilitaryFunds + ",\"militaryFundsMonthlyTrend\":" + num + ",\"activeThreats\":" + activeThreatCount + ",\"pendingWaveSpawns\":" + pendingSpawnCount + ",\"activeWaveGroup\":" + activeGroupIndex + ",\"plannedWaveGroups\":" + plannedGroupCount + ",\"warPhase\":\"" + Escape(componentData2.Phase.ToString()) + "\",\"warIntensity\":" + (componentData2.Intensity * 100f).ToString("0.##", CultureInfo.InvariantCulture) + ",\"activeAttack\":" + ((componentData2.ActiveAttack != 0) ? "true" : "false") + "}";
				if (_launcherBinding != null)
				{
					_launcherBinding.Update();
				}
			}
		}

		private void RefreshRadarEnvironmentSnapshot(float radarSignature)
		{
			_radarDisplayRange = 7250f;
			_mapCenter = float3.zero;
			_radarSiteCenter = float3.zero;
			_nominalRadarRange = 0f;
			_effectiveRadarRange = 0f;
			_radarOperationalCount = 0;
			_radarEquipmentCount = 0;
			_radarAssetCount = 0;
			_radarPositions.Clear();
			_radarRanges.Clear();
			StringBuilder radarAssets = new StringBuilder(768);
			radarAssets.Append('[');
			bool firstRadarAsset = true;
			Action<string, int, string, float3, float, Entity> action = (string kind, int runtimeId, string label, float3 world, float range, Entity entity2) =>
			{
				string text = ((kind == "radar") ? "early_warning_radar" : kind);
				string value2 = label;
				if (entity2 != Entity.Null && EntityManager.Exists(entity2) && EntityManager.HasComponent<WarDefenseIdentity>(entity2))
				{
					string text2 = EntityManager.GetComponentData<WarDefenseIdentity>(entity2).ProfileId.ToString();
					if (!string.IsNullOrEmpty(text2))
					{
						text = text2;
					}
					if (DefenseRegistry.TryGet(text, out var profile) && profile != null && !string.IsNullOrEmpty(profile.DisplayName))
					{
						value2 = profile.DisplayName + " #" + runtimeId;
					}
				}
				float value3 = StrategicWorldSensorRangeKm(text, kind) * WarRuntimeSettings.CommandSensorFactor;
				_radarAssetCount++;
				if (!firstRadarAsset)
				{
					radarAssets.Append(',');
				}
				firstRadarAsset = false;
				radarAssets.Append('{');
				AppendString(radarAssets, "kind", kind);
				radarAssets.Append(',');
				AppendString(radarAssets, "profileId", text);
				radarAssets.Append(',');
				radarAssets.Append("\"id\":").Append(runtimeId).Append(',');
				radarAssets.Append("\"entityIndex\":").Append(entity2.Index).Append(',');
				radarAssets.Append("\"entityVersion\":").Append(entity2.Version).Append(',');
				radarAssets.Append("\"nativeFocus\":1,");
				AppendString(radarAssets, "label", value2);
				radarAssets.Append(',');
				AppendFloat(radarAssets, "x", world.x);
				radarAssets.Append(',');
				AppendFloat(radarAssets, "y", world.y);
				radarAssets.Append(',');
				AppendFloat(radarAssets, "z", world.z);
				radarAssets.Append(',');
				AppendFloat(radarAssets, "range", range);
				radarAssets.Append(',');
				AppendFloat(radarAssets, "strategicRangeKm", value3);
				if (kind != "radar")
				{
					int num3 = 0;
					int value4 = 0;
					bool flag = false;
					if (kind == "gepard" && EntityManager.HasComponent<WarGepardInstallation>(entity2))
					{
						WarGepardInstallation componentData = EntityManager.GetComponentData<WarGepardInstallation>(entity2);
						num3 = math.max(0, componentData.Ammo);
						value4 = math.max(0, componentData.MagazineCapacity);
						flag = componentData.State == DefenseCombatState.Disabled || componentData.Ammo <= 0;
					}
					else if (kind == "patriot" && EntityManager.HasComponent<WarPatriotInstallation>(entity2))
					{
						WarPatriotInstallation componentData2 = EntityManager.GetComponentData<WarPatriotInstallation>(entity2);
						num3 = math.max(0, componentData2.Ammo);
						value4 = math.max(0, componentData2.MagazineCapacity);
						flag = componentData2.State == PatriotState.Empty || componentData2.Ammo <= 0;
					}
					else if (kind == "pantsir" && EntityManager.HasComponent<WarPantsirInstallation>(entity2))
					{
						WarPantsirInstallation componentData3 = EntityManager.GetComponentData<WarPantsirInstallation>(entity2);
						num3 = math.max(0, componentData3.MissileAmmo) + math.max(0, componentData3.GunAmmo);
						value4 = math.max(0, componentData3.MissileCapacity) + math.max(0, componentData3.GunCapacity);
						flag = componentData3.State == AdvancedDefenseState.Disabled || (componentData3.MissileAmmo <= 0 && componentData3.GunAmmo <= 0);
					}
					else if (kind == "thaad" && EntityManager.HasComponent<WarThaadInstallation>(entity2))
					{
						WarThaadInstallation componentData4 = EntityManager.GetComponentData<WarThaadInstallation>(entity2);
						num3 = math.max(0, componentData4.MissileAmmo);
						value4 = math.max(0, componentData4.MissileCapacity);
						flag = componentData4.State == AdvancedDefenseState.Disabled || componentData4.MissileAmmo <= 0;
					}
					else if (kind == "cram" && EntityManager.HasComponent<WarCramInstallation>(entity2))
					{
						WarCramInstallation componentData5 = EntityManager.GetComponentData<WarCramInstallation>(entity2);
						num3 = math.max(0, componentData5.GunAmmo);
						value4 = math.max(0, componentData5.GunCapacity);
						flag = componentData5.State == AdvancedDefenseState.Disabled || componentData5.GunAmmo <= 0;
					}
					else if (kind == "msam" && EntityManager.HasComponent<WarMsamInstallation>(entity2))
					{
						WarMsamInstallation componentData6 = EntityManager.GetComponentData<WarMsamInstallation>(entity2);
						num3 = math.max(0, componentData6.MissileAmmo);
						value4 = math.max(0, componentData6.MissileCapacity);
						flag = componentData6.State == AdvancedDefenseState.Disabled || componentData6.MissileAmmo <= 0;
					}
					DefenseLogisticsStatus defenseLogisticsStatus = (EntityManager.HasComponent<WarDefenseLogistics>(entity2) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity2).Status : DefenseLogisticsStatus.Operational);
					bool flag2 = (defenseLogisticsStatus == DefenseLogisticsStatus.CrewShortage || defenseLogisticsStatus == DefenseLogisticsStatus.Disabled) | flag;
					string value5 = defenseLogisticsStatus switch
					{
						DefenseLogisticsStatus.CrewShortage => "Crew Shortage", 
						DefenseLogisticsStatus.Resupplying => "Resupplying", 
						_ => flag2 ? ((num3 <= 0) ? "Out of Munitions" : "Unavailable") : "Operational", 
					};
					radarAssets.Append(',');
					radarAssets.Append("\"ammo\":").Append(num3).Append(',');
					radarAssets.Append("\"capacity\":").Append(value4).Append(',');
					radarAssets.Append("\"unavailable\":").Append(flag2 ? "true" : "false").Append(',');
					AppendString(radarAssets, "readiness", value5);
				}
				radarAssets.Append('}');
			};
			if (!_radarQuery.IsEmptyIgnoreFilter)
			{
				using NativeArray<Entity> nativeArray = _radarQuery.ToEntityArray(Allocator.Temp);
				using NativeArray<WarRadarInstallation> nativeArray2 = _radarQuery.ToComponentDataArray<WarRadarInstallation>(Allocator.Temp);
				using NativeArray<DefensePosition> nativeArray3 = _radarQuery.ToComponentDataArray<DefensePosition>(Allocator.Temp);
				int num = (_radarEquipmentCount = math.min(nativeArray.Length, math.min(nativeArray2.Length, nativeArray3.Length)));
				for (int num2 = 0; num2 < num; num2++)
				{
					Entity entity = nativeArray[num2];
					if (!EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity))
					{
						continue;
					}
					WarRadarInstallation warRadarInstallation = nativeArray2[num2];
					warRadarInstallation.DetectionRange *= WarRuntimeSettings.CommandSensorFactor;
					if (warRadarInstallation.State == RadarState.Online && !(warRadarInstallation.DetectionRange <= 0f))
					{
						float3 value = nativeArray3[num2].Value;
						if (_radarOperationalCount == 0)
						{
							_radarSiteCenter = value;
							_nominalRadarRange = warRadarInstallation.DetectionRange;
							_effectiveRadarRange = ((radarSignature > 0f) ? (warRadarInstallation.DetectionRange * math.clamp(radarSignature, 0.25f, 1.5f)) : warRadarInstallation.DetectionRange);
						}
						_radarOperationalCount++;
						_radarPositions.Add(value);
						_radarRanges.Add(math.max(100f, warRadarInstallation.DetectionRange));
						action("radar", warRadarInstallation.RuntimeId, "Radar #" + warRadarInstallation.RuntimeId, value, warRadarInstallation.DetectionRange, entity);
					}
				}
			}
			AppendDefenseAssets(_gepardQuery, "gepard", "Gepard", action);
			AppendDefenseAssets(_patriotQuery, "patriot", "Patriot", action);
			AppendDefenseAssets(_pantsirQuery, "pantsir", "Pantsir", action);
			AppendDefenseAssets(_thaadQuery, "thaad", "THAAD", action);
			AppendDefenseAssets(_cramQuery, "cram", "C-RAM", action);
			AppendDefenseAssets(_msamQuery, "msam", "M-SAM", action);
			radarAssets.Append(']');
			_radarAssetsJson = radarAssets.ToString();
			if (_radarOperationalCount == 0)
			{
				_radarTracksJson = "[]";
				_radarTargetsJson = "[]";
				_radarCivilianTracksJson = "[]";
			}
		}

		private void RefreshRadarTrackSnapshot()
		{
			if (_radarOperationalCount <= 0 || _radarPositions.Count == 0 || _threatQuery.IsEmptyIgnoreFilter)
			{
				_radarTracksJson = "[]";
				_radarTargetsJson = "[]";
				return;
			}
			StringBuilder stringBuilder = new StringBuilder(1024);
			StringBuilder stringBuilder2 = new StringBuilder(512);
			stringBuilder.Append('[');
			stringBuilder2.Append('[');
			bool flag = true;
			bool flag2 = true;
			using (NativeArray<Entity> nativeArray = _threatQuery.ToEntityArray(Allocator.Temp))
			{
				using NativeArray<WarThreat> nativeArray2 = _threatQuery.ToComponentDataArray<WarThreat>(Allocator.Temp);
				using NativeArray<ThreatPosition> nativeArray3 = _threatQuery.ToComponentDataArray<ThreatPosition>(Allocator.Temp);
				using NativeArray<RadarContact> nativeArray4 = _threatQuery.ToComponentDataArray<RadarContact>(Allocator.Temp);
				int num = math.min(nativeArray.Length, math.min(nativeArray2.Length, math.min(nativeArray3.Length, nativeArray4.Length)));
				for (int i = 0; i < num; i++)
				{
					Entity entity = nativeArray[i];
					if (!EntityManager.Exists(entity))
					{
						continue;
					}
					WarThreat warThreat = nativeArray2[i];
					if (warThreat.State == ThreatFlightState.Destroyed || warThreat.State == ThreatFlightState.Escaped)
					{
						continue;
					}
					RadarContact radarContact = nativeArray4[i];
					if (radarContact.State == RadarContactState.Unknown)
					{
						continue;
					}
					float3 value = nativeArray3[i].Value;
					string text = warThreat.ProfileId.ToString();
					string value2 = ThreatClassLabel(warThreat.Class) + " #" + warThreat.RuntimeId;
					if (!string.IsNullOrEmpty(text) && ThreatRegistry.TryGet(text, out var profile) && profile != null && !string.IsNullOrEmpty(profile.DisplayName))
					{
						value2 = profile.DisplayName + " #" + warThreat.RuntimeId;
					}
					string value3 = ((warThreat.Class == ThreatClass.Aircraft && radarContact.State != RadarContactState.Classified && radarContact.State != RadarContactState.Engageable) ? "unknown" : "hostile");
					if (!flag)
					{
						stringBuilder.Append(',');
					}
					flag = false;
					stringBuilder.Append('{');
					AppendString(stringBuilder, "kind", value3);
					stringBuilder.Append(',');
					AppendString(stringBuilder, "class", ThreatClassLabel(warThreat.Class));
					stringBuilder.Append(',');
					stringBuilder.Append("\"id\":").Append(warThreat.RuntimeId).Append(',');
					stringBuilder.Append("\"entityIndex\":").Append(entity.Index).Append(',');
					stringBuilder.Append("\"entityVersion\":").Append(entity.Version).Append(',');
					stringBuilder.Append("\"nativeFocus\":0,");
					AppendString(stringBuilder, "label", value2);
					stringBuilder.Append(',');
					AppendString(stringBuilder, "state", radarContact.State.ToString());
					stringBuilder.Append(',');
					AppendFloat(stringBuilder, "x", value.x);
					stringBuilder.Append(',');
					AppendFloat(stringBuilder, "y", value.y);
					stringBuilder.Append(',');
					AppendFloat(stringBuilder, "z", value.z);
					stringBuilder.Append('}');
					if (!EntityManager.HasComponent<WarStrategicTargetAssignment>(entity))
					{
						continue;
					}
					WarStrategicTargetAssignment componentData = EntityManager.GetComponentData<WarStrategicTargetAssignment>(entity);
					if (!(componentData.Target == Entity.Null))
					{
						if (!flag2)
						{
							stringBuilder2.Append(',');
						}
						flag2 = false;
						stringBuilder2.Append('{');
						stringBuilder2.Append("\"threatId\":").Append(warThreat.RuntimeId).Append(',');
						stringBuilder2.Append("\"entityIndex\":").Append(componentData.Target.Index).Append(',');
						stringBuilder2.Append("\"entityVersion\":").Append(componentData.Target.Version).Append(',');
						stringBuilder2.Append("\"nativeFocus\":1,");
						AppendString(stringBuilder2, "name", componentData.Name.ToString());
						stringBuilder2.Append(',');
						AppendFloat(stringBuilder2, "x", componentData.Position.x);
						stringBuilder2.Append(',');
						AppendFloat(stringBuilder2, "y", componentData.Position.y);
						stringBuilder2.Append(',');
						AppendFloat(stringBuilder2, "z", componentData.Position.z);
						stringBuilder2.Append('}');
					}
				}
			}
			stringBuilder.Append(']');
			stringBuilder2.Append(']');
			_radarTracksJson = stringBuilder.ToString();
			_radarTargetsJson = stringBuilder2.ToString();
		}

		private void RefreshRadarCivilianSnapshot()
		{
			if (!_radarCivilianFilterEnabled || _radarOperationalCount <= 0 || _radarPositions.Count == 0 || _nativeAircraftQuery.IsEmptyIgnoreFilter)
			{
				_radarCivilianTracksJson = "[]";
				return;
			}
			StringBuilder stringBuilder = new StringBuilder(1024);
			stringBuilder.Append('[');
			bool flag = true;
			using (NativeArray<Entity> nativeArray = _nativeAircraftQuery.ToEntityArray(Allocator.Temp))
			{
				using NativeArray<Game.Objects.Transform> nativeArray2 = _nativeAircraftQuery.ToComponentDataArray<Game.Objects.Transform>(Allocator.Temp);
				using NativeArray<PrefabRef> nativeArray3 = _nativeAircraftQuery.ToComponentDataArray<PrefabRef>(Allocator.Temp);
				int num = math.min(nativeArray.Length, math.min(nativeArray2.Length, nativeArray3.Length));
				for (int i = 0; i < num; i++)
				{
					Entity entity = nativeArray[i];
					if (entity == Entity.Null || !EntityManager.Exists(entity))
					{
						continue;
					}
					float3 position = nativeArray2[i].m_Position;
					if (!WithinAnyRadar(position, _radarPositions, _radarRanges))
					{
						continue;
					}
					StrategicTargetingSystem.TryGetCachedPrefabName(nativeArray3[i].m_Prefab, out var name);
					int num2;
					int num3;
					if (!EntityManager.HasComponent<Helicopter>(entity))
					{
						if (!string.IsNullOrEmpty(name))
						{
							num2 = ((name.IndexOf("helicopter", StringComparison.OrdinalIgnoreCase) >= 0) ? 1 : 0);
							if (num2 != 0)
							{
								goto IL_0173;
							}
						}
						else
						{
							num2 = 0;
						}
						if (!string.IsNullOrEmpty(name))
						{
							num3 = ((name.IndexOf("cargo", StringComparison.OrdinalIgnoreCase) >= 0) ? 1 : 0);
							goto IL_0174;
						}
					}
					else
					{
						num2 = 1;
					}
					goto IL_0173;
					IL_0174:
					bool flag2 = (byte)num3 != 0;
					string text;
					if (num2 != 0)
					{
						text = "Helicopter";
					}
					else
					{
						text = (flag2 ? "Cargo Plane" : "Passenger Plane");
					}
					string value = ((!string.IsNullOrEmpty(name)) ? name : text);
					if (!flag)
					{
						stringBuilder.Append(',');
					}
					flag = false;
					stringBuilder.Append('{');
					AppendString(stringBuilder, "kind", "civilian");
					stringBuilder.Append(',');
					AppendString(stringBuilder, "class", text);
					stringBuilder.Append(',');
					stringBuilder.Append("\"id\":").Append(entity.Index).Append(',');
					stringBuilder.Append("\"entityIndex\":").Append(entity.Index).Append(',');
					stringBuilder.Append("\"entityVersion\":").Append(entity.Version).Append(',');
					stringBuilder.Append("\"nativeFocus\":1,");
					AppendString(stringBuilder, "label", value);
					stringBuilder.Append(',');
					AppendFloat(stringBuilder, "x", position.x);
					stringBuilder.Append(',');
					AppendFloat(stringBuilder, "y", position.y);
					stringBuilder.Append(',');
					AppendFloat(stringBuilder, "z", position.z);
					stringBuilder.Append('}');
					continue;
					IL_0173:
					num3 = 0;
					goto IL_0174;
				}
			}
			stringBuilder.Append(']');
			_radarCivilianTracksJson = stringBuilder.ToString();
		}

		private string BuildDefenseUnitStatsJson(out string selectedJson)
		{
			StringBuilder stringBuilder = new StringBuilder(4096);
			stringBuilder.Append('[');
			bool first = true;
			AppendDefenseUnitQuery(stringBuilder, _radarQuery, ref first);
			AppendDefenseUnitQuery(stringBuilder, _gepardQuery, ref first);
			AppendDefenseUnitQuery(stringBuilder, _patriotQuery, ref first);
			AppendDefenseUnitQuery(stringBuilder, _pantsirQuery, ref first);
			AppendDefenseUnitQuery(stringBuilder, _thaadQuery, ref first);
			AppendDefenseUnitQuery(stringBuilder, _cramQuery, ref first);
			AppendDefenseUnitQuery(stringBuilder, _msamQuery, ref first);
			stringBuilder.Append(']');
			selectedJson = "{}";
			Entity entity = _lastResolvedSelectedDefense;
			if (entity == Entity.Null || !EntityManager.Exists(entity))
			{
				Entity entity2 = ReadNativeSelectedInfoEntity(out var selectedPosition, out var haveSelectedPosition);
				entity = ResolveSelectedDefenseEntity(entity2, selectedPosition, haveSelectedPosition);
				if (entity == Entity.Null)
				{
					Entity entity3 = ((_toolSystem != null) ? _toolSystem.selected : Entity.Null);
					entity = ResolveSelectedDefenseEntity(entity3, selectedPosition, haveSelectedPosition && (entity2 == Entity.Null || entity2 == entity3));
				}
			}
			string text = BuildDefenseUnitObjectJson(entity);
			if (!string.IsNullOrEmpty(text))
			{
				selectedJson = text;
			}
			return stringBuilder.ToString();
		}

		private Entity ReadNativeSelectedInfoEntity()
		{
			float3 selectedPosition;
			bool haveSelectedPosition;
			return ReadNativeSelectedInfoEntity(out selectedPosition, out haveSelectedPosition);
		}

		private Entity ReadNativeSelectedInfoEntity(out float3 selectedPosition, out bool haveSelectedPosition)
		{
			selectedPosition = float3.zero;
			haveSelectedPosition = false;
			try
			{
				if (_selectedInfoUiSystem != null)
				{
					Entity selectedEntity = _selectedInfoUiSystem.selectedEntity;
					float3 selectedPosition2 = _selectedInfoUiSystem.selectedPosition;
					if (!float.IsNaN(selectedPosition2.x) && !float.IsNaN(selectedPosition2.y) && !float.IsNaN(selectedPosition2.z) && !float.IsInfinity(selectedPosition2.x) && !float.IsInfinity(selectedPosition2.y) && !float.IsInfinity(selectedPosition2.z))
					{
						selectedPosition = selectedPosition2;
						haveSelectedPosition = selectedEntity != Entity.Null;
					}
					if (selectedEntity != Entity.Null && EntityManager.Exists(selectedEntity))
					{
						return selectedEntity;
					}
				}
			}
			catch
			{
			}
			EnsureNativeSelectionReader();
			if (_nativeSelectionSystem == null)
			{
				return Entity.Null;
			}
			try
			{
				if (_nativeSelectionEntityProperty != null)
				{
					Entity entity = (Entity)_nativeSelectionEntityProperty.GetValue(_nativeSelectionSystem, null);
					if (entity != Entity.Null && EntityManager.Exists(entity))
					{
						return entity;
					}
				}
				if (_nativeSelectionEntityField != null)
				{
					Entity entity2 = (Entity)_nativeSelectionEntityField.GetValue(_nativeSelectionSystem);
					if (entity2 != Entity.Null && EntityManager.Exists(entity2))
					{
						return entity2;
					}
				}
			}
			catch
			{
			}
			return Entity.Null;
		}

		private static string FormatEntityForLog(Entity entity)
		{
			if (!(entity == Entity.Null))
			{
				return entity.Index + ":" + entity.Version;
			}
			return "null";
		}

		private void EnsureNativeSelectionReader()
		{
			if (_nativeSelectionReaderProbed)
			{
				return;
			}
			_nativeSelectionReaderProbed = true;
			string[] array = new string[3] { "Game.UI.InGame.SelectedInfoUISystem", "Game.UI.InGame.SelectionUISystem", "Game.UI.InGame.InfoUISystem" };
			string[] array2 = new string[12]
			{
				"selectedEntity", "SelectedEntity", "m_SelectedEntity", "selection", "Selection", "m_Selection", "focusEntity", "FocusEntity", "m_FocusEntity", "entity",
				"Entity", "m_Entity"
			};
			for (int i = 0; i < array.Length; i++)
			{
				Type type = typeof(UISystemBase).Assembly.GetType(array[i], throwOnError: false) ?? typeof(CameraController).Assembly.GetType(array[i], throwOnError: false);
				if (type == null)
				{
					continue;
				}
				object managedSystemByType = GetManagedSystemByType(type);
				if (managedSystemByType == null)
				{
					continue;
				}
				foreach (string name in array2)
				{
					PropertyInfo propertyInfo = null;
					FieldInfo fieldInfo = null;
					try
					{
						propertyInfo = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					}
					catch
					{
					}
					if (propertyInfo != null && propertyInfo.PropertyType == typeof(Entity) && propertyInfo.GetIndexParameters().Length == 0)
					{
						_nativeSelectionSystem = managedSystemByType;
						_nativeSelectionEntityProperty = propertyInfo;
						WarLog.Info("AA STATIC SELECTION READER READY v0.1.1.6: " + type.FullName + "." + propertyInfo.Name + ".");
						return;
					}
					try
					{
						fieldInfo = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					}
					catch
					{
					}
					if (fieldInfo != null && fieldInfo.FieldType == typeof(Entity))
					{
						_nativeSelectionSystem = managedSystemByType;
						_nativeSelectionEntityField = fieldInfo;
						WarLog.Info("AA STATIC SELECTION READER READY v0.1.1.6: " + type.FullName + "." + fieldInfo.Name + ".");
						return;
					}
				}
				try
				{
					FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (FieldInfo fieldInfo2 in fields)
					{
						if (!(fieldInfo2.FieldType != typeof(Entity)))
						{
							string text = fieldInfo2.Name.ToLowerInvariant();
							if (text.Contains("select") || text.Contains("focus"))
							{
								_nativeSelectionSystem = managedSystemByType;
								_nativeSelectionEntityField = fieldInfo2;
								WarLog.Info("AA STATIC SELECTION READER READY v0.1.1.6: fallback " + type.FullName + "." + fieldInfo2.Name + ".");
								return;
							}
						}
					}
				}
				catch
				{
				}
				try
				{
					PropertyInfo[] properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (PropertyInfo propertyInfo2 in properties)
					{
						if (!(propertyInfo2.PropertyType != typeof(Entity)) && propertyInfo2.GetIndexParameters().Length == 0)
						{
							string text2 = propertyInfo2.Name.ToLowerInvariant();
							if (text2.Contains("select") || text2.Contains("focus"))
							{
								_nativeSelectionSystem = managedSystemByType;
								_nativeSelectionEntityProperty = propertyInfo2;
								WarLog.Info("AA STATIC SELECTION READER READY v0.1.1.6: fallback " + type.FullName + "." + propertyInfo2.Name + ".");
								return;
							}
						}
					}
				}
				catch
				{
				}
			}
			WarLog.Warn("AA STATIC SELECTION READER v0.1.1.6: no Entity-valued selected-info member was exposed by this CS2 build; ToolSystem fallback remains active.");
		}

		private Entity ResolveSelectedDefenseEntity(Entity selected)
		{
			return ResolveSelectedDefenseEntity(selected, float3.zero, haveFallbackPosition: false);
		}

		private Entity ResolveSelectedDefenseEntity(Entity selected, float3 fallbackPosition, bool haveFallbackPosition)
		{
			if (selected == Entity.Null || !EntityManager.Exists(selected))
			{
				return Entity.Null;
			}
			if (HasDefenseGameplayComponent(selected))
			{
				return selected;
			}
			Entity entity = selected;
			float3 position = fallbackPosition;
			bool flag = haveFallbackPosition;
			for (int i = 0; i < 5; i++)
			{
				if (!(entity != Entity.Null))
				{
					break;
				}
				if (!EntityManager.Exists(entity))
				{
					break;
				}
				if (HasDefenseGameplayComponent(entity))
				{
					return entity;
				}
				if (!flag && EntityManager.HasComponent<Game.Objects.Transform>(entity))
				{
					position = EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position;
					flag = true;
				}
				if (!EntityManager.HasComponent<Owner>(entity))
				{
					break;
				}
				Owner componentData = EntityManager.GetComponentData<Owner>(entity);
				if (componentData.m_Owner == Entity.Null || componentData.m_Owner == entity)
				{
					break;
				}
				entity = componentData.m_Owner;
			}
			if (entity != Entity.Null && EntityManager.Exists(entity))
			{
				if (HasDefenseGameplayComponent(entity))
				{
					return entity;
				}
				if (!flag && EntityManager.HasComponent<Game.Objects.Transform>(entity))
				{
					position = EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position;
					flag = true;
				}
			}
			if (!flag)
			{
				return Entity.Null;
			}
			Entity best = Entity.Null;
			float bestDistanceSq = 2025f;
			FindNearestDefense(_radarQuery, position, ref best, ref bestDistanceSq);
			FindNearestDefense(_gepardQuery, position, ref best, ref bestDistanceSq);
			FindNearestDefense(_patriotQuery, position, ref best, ref bestDistanceSq);
			FindNearestDefense(_pantsirQuery, position, ref best, ref bestDistanceSq);
			FindNearestDefense(_thaadQuery, position, ref best, ref bestDistanceSq);
			FindNearestDefense(_cramQuery, position, ref best, ref bestDistanceSq);
			FindNearestDefense(_msamQuery, position, ref best, ref bestDistanceSq);
			return best;
		}

		private bool HasDefenseGameplayComponent(Entity entity)
		{
			if (!EntityManager.HasComponent<WarRadarInstallation>(entity) && !EntityManager.HasComponent<WarGepardInstallation>(entity) && !EntityManager.HasComponent<WarPatriotInstallation>(entity) && !EntityManager.HasComponent<WarPantsirInstallation>(entity) && !EntityManager.HasComponent<WarThaadInstallation>(entity) && !EntityManager.HasComponent<WarCramInstallation>(entity))
			{
				return EntityManager.HasComponent<WarMsamInstallation>(entity);
			}
			return true;
		}

		private void FindNearestDefense(EntityQuery query, float3 position, ref Entity best, ref float bestDistanceSq)
		{
			if (query.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
			using NativeArray<DefensePosition> nativeArray2 = query.ToComponentDataArray<DefensePosition>(Allocator.Temp);
			int num = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num; i++)
			{
				Entity entity = nativeArray[i];
				if (!(entity == Entity.Null) && EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
				{
					float num2 = math.lengthsq(nativeArray2[i].Value - position);
					if (num2 < bestDistanceSq)
					{
						bestDistanceSq = num2;
						best = entity;
					}
				}
			}
		}

		private void AppendDefenseUnitQuery(StringBuilder list, EntityQuery query, ref bool first)
		{
			if (query.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
			for (int i = 0; i < nativeArray.Length; i++)
			{
				string value = BuildDefenseUnitObjectJson(nativeArray[i]);
				if (!string.IsNullOrEmpty(value))
				{
					if (!first)
					{
						list.Append(',');
					}
					first = false;
					list.Append(value);
				}
			}
		}

		private string BuildDefenseUnitObjectJson(Entity entity)
		{
			if (entity == Entity.Null || !EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity))
			{
				return null;
			}
			string text = null;
			string text2 = null;
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			int num7 = 0;
			int num8 = 0;
			float num9 = 100f;
			string value = "Not required";
			string text3 = "Operational";
			if (EntityManager.HasComponent<WarRadarInstallation>(entity))
			{
				WarRadarInstallation componentData = EntityManager.GetComponentData<WarRadarInstallation>(entity);
				text = "Radar";
				num = componentData.RuntimeId;
				text2 = "Early Warning Radar #" + num;
				text3 = componentData.State.ToString();
			}
			else if (EntityManager.HasComponent<WarGepardInstallation>(entity))
			{
				WarGepardInstallation componentData2 = EntityManager.GetComponentData<WarGepardInstallation>(entity);
				text = "Gepard";
				num = componentData2.RuntimeId;
				text2 = "Gepard Battery #" + num;
				num2 = componentData2.ConfirmedKills;
				num3 = componentData2.ConfirmedHits;
				num5 = componentData2.BurstsFired;
				num6 = componentData2.BurstsFired * 10;
				num7 = math.max(0, componentData2.Ammo);
				num8 = math.max(0, componentData2.MagazineCapacity);
				text3 = componentData2.State.ToString();
			}
			else if (EntityManager.HasComponent<WarPatriotInstallation>(entity))
			{
				WarPatriotInstallation componentData3 = EntityManager.GetComponentData<WarPatriotInstallation>(entity);
				text = "Patriot";
				num = componentData3.RuntimeId;
				text2 = "Patriot Battery #" + num;
				num2 = componentData3.ConfirmedKills;
				num3 = componentData3.ConfirmedHits;
				num4 = componentData3.MissilesFired;
				num7 = math.max(0, componentData3.Ammo);
				num8 = math.max(0, componentData3.MagazineCapacity);
				text3 = componentData3.State.ToString();
			}
			else if (EntityManager.HasComponent<WarPantsirInstallation>(entity))
			{
				WarPantsirInstallation componentData4 = EntityManager.GetComponentData<WarPantsirInstallation>(entity);
				text = "Pantsir";
				num = componentData4.RuntimeId;
				text2 = "Pantsir Battery #" + num;
				num2 = componentData4.ConfirmedKills;
				num3 = componentData4.ConfirmedHits;
				num4 = componentData4.MissilesFired;
				num5 = componentData4.GunBurstsFired;
				num6 = componentData4.GunBurstsFired * 10;
				int num10 = math.max(0, componentData4.MissileAmmo);
				int num11 = math.max(0, componentData4.MissileCapacity);
				int num12 = math.max(0, componentData4.GunAmmo);
				int num13 = math.max(0, componentData4.GunCapacity);
				num7 = num10 + num12;
				num8 = num11 + num13;
				float x = ((num11 > 0) ? ((float)num10 / (float)num11) : 1f);
				float y = ((num13 > 0) ? ((float)num12 / (float)num13) : 1f);
				num9 = math.min(x, y) * 100f;
				value = num10 + " / " + num11 + " missiles · " + num12 + " / " + num13 + " rounds";
				text3 = componentData4.State.ToString();
			}
			else if (EntityManager.HasComponent<WarThaadInstallation>(entity))
			{
				WarThaadInstallation componentData5 = EntityManager.GetComponentData<WarThaadInstallation>(entity);
				text = "THAAD";
				num = componentData5.RuntimeId;
				text2 = "THAAD Battery #" + num;
				num2 = componentData5.ConfirmedKills;
				num3 = componentData5.ConfirmedHits;
				num4 = componentData5.MissilesFired;
				num7 = math.max(0, componentData5.MissileAmmo);
				num8 = math.max(0, componentData5.MissileCapacity);
				text3 = componentData5.State.ToString();
			}
			else if (EntityManager.HasComponent<WarCramInstallation>(entity))
			{
				WarCramInstallation componentData6 = EntityManager.GetComponentData<WarCramInstallation>(entity);
				text = "C-RAM";
				num = componentData6.RuntimeId;
				text2 = "C-RAM Battery #" + num;
				num2 = componentData6.ConfirmedKills;
				num3 = componentData6.ConfirmedHits;
				num5 = componentData6.GunBurstsFired;
				num6 = componentData6.GunBurstsFired * 12;
				num7 = math.max(0, componentData6.GunAmmo);
				num8 = math.max(0, componentData6.GunCapacity);
				text3 = componentData6.State.ToString();
			}
			else
			{
				if (!EntityManager.HasComponent<WarMsamInstallation>(entity))
				{
					return null;
				}
				WarMsamInstallation componentData7 = EntityManager.GetComponentData<WarMsamInstallation>(entity);
				text = "M-SAM";
				num = componentData7.RuntimeId;
				text2 = "M-SAM Battery #" + num;
				num2 = componentData7.ConfirmedKills;
				num3 = componentData7.ConfirmedHits;
				num4 = componentData7.MissilesFired;
				num7 = math.max(0, componentData7.MissileAmmo);
				num8 = math.max(0, componentData7.MissileCapacity);
				text3 = componentData7.State.ToString();
			}
			string text4 = string.Empty;
			DefenseProfile profile = null;
			if (EntityManager.HasComponent<WarDefenseIdentity>(entity))
			{
				text4 = EntityManager.GetComponentData<WarDefenseIdentity>(entity).ProfileId.ToString();
				DefenseRegistry.TryGet(text4, out profile);
			}
			if (profile != null && !string.IsNullOrEmpty(profile.DisplayName))
			{
				text = profile.DisplayName;
				text2 = profile.DisplayName + " #" + num;
				if (EntityManager.HasComponent<WarGepardInstallation>(entity) && profile.WeaponIds != null && profile.WeaponIds.Length != 0 && WeaponRegistry.TryGet(profile.WeaponIds[0], out var profile2) && profile2 != null)
				{
					num6 = num5 * ((profile2.RoundsPerPacket > 0) ? profile2.RoundsPerPacket : 10);
				}
			}
			if (!EntityManager.HasComponent<WarRadarInstallation>(entity) && !EntityManager.HasComponent<WarPantsirInstallation>(entity))
			{
				num9 = ((num8 > 0) ? math.clamp((float)num7 / (float)num8 * 100f, 0f, 100f) : 100f);
				bool flag = EntityManager.HasComponent<WarGepardInstallation>(entity) || EntityManager.HasComponent<WarCramInstallation>(entity);
				value = num7 + " / " + num8 + (flag ? " rounds" : " missiles");
			}
			bool flag2 = false;
			bool flag3 = EntityManager.HasComponent<WarDefenseLogistics>(entity);
			if (flag3)
			{
				WarDefenseLogistics componentData8 = EntityManager.GetComponentData<WarDefenseLogistics>(entity);
				flag2 = componentData8.Status == DefenseLogisticsStatus.Resupplying;
				if (componentData8.Status != DefenseLogisticsStatus.Operational)
				{
					text3 = componentData8.Status.ToString();
				}
			}
			int num14 = 0;
			int num15 = 0;
			int num16 = 0;
			int num17 = 0;
			float value2 = 0f;
			if (!EntityManager.HasComponent<WarRadarInstallation>(entity))
			{
				if (EntityManager.HasComponent<WarDefenseCrewExperience>(entity))
				{
					WarDefenseCrewExperience componentData9 = EntityManager.GetComponentData<WarDefenseCrewExperience>(entity);
					num14 = math.clamp((componentData9.Level <= 0) ? DefenseCrewExperienceService.LevelForExperience(componentData9.Experience) : componentData9.Level, 1, 5);
					num15 = math.max(0, componentData9.Experience);
					num2 = math.max(num2, componentData9.LifetimeKills);
					num3 = math.max(num3, componentData9.LifetimeHits);
					num4 = math.max(num4, componentData9.LifetimeMissilesFired);
					num5 = math.max(num5, componentData9.LifetimeGunBurstsFired);
					num6 = math.max(num6, componentData9.LifetimeGunRoundsFired);
				}
				else
				{
					num14 = 1;
				}
				int num18 = DefenseCrewExperienceService.LevelStartXp(num14);
				int num19 = DefenseCrewExperienceService.NextLevelXp(num14);
				num16 = math.max(0, num15 - num18);
				num17 = ((num14 < 5) ? math.max(1, num19 - num18) : 0);
				value2 = ((num14 >= 5) ? 100f : math.clamp((float)num16 / (float)num17 * 100f, 0f, 100f));
			}
			bool flag4 = ((text != "Radar") & flag3) && !flag2 && num8 > 0 && num9 < 99.5f;
			string value3 = text2;
			if (EntityManager.HasComponent<WarDefenseIdentity>(entity))
			{
				string text5 = EntityManager.GetComponentData<WarDefenseIdentity>(entity).CustomName.ToString().Trim();
				if (!string.IsNullOrEmpty(text5))
				{
					value3 = text5;
				}
			}
			int num20 = num4 + num5;
			float value4 = ((num20 > 0) ? math.clamp((float)num3 / (float)num20 * 100f, 0f, 100f) : 0f);
			float3 float5 = (EntityManager.HasComponent<DefensePosition>(entity) ? EntityManager.GetComponentData<DefensePosition>(entity).Value : float3.zero);
			StringBuilder stringBuilder = new StringBuilder(420);
			stringBuilder.Append('{');
			stringBuilder.Append("\"entityIndex\":").Append(entity.Index).Append(',');
			stringBuilder.Append("\"entityVersion\":").Append(entity.Version).Append(',');
			stringBuilder.Append("\"runtimeId\":").Append(num).Append(',');
			int num21 = DefenseTargetPolicy.Supported(text4);
			int num22 = (EntityManager.HasComponent<WarDefenseTargetFilter>(entity) ? EntityManager.GetComponentData<WarDefenseTargetFilter>(entity).DisabledMask : 0);
			stringBuilder.Append("\"supportedTargets\":").Append(num21).Append(',');
			stringBuilder.Append("\"enabledTargets\":").Append(num21 & ~num22).Append(',');
			AppendString(stringBuilder, "profileId", text4);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "type", text);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "name", value3);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "defaultName", text2);
			stringBuilder.Append(',');
			string text6 = "";
			if (EntityManager.HasComponent<WarStrategicDamage>(entity))
			{
				WarStrategicDamage componentData10 = EntityManager.GetComponentData<WarStrategicDamage>(entity);
				if (componentData10.State == StrategicDamageState.Destroyed)
				{
					text6 = "Destroyed";
				}
				else if (componentData10.Integrity < 100f)
				{
					text6 = "Damaged";
				}
			}
			if (text6.Length == 0 && (text3 == "Disabled" || text3 == "Inoperable"))
			{
				text6 = "Inoperable";
			}
			AppendString(stringBuilder, "damageLabel", text6);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "state", text3);
			stringBuilder.Append(',');
			stringBuilder.Append("\"kills\":").Append(math.max(0, num2)).Append(',');
			stringBuilder.Append("\"hits\":").Append(math.max(0, num3)).Append(',');
			stringBuilder.Append("\"missilesFired\":").Append(math.max(0, num4)).Append(',');
			stringBuilder.Append("\"gunRoundsFired\":").Append(math.max(0, num6)).Append(',');
			AppendFloat(stringBuilder, "accuracy", value4);
			stringBuilder.Append(',');
			AppendString(stringBuilder, "ammoStatus", value);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "ammoPercent", num9);
			stringBuilder.Append(',');
			stringBuilder.Append("\"crewLevel\":").Append(num14).Append(',');
			stringBuilder.Append("\"crewXp\":").Append(num15).Append(',');
			stringBuilder.Append("\"crewXpCurrent\":").Append(num16).Append(',');
			stringBuilder.Append("\"crewXpRequired\":").Append(num17).Append(',');
			AppendFloat(stringBuilder, "crewProgress", value2);
			stringBuilder.Append(',');
			stringBuilder.Append("\"resupplying\":").Append(flag2 ? "true" : "false").Append(',');
			stringBuilder.Append("\"canResupply\":").Append(flag4 ? "true" : "false").Append(',');
			stringBuilder.Append("\"isRadar\":").Append((text == "Radar") ? "true" : "false").Append(',');
			stringBuilder.Append("\"hasPosition\":").Append(EntityManager.HasComponent<DefensePosition>(entity) ? "true" : "false").Append(',');
			AppendFloat(stringBuilder, "x", float5.x);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "y", float5.y);
			stringBuilder.Append(',');
			AppendFloat(stringBuilder, "z", float5.z);
			stringBuilder.Append('}');
			return stringBuilder.ToString();
		}

		private string GetDefenseDisplayName(Entity entity, string label, int runtimeId)
		{
			string text = ((label == "Radar") ? "" : " Battery");
			string result = ((label == "Radar") ? ("Early Warning Radar #" + runtimeId) : (label + text + " #" + runtimeId));
			if (EntityManager.HasComponent<WarDefenseIdentity>(entity))
			{
				string text2 = EntityManager.GetComponentData<WarDefenseIdentity>(entity).CustomName.ToString().Trim();
				if (!string.IsNullOrEmpty(text2))
				{
					return text2;
				}
			}
			return result;
		}

		private string BuildUnarmedDefenseSitesJson()
		{
			StringBuilder sites = new StringBuilder(1536);
			sites.Append('[');
			bool first = true;
			float warningThreshold = math.clamp(WarRuntimeSettings.LowAmmoWarningRatio, 0.05f, 0.75f);
			int warningPercent = (int)math.round(warningThreshold * 100f);
			Action<EntityQuery, string> action = (EntityQuery query, string label) =>
			{
				if (query.IsEmptyIgnoreFilter)
				{
					return;
				}
				using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
				using NativeArray<DefensePosition> nativeArray2 = query.ToComponentDataArray<DefensePosition>(Allocator.Temp);
				int num = math.min(nativeArray.Length, nativeArray2.Length);
				for (int i = 0; i < num; i++)
				{
					Entity entity = nativeArray[i];
					if (!(entity == Entity.Null) && EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
					{
						DefenseLogisticsStatus defenseLogisticsStatus = (EntityManager.HasComponent<WarDefenseLogistics>(entity) ? EntityManager.GetComponentData<WarDefenseLogistics>(entity).Status : DefenseLogisticsStatus.Operational);
						if (defenseLogisticsStatus != DefenseLogisticsStatus.Resupplying)
						{
							int runtimeId = 0;
							int num2 = 0;
							int num3 = 0;
							float num4 = 1f;
							bool flag = defenseLogisticsStatus == DefenseLogisticsStatus.CrewShortage || defenseLogisticsStatus == DefenseLogisticsStatus.Disabled;
							string text = string.Empty;
							switch (label)
							{
							case "Gepard":
							{
								WarGepardInstallation componentData5 = EntityManager.GetComponentData<WarGepardInstallation>(entity);
								runtimeId = componentData5.RuntimeId;
								num2 = math.max(0, componentData5.Ammo);
								num3 = math.max(0, componentData5.MagazineCapacity);
								num4 = ((num3 > 0) ? ((float)num2 / (float)num3) : 1f);
								flag |= componentData5.State == DefenseCombatState.Disabled || componentData5.Ammo <= 0;
								text = num2 + " / " + num3 + " rounds";
								break;
							}
							case "Patriot":
							{
								WarPatriotInstallation componentData3 = EntityManager.GetComponentData<WarPatriotInstallation>(entity);
								runtimeId = componentData3.RuntimeId;
								num2 = math.max(0, componentData3.Ammo);
								num3 = math.max(0, componentData3.MagazineCapacity);
								num4 = ((num3 > 0) ? ((float)num2 / (float)num3) : 1f);
								flag |= componentData3.State == PatriotState.Empty || componentData3.Ammo <= 0;
								text = num2 + " / " + num3 + " missiles";
								break;
							}
							case "Pantsir":
							{
								WarPantsirInstallation componentData6 = EntityManager.GetComponentData<WarPantsirInstallation>(entity);
								runtimeId = componentData6.RuntimeId;
								int num5 = math.max(0, componentData6.MissileAmmo);
								int num6 = math.max(0, componentData6.MissileCapacity);
								int num7 = math.max(0, componentData6.GunAmmo);
								int num8 = math.max(0, componentData6.GunCapacity);
								float x = ((num6 > 0) ? ((float)num5 / (float)num6) : 1f);
								float y = ((num8 > 0) ? ((float)num7 / (float)num8) : 1f);
								num4 = math.min(x, y);
								flag |= componentData6.State == AdvancedDefenseState.Disabled || (componentData6.MissileAmmo <= 0 && componentData6.GunAmmo <= 0);
								text = num5 + " / " + num6 + " missiles, " + num7 + " / " + num8 + " rounds";
								break;
							}
							case "THAAD":
							{
								WarThaadInstallation componentData4 = EntityManager.GetComponentData<WarThaadInstallation>(entity);
								runtimeId = componentData4.RuntimeId;
								num2 = math.max(0, componentData4.MissileAmmo);
								num3 = math.max(0, componentData4.MissileCapacity);
								num4 = ((num3 > 0) ? ((float)num2 / (float)num3) : 1f);
								flag |= componentData4.State == AdvancedDefenseState.Disabled || componentData4.MissileAmmo <= 0;
								text = num2 + " / " + num3 + " missiles";
								break;
							}
							case "C-RAM":
							{
								WarCramInstallation componentData2 = EntityManager.GetComponentData<WarCramInstallation>(entity);
								runtimeId = componentData2.RuntimeId;
								num2 = math.max(0, componentData2.GunAmmo);
								num3 = math.max(0, componentData2.GunCapacity);
								num4 = ((num3 > 0) ? ((float)num2 / (float)num3) : 1f);
								flag |= componentData2.State == AdvancedDefenseState.Disabled || componentData2.GunAmmo <= 0;
								text = num2 + " / " + num3 + " rounds";
								break;
							}
							case "M-SAM":
							{
								WarMsamInstallation componentData = EntityManager.GetComponentData<WarMsamInstallation>(entity);
								runtimeId = componentData.RuntimeId;
								num2 = math.max(0, componentData.MissileAmmo);
								num3 = math.max(0, componentData.MissileCapacity);
								num4 = ((num3 > 0) ? ((float)num2 / (float)num3) : 1f);
								flag |= componentData.State == AdvancedDefenseState.Disabled || componentData.MissileAmmo <= 0;
								text = num2 + " / " + num3 + " missiles";
								break;
							}
							}
							bool flag2 = num4 <= warningThreshold;
							if (flag || flag2)
							{
								string value = defenseLogisticsStatus switch
								{
									DefenseLogisticsStatus.Disabled => "Logistics unavailable", 
									DefenseLogisticsStatus.CrewShortage => "Crew shortage", 
									_ => flag ? "Out of munitions" : ("Low ammunition (≤" + warningPercent + "%)"), 
								};
								if (!first)
								{
									sites.Append(',');
								}
								first = false;
								float3 value2 = nativeArray2[i].Value;
								sites.Append('{');
								sites.Append("\"entityIndex\":").Append(entity.Index).Append(',');
								sites.Append("\"entityVersion\":").Append(entity.Version).Append(',');
								sites.Append("\"nativeFocus\":0,");
								AppendString(sites, "name", GetDefenseDisplayName(entity, label, runtimeId));
								sites.Append(',');
								AppendString(sites, "state", value);
								sites.Append(',');
								AppendString(sites, "detail", text + " (" + math.round(num4 * 100f) + "%)");
								sites.Append(',');
								sites.Append("\"hasPosition\":true,");
								AppendFloat(sites, "x", value2.x);
								sites.Append(',');
								AppendFloat(sites, "y", value2.y);
								sites.Append(',');
								AppendFloat(sites, "z", value2.z);
								sites.Append('}');
							}
						}
					}
				}
			};
			action(_gepardQuery, "Gepard");
			action(_patriotQuery, "Patriot");
			action(_pantsirQuery, "Pantsir");
			action(_thaadQuery, "THAAD");
			action(_cramQuery, "C-RAM");
			action(_msamQuery, "M-SAM");
			sites.Append(']');
			return sites.ToString();
		}

		private string BuildStrategicDamageSitesJson()
		{
			if (_strategicDamageUiQuery.IsEmptyIgnoreFilter)
			{
				return "[]";
			}
			StringBuilder stringBuilder = new StringBuilder(1024);
			stringBuilder.Append('[');
			bool flag = true;
			using (NativeArray<Entity> nativeArray = _strategicDamageUiQuery.ToEntityArray(Allocator.Temp))
			{
				using NativeArray<WarStrategicDamage> nativeArray2 = _strategicDamageUiQuery.ToComponentDataArray<WarStrategicDamage>(Allocator.Temp);
				int num = math.min(nativeArray.Length, nativeArray2.Length);
				for (int i = 0; i < num; i++)
				{
					Entity entity = nativeArray[i];
					if (entity == Entity.Null || !EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity) || EntityManager.HasComponent<Unspawned>(entity))
					{
						continue;
					}
					WarStrategicDamage warStrategicDamage = nativeArray2[i];
					if ((warStrategicDamage.State != StrategicDamageState.Destroyed || !EntityManager.HasComponent<Building>(entity) || EntityManager.HasComponent<Destroyed>(entity)) && (!(warStrategicDamage.Integrity >= 100f) || warStrategicDamage.State != StrategicDamageState.Operational))
					{
						float3 float5 = float3.zero;
						bool flag2 = false;
						if (EntityManager.HasComponent<Game.Objects.Transform>(entity))
						{
							float5 = EntityManager.GetComponentData<Game.Objects.Transform>(entity).m_Position;
							flag2 = true;
						}
						else if (EntityManager.HasComponent<DefensePosition>(entity))
						{
							float5 = EntityManager.GetComponentData<DefensePosition>(entity).Value;
							flag2 = true;
						}
						bool flag3 = EntityManager.HasComponent<Building>(entity) && EntityManager.HasComponent<Destroyed>(entity);
						bool flag4 = warStrategicDamage.Integrity < 100f && !flag3;
						string value = warStrategicDamage.Name.ToString();
						if (string.IsNullOrEmpty(value))
						{
							value = "Strategic Asset #" + entity.Index;
						}
						if (!flag)
						{
							stringBuilder.Append(',');
						}
						flag = false;
						stringBuilder.Append('{');
						stringBuilder.Append("\"entityIndex\":").Append(entity.Index).Append(',');
						stringBuilder.Append("\"entityVersion\":").Append(entity.Version).Append(',');
						stringBuilder.Append("\"nativeFocus\":1,");
						AppendString(stringBuilder, "name", value);
						stringBuilder.Append(',');
						AppendString(stringBuilder, "state", warStrategicDamage.State.ToString());
						stringBuilder.Append(',');
						AppendString(stringBuilder, "category", warStrategicDamage.Category.ToString());
						stringBuilder.Append(',');
						AppendFloat(stringBuilder, "integrity", math.clamp(warStrategicDamage.Integrity, 0f, 100f));
						stringBuilder.Append(',');
						stringBuilder.Append("\"repairDelayHours\":").Append(math.max(0, warStrategicDamage.RepairDelayHours)).Append(',');
						stringBuilder.Append("\"repairing\":").Append(flag4 ? "true" : "false").Append(',');
						stringBuilder.Append("\"hasPosition\":").Append(flag2 ? "true" : "false").Append(',');
						AppendFloat(stringBuilder, "x", float5.x);
						stringBuilder.Append(',');
						AppendFloat(stringBuilder, "y", float5.y);
						stringBuilder.Append(',');
						AppendFloat(stringBuilder, "z", float5.z);
						stringBuilder.Append('}');
					}
				}
			}
			stringBuilder.Append(']');
			return stringBuilder.ToString();
		}

		private static float StrategicWorldSensorRangeKm(string profileId, string kind)
		{
			string text = (profileId ?? string.Empty).ToLowerInvariant();
			if (text == "trml4d")
			{
				return 260f;
			}
			if (text == "early_warning_radar" || kind == "radar")
			{
				return 180f;
			}
			switch (text)
			{
			case "thaad":
			case "skysonic":
				return 180f;
			case "samp_t_ng":
				return 120f;
			case "patriot":
				return 120f;
			case "msam":
			case "barak8":
				return 90f;
			case "iris_t_slm":
			case "nasams3":
				return 70f;
			case "iron_dome":
			case "pantsir":
				return 40f;
			case "type93":
			case "avenger":
				return 30f;
			case "skyranger30":
			case "pgz09":
			case "gepard":
			case "shika":
			case "zu23":
			case "cram":
				return 20f;
			default:
				switch (kind)
				{
				case "patriot":
					return 120f;
				case "thaad":
					return 180f;
				case "msam":
					return 90f;
				case "pantsir":
					return 40f;
				case "gepard":
				case "cram":
					return 20f;
				default:
					return 0f;
				}
			}
		}

		private void AppendDefenseAssets(EntityQuery query, string kind, string label, Action<string, int, string, float3, float, Entity> appendAsset)
		{
			if (query.IsEmptyIgnoreFilter)
			{
				return;
			}
			using NativeArray<Entity> nativeArray = query.ToEntityArray(Allocator.Temp);
			using NativeArray<DefensePosition> nativeArray2 = query.ToComponentDataArray<DefensePosition>(Allocator.Temp);
			int num = math.min(nativeArray.Length, nativeArray2.Length);
			for (int i = 0; i < num; i++)
			{
				Entity entity = nativeArray[i];
				if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
				{
					int arg = 0;
					float arg2 = 0f;
					switch (kind)
					{
					case "gepard":
					{
						WarGepardInstallation componentData6 = EntityManager.GetComponentData<WarGepardInstallation>(entity);
						arg = componentData6.RuntimeId;
						arg2 = componentData6.EngagementRange;
						break;
					}
					case "patriot":
					{
						WarPatriotInstallation componentData5 = EntityManager.GetComponentData<WarPatriotInstallation>(entity);
						arg = componentData5.RuntimeId;
						arg2 = componentData5.EngagementRange;
						break;
					}
					case "pantsir":
					{
						WarPantsirInstallation componentData4 = EntityManager.GetComponentData<WarPantsirInstallation>(entity);
						arg = componentData4.RuntimeId;
						arg2 = componentData4.MissileRange;
						break;
					}
					case "thaad":
					{
						WarThaadInstallation componentData3 = EntityManager.GetComponentData<WarThaadInstallation>(entity);
						arg = componentData3.RuntimeId;
						arg2 = componentData3.EngagementRange;
						break;
					}
					case "cram":
					{
						WarCramInstallation componentData2 = EntityManager.GetComponentData<WarCramInstallation>(entity);
						arg = componentData2.RuntimeId;
						arg2 = componentData2.GunRange;
						break;
					}
					case "msam":
					{
						WarMsamInstallation componentData = EntityManager.GetComponentData<WarMsamInstallation>(entity);
						arg = componentData.RuntimeId;
						arg2 = componentData.EngagementRange;
						break;
					}
					}
					appendAsset(kind, arg, label + " #" + arg, nativeArray2[i].Value, arg2, entity);
				}
			}
		}

		private static bool WithinAnyRadar(float3 world, List<float3> radarPositions, List<float> radarRanges)
		{
			float2 float5 = new float2(world.x, world.z);
			int num = math.min(radarPositions.Count, radarRanges.Count);
			for (int i = 0; i < num; i++)
			{
				float3 float6 = radarPositions[i];
				float num2 = radarRanges[i];
				if (math.lengthsq(float5 - new float2(float6.x, float6.z)) <= num2 * num2)
				{
					return true;
				}
			}
			return false;
		}

		private static string ThreatClassLabel(ThreatClass threatClass)
		{
			return threatClass switch
			{
				ThreatClass.Drone => "Drone", 
				ThreatClass.Aircraft => "Aircraft", 
				ThreatClass.CruiseMissile => "Cruise Missile", 
				ThreatClass.BallisticMissile => "Ballistic Missile", 
				ThreatClass.Hypersonic => "Hypersonic Missile", 
				ThreatClass.GroundUnit => "Ground Unit", 
				_ => threatClass.ToString(), 
			};
		}

		private static float Max(float a, float b, float c)
		{
			return math.max(a, math.max(b, c));
		}

		private static float3 ToFloat3(Vector3 value)
		{
			return new float3(value.x, value.y, value.z);
		}

		private void AppendGroundDefenseCounts(StringBuilder sb)
		{
			GroundInvasionSystem existingSystemManaged = World.GetExistingSystemManaged<GroundInvasionSystem>();
			sb.Append("\"groundTowTotal\":").Append(existingSystemManaged?.DefenseCount(1) ?? 0).Append(',');
			sb.Append("\"groundM1167Total\":").Append(existingSystemManaged?.DefenseCount(2) ?? 0).Append(',');
		}

		private static void AppendString(StringBuilder sb, string key, string value)
		{
			sb.Append('"').Append(key).Append("\":\"")
				.Append(Escape(value))
				.Append('"');
		}

		private static void AppendFloat(StringBuilder sb, string key, float value)
		{
			sb.Append('"').Append(key).Append("\":")
				.Append(UiJsonText.Number(value));
		}

		private static string Escape(string value)
		{
			return UiJsonText.Escape(value);
		}

		private void InitializeWorldNews()
		{
			_worldNewsBinding = new GetterValueBinding<string>("WarSkylinesII", "WorldNewsState", () => _worldNewsJson);
			AddBinding(_worldNewsBinding);
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "SetWorldNewsSetting", SetWorldNewsSetting));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "OpenWorldNews", (string value) =>
			{
				if (TryNewsId(value, out var id))
				{
					OpenWorldNews(id);
				}
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "WorldNewsOpened", (string value) =>
			{
				if (TryNewsId(value, out var id))
				{
					WorldNewsOpened(id);
				}
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "DeferWorldNews", (string value) =>
			{
				if (TryNewsId(value, out var id))
				{
					DeferWorldNews(id);
				}
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "MarkWorldNewsRead", (string value) =>
			{
				if (TryNewsId(value, out var id))
				{
					MarkWorldNewsRead(id);
				}
			}));
			AddBinding(new TriggerBinding<string>("WarSkylinesII", "ResolveWorldNews", ResolveWorldNews));
		}

		private bool TryNewsId(string value, out int id)
		{
			id = 0;
			string[] array = (value ?? "").Split('|');
			if (array.Length == 2 && int.TryParse(array[0], out id) && int.TryParse(array[1], out var result))
			{
				return result == _uiSessionId;
			}
			return false;
		}

		private void TickWorldNews(Entity city)
		{
			if (EntityManager.HasComponent<WarSavePreferences>(city))
			{
				if (_worldNewsCity != city)
				{
					_worldNewsCity = city;
					_worldNewsRevision = int.MinValue;
					_worldNewsGeoRevision = int.MinValue;
					_worldNewsRequestedId = 0;
					_worldNewsOpenedId = 0;
					_worldNewsError = "";
					_worldNewsPause.Reset();
				}
				if (_worldNewsPause.OwnsPause && _worldNewsSimulation != null && _worldNewsSimulation.selectedSpeed != 0f)
				{
					_worldNewsPause.Observe(_worldNewsSimulation.selectedSpeed);
					_worldNewsRevision = int.MinValue;
				}
				WarSavePreferences componentData = EntityManager.GetComponentData<WarSavePreferences>(city);
				if ((componentData.StrategicWorldEnabled == 0 || componentData.WorldNewsPopups == 0 || componentData.WorldNewsAutoPause == 0) && _worldNewsPause.OwnsPause)
				{
					ReleaseWorldNewsPause();
				}
				if (componentData.WorldNewsRevision != _worldNewsRevision || componentData.GeopoliticsRevision != _worldNewsGeoRevision || StrategicWorldSimulationSystem.CurrentMinuteKey >= _worldNewsNextAvailabilityMinute)
				{
					RefreshWorldNews();
				}
			}
		}

		private void RefreshWorldNews()
		{
			if (TryGetSavePreferences(out var city, out var preferences))
			{
				_worldNewsJson = WorldNewsService.Json(EntityManager, city, preferences, _worldNewsRequestedId, _worldNewsError, _worldNewsPause.OwnsPause, StrategicWorldSimulationSystem.CurrentMinuteKey).Insert(1, "\"responseId\":" + _worldNewsResponseId + ",\"sessionId\":" + _uiSessionId + ",");
				_worldNewsRevision = preferences.WorldNewsRevision;
				_worldNewsGeoRevision = preferences.GeopoliticsRevision;
				_worldNewsNextAvailabilityMinute = DiplomaticAgreements.NextAvailabilityChange(preferences, StrategicWorldSimulationSystem.CurrentMinuteKey);
				if (_worldNewsBinding != null)
				{
					_worldNewsBinding.Update();
				}
			}
		}

		private void SetWorldNewsSetting(string value)
		{
			string[] array = (value ?? "").Split('|');
			if (array.Length == 3 && (!(array[1] != "0") || !(array[1] != "1")) && int.TryParse(array[2], out var result) && result == _uiSessionId && TryGetSavePreferences(out var city, out var preferences))
			{
				byte b = ((array[1] == "1") ? ((byte)1) : ((byte)0));
				switch (array[0])
				{
				default:
					return;
				case "pause":
					preferences.WorldNewsAutoPause = b;
					break;
				case "popups":
					preferences.WorldNewsPopups = b;
					break;
				case "major":
					preferences.WorldNewsMajorAlerts = b;
					break;
				}
				preferences.WorldNewsRevision++;
				EntityManager.SetComponentData(city, preferences);
				UiTelemetryRevision.MarkPersistence();
				if (b == 0 && (array[0] == "pause" || array[0] == "popups"))
				{
					ReleaseWorldNewsPause();
				}
				RefreshWorldNews();
			}
		}

		private void OpenWorldNews(int id)
		{
			if (TryGetSavePreferences(out var _, out var preferences) && WorldNewsService.Load(preferences).Any((WorldNewsRecord r) => r.Id == id && r.Tier == "WORLD"))
			{
				_worldNewsRequestedId = id;
				_worldNewsOpenedId = 0;
				_worldNewsError = "";
				RefreshWorldNews();
			}
		}

		private void WorldNewsOpened(int id)
		{
			if (id != _worldNewsOpenedId && TryGetSavePreferences(out var _, out var preferences) && preferences.StrategicWorldEnabled != 0 && preferences.StrategicSetupCompleted != 0)
			{
				WorldNewsRecord worldNewsRecord = WorldNewsService.Load(preferences).FirstOrDefault((WorldNewsRecord n) => n.Id == id && n.Tier == "WORLD" && string.IsNullOrEmpty(n.Choice));
				if (worldNewsRecord != null && (_worldNewsRequestedId == id || (preferences.WorldNewsPopups != 0 && !worldNewsRecord.Snoozed)))
				{
					_worldNewsOpenedId = id;
					_worldNewsSimulation = World.GetOrCreateSystemManaged<SimulationSystem>();
					_worldNewsSimulation.selectedSpeed = _worldNewsPause.Open(_worldNewsSimulation.selectedSpeed, preferences.WorldNewsAutoPause != 0);
					RefreshWorldNews();
				}
			}
		}

		private void ReleaseWorldNewsPause()
		{
			if (_worldNewsSimulation != null && _worldNewsCity == _citySystem.City)
			{
				_worldNewsSimulation.selectedSpeed = _worldNewsPause.Close(_worldNewsSimulation.selectedSpeed);
			}
			else
			{
				_worldNewsPause.Reset();
			}
			_worldNewsRevision = int.MinValue;
		}

		private void DeferWorldNews(int id)
		{
			if (TryGetSavePreferences(out var city, out var _))
			{
				WorldNewsService.Defer(EntityManager, city, id);
				_worldNewsRequestedId = 0;
				_worldNewsOpenedId = 0;
				_worldNewsError = "";
				ReleaseWorldNewsPause();
				RefreshWorldNews();
			}
		}

		private void ResolveWorldNews(string value)
		{
			string[] array = (value ?? "").Split('|');
			if (array.Length == 3 && int.TryParse(array[0], out var result) && int.TryParse(array[2], out var result2) && result2 == _uiSessionId && TryGetSavePreferences(out var city, out var _))
			{
				if (WorldNewsService.Resolve(EntityManager, city, result, array[1], out var result3, ResearchMinute))
				{
					_worldNewsError = "";
					_worldNewsRequestedId = 0;
					_worldNewsOpenedId = 0;
					ReleaseWorldNewsPause();
					RefreshGeopoliticsBinding();
				}
				else
				{
					_worldNewsError = result3;
				}
				_worldNewsResponseId++;
				RefreshWorldNews();
			}
		}

		private void MarkWorldNewsRead(int id)
		{
			if (TryGetSavePreferences(out var city, out var preferences) && id > preferences.WorldNewsMajorSeen && id <= preferences.GeopoliticsSequence)
			{
				preferences.WorldNewsMajorSeen = id;
				preferences.WorldNewsRevision++;
				EntityManager.SetComponentData(city, preferences);
				UiTelemetryRevision.MarkPersistence();
				RefreshWorldNews();
			}
		}

		[Preserve]
		public WarDebugUISystem()
		{
		}
	}
}
