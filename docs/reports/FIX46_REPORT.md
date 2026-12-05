# Fix46 route limits and arrival-based retreat clock

Fix46 is an offline-built candidate, copied from Fix45_ThinWallRaster. Fix45 itself is unchanged. The game and the Unity editor were not launched, nothing was published and nothing was deleted. **Native gameplay is unverified.**

- **Candidate DLL SHA256:** `BCF35FE98578F6D9F466F7C9A018071970B4A14BC43C1C7D547E94253EBCF995`
- **Build:** `BUILD_FIX46.ps1`
- **Checks:** `Run_Fix46_Checks.py`: **1,015 checks, all passed**. This is the 975 inherited checks, which include the prebuilt retreat and arrival regression suites, plus 40 spawn and route checks, 9 of them new.
- **Package:** `Prepare_Fix46_Package.py` writes `Staging/Fix46_RouteLimits_RC` and `Releases/War_Skylines_II_GROUND_UPDATE_1_5_Fix46_ROUTE_LIMITS_RC.zip`.

## Changes

1. **Combat rerouting**
   - `GroundTravelRoute.Find` now uses the same road search as spawn planning: 1000 m connector radius (was 240 m) and compact level legs, so road routes longer than ~4 km no longer hit the 4096-point profile cap. `GroundTravelRoute.Find` is used for target travel, friendly attack routes and approach rerouting.
   - The artillery escort probe (`GroundArtilleryNative`) uses the same settings.
2. **Player armor orders**
   - `GroundPlayerOrdersNative` no longer has the `Roads.Count<=12000` gate. The road graph is always copied, incrementally.
3. **Retreat clock**
   - `GroundRaidRuntime.Enable` (game hours, every native tick) now runs `GroundArrivalDriver.RaidClockAfterEnable` at every return. The patcher adds this with `BeforeReturns`.
   - The hook keeps two clocks per wave: hours since deployment, and hours since the wave reached the city.
   - **Reached the city:** any moving, live unit within 300 m (or the configured arrival radius, if larger) of the wave objective. A staged artillery battery counts as arrived at deployment, so its 2 h lifetime is unchanged.
   - **Retreat timing:** it presents `ElapsedHours = max(cityHours, deployHours − 2)` to the original 2 h check, so the wave retreats 2 h after arrival or at the 4 h safety cap after deployment. The original retreat transition (target clear, hold release, exit routing) and the cooldown are unchanged.
   - **Pause or rewind:** a game clock that pauses or goes backwards adds no time.
   - **Save/load:** raid sessions are in memory only (as before). A restored wave starts fresh clocks. If it is already in the city it retreats 2 h after load; otherwise the 4 h cap applies from load. Before Fix46, a restored wave got a fresh 2 h from load.

The 0.5 m/m ledge rule was not changed.

## New tests (SpawnSearchTests)

- **Long combat route:** a combat travel route takes a 6.5 km road whose nearest point is 500 m away (mode=road, 737 points). As a control, the same road with the old uncompacted profile fails with `RoadProfileLimit`.
- **IL checks:**
  - player-order road copy has no 12000 gate and calls `CopyGraph`;
  - the artillery probe calls the 9-argument road search;
  - every return of `GroundRaidRuntime.Enable` calls the new clock hook.
- **Retreat clock:**
  - a wave still 9 km out does not retreat at 2.5 h or 3.95 h, and does at 4.1 h;
  - a wave that arrives at 1 h does not retreat at 2.95 h, and does at 3.15 h;
  - pauses and a rewind add no time;
  - a wave restored into the city at 10 h retreats at about 12 h.

## Changed files compared with Fix45

| File | Change |
|---|---|
| Source/GroundArrivalDriver.cs | retreat clock |
| Source/GroundTravelRoute.cs | road search settings |
| Source/GroundArtilleryNative.cs | road search settings |
| Source/GroundPlayerOrdersNative.cs | gate removed |
| Source/IncrementalRoadRoute.cs | comment only |
| Patcher/Program.cs | Enable hook |
| SpawnSearchTests/Program.cs | 9 new checks |
| BUILD_FIX46.ps1, Run_Fix46_Checks.py, Prepare_Fix46_Package.py, FIX46_REPORT.md | new |
| Test result JSON | regenerated |

## Not verified

- Native timing.
- How often combat reroutes now take the longer road connectors, and their extra Segment cost.
- In-game retreat behaviour.
- Artillery-battery expiry under the new hook. This is covered only by code inspection and the inherited suites.
