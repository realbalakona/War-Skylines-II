# Ground invasion: rewrite plan (read-only review of the Fix46 state)

## Scope and method

The ground invasion code is built in three layers:
1. **The original v0.1.1.50 release**, decompiled in `Decompiled/`.
2. **A pinned "Baseline" DLL** (`Fix46_RouteLimits/Baseline/WarSkylinesII.dll`, SHA256 `8978D16E…`). It already contains the earlier Cecil patch layers, for example `GroundRaidRuntime`, which is not in the original release.
3. **The Fix26+ donor project** (`Fix46_RouteLimits/Source`, 43 files, 415 KB), merged into the baseline by `Patcher/Program.cs`.

The integrated native host can only be read as decompiler output (`Fix46_RouteLimits/Investigation/WO7_IntegratedHost.cs`). All paths below are relative to `GitHub_Review/Ground_Update_v0.1.1.50_20261118/`.

**Not done:**
- nothing was run in the game;
- I did not read every line of the 77 MB UI bundle or all 60 KB of `GroundInvasionSystem`;
- I sampled for evidence and say where a finding is an inference.

**Size key:** S is about a day, M is a few days, L is a week or more, and assumes the current toolchain.

## Ranked list, highest player impact first

| # | Area | Problem | Fix47 | Size | Risk |
|---|---|---|---|---|---|
| 1 | Spawning | Spawn search slow, repeated every wave | **Largely covered** | M (rest) | M |
| 2 | Ground fit | Vehicles roll, spin, float | **Covered** | – | – |
| 3 | Movement / steering | Kinematic point movement, synchronous repaths, no local avoidance → stuck tanks, frame spikes | Not covered | L | M–H |
| 4 | Time base | Movement runs in real seconds, retreat clock in game hours; no 2×/3× speed-up | Not covered | S–M | M |
| 5 | Vehicle spawn hitch | Model JSON read and meshes built per vehicle on the main thread | Not covered | M | M |
| 6 | Artillery and escorts | Lock-step formation legs, slow, can look stuck | Speed only | M | M |
| 7 | Save/load | Active waves and retreat clocks live only in memory | Not covered | M | M |
| 8 | Combat simulation cost | Every round tested against every vehicle hitbox, 8 substeps per tick | Not covered | M | L–M |
| 9 | Effects and audio | Particle GameObjects created and destroyed per effect | Not covered | S–M | L |
| 10 | Player armor and AT | Separate planners and movement from the enemy waves | Not covered | M–L | M |
| 11 | Targeting / AI priorities | Reasonable; polling and linear scans | Not covered | S–M | L |
| 12 | Wave director | Fixed 5-vehicle waves, simple pacing | Not covered | S–M | L |
| 13 | UI | Ground UI injected into a 77 MB bundle by string replacement | Not covered | M | M |
| 14 | Build pipeline | 3-layer Cecil patching of a pinned DLL | Not covered | L | H |
| 15 | Tests | Synthetic terrain only, IL-shape audits, 1.5 GB prebuilt binaries | Partly (new field tests) | M | L |
| 16 | Small allocations | Arrays and LINQ in hot or semi-hot paths | Not covered | S | L |

---

## 1. Spawning and route search (largely covered by Fix47)

**Weak**
- Every one of the 12 lanes ran a full route search: 1 m footprint checks over kilometres of route, plus Reduce re-validation.
- All 12 finished before one was chosen, and nothing persisted between waves.
  - `Fix46_RouteLimits/Source/SpawnApproachPlanner.cs:28-36` loops every accepted lane.
  - `Source/GroundIncrementalNative.cs` waits for 12/12.
- Each search also used a fresh `IncrementalNavigation` cache.

**Fix47 covers:**
- a persistent per-city grid and planning cache with regional invalidation;
- a single flood from the city;
- ranked lanes, early stop, and a variety rule;
- measured 2–5× fewer samples on the first wave and zero planning samples on repeat lanes.

**Remaining rewrite:**
- **The final proof** (`SpawnFinalValidation`) still re-samples every route at 1 m with a fresh navigator, about 15k samples per wave. A proof that reuses the field's change log, re-checking only legs whose region changed since the plan was validated, would cut the repeat-wave cost to near zero. **Gain:** later waves start almost instantly. **Risk:** M, because this is the safety gate and the invalidation must be exact. **Size:** M.
- **Grid sampling cost:** the first-wave grid costs 14–18k cell samples. A bulk height/water snapshot (copying `TerrainHeightData`/water arrays once) would make grid building nearly free and possible on a worker thread. **Size:** M. **Risk:** M, because it needs native verification of the CS2 data access.

## 2. Ground fitting (covered by Fix47)

**Weak:** `GroundSurfaceDriver.Fit` used `TerrainUtils.SampleHeight`'s heightmap-space normal, which exaggerates slopes about 50× (decompiled `Game.Simulation.TerrainUtils.SampleHeight`). It also rebuilt the forward axis from that normal, and returned early when the hull was more than 0.75 m off the ground.

**Fix47:** the four-contact plane fit in `GroundFit.cs`.

**Remaining:**
- wheel/track suspension visuals do not use the contact heights;
- the hull box is used instead of per-model contact points.
- **Size:** S. **Gain:** visual polish only.

## 3. Movement, steering and repaths (high impact, not covered)

**Weak**
- **Movement model:** each unit is a kinematic point with a turn rate, braking and a route waypoint (`Decompiled/GroundInvasion/InvasionWaveController.cs:293-436`).
- **No local avoidance:** units brake for each other, but there is no lateral steering. Congestion at bottlenecks was a long-standing hypothesis that has never been checked in the game.
- **Synchronous re-routing:**
  - a blocked unit calls `wave.planner.TryFindRoute(..., 2048)` synchronously inside the 1/60 tick (`Fix46_RouteLimits/Source/GroundArrivalDriver.cs:173`);
  - `GridRoutePlanner.TryFindRoute` is a blocking A* that allocates per call (`Decompiled/GroundInvasion/GridRoutePlanner.cs:155-305`);
  - repaths fire on `RepathIntervalSeconds` (`InvasionWaveController.cs:436`).
  - When several units are stuck, those synchronous searches land in the same frames, which is an inferred source of hitches.
- **Duplicated routing:** about six route systems coexist: `GridRoutePlanner`, `IncrementalNavigation.Find`, `SpawnRasterRoute`, `IncrementalRoadRoute`, `GroundTravelRoute`, and the arrival lattice.

**Rewrite**
- One navigation service for every unit, built on the Fix47 city field: a distance-to-city flow field plus the fine raster for local detail.
- Units follow the field gradient. No per-unit A* is needed on the way to the city.
- Local steering with separation and convoy spacing (a simple velocity-obstacle or boids-style rule).
- Any remaining route requests go through the cooperative scheduler (`PlanningScheduler`), never synchronously in the tick.

**Gain:** fewer stuck tanks, no repath hitches, one code path to test.
**Risk:** M–H (behaviour change everywhere). **Size:** L.

## 4. Time base (covered by Fix48: frame delta × SimulationSystem.smoothSpeed)

**Weak**
- The host accumulates `World.Time.DeltaTime` and runs fixed 1/60 ticks, at most 16 per frame (`Investigation/WO7_IntegratedHost.cs:7680-7705`). Movement therefore runs in real seconds.
- The Fix07/Fix46 retreat clock uses game hours from `SimulationSystem.frameIndex`.
- Results:
  - at 2× or 3× game speed, tanks don't speed up while the city does;
  - a long drive could take many in-game hours;
  - below about 4 FPS the 16-tick cap silently drops time.

**Rewrite:** drive the simulation from the simulation frame delta, the same source as the clock. Keep a fixed step and a cap, and report dropped time.
**Gain:** consistent pacing at every game speed.
**Risk:** M (CS2 time semantics need checking in the game).
**Size:** S–M.

## 5. Vehicle creation hitch (covered by Fix48, corrected)

**Correction (Fix48 investigation):** the current build already shares one parsed asset per model. The real problem is that `GroundVehicleVisual.Dispose` destroys that shared asset when the last vehicle using it is disposed, so every wave re-reads and rebuilds its models during deployment. Fix48 holds one session reference per model and loads the models during the search. The original text is kept below for the record.

**Weak**
- `NativeGroundVehicleVisualBackend` reads model data with `File.ReadAllText` on the main thread (`Decompiled/WarSkylinesII.GroundIntegration/NativeGroundVehicleVisualBackend.cs:213`).
- `GroundVehicleVisual` builds new `Mesh` objects for every part of every vehicle (`Decompiled/GroundInvasion.Unity/GroundVehicleVisual.cs:416-466`, `ownedMeshes` at :130), so identical vehicles don't share meshes.
- Fix39's Rockcreek log measured **1.25 s of vehicle creation** for one 5-vehicle deployment (`FIX39_REPORT.md`).

**Rewrite:**
- parse each model once per session, off the main thread;
- upload the meshes once;
- share meshes and materials between instances;
- pre-warm while the search runs.

**Gain:** the spawn hitch goes away and memory use drops. **Risk:** M (Unity object lifetimes). **Size:** M.

## 6. Artillery battery and escorts (speed only in Fix47)

**Weak**
- Escorts move as one lock-step formation along shared legs (`Source/ArtilleryCombat.cs:595-642`).
  - Every member must finish turning before anyone moves.
  - Legs are re-planned every 2–3 s, and only when they gain shots (:575-576).
  - Patrol checkpoints are fixed offsets (:523).
- Speed was 45% (Fix47: 80%).
- Inside the 260 m circle this reads as "stuck".
- Escort planning also allocates a new checkpoint array per plan.

**Rewrite:**
- per-escort behaviours (guard sector, intercept, return) on the shared navigation service;
- turning while moving, with a firing-lane hold only while actually firing.

**Gain:** artillery batteries look alive and defend sensibly. **Risk:** M (an existing test encodes the lane-hold rule). **Size:** M.

## 7. Save/load (not covered)

**Weak**
- Raid sessions, arrival slots, retreat clocks, escort sessions and planning state are kept in `ConditionalWeakTable`s, in memory only (`GroundRaidRuntime` in the decompiled candidate; `Source/GroundArrivalDriver.cs:5-6`; `ArtilleryCombat` sessions).
- Persistence covers defenses, ammunition and reloads:
  - `WarGroundDefenseSave` (`Decompiled/WarSkylinesII.GroundIntegration/WarGroundDefenseSave.cs:103-139`);
  - `GroundPersistenceNativeDriver` (`WO7_IntegratedHost.cs:2863`).
- I found no serialization of an active enemy wave, so after a load an in-progress wave is lost or restarts its clocks. Fix46 documents the clock reset.

**Rewrite:** a versioned wave save (units, health, routes, raid and retreat clocks, battery state), following the existing `WarGroundDefenseSave` pattern.
**Gain:** saving mid-battle works. **Risk:** M (save compatibility). **Size:** M.

## 8. Combat simulation cost (not covered)

**Weak**
- `GroundSimulation` tests rounds against every vehicle and every hitbox, in several loops (`Decompiled/GroundInvasion/GroundSimulation.cs:208-237, 298-312, 432-436`).
- The host runs `combat.Advance(dt, 8)`, 8 substeps per tick (`WO7_IntegratedHost.cs:7888`).
- Cost grows with rounds × vehicles × hitboxes × 8.

**Rewrite:** a broad phase (uniform grid or sweep), and substeps only for rounds that are near targets.
**Gain:** large battles and artillery barrages stay smooth. **Risk:** L–M (hit determinism; there are tests). **Size:** M.

## 9. Effects and audio (not covered)

**Weak**
- Impact particle systems are created as new GameObjects and destroyed (`Decompiled/GroundInvasion.Unity/UnityGroundPresenter.cs:316-325, 375, 409-440`); artillery effects add more.
- Audio volume is derived per shot (`GroundArtilleryWeapons.AudioVolume` via the presentation hook).
- I didn't find audio pooling or voice limits in the reviewed sources (inference: there may be none).

**Rewrite:** pooled emitters and a capped, distance-culled audio voice pool.
**Gain:** no GC spikes in barrages, bounded audio. **Risk:** L. **Size:** S–M.

## 10. Player armor, anti-tank defenses and orders (not covered)

**Weak**
- Player units use their own controller, `GroundPlayerAttackController` (30 KB), plus `GroundTravelRoute` routes and separate fitting cadences.
  - `WO7_IntegratedHost.cs:1110-1150` fits only every 0.2 s and only when there's budget, which is visible as stepping.
- Research, placement and AT logic are split across `PlayerArmorCatalog`, `GroundPlayerArmorNative`, `GroundCommandsNative`, `GroundDefensePlacementTool` and the original `AntiTankDirector`.

**Rewrite:** player and enemy units share one unit model, movement, fitting and navigation service, keeping only the order layer separate.
**Gain:** consistent behaviour, fewer bugs fixed twice. **Risk:** M. **Size:** M–L.

## 11. Targeting and AI priorities (not covered)

**Weak**
- Targets are polled every 0.25 s (`WO7_IntegratedHost.cs:7877`) and scored per candidate (`Source/GroundTargetPolicy.cs:23-61`, `GroundTargetRouting.CombatScore`).
- Target approach routes are planned per unit (`Source/GroundTargetRouting.cs:43-58`).
- This is sound, but candidate scans are linear and every unit plans its own approach.

**Rewrite:** a spatial index of targets and squad-level target assignment, so units don't all retarget at once.
**Gain:** better focus fire, less work. **Risk:** L. **Size:** S–M.

## 12. Wave director and lifecycle (not covered)

**Weak:** waves are a fixed 5 vehicles (heavy/light counts in `InvasionWaveSettings`) with simple retry countdowns (`WO7_IntegratedHost.cs:7860-7871`). There is no difficulty scaling or composition variety.

**Rewrite:** a director with budgets per difficulty, composition tables, and spawn timing tied to the field's spawn knowledge.
**Gain:** gameplay variety. **Risk:** L. **Size:** S–M.

## 13. UI (not covered)

**Weak**
- The ground UI lives inside a 77 MB `WarSkylinesII.mjs` bundle (`Fix46_RouteLimits/Candidate/WarSkylinesII.mjs`).
- It is produced by `Build_Fix42_UI.py` doing exact-match string replacements on Fix41's bundle (`Build_Fix42_UI.py:7-11`).
- Any change to the original bundle breaks the build. Diagnostics such as the field progress are only plain text.

**Rewrite:** a separate ground UI module registered alongside the main bundle, with a small status panel: phase, progress, last failure reason, timings.
**Gain:** maintainable UI, better player feedback. **Risk:** M (module loading in CS2's UI system). **Size:** M.

## 14. Build pipeline (not covered; the root cause of most fragility)

**Weak**
- Fixes are layered as Cecil merges on top of a pinned DLL that itself contains older merges.
- `Patcher/Program.cs` (213 lines, 45 KB) does all of the following:
  - wraps methods (`Wrap`), inserts prefixes and before-return hooks;
  - hand-edits IL, e.g. `:82-89` (SuppressRemoval and FitToTerrain bodies);
  - nests donor types inside original types to reach private fields (the nest map at `:16`).
- Some donor files are decompiler output, e.g. `GroundArrivalDriver.Advance`, with decompiler-style code.
- `IntegrityAudit` guards this with IL-shape checks, which fail whenever code is reorganised (two hooks had to change in Fix47).

**Rewrite:**
- reconstruct the ground subsystem as one normal C# project compiled against the game DLLs;
- keep the public and serialized type layouts (IntegrityAudit already lists them) for save compatibility;
- drop the patcher.

**Gain:** normal debugging, refactoring and code review; much faster fixes.
**Risk:** H (an exact behavioural match with the baseline is needed; the save-layout constraint). **Size:** L.

## 15. Tests (partly covered)

**Weak**
- About 1,040 offline checks on synthetic terrain.
- The inherited suites are prebuilt binaries copied from `TestFixtures` (`RegressionRun/` is 1.5 GB).
- There is no native harness, so performance and behaviour on real maps are unproven.

**Rewrite:** export a real terrain, road and building snapshot around a city once from the game (heights, water, footprints, roads) and replay it offline. Add frame-time benchmarks for search, combat and fitting.
**Gain:** realistic regression and performance tests without launching the game each time. **Risk:** L. **Size:** M.

## 16. Small allocations (not covered)

**Weak**
- `new[]{...}` inside loops (`Source/GroundSurfaceDriver.cs:231` in road collection, `Source/SpawnRasterRoute.cs:159`, `Source/ArtilleryCombat.cs:523`).
- Site arrays copied per search (`Source/GroundIncrementalNative.cs:47-48`).
- Per-unit `ConditionalWeakTable` lookups every tick.

**Rewrite:** reuse buffers and store per-unit state on the unit.
**Gain:** small. **Risk:** L. **Size:** S.

---

## Suggested order if approved

1. Item 4 (time base) and item 5 (spawn hitch): small, high visibility.
2. Item 3 (one navigation and movement service on the Fix47 field), with item 6 (escorts) and item 10 (player units) folded in.
3. Item 7 (wave saves) and item 8 (combat broad phase).
4. Item 15 (real-terrain replay tests) before or alongside item 3, to make that rewrite safe.
5. Item 14 (single source project) as the long-term foundation. It is the largest and riskiest, but it makes every later change cheaper.
