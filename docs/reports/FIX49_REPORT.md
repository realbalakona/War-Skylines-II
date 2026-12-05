# Fix49: real-map snapshot exporter and replay tests (rewrite plan item 15)

Fix49 is an offline-built candidate, copied from Fix48_GameSpeedModels. Fix48 itself is unchanged, and the installed build is still Fix46. The game and the Unity editor were not launched, nothing was installed or published, and nothing was deleted.

- **Candidate DLL SHA256:** `8E8D8744357406FDB10A8DD6F5601ACF5395C222C13618C522E5748D55988060`
- **Build:** `BUILD_FIX49.ps1`
- **Checks:** `Run_Fix49_Checks.py`: **1,059 checks, all passed** (1,046 from Fix48 plus 13 new SnapshotReplayTests).
- **Package:** `Prepare_Fix49_Package.py` writes `Staging/Fix49_ReplaySnapshots_RC` and `Releases/War_Skylines_II_GROUND_UPDATE_1_5_Fix49_REPLAY_SNAPSHOTS_RC.zip`.

Gameplay behaviour is the same as Fix48. The only addition is the exporter, which does nothing unless a request file exists.

## What was added

| File | What it does |
|---|---|
| `Source/GroundSnapshot.cs` | The snapshot file format (`.wsgs`, version 1): terrain heights and water depths on a regular grid; every indexed building and defense footprint box (centre, half extents, rotation, flags); city and protected site positions; and the published road graph (points, segments, half widths). It also contains `SnapshotTerrain`, an offline terrain that follows `GroundSurfaceDriver.Sample` step by step: terrain surface, road layer choice, rim heights with deck substitution, the FootprintSlope verdict, and box occupancy. It acts as a field host, so the Fix47 field and its regional invalidation work on replays. |
| `Source/GroundSnapshotExporter.cs` | Nested in `GroundWorldAdapter`. When the request file exists, the next ground search exports the loaded city. The export runs inside the 2 ms planning budget, writes to `.partial` and then renames to `.wsgs`, writes a `.txt` summary and logs `GROUND SNAPSHOT EXPORTED`. Each request is exported once: its timestamp is recorded in `REQUEST.txt.done`. Nothing is deleted. |
| `Source/RoadNetwork.cs` | `ExportSegments` (the published road geometry). |
| `Source/GroundIncrementalNative.cs` | Calls the exporter at the start of a search. |
| `Patcher/Program.cs` | Nest-map entry for the exporter. |
| `SnapshotReplayTests/` (new) | The harness. |

## Harness

- **Format tests:** an exact round trip, and rejection of a file that isn't a snapshot.
- **Sampler tests:**
  - bilinear heights;
  - water;
  - rotated building boxes;
  - road selection;
  - a 12 m bridge deck used from the deck, with the ground below used from the ground.
- **End-to-end replay:** a synthetic 8 km snapshot is written to a real file, read back, and replayed:

  | Run | Samples | Time |
  |---|---|---|
  | Fix46 search | 81,199 | 155 ms |
  | Fix47 first wave | 32,518 | 63 ms (2 lanes checked) |
  | Fix47 later wave | 12,277 | |

  The ground fit along the accepted route stayed within 0.9° of tilt.
- **Real snapshots:** every `.wsgs` file in the game's export folder or in `Fix49_ReplaySnapshots/ReplaySnapshots/` is replayed (read-only). The results, with sample counts and timings for Fix46 vs Fix47 and the fit tilt, go to `replay-results.json`. **None exist yet.**

## What the player needs to do in the game

1. **Install Fix49.** The exporter exists only in Fix49.
2. **Create the request file**, with the game running or closed:
   - `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\ModsData\WarSkylinesII\GroundSnapshots\REQUEST.txt`
   - Optional content: `cell=16`, the grid spacing in metres (4–64, default 16). Use `cell=8` for more detail; about 25 MB on a full map.
3. Load the city (for example a copy of the Rockcreek save) and **launch a test wave**.
4. The search status first shows "exporting ground snapshot: terrain N%". At 16 m this should take a few seconds at most. The search then continues normally.
5. The folder now contains `ground-snapshot_<date>_<time>.wsgs` and a `.txt` summary.
6. Repeat for a second city if you like. Edit or re-save `REQUEST.txt` to request another export.
7. Tell Claude when it's done. The harness picks up the files from that folder on its own.

## Risks

- The replay uses bilinear terrain on the export grid, not the native heightmap, so small bumps under 16 m are smoothed.
- Moving player armor is not exported.
- The export's time and memory cost on a full map is estimated, not measured.
