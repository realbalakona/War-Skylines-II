# Fix45 thin-wall raster

Fix45 is an offline-built candidate, copied from Fix44_SpawnSearchRepair. Fix44 is unchanged: all of its files still match on size and timestamp. The game and the Unity editor were not launched. Nothing was installed or published, and nothing was deleted. **Native gameplay is unverified.**

- Candidate DLL SHA256: `556849F4DFAFE6A6748F60AEEBDCFFFD3E5C447F73A95F09098382C0FEE5D049`
- UI module: unchanged.
- Build: `BUILD_FIX45.ps1`.
- Checks: `Run_Fix45_Checks.py` ran **1006 checks and all passed** (the 975 inherited checks plus 31 SpawnSearchTests). Results: `Investigation/FIX45_CHECKS.json`.
- Package: `Prepare_Fix45_Package.py` writes `Staging/Fix45_ThinWallRaster_RC` and `Releases/War_Skylines_II_GROUND_UPDATE_1_5_Fix45_THIN_WALL_RASTER_RC.zip`. The checksum is in `Investigation/FIX45_PACKAGE.json`.

## Most important finding: angled corridors (Fix43 and Fix44)

A line formation could not get its connectors whenever its corridor left at an angle to the formation's normal. Each vehicle's straight-ahead egress passed within 2r + separation of the neighbouring vehicle's spawn spot.

| Corridor angle | Fix43 | Fix44 | Fix45 |
|---|---|---|---|
| 0° | plan | plan | plan |
| 5° | no plan | no plan | plan |
| 15° | no plan | no plan | plan |
| 30° | no plan | no plan | plan |

This was measured on flat, open ground against the actual DLLs. Real map-edge lanes rarely point straight at the city, so this was likely a major cause of failed spawns. The existing tests only used perpendicular corridors.

The fix is in SpawnApproachPlanner.cs: a second egress option that drives straight out of the formation (perpendicular to its seed line, on the route side). The original forward egress is still tried first, and the Fix44 sideways options come after.

## Thin-wall change (Source/SpawnRasterRoute.cs)

1. **In-between samples.** Every search move samples the ground between its two points:
   - At most min(cell/2, 1.7r) apart (8 m for r = 4.8). That is closer than one footprint diameter, so any obstacle crossing the move is hit by a sample.
   - With the same widened footprint as `nav.Segment`'s in-between samples (r + spacing/2), so the search and the proof agree.
   - With the height rule checked between consecutive samples.
   - Cached per move, in both directions.
2. **Diagonal moves** also need both corner cells and all four sides of their 2×2 block to be clear. Any wall separating the two cells therefore crosses at least one sampled side.
3. **Narrow gaps at any grid alignment.** A cell whose centre is blocked by a building, and its 8 neighbours, also offer their passable third-of-a-cell offset points as search nodes. This gives sample rows 5.3 m apart on both sides of a wall, so a 20 m gap is usable wherever it falls relative to the grid. Without this, 3 of 8 tested gap positions failed. Offset nodes are only sampled near building-blocked cells, so open terrain, water and slopes cost no extra.
4. **String-pulling** uses the same move rule and cell centres only. Offset nodes stay as waypoints.
5. **Unchanged:** the 60,000 expansion budget, the 1.5× heuristic, the Segment proof and the 8-repair limit.

A direct sample along the diagonal was tried and dropped. It cost 2.5× more in-between samples on the lake (13,553 instead of 5,319) and removed no repairs.

## Diagnostics

`SpawnApproachResult.RasterMoveSamples` is new. The GROUND APPROACH RESULTS log line now includes `rasterMoveSamples=`.

## Lake test (9 km around a 1.8 km lake, full approach)

| | Fix44 | Fix45 |
|---|---|---|
| Expansions | 1,549 | 1,549 |
| Cell samples | 3,194 | 3,204 |
| In-between samples | 0 | 5,319 |
| Scheduler steps | 81,443 | 86,769 (+6.5%) |
| Repairs | 0 | 0 |

The raster search alone takes 27,877 steps in Fix45.

## Wall tests (2 m thick wall, start and goal 600 m either side)

- **One 20 m gap, 8 positions spanning one cell:** all routed through the gap, crossing within the safe window. Each case took 261–1,048 expansions, 742–809 cell samples, 3,489–3,942 in-between samples and 0–3 repairs (10 in total).
- **Why repairs still happen:** a gap corner can clip a route between samples that are 8 m apart; the 1 m Segment proof catches it and the repair loop handles it.
- **Full five-vehicle approach through the gap:** passes final validation.
- **No gap:** fails as `RasterDisconnected` within budget, with 0 repairs and no legs attempted (2,432 expansions, 13,355 samples).
- **0.2 m wall, no gap:** also seen by the search.

## Changed files compared with Fix44

- Source/SpawnRasterRoute.cs
- Source/SpawnApproachPlanner.cs (perpendicular egress, `RasterMoveSamples`)
- Source/GroundIncrementalNative.cs (log field)
- SpawnSearchTests/Program.cs (7 new checks)
- New: BUILD_FIX45.ps1, Run_Fix45_Checks.py, Prepare_Fix45_Package.py, FIX45_REPORT.md
- Regenerated: test result JSON files

No existing assertions were changed.

## Limits and costs (not measured natively)

- Cells near buildings sample 9 points instead of 1, and every move adds about 1–5 in-between samples. Searches through built-up areas will cost more frames.
- The frame budget is unchanged (2 ms, cooperative).
- Native timing, Rockcreek gameplay and arrival at the city remain unverified.
