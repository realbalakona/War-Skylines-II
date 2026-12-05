# War Skylines II

A war mod for Cities: Skylines II. It has air defence, missile and drone attacks, a war economy and factories. The Ground Update adds ground warfare:
- player and enemy armour (M1A2 Abrams, T-90A, BMP-3, M2A3 Bradley, BTR-82A);
- anti-tank units (M1134 ATGM, M1167 TOW, stationary TOW);
- howitzer batteries (PzH 2000, 2S19 Msta-S, 2S43 Malva);
- battalions, direct driving, battle positions and tactics;
- directional armour and hull damage, research, and a War Room UI.

## Current build: Ground Update 1.5, Fix62 (experimental, local test)

- **Soft smoke:** fire and smoke puffs no longer draw as black squares.
- **Faster shells:** tank guns are 3x faster (Abrams 780 m/s, T-90A 750 m/s). APC cannons are 2x faster (BMP-3, Bradley, BTR-82A). Guided missiles and howitzers are unchanged.
- **New M1A2 Abrams model:** Trophy APS variant, 3 LODs. Turret, gun and muzzle points are the same as before.
- Fix61 UI: Ground Forces tab, jump buttons, War Room hotkey, ground status and the in-world mode bar.

Gameplay in the game itself has not been verified for this build; use a copied save. Full notes: [docs/reports/FIX62_REPORT.md](docs/reports/FIX62_REPORT.md).

## Install (players)

1. Download `WarSkylinesII_Fix62_mod.zip` from the Releases page.
2. Extract it fully to a short folder, for example `Downloads\WSII_Fix62`.
3. Close Cities: Skylines II.
4. Run **`Install RC.cmd`**. It:
   - checks every file;
   - moves your current `Mods\WarSkylinesII` to a backup folder;
   - installs the new build into `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\WarSkylinesII`.

   Backups go to `%USERPROFILE%\Downloads\War_Skylines_II_GROUND_UPDATE_1_5\WSII_Backups`. Only the newest backup is kept.
5. To go back, run **`Rollback latest.cmd`**.

Other installer options (run in PowerShell from the extracted folder):

```powershell
powershell -File INSTALL-LOCAL.ps1 -ValidateOnly
powershell -File INSTALL-LOCAL.ps1 -ListBackups
powershell -File INSTALL-LOCAL.ps1 -RestoreBackup "<backup name>"
```

Disable any other subscribed or local copy of War Skylines II before testing.

## Build from source (developers)

Requirements:
- Windows
- the .NET 10 SDK
- Cities: Skylines II installed (the build references the game's own `Cities2_Data\Managed` DLLs; none of them are in this repository)

```powershell
.\build.ps1 -RegistryDll <path to the WarSkylinesII.dll from the Fix62 release zip> -GameManagedPath "<game folder>\Cities2_Data\Managed"
```

- Unity generates the mod's ECS type registry with its IL post-processor, and that code has no C# form.
- `tools\RegistryInjector` therefore copies it from a released `WarSkylinesII.dll` into the DLL compiled from `src\`.
- With the Fix62 release DLL as input, `build.ps1` produces a byte-identical `out\WarSkylinesII.dll` (SHA256 `3734ECA5ADFC78300B00E81FC327E28F6821386F6CF8056411A9A761E3B34E99`).

The UI bundle `WarSkylinesII.mjs` is not rebuilt from scratch. The scripts in `ui\` patch the released bundle. `ui\Fix59` holds the earlier UI pieces (ground commands, player armour, Fix54–Fix57 UI) and their tests. On top of that run `ui\Fix60\Build_Fix60_UI.js`, then `ui\Fix61\Build_Fix61_UI.js`, each as `node <script> <input.mjs> <output.mjs>`. Fix62 uses the Fix61 bundle unchanged.

### Tests

```powershell
.\tests\Run_Tests.ps1 -Dll .\out\WarSkylinesII.dll -Label Fix62
```

This runs 13 C# test suites against the built DLL and writes `tests\logs\<Label>\SUMMARY.txt`.

Fix62 results:
- Everything passes except the known failures below.
- **Fix59_TacticsTests 32/34:** the faster tank shells kill the single test target at long range, so the tanks never halt to fire.
- **Old TacticsTests 25/26:** a known failure, explained in the Fix61 notes.

## Repository layout

| Folder | Contents |
|---|---|
| `src/WarSkylinesII` | C# source of the mod (net48), with embedded sounds and effect textures |
| `tools/` | RegistryInjector (build step), source-conversion and equivalence tools, ModelLod/ModelCut |
| `ui/` | UI patch scripts and UI tests (Fix59, Fix60, Fix61) |
| `installer/` | INSTALL-LOCAL.ps1, Install/Rollback .cmd, player read-me, in-game acceptance checklist; `history/` has the local build and packaging scripts |
| `tests/` | C# behaviour test suites and the test runner |
| `models/` | Model export, validation and packaging scripts plus asset notes (Abrams, M1134, howitzers). Blender/FBX sources and textures are not included |
| `docs/` | Fix reports, project state, ground rewrite plan, issue tracker, mod review, rollback notes |

Not in this repository:
- compiled DLLs and the UI bundle;
- the runtime `.cok` models and textures (these are in the release zip);
- Blender and FBX sources;
- any Cities: Skylines II or Unity files.
