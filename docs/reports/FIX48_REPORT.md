# Fix48: game speed and spawn hitch (rewrite plan items 4 and 5)

Fix48 is an offline-built candidate, copied from Fix47_SpawnField. Fix47 itself is unchanged, and the installed build is still Fix46. The game and the Unity editor were not launched, nothing was installed or published, and nothing was deleted. **Native behaviour is unverified.**

- **Candidate DLL SHA256:** `924AFD05FC36F532CA62813644E5B4D485E6D72A64CA5D77210169AE99697821`
- **Build:** `BUILD_FIX48.ps1`
- **Checks:** `Run_Fix48_Checks.py`: **1,046 checks, all passed**. That is the 1,040 from Fix47 plus 6 new SpawnFieldTests checks.
- **Package:** `Prepare_Fix48_Package.py` writes `Staging/Fix48_GameSpeedModels_RC` and `Releases/War_Skylines_II_GROUND_UPDATE_1_5_Fix48_GAME_SPEED_MODELS_RC.zip`.

## Item 4: movement follows the game speed

- **Before:**
  - `GroundInvasionSystem.OnUpdate` accumulated `World.Time.DeltaTime` (real seconds) and ran fixed 1/60 s ticks, at most 16 per frame. Ground units therefore ignored the 2×/3× speed setting.
  - Each frame's real seconds kept accumulating even while the game was paused; only the mod's own pause flag stopped them.
  - Meanwhile the retreat clock used game hours.
- **Evidence:** the installed `Game.Simulation.SimulationSystem` steps `UnityEngine.Time.deltaTime × selectedSpeed × 60` frames, limited by its own performance throttle. The achieved ratio is published as `smoothSpeed`, which is 0 when paused.
- **Now:** the patcher routes the single `DeltaTime` read in `OnUpdate` through `GroundTimeDriver.Scale(realSeconds, host)`. That multiplies by `SimulationSystem.smoothSpeed`, capped at 16/60 s per frame so the 16-tick cap never builds a backlog.
- **Effect:**
  - paused game: ground units stop, and their visuals pause too, via the existing `deltaTime <= 0` branch;
  - 2×/3×: units move, fire and reload at that speed;
  - throttled simulation: units slow down with the game.
- **If the simulation system is unavailable**, the old real-time behaviour is kept.
- **Tests:**
  - scaling rules (paused 0, 1×, 3×, throttled, invalid input, frame cap);
  - 10 real seconds at 3× moves a heavy vehicle 240 m;
  - IL check that the delta passes through `Scale`.

## Item 5: spawn hitch

- **Correction to the rewrite plan:** I had stated that every vehicle rebuilt its meshes. In the current build, `GroundVehicleVisual` already shares one parsed asset per model, `Cache` keyed by directory.
- **The real problem:** `Dispose` destroys that shared asset when its last vehicle is disposed (`GroundVehicleVisual.Dispose`: `--asset.References <= 0` → `Cache.Remove` + `DestroyAsset`). Every wave's vehicles are removed when it ends, so **every** new wave re-read `model.json` (up to 2 MB), parsed it, and rebuilt meshes and textures on the main thread inside the deployment frame. Fix39 measured 1.25 s of vehicle creation for one deployment.
- **Now:** a new `GroundModelWarmup`, nested by the patcher inside `GroundVehicleVisual`:
  - holds one session reference per model, so the shared asset survives between waves;
  - loads the asset during the search ("preparing vehicle model …", one model per step) instead of during deployment;
  - re-validates held assets and reloads them if Unity has destroyed their meshes;
  - is called at the start of every search (2 heavy and 3 light models) and when the artillery fallback begins (3 howitzer models). It only applies when animated runtime models are in use, which is the default.
- **Effect:** the first search of a session loads each model once, during the "Searching" phase. Later waves create vehicles from already-loaded assets.
- **Cost:** the held assets stay in memory for the session, which is a few tens of MB at most (estimate).
- **Tests:** IL checks that the warm-up is nested, reads the asset and holds a reference, and that both the search and the artillery fallback call it.

## Changed files compared with Fix47

- **New:** `Source/GroundTimeDriver.cs` (with `GroundTimeScale`), `Source/GroundModelWarmup.cs`
- `Source/GroundIncrementalNative.cs`: model warm-up in the search and the fallback
- `Patcher/Program.cs`: the `OnUpdate` delta hook, and the warm-up nested in `GroundVehicleVisual`
- `SpawnFieldTests/Program.cs` and `SpawnFieldTests/Tests.csproj`: 6 checks, and a Mono.Cecil reference
- `BUILD_FIX48.ps1`, `Run_Fix48_Checks.py`, `Prepare_Fix48_Package.py`, this report

## Risks

- `smoothSpeed` semantics are read from the decompiled Game.dll, not observed in play. If CS2 already scales `World.Time.DeltaTime` by game speed, units would move at speed² at 2×/3×. That is unlikely, because `SimulationSystem` itself multiplies `UnityEngine.Time.deltaTime` by `selectedSpeed`, but it is unverified.
- At 3×, three times as many ticks run per frame, so the mod's CPU cost per frame grows with game speed, just as the game's own simulation does.
- Below about 4 FPS at 1× (or about 12 FPS at 3×), the 16-tick-per-frame cap still drops time, as it did before. It is now clamped instead of piling up.
- Held model assets are not released until the game process ends.
