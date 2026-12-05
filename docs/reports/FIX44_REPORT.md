# Fix44 spawn search repair

Fix44 is an offline-built candidate. It is based on Fix43_ContinuousSpawnSearch, which is unchanged: all 1,641 files match on size and timestamp after the work. Cities: Skylines II and the Unity editor were not launched. Nothing was installed in the Mods folder or published. **Native gameplay is unverified.**

- Candidate DLL SHA256: `B5A71DFD71DBC25CC57FA6E98DF72BD477B5B18A84B9572681029E31510EECC8`
- UI module: unchanged from Fix43.
- Build: `BUILD_FIX44.ps1` (ReferenceMaker, then Source/Donor.csproj, then Patcher against the pinned baseline hash, then Build_Fix42_UI.py).
- Checks: `Run_Fix44_Checks.py` ran **999 checks and all passed** (975 inherited Fix43 checks and 24 new ones). Results: `Investigation/FIX44_CHECKS.json`.
- Package: `Prepare_Fix44_Package.py` writes `Staging/Fix44_SpawnSearchRepair_RC` and `Releases/War_Skylines_II_GROUND_UPDATE_1_5_Fix44_SPAWN_SEARCH_REPAIR_RC.zip`. The ZIP checksum is in `Investigation/FIX44_PACKAGE.json` and the `.sha256.txt` file next to the ZIP.

## Changes by file (Source/)

### GroundIncrementalNative.cs
- Removed the `Roads.Count<=12000` gates from the spawn search and the artillery fallback, so the road graph is now always copied. `Count` is the number of road points, which can reach 50,000, so most real cities previously got no roads at all. `CopyGraph` was already incremental.
- The placement log now shows, for each lane, the shape, the number of sub-positions tried and the most common rejection reason.
- The approach log now shows `roadPoints`, `rasterSamples` and `rasterRepairs`.

### GroundSurfaceDriver.cs
- **Sample and SampleSteps** now share one verdict, `FootprintVerdict`, which uses `FootprintSlope`:
  - A least-squares plane is fitted through the centre and the eight rim heights. The slope is the plane's slope, and terrain normals are no longer used.
  - A cliff or step is rejected when the residual spread (max minus min) is greater than 1.0 m. The spread is never smaller than any single residual, so the requested "deviation > 1 m" rule still holds.
  - The spread was needed because a 2 m step only produces a residual of about 0.5–0.7 m. A plain per-point 1.0 m threshold would have let 2–3 m steps through.
  - Stepped footprints report a slope of 90°.
- The slope limit now comes from `RoutePlannerSettings.MaximumSlopeDegrees` (25). This applies to Sample, SampleSteps, telemetry, the deck reach and `Fit`.
- SampleSteps no longer allocates `w.nearby.ToArray()` or `new List(GroundDefenses).ToArray()`. The nearby list and the defense list are checked by index in the same step as `FindNearby`. Nothing yields in between, so the live lists cannot change mid-check.
- **BuildRoads**:
  - Samples every 16 m (`ceil(len/16)` steps, minimum 2, maximum 128).
  - Collects up to 20,000 roads and 50,000 point samples; the node cap stays at 50,000.
  - The minimum eligible half-width is now 3 m instead of 5 m.
  - A road whose samples leave the terrain (map-edge or outside-connection roads) or dip into a tunnel keeps its usable runs instead of being dropped whole. A cut end gets a private junction id, so it cannot connect to anything it does not physically reach.

### IncrementalRoadRoute.cs
- The connector search radius is now a parameter. Spawn planning passes 1000 m; the other callers (GroundTravelRoute, artillery escort probe) keep the old 240 m.
- Spawn planning gives the road search its own budget of 8000 expansions instead of half of 1536.
- The queue now uses A* ordering (Euclidean distance to the goal, which is admissible). Previously it was Dijkstra, which expanded the network radially from a map edge.
- **Bug found and fixed for spawn planning:** road profiles store about one point per metre and were capped at 4096 points, so every road corridor longer than about 4 km failed. Spawn planning now compacts level legs to a single waypoint, the same way `AcrossMap` does. Other callers are unchanged.
- The node-scan and initialisation loops now yield every 256 points instead of every point.

### SpawnPlacementFilter.cs
- There are still 12 lanes (the UI and logs still show 12/12). Each lane now tries sub-positions:
  - inland insets from 64 m to 832 m in 96 m steps (9 levels), and
  - for each inset, slides along the edge of 0, ±120, ±240 and ±360 m. Slides that would leave the range are skipped, not clamped onto duplicates.
- At each sub-position it tries three shapes in order:
  - a line parallel to the edge,
  - a column pointing inland,
  - a staggered 2+3 block.
- The first fully passable formation wins.
- Distance to the city and protected sites:
  - computed at most once per sub-position, with yields every 256 sites;
  - an exact nearest distance at one reference point, combined with the triangle inequality, avoids most rescans (12 scans in the harsh-edge test).
- Rejection reasons are counted per lane. `Rejection` is the most common reason, and `CommonRejection` is logged.
- The three nearest city sites are stored in `Anchors`.
- **Latent bug fixed:** formation spacing is now 2r + separation + 1 cm. At map coordinates of several kilometres, float rounding left neighbours about 0.0002 m short of the exact clearance. The strict separation checks in the approach planner and final validation then rejected valid formations.

### SpawnApproachPlanner.cs
- **City endpoint:** tries up to the 3 nearest city sites, lanes of 0, ±24, ±48 and ±72 m, and distances from 40 m. Probes farther than 215 m from their site are skipped, because `SpawnFinalValidation` requires the objective within 220 m of a city site; 240–400 m probes would always fail the final proof. The effective range is 40–200 m.
- **Route:**
  1. the direct `AcrossMap` attempt;
  2. then the road route (1000 m radius, 8000 expansions);
  3. then the new `SpawnRasterRoute`, which replaces `nav.Find`. `ExpansionsPerApproach` is now the raster budget of 60,000.
- **Connectors:** if the straight forward egress is blocked by other vehicles' spawn positions (column or block shapes, or a line facing along the route), a sideways egress is tried, alternating sides per vehicle. Column and block formations may merge up to the 6th corridor point.
- **Logging:** rejection messages say which unit and stage failed. Per-stage counters were added (DirectRoutes, RoadRoutes, RasterRoutes, RasterSamples, RasterRepairs).

### SpawnRasterRoute.cs (new)
- **Raster:** a lazy passability raster over the start–goal box. Padding is max(300 m, 20% of the distance), capped at 2000 m (see the deviations below). Cells are 16 m and grow only if the grid would exceed 1024×1024.
- **Sampling:** each cell is sampled once through `nav.Sample` (passable flag and height cached by cell index). The start and goal cells use the exact endpoints.
- **Search:** A* over 8 neighbours using cell lookups only. A move needs both cells passable, both diagonal corner cells passable, and |Δh| ≤ tan(MaximumSlope)·distance + 0.75 m. The search is a single pass with no restarting stages and a budget of 60,000 expansions. It yields every 32 expansions or line-of-sight steps and between all footprint samples.
- **Heuristic:** Euclidean, weighted ×1.5. An exactly optimal 9 km lake detour needed about 78k expansions on this grid; the weighted version took 1,549.
- **Proof:** the path is string-pulled with raster line of sight, with legs of at most 1000 m. Each kept leg is proven with `nav.Segment`. If a leg fails, the planner falls back to the unsmoothed cell-to-cell legs.
- **Repair:** if a cell leg fails, the failing cell is blocked (or only that move, when the failure is in the origin or endpoint cell) and A* re-runs, reusing the cell cache, up to 8 times.
- **Output:** `IncrementalNavigation.Result`, in the same planar-leg form as `AcrossMap`, so `Reduce`, connectors and the plan are unchanged.

### FootprintSlope.cs (new)
- `FootprintHeights` (an allocation-free value type) and `FootprintSlope`, which does the plane fit and step check.
- `SpawnRoadLimits`, which holds the road sampling, cap, radius and budget constants. It is public so the offline checks can test it.

### SpawnFinalValidation.cs
- Unchanged. It remains the single authoritative proof.

## Tests

Pass counts:

| Suite | Result |
|---|---|
| Inherited regressions (Run_Regressions.py) | 462 pass |
| Async | 23 |
| NavigationOutcome | 4 |
| Scheduler | 7 |
| TargetTravel | 21 |
| Placement | 19 |
| Approach | 38 |
| Artillery | 52 |
| ArtilleryCombat | 65 |
| PlayerArmor | 50 |
| GroundCommand | 39 |
| PlayerOrder | 62 |
| Integration | 18 |
| HeightClearance | 20 |
| **SpawnSearchTests (new)** | **24** |
| PlayerArmorUI | 28 |
| GroundCommandUI | 23 |
| InstallerTransactions | 21 |
| RepairRegression | 20 |
| ArrivalAssertions | 3 |
| UI syntax, integrity audit (0 unexpected method changes), native decompile | pass |

Total: **999 checks, 0 failures.**

### Tests changed (they encoded the old placement geometry)

All four are in PlacementTests/Program.cs:

1. *Map-edge city east lane:* the test expected the east lane to be rejected. With inland sub-positions it can now be accepted at least 180 m from the city. The test now asserts:
   - "Too close" sub-positions were rejected;
   - the lane is either rejected or every position is at least 180 m from the city;
   - distant alternatives remain.
2. *No-safe-ground termination:* the test expected Rounds==3 and at most 36 footprint checks. It now asserts:
   - a fixed 9×7 sub-position grid per lane;
   - at most 12×63×3 footprint checks;
   - Rounds equals the number of inset levels.
3. *Inland edge-band adjustment:* the safe band moved from the old 128 m inset (1867.2) to the new second inset level (164.8 m, 1835.2). The test still asserts Rounds==2 and that the formation is at that inset.
4. *Player-defense proximity:* the test expected the north lane's final result to be "Too close". A ±240 m slide is now accepted. The test now asserts:
   - "Too close" sub-positions were counted;
   - accepted positions keep at least 180 m from the defense.

No other test was changed. The 240 m radius and the 12000-point gate were not asserted by any existing test.

### New tests (SpawnSearchTests, 24 checks)

1. **Large road graph (13,001 points), spawn 500 m from the road.**
   - The road corridor is found (989 expansions).
   - The 240 m radius fails on the same case and the 1000 m radius succeeds.
   - IL checks confirm:
     - the native SearchCore and Fallback no longer contain the 12000 gate;
     - BuildRoads uses the new limits;
     - TryCandidate calls `SpawnRasterRoute.Find`, not `nav.Find`;
     - Sample and SampleSteps share the plane-fit verdict, and SampleSteps copies no lists.
2. **Steep or water edges everywhere except a 110 m dry spot 600 m inland and 300 m along the edge.**
   - The spot is found as a line at slide +240 and inset 548.8 (2,198 footprint checks, 732 sub-positions).
   - The other lanes report Water or Unsafe slope.
   - The old fixed lane positions could not reach the spot.
   - Posts that break the edge line give a column at the same sub-position.
   - A column formation gets 5 separated connectors.
   - The block keeps vehicle separation.
3. **9 km approach around a 1.8 km lake.**
   - The raster route succeeds: 1,549 expansions, 3,194 cell samples, 0 repairs, route length 9.37 km.
   - The route stays dry, and `SpawnFinalValidation` proves it independently.
   - A barrier that closes the whole box fails within budget and is reported as bounded.
   - At most one footprint sample is taken per scheduler step.
4. **Slope.**
   - 200 noisy footprints at 5–22° are all accepted. The old max-of-normals rule rejected 145 of them.
   - A 2 m cliff is rejected in all 56 positions and orientations.
   - A 30° plane is rejected, a 24° plane is accepted, and a 0.4 m kerb is not treated as a cliff.

## Deviations from the brief and items not done

- **Raster padding:** max(300 m, 20% of the distance), capped at 2000 m, instead of a flat 300 m. With 300 m, a 9 km approach could only detour 300 m to either side of the straight line.
- **Raster heuristic:** weighted ×1.5 for budget reasons (see above). Routes are still proven by `nav.Segment`.
- **City endpoint probes:** stop at 200 m, because final validation requires the objective within 220 m of a city site.
- **Road radius:** 1000 m and the road-profile compaction apply to spawn planning only. GroundTravelRoute and the artillery escort probe keep 240 m and their old profile form. `GroundPlayerOrdersNative` still has its own `Roads.Count<=12000` gate, which was outside this scope.
- **Added beyond the brief:**
  - the sideways egress fallback, because without it column and block formations can rarely get connectors past the vehicles ahead;
  - the spacing margin;
  - A* ordering for the road search;
  - the profile compaction.
- **Known limitation:** an obstacle thinner than the gap between two neighbouring cell footprints (about 6 m) is not seen by the raster. It is caught by the Segment proof and handled by the repair loop. A long thin wall can exhaust the 8 repairs.
- **Not measured:** native timing (per-frame cost, terrain sample cost, road rebuild time with the larger caps). The 2 ms frame budget and cooperative yields are unchanged, but a full-city road collection now takes more frames, and each lane can now do more sampling.

## Remaining native acceptance (unverified)

1. On Rockcreek and one large city, launch a manual wave. In the log, check:
   - GROUND PLACEMENT FILTER: shape and commonRejection for each lane;
   - GROUND APPROACH RESULTS: roadPoints > 0 and rasterSamples.
2. Confirm that 5/5 units deploy without severe frame spikes and drive to the city.
3. Repeat with automatic waves.
4. Measure search time and the worst planning step before and after.
