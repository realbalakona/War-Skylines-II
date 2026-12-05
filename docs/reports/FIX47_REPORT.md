# Fix47: spawn field rewrite, ground fitting and escort speed

Fix47 is an offline-built candidate, copied from Fix46_RouteLimits. Fix46 is unchanged and is still the installed build. The game and the Unity editor were not launched, nothing was installed or published, and nothing was deleted. **Native gameplay and timing are unverified.**

- **Candidate DLL SHA256:** `CC1CC5466B59A9E0A2965AC2C57F6CE9772BA6A97360BFDE0BEAA6C200C22853`
- **Build:** `BUILD_FIX47.ps1`
- **Checks:** `Run_Fix47_Checks.py`, **1,040 checks, all passed**: 975 inherited checks, 40 SpawnSearchTests and 25 new SpawnFieldTests.
- **Package:** `Prepare_Fix47_Package.py` writes `Staging/Fix47_SpawnField_RC` and `Releases/War_Skylines_II_GROUND_UPDATE_1_5_Fix47_SPAWN_FIELD_RC.zip`.

## 1. Spawn search rewrite

**Why Fix46 was slow.** Every one of the 12 lanes ran its own complete route search to the city. That meant 1 m footprint checks along kilometres of route, plus a second check pass when the route was smoothed. Each search also started with an empty cache. All 12 lanes finished before one was chosen, and the next wave repeated everything.

**What Fix47 changes:**

| File | Change |
|---|---|
| `SpawnGroundField.cs` (new) | Persistent per-city knowledge, kept between waves. A shared planning sample cache, used for planning only; the final proof always samples fresh. A coarse ground grid of 96 m cells (at most 192 per side), sampled lazily, one footprint sample per cell. A Dijkstra flood outward from the city (road cells are cheaper) that ranks lanes by route distance and supplies their corridors. |
| `SpawnGeometryEpoch.cs` | A bounded log of changed building/defense footprint boxes per revision. The field invalidates only grid cells and cached samples near a changed box. A road republish or an unknown change resets the field. |
| `SpawnFieldPlanner.cs` (new) | Floods until the next 3 lanes are reached and tries them in route-distance order. Variety rule: wave N starts with the (N mod 3)-th best lane. For each lane it builds the corridor along the field (straight runs merged, every leg proven with `Segment`, failing legs repaired with the fine raster, or the cell is blocked and the city is reflooded), then runs the shared formation-connector stage. It deploys the first plan that passes the caller's final verification. Lanes the field can't reach fall back to the Fix46 per-lane search. |
| `SpawnApproachPlanner.cs` | The connector stage is extracted unchanged as `Formation`. `TryCandidate` still uses it. |
| `IncrementalNavigation.cs` | Optional shared cache, synchronised to the field before every lookup. |
| `GroundSurfaceDriver.SpawnTerrain` | Acts as the field host: the field is kept per city world, and invalidation comes from the epoch log. |
| `GroundIncrementalNative.cs` | The search now uses the field planner with `VerifyPlan` (unchanged `SpawnFinalValidation`) as the safety gate. Progress text: "Building ground map (n cells, k/3 approaches reached)", "Checking approach k (lane L)", "Final check of approach k". The GROUND INCREMENTAL log line gains `gridBuildMs`, `fieldSearchMs`, `samples`, `fieldCells` and `cachedSamplesAtStart`. GROUND APPROACH RESULTS reports field statistics. |

**Measured on 14 × 14 km synthetic maps** (terrain samples, the expensive operation). "Repeat lane" is a later wave reusing a lane that has already been used.

| Map | Fix46 (12 lanes) | Fix47 first wave | Fix47 repeat lane | First-wave reduction |
|---|---|---|---|---|
| Open | 99,058 samples / 333k steps | 43,231 / 121k | 15,282 (final proof only) | 2.3× samples, 2.8× steps |
| Lake | 205,823 / 536k | 40,394 / 118k | 15,282 | 5.1×, 4.5× |
| Mountain edges | 39,778 / 144k | 41,639 / 120k | 15,282 | 1.0×, 1.2× |
| Dense city | 85,236 / 290k | 41,679 / 114k | 13,554 | 2.0×, 2.5× |

- **Mountain edges:** most lanes fail placement early on this map, so Fix46 was already cheap there.
- **Repeat lanes:** a wave on an already-used lane needs **zero** new planning samples. Its cost is the authoritative final proof, which Fix47 deliberately keeps fresh. Consecutive waves rotate over the top 3 lanes, so each lane pays its corridor cost once.
- **Building on the route:** 9 grid cells and 147 cached samples were invalidated and only those 9 cells were resampled. The next wave avoided the building and passed the final check.

## 2. Vehicles tilting, spinning and not sticking to the ground

**Cause.** `GroundSurfaceDriver.Fit` oriented the hull to the normal from `TerrainUtils.SampleHeight(..., out normal)`. Decompiling the installed Game.dll shows that normal is built in heightmap space: raw 16-bit height steps over one texel. On a standard map this exaggerates slopes about 50×, so a 2° slope reads as about 63°.

`Fit` also rebuilt the hull's forward axis from that normal on every tick, which dragged the heading around ("rotating", random yaw).

- **Before Fix44**, the same exaggerated normals pushed the sampled slope over 25° almost everywhere. `Fit` then returned early and vehicles were never tilted. This was also the source of the original "172 slope rejections".
- **Fix44's plane-fit slope removed that accidental guard**, which exposed the bug.
- **Separately**, `Fit` skipped re-snapping whenever the hull was more than 0.75 m off the surface, so a displaced vehicle could stay floating.

**Fix** (`GroundFit.cs`, new; `GroundSurfaceDriver.Fit`):
- Pitch and roll come from a plane over the four hull-corner contact heights. Hull hitbox extents are used, with defaults of 2.6 × 1.4 m.
- Terrain normals are never used.
- Each contact uses the surface layer nearest the hull: terrain or road deck. This keeps vehicles on a bridge deck or under it.
- Yaw is kept exactly.
- Pitch and roll are blended at 35% per tick and clamped to 35°.
- A hull below the ground is lifted at once; a hull above it settles down over a few ticks. It always sticks to the surface.
- The per-tick footprint occupancy query is no longer run, so `Fit` is also cheaper.

**Tests:**
- flat ground (level, yaw kept);
- 10° slope ahead gives 10° pitch; 10° slope to the side gives 10° roll;
- a 2° slope gives about 2° of tilt;
- 600 ticks over noisy bumps change yaw by 0.001°;
- a floating hull settles and a buried hull is lifted;
- tilt is clamped on a cliff;
- layer choice on a bridge.

## 3. Yaw and speed

- **Yaw.** Spawn sets yaw toward the route, or toward the target for artillery staging, consistently for howitzers and escorts. Escort turns apply `CreateFromAxisAngle` increments. The random headings were caused by the `Fit` forward-axis rebuild above.
- **Escort speed.** `StepEscorts` moved the escort formation at **45%** of the slowest member's speed (3.6 m/s for an 8 m/s heavy vehicle). Every member also had to be aligned within about 5° before anyone moved, and legs were re-planned only every 2–3 s and only when a move gained shots. Fix47 raises the speed to **80%**.
  - I tried letting escorts drive while still turning, but it broke the existing check "Formation keeps its current firing lane", so I reverted it. Escorts still stop to align before moving.
- **Regular waves** use the configured speeds: 8 m/s heavy and 12 m/s light. The 2 ms planning budget does not throttle movement, which runs in the fixed 1/60 tick.
- **Not changed, needs in-game confirmation:** the native tick advances by `World.Time.DeltaTime` in fixed 1/60 steps (at most 16 per frame). Movement therefore runs in real seconds and does not speed up at 2× or 3× game speed, while the retreat clock uses game hours. Scaling movement by the simulation frame delta (as the Fix07 clock does) would make vehicles keep pace at higher game speeds. That needs in-game verification of the CS2 time semantics first.

## Tests changed

| File | Change |
|---|---|
| `IntegrityAudit/Program.cs` | Two hooks encoded the old 12/12 search. `usesValidatedPlacementGroups` now requires SearchCore → `SpawnFieldPlanner.Run`, which uses the shared `Formation` stage and the per-lane `Build` fallback. `spawnChecksCompletedBeforeSelection` (the old "visit every lane" string) now requires that deployment goes through the verification delegate and that `VerifyPlan` calls `SpawnFinalValidation.Check`. |
| `SpawnSearchTests/Program.cs` | The IL check for the road-copy gate now inspects the whole GroundIncrementalNative type tree, because the road copy moved into the fallback delegate. It still asserts that no 12000 gate exists. |

## Risks and not verified

- **Coarse grid and narrow crossings:** the 96 m grid can miss narrow bridges or gaps. Lanes the flood can't reach fall back to the Fix46 search (slow, but safe).
- **First-wave cost:** on a map with a centred city, the first wave still samples about 14–18k grid cells.
- **Road changes** reset the field; only building/defense changes are regional. A city whose roads change constantly will rebuild the grid more often.
- **Moving player armor:** the planning cache can hold stale occupancy near moving player armor. The fresh final proof and the immediate pre-spawn check catch it.
- **Game-speed scaling** of movement is not changed.
- **No native measurements:** frame cost, real sample time, behaviour on Rockcreek.
