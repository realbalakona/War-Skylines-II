# Fix50: unified ground driving (rewrite plan items 3, 6 and 10)

Fix50 is an offline-built candidate, copied from Fix49_ReplaySnapshots. It was built and tested in the cloud. Fix49 and earlier folders are unchanged, and the installed build is still Fix46. The game and the Unity editor were not launched. Nothing was installed, published or deleted.

- **Candidate DLL SHA256:** see `Investigation/FIX50_CHECKS.json` after `Run_Fix50_Checks.py`. The cloud build gave `C5002EBAB92EEB75F541BD0E2717DC678980D3D895713217BB9F6BCACE7F611B`. The same toolchain rebuilt Fix49 byte for byte (`8E8D8744…5988060`), so `BUILD_FIX50.ps1` on the PC should give the same hash.
- **Build:** `BUILD_FIX50.ps1`, the same chain as Fix49.
- **Checks run in the cloud:**
  - 520 checks, all passing: the 502 Fix49 project checks plus 18 new `MotionTests`;
  - the arrival simulation (3/3);
  - the integrity audit, including a new hook that Move never searches inside the tick.
- **Checks that only run on the PC:** these need files that were not uploaded (the legacy regression DLLs, the Fix41 UI bundle, PowerShell and ILSpy):
  - the inherited legacy regressions;
  - the UI tests;
  - the installer tests;
  - RepairRegression;
  - the decompile check.

  `Run_Fix50_Checks.py` runs everything.

## What changed

| Area | Before | Fix50 |
|---|---|---|
| Enemy driving (`InvasionWaveController.Move`) | Point-like vehicles that braked to zero behind anyone in their lane and never steered around them. | The whole method is replaced by `GroundMotionDriver.Move`, built on the shared `GroundLocalSteering` model. See the list below the table. |
| Speed along routes | Braked to a stop at every waypoint, then accelerated again. | Brakes only down to the speed the next corner allows, limited by turn rate × radius. Waypoints count as reached once the vehicle passes the end of the leg. |
| Route searches | `planner.TryFindRoute` ran **inside the game tick** in three places: the blocked-step repath, the stall recovery, and the arrival driver's 2048-node retry. The route-restore fallback was a fourth. | All four go through `GroundMotionDriver.RequestRoute`. See the list below the table. |
| Artillery escorts (item 6) | Moved as one rigid pair in lockstep. Both stopped until both were aligned, and any problem stopped the whole move. | Each escort turns while driving, runs at its own speed, accelerates and brakes on its own, and gives way to the other escort's actual position. An invalid leg stops only that escort. A stand-off releases after 2 s. |
| Player armor (item 10) | Stopped dead for every heading change over 4.6°. Stopped a full step short of any nearby vehicle. | Same driving model: keeps rolling through corrections up to 20° (it stays on the checked permit line), keeps convoy spacing behind other player armor on the same level, and creeps up to the free distance before yielding. |

**Enemy driving now:**
- **Convoy spacing:** behind a moving leader, the vehicle matches its speed and keeps a speed-scaled gap (2 m + 1.2 s × speed).
- **Overtaking:** a slow, stopped or wrecked vehicle ahead is passed, on the side the vehicle is already offset toward. The side lane is checked against terrain every 0.5 s, and if it is blocked the other side is tried. If neither side is clear, the vehicle brakes.
- **Sliding:** if the next step would close on a neighbour, the vehicle slides along it instead of stopping.

**Route searches now:**
- **Bounded jobs:** each search is queued as a cooperative job inside the shared 2 ms frame budget.
- **Same cost model:** it uses `GroundTravelRoute` (direct, roads and grid), the same costs combat rerouting uses.
- **Local repair first:** it tries to rejoin the current route 120, 250 or 500 m ahead before falling back to a whole-city search.
- **Starting off an edge:** a vehicle stopped against an obstacle searches from a clear point 3–10 m back and drives that short hop first.
- **While waiting:** the vehicle shows "Planning detour" and cannot time out while its search is in flight.

The unchanged parts of Move were ported line for line: the death and immobilised checks, arrival, shortcuts, surface speed, reversing recovery, progress monitor, stall timeout and terrain fit.

## Files

- New: `Source/GroundLocalSteering.cs`, `Source/GroundMotionDriver.cs`, `MotionTests/`, `BUILD_FIX50.ps1`, `Run_Fix50_Checks.py`, `Prepare_Fix50_Package.py`, `APPLY_FIX50.ps1`.
- Changed:
  - `Source/ArtilleryCombat.cs` (StepEscorts)
  - `Source/GroundPlayerAttackController.cs`
  - `Source/GroundArrivalDriver.cs`
  - `Source/GroundRouteRestoreDriver.cs`
  - `Source/GroundTargetRouting.cs` (shared road snapshot, stop hook)
  - `Patcher/Program.cs` (Move is wrapped; the old IL edits inside Move are gone)
  - `IntegrityAudit/Program.cs` (hooks updated for the wrapped Move)
  - `ArtilleryCombatTests/Program.cs`: one settle time changed from 4 s to 10 s, because escorts now accelerate individually. The assertion itself is unchanged.

## New MotionTests (18)

**Pure steering:**
- convoy following;
- gap-scaled slowdown;
- overtaking, including side choice and the fallback to the other side;
- braking when no lane is clear;
- vehicles behind are ignored;
- turning speeds and the turn-rate limit;
- sliding.

**Wave scenarios on synthetic terrain:**

| Scenario | Result |
|---|---|
| Five tanks over 1.2 km | All 5 arrive at 7.7 m/s on average (top speed 8). The closest any two came was 1.0 m, never touching. |
| 40-bend zig-zag route | 7.3 m/s on average. |
| Immobilised leader | The 4 tanks behind all pass it, with no overlap. |
| A wall appears across the road after deployment | 8 queued detour searches, 8 applied, 3/3 arrive through the gap. The worst Advance call took 4.7 ms. |

## Risks

- **Not tested in game.** The synthetic terrain has no buildings next to roads. Overtaking on narrow city streets relies on the 0.5 s side-lane check and the per-step terrain check. Watch for vehicles scraping corners.
- **Faster cornering:** vehicles corner faster than before, so a vehicle can cut slightly inside a bend. The per-step terrain check still stops it at obstacles.
- **Search load:** detour searches share the 2 ms planning budget with spawn and combat searches, so in a large battle a detour can take a few seconds to arrive.
- **Bridges:** enemy neighbour checks are still horizontal only, as before. Player armor now ignores allies on another level, as `Free` already did.
