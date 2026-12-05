# Fix51: battle saves and large-battle speed-up (rewrite plan items 7 and 8)

Fix51 is an offline-built candidate, copied from Fix50_UnifiedNavigation. It was built and tested in the cloud. Fix50 and earlier folders are unchanged, and the installed build is still Fix46. The game and the Unity editor were not launched. Nothing was installed, published or deleted.

- **Candidate DLL SHA256:** see `Investigation/FIX51_CHECKS.json` after `Run_Fix51_Checks.py`. The cloud build gave `DA1685A22B835443C5D62B48C529E4E45AA99967A0CF845EC790D1F29FD36AA4`, with the same toolchain that rebuilt Fix49 byte for byte.
- **Build:** `BUILD_FIX51.ps1`, the same chain as Fix50.
- **Checks run in the cloud:**
  - 561 checks, all passing: the 502 Fix49 project checks, the 18 Fix50 `MotionTests`, 10 new `HitIndexTests` and 31 new `WaveSaveTests`;
  - the arrival simulation (3/3);
  - the integrity audit: 88 hooks, 12 of them new for Fix51. The audit also confirms that no saved component changed its layout.
- **Checks that only run on the PC:** the inherited legacy regressions, the UI tests, the installer tests, RepairRegression and the decompile check. `Run_Fix51_Checks.py` runs everything.

**Breaking change you accepted:** a save made *while an enemy wave is on the map* cannot be loaded by Fix50 or older builds. A save made with no wave on the map is byte-for-byte what Fix50 writes, so it still loads everywhere.

## What changed

| Area | Before | Fix51 |
|---|---|---|
| Saving during an attack (item 7) | The wave was not saved. After loading, the enemy tanks were gone and the next wave started from scratch. | The live wave is saved with the city and resumes after loading. See the list below the table. |
| Shell hit tests (item 8) | Every shell step tested every hit box of every vehicle, with three small allocations per box. | A flat 16 m grid of vehicle hit boxes, rebuilt every simulation tick. A shell step only tests the boxes in the cells it crosses, in the original order, with the original test, so the chosen hit is identical. |
| Repeated detours | A vehicle that needed many detours over a long drive could use up its repath limit and give up. | The limit counts consecutive failed detours: once a detour has carried the vehicle 50 m, its count resets. |

**What a battle save keeps:**
- each living enemy vehicle: its model, position, heading, speed, health, immobilisation, reload, armor damage and any fire;
- each vehicle's remaining route to the city, so it drives on at once. A vehicle whose route led somewhere else (a target or an exit) gets a fresh route search after loading, queued in the shared 2 ms budget;
- the wave's objective, age and number;
- the retreat clock: hours since deployment, hours since reaching the city, how many vehicles already withdrew, and each vehicle's original spawn point. A wave saved before its withdrawal was due keeps attacking and withdraws on schedule. A wave saved while withdrawing withdraws again right after loading.

**What it does not keep:** destroyed or arrived vehicles (they do not come back), the vehicles' current targets (they pick targets again), and staged artillery batteries. A battery wave is not saved because its firing posts cannot be rebuilt after a load.

**How it works:**
- The wave travels inside the existing anti-tank save record, because a new kind of save data needs a game registry entry that a patch cannot add. The anti-tank part is written first in the original format, and the wave is appended with its own marker, version and checksum. The size limit of that record grows from 1 KB to 64 KB. A full 24-vehicle wave with long routes fits.
- The live wave is copied for saving every 0.5 s, so an autosave never stalls the game.
- On loading, the wave comes back once the city, the anti-tank units and the terrain are ready, through the normal vehicle factory, so models, names and the 15-second red spawn outline appear as for a new wave.
- A vehicle that no longer sits on the ground (the terrain changed by more than 3 m) is left out, and the rest of the wave is restored. A damaged wave section is ignored and logged, and the anti-tank units still load.

## Files

- New:
  - `Source/GroundHitIndex.cs`
  - `Source/GroundWaveSave.cs` (save format and the replaced anti-tank record codec)
  - `Source/GroundWaveRestore.cs` (capture and restore, nested in the wave controller)
  - `Source/GroundWaveSaveNative.cs` (game hooks: save copy, claim on load, restore, reset)
  - `HitIndexTests/`, `WaveSaveTests/`
  - `BUILD_FIX51.ps1`, `Run_Fix51_Checks.py`, `Prepare_Fix51_Package.py`, `APPLY_FIX51.ps1`
- Changed:
  - `Source/GroundMotionDriver.cs` (repath limit resets after 50 m of progress)
  - `Source/GroundArrivalDriver.cs` (the retreat clock takes a restored wave's saved hours)
  - `Patcher/Program.cs` (hit index hooks; wave save hooks; the anti-tank record size limit)
  - `IntegrityAudit/Program.cs` (12 new hooks)
- The overlay also carries every Fix50 change, so `APPLY_FIX51.ps1` works on top of either the Fix50 or the Fix49 folder.

## New tests

**HitIndexTests (10):**

| Check | Result |
|---|---|
| Same hit as the original | 20,000 random shell steps each with 20, 120 and 400 vehicles: 0 differences |
| Speed, 2,000 hit boxes | 124.8 ms → 0.72 ms per 1,000 shell steps; rebuilding the grid takes 0.46 ms |
| Fallbacks | Ground-height worlds, stale grids, very long steps and small battles use the original test |

**WaveSaveTests (31):**

| Area | What is checked |
|---|---|
| Compatibility | Without a wave, the record is byte-identical to the old format. Old records decode unchanged. Bad old records are still rejected. |
| Round trip | Every saved field comes back exactly. A damaged or cut-short wave section is dropped and reported, and the anti-tank units still load. The largest wave fits in 64 KB. |
| Restore | All 5 vehicles are rebuilt through the factory with the saved models, positions, headings, health, armor damage and fire. They drive on along their saved routes: 4/4 mobile vehicles reach the city. A wave is never restored on top of a live one. |
| Partial | A vehicle off the ground is left out. A vehicle without a route queues a search and still arrives. Artillery batteries and dead waves are not saved. |
| Clocks | Deployment and city hours, withdrawn count and spawn points resume. The restored wave withdraws on schedule, and a wave saved while withdrawing withdraws again. |
| End of wave | When the wave ends, the next save carries no wave. |

## Risks

- **Not tested in game.** The game's own load order was checked in the decompiled code: the anti-tank record is read with the city, before the ground session starts. It has not been seen running. Watch for the log lines `GROUND WAVE SAVE: found saved wave` and `restored wave`.
- **Older builds:** a save made during an attack fails to load its anti-tank record on Fix50 or older. Keep a save made between waves if you might roll back.
- **Restored routes:** vehicles that were chasing a target resume toward the city first and pick targets again. A short "Planning route after load" pause is normal for them.
- **Model match:** the saved model is matched by name. If a model package names a tank differently, the restored tank may use another model of the same class. The class, health and position are still correct.
- **Hit index:** the grid is used only from 24 hit boxes up, and only for vehicle boxes. Terrain and building hits are unchanged.
