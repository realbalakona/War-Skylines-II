using System;
using System.Text.RegularExpressions;
using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WarSkylinesII.UI
{
	public struct WarSavePreferences : IComponentData, IQueryTypeParameter, ISerializable
	{
		public const int CurrentSchema = 24;

		public int SchemaVersion;

		public int ResearchTimePercent;

		public FixedString512Bytes DiplomaticAgreements;

		public int DefenseResearchBit;

		public int PendingCommandBit;

		public long DefenseResearchDue;

		public long CommandResearchDue;

		public long DiplomacyAILastMinute;

		public int CommandResearchMask;

		public byte WorldNewsThreatSeen;

		public FixedString512Bytes RadarSharingPairs;

		private PackedWorldNewsArchive _worldNewsArchive;

		public int WorldNewsRevision;

		public int WorldNewsMajorSeen;

		public int WorldNewsExpiredPending;

		public long WorldNewsLastBriefMinute;

		public byte WorldNewsAutoPause;

		public byte WorldNewsPopups;

		public byte WorldNewsMajorAlerts;

		public float WindowX;

		public float WindowY;

		public int ActivePage;

		public int RadarFilterMask;

		public int RadarCenterMode;

		public byte FollowRadarSelection;

		public byte ShowNoRadarWarning;

		public int RadarRefreshMode;

		public byte AutoResupplyEnabled;

		public byte WarDirectorEnabled;

		public float WarDirectorAnchorX;

		public float WarDirectorAnchorY;

		public float WarDirectorAnchorZ;

		public float WarDirectorDirectionX;

		public float WarDirectorDirectionY;

		public float WarDirectorDirectionZ;

		public int EconomyMode;

		public float MilitaryTaxAllocationPercent;

		public int CombatEffectsQuality;

		public int SmokeQuality;

		public int CountermeasureQuality;

		public int AttackDirectionMask;

		public float ThreatScale;

		public int Difficulty;

		public long MilitaryFunds;

		public byte CityDamageEnabled;

		public long CivilianCasualties;

		public long MilitaryCasualties;

		public int ResupplyCostPercent;

		public int UiScalePercent;

		public float LauncherX;

		public float LauncherY;

		public int QuickPanelMask;

		public float QuickRadarX;

		public float QuickRadarY;

		public float QuickRadarW;

		public float QuickRadarH;

		public float QuickAlertsX;

		public float QuickAlertsY;

		public float QuickAlertsW;

		public float QuickAlertsH;

		public float QuickDefenseX;

		public float QuickDefenseY;

		public float QuickDefenseW;

		public float QuickDefenseH;

		public float QuickAttackX;

		public float QuickAttackY;

		public float QuickAttackW;

		public float QuickAttackH;

		public int UiLanguage;

		public float QuickUpkeepX;

		public float QuickUpkeepY;

		public float QuickUpkeepW;

		public float QuickUpkeepH;

		public byte InitialSetupCompleted;

		public float InitialSetupX;

		public float InitialSetupY;

		public float InitialSetupW;

		public float InitialSetupH;

		public int SirenSelection;

		public int SirenVolumePercent;

		public int EscalationMultiplierPercent;

		public int LowAmmoWarningPercent;

		public int AcquisitionMask;

		public byte StrategicWorldEnabled;

		public byte StrategicSetupCompleted;

		public float StrategicCityLatitude;

		public float StrategicCityLongitude;

		public int StrategicGeographicNationCode;

		public int StrategicHomeNationCode;

		public byte StrategicCityState;

		public byte StrategicEnemySelectionMode;

		public int StrategicEnemyNationCode;

		public byte StrategicEnemyRevealed;

		public int StrategicWorldLayerMask;

		public int StrategicWorldPanelMask;

		public long StrategicWorldEpochMinute;

		public byte GeopoliticsMode;

		public byte StrategicWorldViewMode;

		public byte TabletUiFramesEnabled;

		public byte GeopoliticsInitialized;

		public int GeopoliticsLastStoryPhaseOrder;

		public long GeopoliticsLastDynamicNewsMinute;

		public long GeopoliticsLastCivilianCasualties;

		public long GeopoliticsPendingCivilianCasualties;

		public int GeopoliticsSequence;

		public int GeopoliticsRevision;

		public long GeopoliticsLastBaselineEventMinute;

		public int GeopoliticsRelationshipRevision;

		public FixedString512Bytes GeopoliticsNewsEntries;

		public FixedString4096Bytes GeopoliticsRelationshipEntries;

		public FixedString4096Bytes WorldNewsArchive
		{
			get
			{
				return new FixedString4096Bytes(_worldNewsArchive.ToBase64());
			}
			set
			{
				_worldNewsArchive.SetBase64(value.ToString());
			}
		}

		public bool HasWorldNewsArchive => _worldNewsArchive.HasData;

		// Fix57: ground research (BMP-3, Bradley, battalions, batteries) has no fields of its own, because the
		// game's ECS registry refuses a new layout for this component. Owned bits live in CommandResearchMask
		// bits 24-29 and a running project in PendingCommandBit bits 24-29; command research uses bits 0-23 and
		// older builds strip the rest. A running ground project holds the shared defense slot, so its due time is
		// DefenseResearchDue. See GroundInvasion.GroundResearch.
		public int GroundResearchMask
		{
			get
			{
				return GroundInvasion.GroundResearch.High(CommandResearchMask);
			}
			set
			{
				CommandResearchMask = GroundInvasion.GroundResearch.WithHigh(CommandResearchMask, value);
			}
		}

		public int GroundResearchBit
		{
			get
			{
				return GroundInvasion.GroundResearch.High(PendingCommandBit);
			}
			set
			{
				PendingCommandBit = GroundInvasion.GroundResearch.WithHigh(PendingCommandBit, value);
			}
		}

		public int CommandResearchPending => PendingCommandBit & GroundInvasion.GroundResearch.CommandBits;

		public static WarSavePreferences CreateDefault()
		{
			return new WarSavePreferences
			{
				SchemaVersion = 25,
				ResearchTimePercent = 100,
				WorldNewsAutoPause = 1,
				WorldNewsPopups = 1,
				WorldNewsMajorAlerts = 1,
				WindowX = -1f,
				WindowY = 58f,
				ActivePage = 0,
				RadarFilterMask = 59,
				RadarCenterMode = 0,
				FollowRadarSelection = 1,
				ShowNoRadarWarning = 1,
				RadarRefreshMode = 1,
				AutoResupplyEnabled = 1,
				WarDirectorEnabled = 1,
				WarDirectorAnchorX = 0f,
				WarDirectorAnchorY = 0f,
				WarDirectorAnchorZ = 0f,
				WarDirectorDirectionX = 0f,
				WarDirectorDirectionY = 0f,
				WarDirectorDirectionZ = 1f,
				EconomyMode = 0,
				MilitaryTaxAllocationPercent = 10f,
				CombatEffectsQuality = 1,
				SmokeQuality = 1,
				CountermeasureQuality = 1,
				AttackDirectionMask = 15,
				ThreatScale = 1f,
				Difficulty = 1,
				MilitaryFunds = 50000L,
				CityDamageEnabled = 1,
				CivilianCasualties = 0L,
				MilitaryCasualties = 0L,
				ResupplyCostPercent = 100,
				UiScalePercent = 100,
				LauncherX = -1f,
				LauncherY = 105f,
				QuickPanelMask = 16,
				QuickRadarX = -1f,
				QuickRadarY = 105f,
				QuickRadarW = 242f,
				QuickRadarH = 214f,
				QuickAlertsX = -1f,
				QuickAlertsY = 325f,
				QuickAlertsW = 242f,
				QuickAlertsH = 132f,
				QuickDefenseX = -1f,
				QuickDefenseY = 463f,
				QuickDefenseW = 242f,
				QuickDefenseH = 133f,
				QuickAttackX = -1f,
				QuickAttackY = 602f,
				QuickAttackW = 242f,
				QuickAttackH = 96f,
				UiLanguage = 0,
				QuickUpkeepX = -1f,
				QuickUpkeepY = 430f,
				QuickUpkeepW = 225f,
				QuickUpkeepH = 112f,
				InitialSetupCompleted = 0,
				InitialSetupX = -1f,
				InitialSetupY = 72f,
				InitialSetupW = 570f,
				InitialSetupH = 560f,
				SirenSelection = 0,
				SirenVolumePercent = 70,
				EscalationMultiplierPercent = 100,
				LowAmmoWarningPercent = 25,
				AcquisitionMask = 0,
				StrategicWorldEnabled = 1,
				StrategicSetupCompleted = 0,
				StrategicCityLatitude = 0f,
				StrategicCityLongitude = 0f,
				StrategicGeographicNationCode = 0,
				StrategicHomeNationCode = 0,
				StrategicCityState = 0,
				StrategicEnemySelectionMode = 0,
				StrategicEnemyNationCode = 0,
				StrategicEnemyRevealed = 0,
				StrategicWorldLayerMask = 30719,
				StrategicWorldPanelMask = 15,
				StrategicWorldEpochMinute = 0L,
				GeopoliticsMode = 0,
				StrategicWorldViewMode = 0,
				TabletUiFramesEnabled = 1,
				GeopoliticsInitialized = 0,
				GeopoliticsLastStoryPhaseOrder = 0,
				GeopoliticsLastDynamicNewsMinute = 0L,
				GeopoliticsLastCivilianCasualties = 0L,
				GeopoliticsPendingCivilianCasualties = 0L,
				GeopoliticsSequence = 0,
				GeopoliticsRevision = 0,
				GeopoliticsLastBaselineEventMinute = 0L,
				GeopoliticsRelationshipRevision = 0,
				GeopoliticsNewsEntries = default,
				GeopoliticsRelationshipEntries = default
			};
		}

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			SchemaVersion = 25;
			int schemaVersion = SchemaVersion;
			writer.Write(schemaVersion);
			float windowX = WindowX;
			writer.Write(windowX);
			float windowY = WindowY;
			writer.Write(windowY);
			int activePage = ActivePage;
			writer.Write(activePage);
			int radarFilterMask = RadarFilterMask;
			writer.Write(radarFilterMask);
			int radarCenterMode = RadarCenterMode;
			writer.Write(radarCenterMode);
			byte followRadarSelection = FollowRadarSelection;
			writer.Write(followRadarSelection);
			byte showNoRadarWarning = ShowNoRadarWarning;
			writer.Write(showNoRadarWarning);
			int radarRefreshMode = RadarRefreshMode;
			writer.Write(radarRefreshMode);
			byte autoResupplyEnabled = AutoResupplyEnabled;
			writer.Write(autoResupplyEnabled);
			byte warDirectorEnabled = WarDirectorEnabled;
			writer.Write(warDirectorEnabled);
			float warDirectorAnchorX = WarDirectorAnchorX;
			writer.Write(warDirectorAnchorX);
			float warDirectorAnchorY = WarDirectorAnchorY;
			writer.Write(warDirectorAnchorY);
			float warDirectorAnchorZ = WarDirectorAnchorZ;
			writer.Write(warDirectorAnchorZ);
			float warDirectorDirectionX = WarDirectorDirectionX;
			writer.Write(warDirectorDirectionX);
			float warDirectorDirectionY = WarDirectorDirectionY;
			writer.Write(warDirectorDirectionY);
			float warDirectorDirectionZ = WarDirectorDirectionZ;
			writer.Write(warDirectorDirectionZ);
			int economyMode = EconomyMode;
			writer.Write(economyMode);
			float militaryTaxAllocationPercent = MilitaryTaxAllocationPercent;
			writer.Write(militaryTaxAllocationPercent);
			int combatEffectsQuality = CombatEffectsQuality;
			writer.Write(combatEffectsQuality);
			int smokeQuality = SmokeQuality;
			writer.Write(smokeQuality);
			int countermeasureQuality = CountermeasureQuality;
			writer.Write(countermeasureQuality);
			int attackDirectionMask = AttackDirectionMask;
			writer.Write(attackDirectionMask);
			float threatScale = ThreatScale;
			writer.Write(threatScale);
			int difficulty = Difficulty;
			writer.Write(difficulty);
			long militaryFunds = MilitaryFunds;
			writer.Write(militaryFunds);
			byte cityDamageEnabled = CityDamageEnabled;
			writer.Write(cityDamageEnabled);
			long civilianCasualties = CivilianCasualties;
			writer.Write(civilianCasualties);
			long militaryCasualties = MilitaryCasualties;
			writer.Write(militaryCasualties);
			int resupplyCostPercent = ResupplyCostPercent;
			writer.Write(resupplyCostPercent);
			int uiScalePercent = UiScalePercent;
			writer.Write(uiScalePercent);
			float launcherX = LauncherX;
			writer.Write(launcherX);
			float launcherY = LauncherY;
			writer.Write(launcherY);
			int quickPanelMask = QuickPanelMask;
			writer.Write(quickPanelMask);
			float quickRadarX = QuickRadarX;
			writer.Write(quickRadarX);
			float quickRadarY = QuickRadarY;
			writer.Write(quickRadarY);
			float quickRadarW = QuickRadarW;
			writer.Write(quickRadarW);
			float quickRadarH = QuickRadarH;
			writer.Write(quickRadarH);
			float quickAlertsX = QuickAlertsX;
			writer.Write(quickAlertsX);
			float quickAlertsY = QuickAlertsY;
			writer.Write(quickAlertsY);
			float quickAlertsW = QuickAlertsW;
			writer.Write(quickAlertsW);
			float quickAlertsH = QuickAlertsH;
			writer.Write(quickAlertsH);
			float quickDefenseX = QuickDefenseX;
			writer.Write(quickDefenseX);
			float quickDefenseY = QuickDefenseY;
			writer.Write(quickDefenseY);
			float quickDefenseW = QuickDefenseW;
			writer.Write(quickDefenseW);
			float quickDefenseH = QuickDefenseH;
			writer.Write(quickDefenseH);
			float quickAttackX = QuickAttackX;
			writer.Write(quickAttackX);
			float quickAttackY = QuickAttackY;
			writer.Write(quickAttackY);
			float quickAttackW = QuickAttackW;
			writer.Write(quickAttackW);
			float quickAttackH = QuickAttackH;
			writer.Write(quickAttackH);
			int uiLanguage = UiLanguage;
			writer.Write(uiLanguage);
			float quickUpkeepX = QuickUpkeepX;
			writer.Write(quickUpkeepX);
			float quickUpkeepY = QuickUpkeepY;
			writer.Write(quickUpkeepY);
			float quickUpkeepW = QuickUpkeepW;
			writer.Write(quickUpkeepW);
			float quickUpkeepH = QuickUpkeepH;
			writer.Write(quickUpkeepH);
			byte initialSetupCompleted = InitialSetupCompleted;
			writer.Write(initialSetupCompleted);
			float initialSetupX = InitialSetupX;
			writer.Write(initialSetupX);
			float initialSetupY = InitialSetupY;
			writer.Write(initialSetupY);
			float initialSetupW = InitialSetupW;
			writer.Write(initialSetupW);
			float initialSetupH = InitialSetupH;
			writer.Write(initialSetupH);
			int sirenSelection = SirenSelection;
			writer.Write(sirenSelection);
			int sirenVolumePercent = SirenVolumePercent;
			writer.Write(sirenVolumePercent);
			int escalationMultiplierPercent = EscalationMultiplierPercent;
			writer.Write(escalationMultiplierPercent);
			int lowAmmoWarningPercent = LowAmmoWarningPercent;
			writer.Write(lowAmmoWarningPercent);
			int acquisitionMask = AcquisitionMask;
			writer.Write(acquisitionMask);
			byte strategicWorldEnabled = StrategicWorldEnabled;
			writer.Write(strategicWorldEnabled);
			byte strategicSetupCompleted = StrategicSetupCompleted;
			writer.Write(strategicSetupCompleted);
			float strategicCityLatitude = StrategicCityLatitude;
			writer.Write(strategicCityLatitude);
			float strategicCityLongitude = StrategicCityLongitude;
			writer.Write(strategicCityLongitude);
			int strategicGeographicNationCode = StrategicGeographicNationCode;
			writer.Write(strategicGeographicNationCode);
			int strategicHomeNationCode = StrategicHomeNationCode;
			writer.Write(strategicHomeNationCode);
			byte strategicCityState = StrategicCityState;
			writer.Write(strategicCityState);
			byte strategicEnemySelectionMode = StrategicEnemySelectionMode;
			writer.Write(strategicEnemySelectionMode);
			int strategicEnemyNationCode = StrategicEnemyNationCode;
			writer.Write(strategicEnemyNationCode);
			byte strategicEnemyRevealed = StrategicEnemyRevealed;
			writer.Write(strategicEnemyRevealed);
			int strategicWorldLayerMask = StrategicWorldLayerMask;
			writer.Write(strategicWorldLayerMask);
			int strategicWorldPanelMask = StrategicWorldPanelMask;
			writer.Write(strategicWorldPanelMask);
			long strategicWorldEpochMinute = StrategicWorldEpochMinute;
			writer.Write(strategicWorldEpochMinute);
			byte geopoliticsMode = GeopoliticsMode;
			writer.Write(geopoliticsMode);
			byte strategicWorldViewMode = StrategicWorldViewMode;
			writer.Write(strategicWorldViewMode);
			byte tabletUiFramesEnabled = TabletUiFramesEnabled;
			writer.Write(tabletUiFramesEnabled);
			byte geopoliticsInitialized = GeopoliticsInitialized;
			writer.Write(geopoliticsInitialized);
			int geopoliticsLastStoryPhaseOrder = GeopoliticsLastStoryPhaseOrder;
			writer.Write(geopoliticsLastStoryPhaseOrder);
			long geopoliticsLastDynamicNewsMinute = GeopoliticsLastDynamicNewsMinute;
			writer.Write(geopoliticsLastDynamicNewsMinute);
			long geopoliticsLastCivilianCasualties = GeopoliticsLastCivilianCasualties;
			writer.Write(geopoliticsLastCivilianCasualties);
			long geopoliticsPendingCivilianCasualties = GeopoliticsPendingCivilianCasualties;
			writer.Write(geopoliticsPendingCivilianCasualties);
			int geopoliticsSequence = GeopoliticsSequence;
			writer.Write(geopoliticsSequence);
			int geopoliticsRevision = GeopoliticsRevision;
			writer.Write(geopoliticsRevision);
			long geopoliticsLastBaselineEventMinute = GeopoliticsLastBaselineEventMinute;
			writer.Write(geopoliticsLastBaselineEventMinute);
			int geopoliticsRelationshipRevision = GeopoliticsRelationshipRevision;
			writer.Write(geopoliticsRelationshipRevision);
			ref TWriter reference = ref writer;
			TWriter val = default;
			if (val == null)
			{
				val = reference;
				reference = ref val;
			}
			string value = GeopoliticsNewsEntries.ToString();
			reference.Write(value);
			ref TWriter reference2 = ref writer;
			val = default;
			if (val == null)
			{
				val = reference2;
				reference2 = ref val;
			}
			string value2 = GeopoliticsRelationshipEntries.ToString();
			reference2.Write(value2);
			ref TWriter reference3 = ref writer;
			val = default;
			if (val == null)
			{
				val = reference3;
				reference3 = ref val;
			}
			string value3 = WorldNewsArchive.ToString();
			reference3.Write(value3);
			int worldNewsRevision = WorldNewsRevision;
			writer.Write(worldNewsRevision);
			int worldNewsMajorSeen = WorldNewsMajorSeen;
			writer.Write(worldNewsMajorSeen);
			int worldNewsExpiredPending = WorldNewsExpiredPending;
			writer.Write(worldNewsExpiredPending);
			long worldNewsLastBriefMinute = WorldNewsLastBriefMinute;
			writer.Write(worldNewsLastBriefMinute);
			byte worldNewsAutoPause = WorldNewsAutoPause;
			writer.Write(worldNewsAutoPause);
			byte worldNewsPopups = WorldNewsPopups;
			writer.Write(worldNewsPopups);
			byte worldNewsMajorAlerts = WorldNewsMajorAlerts;
			writer.Write(worldNewsMajorAlerts);
			long diplomacyAILastMinute = DiplomacyAILastMinute;
			writer.Write(diplomacyAILastMinute);
			int commandResearchMask = CommandResearchMask;
			writer.Write(commandResearchMask);
			byte worldNewsThreatSeen = WorldNewsThreatSeen;
			writer.Write(worldNewsThreatSeen);
			ref TWriter reference4 = ref writer;
			val = default;
			if (val == null)
			{
				val = reference4;
				reference4 = ref val;
			}
			string value4 = RadarSharingPairs.ToString();
			reference4.Write(value4);
			int defenseResearchBit = DefenseResearchBit;
			writer.Write(defenseResearchBit);
			long defenseResearchDue = DefenseResearchDue;
			writer.Write(defenseResearchDue);
			int pendingCommandBit = PendingCommandBit;
			writer.Write(pendingCommandBit);
			long commandResearchDue = CommandResearchDue;
			writer.Write(commandResearchDue);
			int researchTimePercent = ResearchTimePercent;
			writer.Write(researchTimePercent);
			ref TWriter reference5 = ref writer;
			val = default;
			if (val == null)
			{
				val = reference5;
				reference5 = ref val;
			}
			string value5 = DiplomaticAgreements.ToString();
			reference5.Write(value5);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			WarSavePreferences warSavePreferences = CreateDefault();
			this = warSavePreferences;
			reader.Read(out int value);
			SchemaVersion = value;
			if (value >= 1)
			{
				ref float windowX = ref WindowX;
				reader.Read(out windowX);
				ref float windowY = ref WindowY;
				reader.Read(out windowY);
				ref int activePage = ref ActivePage;
				reader.Read(out activePage);
				ref int radarFilterMask = ref RadarFilterMask;
				reader.Read(out radarFilterMask);
				ref int radarCenterMode = ref RadarCenterMode;
				reader.Read(out radarCenterMode);
				ref byte followRadarSelection = ref FollowRadarSelection;
				reader.Read(out followRadarSelection);
				ref byte showNoRadarWarning = ref ShowNoRadarWarning;
				reader.Read(out showNoRadarWarning);
				ref int radarRefreshMode = ref RadarRefreshMode;
				reader.Read(out radarRefreshMode);
				ref byte autoResupplyEnabled = ref AutoResupplyEnabled;
				reader.Read(out autoResupplyEnabled);
				ref byte warDirectorEnabled = ref WarDirectorEnabled;
				reader.Read(out warDirectorEnabled);
				ref float warDirectorAnchorX = ref WarDirectorAnchorX;
				reader.Read(out warDirectorAnchorX);
				ref float warDirectorAnchorY = ref WarDirectorAnchorY;
				reader.Read(out warDirectorAnchorY);
				ref float warDirectorAnchorZ = ref WarDirectorAnchorZ;
				reader.Read(out warDirectorAnchorZ);
				ref float warDirectorDirectionX = ref WarDirectorDirectionX;
				reader.Read(out warDirectorDirectionX);
				ref float warDirectorDirectionY = ref WarDirectorDirectionY;
				reader.Read(out warDirectorDirectionY);
				ref float warDirectorDirectionZ = ref WarDirectorDirectionZ;
				reader.Read(out warDirectorDirectionZ);
				ref int economyMode = ref EconomyMode;
				reader.Read(out economyMode);
				ref float militaryTaxAllocationPercent = ref MilitaryTaxAllocationPercent;
				reader.Read(out militaryTaxAllocationPercent);
			}
			if (value >= 2)
			{
				ref int combatEffectsQuality = ref CombatEffectsQuality;
				reader.Read(out combatEffectsQuality);
				ref int smokeQuality = ref SmokeQuality;
				reader.Read(out smokeQuality);
				ref int countermeasureQuality = ref CountermeasureQuality;
				reader.Read(out countermeasureQuality);
				ref int attackDirectionMask = ref AttackDirectionMask;
				reader.Read(out attackDirectionMask);
				ref float threatScale = ref ThreatScale;
				reader.Read(out threatScale);
				ref int difficulty = ref Difficulty;
				reader.Read(out difficulty);
			}
			if (value >= 3)
			{
				ref long militaryFunds = ref MilitaryFunds;
				reader.Read(out militaryFunds);
			}
			else
			{
				MilitaryFunds = -1L;
			}
			if (value >= 4)
			{
				ref byte cityDamageEnabled = ref CityDamageEnabled;
				reader.Read(out cityDamageEnabled);
				ref long civilianCasualties = ref CivilianCasualties;
				reader.Read(out civilianCasualties);
				ref long militaryCasualties = ref MilitaryCasualties;
				reader.Read(out militaryCasualties);
			}
			if (value >= 5)
			{
				ref int resupplyCostPercent = ref ResupplyCostPercent;
				reader.Read(out resupplyCostPercent);
				ref int uiScalePercent = ref UiScalePercent;
				reader.Read(out uiScalePercent);
				ref float launcherX = ref LauncherX;
				reader.Read(out launcherX);
				ref float launcherY = ref LauncherY;
				reader.Read(out launcherY);
				ref int quickPanelMask = ref QuickPanelMask;
				reader.Read(out quickPanelMask);
			}
			if (value >= 6)
			{
				ref float quickRadarX = ref QuickRadarX;
				reader.Read(out quickRadarX);
				ref float quickRadarY = ref QuickRadarY;
				reader.Read(out quickRadarY);
				ref float quickRadarW = ref QuickRadarW;
				reader.Read(out quickRadarW);
				ref float quickRadarH = ref QuickRadarH;
				reader.Read(out quickRadarH);
				ref float quickAlertsX = ref QuickAlertsX;
				reader.Read(out quickAlertsX);
				ref float quickAlertsY = ref QuickAlertsY;
				reader.Read(out quickAlertsY);
				ref float quickAlertsW = ref QuickAlertsW;
				reader.Read(out quickAlertsW);
				ref float quickAlertsH = ref QuickAlertsH;
				reader.Read(out quickAlertsH);
				ref float quickDefenseX = ref QuickDefenseX;
				reader.Read(out quickDefenseX);
				ref float quickDefenseY = ref QuickDefenseY;
				reader.Read(out quickDefenseY);
				ref float quickDefenseW = ref QuickDefenseW;
				reader.Read(out quickDefenseW);
				ref float quickDefenseH = ref QuickDefenseH;
				reader.Read(out quickDefenseH);
				ref float quickAttackX = ref QuickAttackX;
				reader.Read(out quickAttackX);
				ref float quickAttackY = ref QuickAttackY;
				reader.Read(out quickAttackY);
				ref float quickAttackW = ref QuickAttackW;
				reader.Read(out quickAttackW);
				ref float quickAttackH = ref QuickAttackH;
				reader.Read(out quickAttackH);
			}
			if (value >= 7)
			{
				ref int uiLanguage = ref UiLanguage;
				reader.Read(out uiLanguage);
			}
			if (value >= 8)
			{
				ref float quickUpkeepX = ref QuickUpkeepX;
				reader.Read(out quickUpkeepX);
				ref float quickUpkeepY = ref QuickUpkeepY;
				reader.Read(out quickUpkeepY);
				ref float quickUpkeepW = ref QuickUpkeepW;
				reader.Read(out quickUpkeepW);
				ref float quickUpkeepH = ref QuickUpkeepH;
				reader.Read(out quickUpkeepH);
			}
			else
			{
				QuickPanelMask |= 16;
			}
			if (value >= 9)
			{
				ref byte initialSetupCompleted = ref InitialSetupCompleted;
				reader.Read(out initialSetupCompleted);
				ref float initialSetupX = ref InitialSetupX;
				reader.Read(out initialSetupX);
				ref float initialSetupY = ref InitialSetupY;
				reader.Read(out initialSetupY);
				ref float initialSetupW = ref InitialSetupW;
				reader.Read(out initialSetupW);
				ref float initialSetupH = ref InitialSetupH;
				reader.Read(out initialSetupH);
			}
			else
			{
				InitialSetupCompleted = 1;
			}
			if (value >= 10)
			{
				ref int sirenSelection = ref SirenSelection;
				reader.Read(out sirenSelection);
				ref int sirenVolumePercent = ref SirenVolumePercent;
				reader.Read(out sirenVolumePercent);
				ref int escalationMultiplierPercent = ref EscalationMultiplierPercent;
				reader.Read(out escalationMultiplierPercent);
			}
			if (value >= 11)
			{
				ref int lowAmmoWarningPercent = ref LowAmmoWarningPercent;
				reader.Read(out lowAmmoWarningPercent);
			}
			if (value >= 12)
			{
				ref int acquisitionMask = ref AcquisitionMask;
				reader.Read(out acquisitionMask);
			}
			else
			{
				AcquisitionMask = 127;
			}
			if (value >= 13)
			{
				ref byte strategicWorldEnabled = ref StrategicWorldEnabled;
				reader.Read(out strategicWorldEnabled);
				ref byte strategicSetupCompleted = ref StrategicSetupCompleted;
				reader.Read(out strategicSetupCompleted);
				ref float strategicCityLatitude = ref StrategicCityLatitude;
				reader.Read(out strategicCityLatitude);
				ref float strategicCityLongitude = ref StrategicCityLongitude;
				reader.Read(out strategicCityLongitude);
				ref int strategicGeographicNationCode = ref StrategicGeographicNationCode;
				reader.Read(out strategicGeographicNationCode);
				ref int strategicHomeNationCode = ref StrategicHomeNationCode;
				reader.Read(out strategicHomeNationCode);
				ref byte strategicCityState = ref StrategicCityState;
				reader.Read(out strategicCityState);
				ref byte strategicEnemySelectionMode = ref StrategicEnemySelectionMode;
				reader.Read(out strategicEnemySelectionMode);
				ref int strategicEnemyNationCode = ref StrategicEnemyNationCode;
				reader.Read(out strategicEnemyNationCode);
				ref byte strategicEnemyRevealed = ref StrategicEnemyRevealed;
				reader.Read(out strategicEnemyRevealed);
			}
			if (value >= 14)
			{
				ref int strategicWorldLayerMask = ref StrategicWorldLayerMask;
				reader.Read(out strategicWorldLayerMask);
				ref int strategicWorldPanelMask = ref StrategicWorldPanelMask;
				reader.Read(out strategicWorldPanelMask);
			}
			if (value >= 15)
			{
				ref long strategicWorldEpochMinute = ref StrategicWorldEpochMinute;
				reader.Read(out strategicWorldEpochMinute);
			}
			if (value >= 16)
			{
				ref byte geopoliticsMode = ref GeopoliticsMode;
				reader.Read(out geopoliticsMode);
				ref byte strategicWorldViewMode = ref StrategicWorldViewMode;
				reader.Read(out strategicWorldViewMode);
			}
			if (value >= 17)
			{
				ref byte tabletUiFramesEnabled = ref TabletUiFramesEnabled;
				reader.Read(out tabletUiFramesEnabled);
			}
			if (value >= 18)
			{
				string value2 = string.Empty;
				string value3 = string.Empty;
				ref byte geopoliticsInitialized = ref GeopoliticsInitialized;
				reader.Read(out geopoliticsInitialized);
				ref int geopoliticsLastStoryPhaseOrder = ref GeopoliticsLastStoryPhaseOrder;
				reader.Read(out geopoliticsLastStoryPhaseOrder);
				ref long geopoliticsLastDynamicNewsMinute = ref GeopoliticsLastDynamicNewsMinute;
				reader.Read(out geopoliticsLastDynamicNewsMinute);
				ref long geopoliticsLastCivilianCasualties = ref GeopoliticsLastCivilianCasualties;
				reader.Read(out geopoliticsLastCivilianCasualties);
				ref long geopoliticsPendingCivilianCasualties = ref GeopoliticsPendingCivilianCasualties;
				reader.Read(out geopoliticsPendingCivilianCasualties);
				ref int geopoliticsSequence = ref GeopoliticsSequence;
				reader.Read(out geopoliticsSequence);
				ref int geopoliticsRevision = ref GeopoliticsRevision;
				reader.Read(out geopoliticsRevision);
				ref long geopoliticsLastBaselineEventMinute = ref GeopoliticsLastBaselineEventMinute;
				reader.Read(out geopoliticsLastBaselineEventMinute);
				ref int geopoliticsRelationshipRevision = ref GeopoliticsRelationshipRevision;
				reader.Read(out geopoliticsRelationshipRevision);
				reader.Read(out value2);
				reader.Read(out value3);
				if (value2 == null)
				{
					value2 = string.Empty;
				}
				if (value3 == null)
				{
					value3 = string.Empty;
				}
				value2 = CompactTail(value2, 440);
				value3 = CompactHead(value3, (value >= 20) ? 3800 : 440);
				GeopoliticsNewsEntries = new FixedString512Bytes(value2);
				GeopoliticsRelationshipEntries = new FixedString4096Bytes(value3);
			}
			if (value >= 19)
			{
				reader.Read(out string value4);
				WorldNewsArchive = new FixedString4096Bytes((!string.IsNullOrEmpty(value4) && value4.Length <= 3800) ? value4 : "");
				ref int worldNewsRevision = ref WorldNewsRevision;
				reader.Read(out worldNewsRevision);
				ref int worldNewsMajorSeen = ref WorldNewsMajorSeen;
				reader.Read(out worldNewsMajorSeen);
				ref int worldNewsExpiredPending = ref WorldNewsExpiredPending;
				reader.Read(out worldNewsExpiredPending);
				ref long worldNewsLastBriefMinute = ref WorldNewsLastBriefMinute;
				reader.Read(out worldNewsLastBriefMinute);
				ref byte worldNewsAutoPause = ref WorldNewsAutoPause;
				reader.Read(out worldNewsAutoPause);
				ref byte worldNewsPopups = ref WorldNewsPopups;
				reader.Read(out worldNewsPopups);
				ref byte worldNewsMajorAlerts = ref WorldNewsMajorAlerts;
				reader.Read(out worldNewsMajorAlerts);
				WorldNewsAutoPause = ((WorldNewsAutoPause != 0) ? ((byte)1) : ((byte)0));
				WorldNewsPopups = ((WorldNewsPopups != 0) ? ((byte)1) : ((byte)0));
				WorldNewsMajorAlerts = ((WorldNewsMajorAlerts != 0) ? ((byte)1) : ((byte)0));
			}
			if (value >= 20)
			{
				ref long diplomacyAILastMinute = ref DiplomacyAILastMinute;
				reader.Read(out diplomacyAILastMinute);
				ref int commandResearchMask = ref CommandResearchMask;
				reader.Read(out commandResearchMask);
				ref byte worldNewsThreatSeen = ref WorldNewsThreatSeen;
				reader.Read(out worldNewsThreatSeen);
				CommandResearchMask &= GroundInvasion.GroundResearch.StoredBits;
			}
			if (value >= 21)
			{
				reader.Read(out string value5);
				RadarSharingPairs = new FixedString512Bytes((value5 != null && value5.Length <= 480 && Regex.IsMatch(value5, "^([A-Z]{3}:[A-Z]{3})(\\|[A-Z]{3}:[A-Z]{3})*$")) ? value5 : "");
			}
			ResearchTimePercent = 100;
			if (value >= 22)
			{
				ref int defenseResearchBit = ref DefenseResearchBit;
				reader.Read(out defenseResearchBit);
				ref long defenseResearchDue = ref DefenseResearchDue;
				reader.Read(out defenseResearchDue);
				ref int pendingCommandBit = ref PendingCommandBit;
				reader.Read(out pendingCommandBit);
				ref long commandResearchDue = ref CommandResearchDue;
				reader.Read(out commandResearchDue);
			}
			if (value >= 23)
			{
				ref int researchTimePercent = ref ResearchTimePercent;
				reader.Read(out researchTimePercent);
				ResearchTimePercent = math.clamp(ResearchTimePercent, 0, 200);
			}
			if (value >= 24)
			{
				reader.Read(out string value6);
				DiplomaticAgreements = new FixedString512Bytes((value6 != null && value6.Length <= 480) ? value6 : "");
			}
			// Fix57: schema 25 adds no data (the ECS layout must match the release registry); it only marks that
			// the spare bits holding ground research are valid. Older saves get it from the tanks they own.
			CommandResearchMask &= GroundInvasion.GroundResearch.StoredBits;
			PendingCommandBit &= GroundInvasion.GroundResearch.StoredBits;
			if (value < 25)
			{
				PendingCommandBit &= GroundInvasion.GroundResearch.CommandBits;
				GroundResearchMask = GroundInvasion.GroundResearch.Migrate(AcquisitionMask & int.MaxValue);
			}
			int pendingGround = GroundResearchBit;
			if (pendingGround != 0 && (DefenseResearchBit != 0 || (pendingGround & (pendingGround - 1)) != 0 || (GroundResearchMask & pendingGround) != 0))
			{
				GroundResearchBit = 0;
				if (DefenseResearchBit == 0)
				{
					DefenseResearchDue = 0L;
				}
			}
			if (ActivePage < 0 || ActivePage > 7)
			{
				ActivePage = 0;
			}
			if (ActivePage == 6)
			{
				ActivePage = 0;
			}
			RadarFilterMask &= 63;
			if (RadarCenterMode < 0 || RadarCenterMode > 1)
			{
				RadarCenterMode = 0;
			}
			if (RadarRefreshMode < 0 || RadarRefreshMode > 2)
			{
				RadarRefreshMode = 1;
			}
			if (EconomyMode < 0 || EconomyMode > 2)
			{
				EconomyMode = 0;
			}
			if (MilitaryTaxAllocationPercent < 0f)
			{
				MilitaryTaxAllocationPercent = 0f;
			}
			if (MilitaryTaxAllocationPercent > 100f)
			{
				MilitaryTaxAllocationPercent = 100f;
			}
			if (CombatEffectsQuality < 0 || CombatEffectsQuality > 3)
			{
				CombatEffectsQuality = 1;
			}
			if (SmokeQuality < 0 || SmokeQuality > 3)
			{
				SmokeQuality = 1;
			}
			if (CountermeasureQuality < 0 || CountermeasureQuality > 3)
			{
				CountermeasureQuality = 1;
			}
			AttackDirectionMask &= 15;
			if (AttackDirectionMask == 0)
			{
				AttackDirectionMask = 15;
			}
			if (ThreatScale < 0.25f)
			{
				ThreatScale = 0.25f;
			}
			if (ThreatScale > 3f)
			{
				ThreatScale = 3f;
			}
			if (Difficulty < 0 || Difficulty > 2)
			{
				Difficulty = 1;
			}
			if (MilitaryFunds < -1)
			{
				MilitaryFunds = -1L;
			}
			CityDamageEnabled = ((CityDamageEnabled != 0) ? ((byte)1) : ((byte)0));
			if (CivilianCasualties < 0)
			{
				CivilianCasualties = 0L;
			}
			if (MilitaryCasualties < 0)
			{
				MilitaryCasualties = 0L;
			}
			if (ResupplyCostPercent < 25)
			{
				ResupplyCostPercent = 25;
			}
			if (ResupplyCostPercent > 200)
			{
				ResupplyCostPercent = 200;
			}
			if (UiScalePercent != 50 && UiScalePercent != 75 && UiScalePercent != 100 && UiScalePercent != 125 && UiScalePercent != 150)
			{
				UiScalePercent = 100;
			}
			if (LauncherX < -1f)
			{
				LauncherX = -1f;
			}
			if (LauncherY < 0f)
			{
				LauncherY = 105f;
			}
			QuickPanelMask &= 31;
			ClampPanelGeometry(ref QuickRadarX, ref QuickRadarY, ref QuickRadarW, ref QuickRadarH, 242f, 214f);
			ClampPanelGeometry(ref QuickAlertsX, ref QuickAlertsY, ref QuickAlertsW, ref QuickAlertsH, 242f, 132f);
			ClampPanelGeometry(ref QuickDefenseX, ref QuickDefenseY, ref QuickDefenseW, ref QuickDefenseH, 242f, 133f);
			ClampPanelGeometry(ref QuickAttackX, ref QuickAttackY, ref QuickAttackW, ref QuickAttackH, 242f, 96f);
			ClampPanelGeometry(ref QuickUpkeepX, ref QuickUpkeepY, ref QuickUpkeepW, ref QuickUpkeepH, 225f, 112f);
			if (UiLanguage < 0 || UiLanguage > 12)
			{
				UiLanguage = 0;
			}
			InitialSetupCompleted = ((InitialSetupCompleted != 0) ? ((byte)1) : ((byte)0));
			ClampSetupGeometry(ref InitialSetupX, ref InitialSetupY, ref InitialSetupW, ref InitialSetupH);
			if (SirenSelection < 0)
			{
				SirenSelection = 0;
			}
			if (SirenVolumePercent < 0)
			{
				SirenVolumePercent = 0;
			}
			if (SirenVolumePercent > 100)
			{
				SirenVolumePercent = 100;
			}
			if (EscalationMultiplierPercent < 50)
			{
				EscalationMultiplierPercent = 50;
			}
			if (EscalationMultiplierPercent > 200)
			{
				EscalationMultiplierPercent = 200;
			}
			if (LowAmmoWarningPercent < 5)
			{
				LowAmmoWarningPercent = 5;
			}
			if (LowAmmoWarningPercent > 75)
			{
				LowAmmoWarningPercent = 75;
			}
			AcquisitionMask &= int.MaxValue;
			StrategicWorldEnabled = ((StrategicWorldEnabled != 0) ? ((byte)1) : ((byte)0));
			StrategicSetupCompleted = ((StrategicSetupCompleted != 0) ? ((byte)1) : ((byte)0));
			StrategicCityLatitude = math.clamp(StrategicCityLatitude, -90f, 90f);
			StrategicCityLongitude = math.clamp(StrategicCityLongitude, -180f, 180f);
			StrategicCityState = ((StrategicCityState != 0) ? ((byte)1) : ((byte)0));
			if (StrategicEnemySelectionMode > 2)
			{
				StrategicEnemySelectionMode = 0;
			}
			StrategicEnemyRevealed = ((StrategicEnemyRevealed != 0) ? ((byte)1) : ((byte)0));
			StrategicWorldLayerMask &= 32767;
			if (value < 14)
			{
				StrategicWorldLayerMask = 30719;
			}
			StrategicWorldPanelMask &= 15;
			if (value < 14)
			{
				StrategicWorldPanelMask = 15;
			}
			if (StrategicWorldEpochMinute < 0)
			{
				StrategicWorldEpochMinute = 0L;
			}
			if (GeopoliticsMode > 1)
			{
				GeopoliticsMode = 0;
			}
			if (StrategicWorldViewMode > 2)
			{
				StrategicWorldViewMode = 0;
			}
			TabletUiFramesEnabled = ((TabletUiFramesEnabled != 0) ? ((byte)1) : ((byte)0));
			GeopoliticsInitialized = ((GeopoliticsInitialized != 0) ? ((byte)1) : ((byte)0));
			GeopoliticsLastStoryPhaseOrder = math.max(0, GeopoliticsLastStoryPhaseOrder);
			GeopoliticsLastDynamicNewsMinute = Math.Max(0L, GeopoliticsLastDynamicNewsMinute);
			GeopoliticsLastCivilianCasualties = Math.Max(0L, GeopoliticsLastCivilianCasualties);
			GeopoliticsPendingCivilianCasualties = Math.Max(0L, GeopoliticsPendingCivilianCasualties);
			GeopoliticsSequence = math.max(0, GeopoliticsSequence);
			GeopoliticsRevision = math.max(0, GeopoliticsRevision);
			GeopoliticsLastBaselineEventMinute = Math.Max(0L, GeopoliticsLastBaselineEventMinute);
			GeopoliticsRelationshipRevision = math.max(0, GeopoliticsRelationshipRevision);
			if (StrategicSetupCompleted == 0)
			{
				StrategicHomeNationCode = 0;
				StrategicEnemySelectionMode = 0;
				StrategicEnemyNationCode = 0;
				StrategicEnemyRevealed = 0;
			}
		}

		private static string CompactTail(string value, int maxChars)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			if (value.Length <= maxChars)
			{
				return value;
			}
			int startIndex = value.Length - maxChars;
			int num = value.IndexOf('\n', startIndex);
			if (num < 0 || num + 1 >= value.Length)
			{
				return value.Substring(startIndex);
			}
			return value.Substring(num + 1);
		}

		private static string CompactHead(string value, int maxChars)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			if (value.Length <= maxChars)
			{
				return value;
			}
			int num = value.LastIndexOf('\n', maxChars);
			if (num <= 0)
			{
				return value.Substring(0, maxChars);
			}
			return value.Substring(0, num);
		}

		private static void ClampPanelGeometry(ref float x, ref float y, ref float w, ref float h, float defaultW, float defaultH)
		{
			if (x < -1f)
			{
				x = -1f;
			}
			if (y < 0f)
			{
				y = 0f;
			}
			if (w < 150f || w > 760f)
			{
				w = defaultW;
			}
			if (h < 78f || h > 640f)
			{
				h = defaultH;
			}
		}

		private static void ClampSetupGeometry(ref float x, ref float y, ref float w, ref float h)
		{
			if (x < -1f)
			{
				x = -1f;
			}
			if (y < 0f)
			{
				y = 72f;
			}
			if (w < 420f || w > 900f)
			{
				w = 570f;
			}
			if (h < 440f || h > 850f)
			{
				h = 560f;
			}
		}
	}
}
