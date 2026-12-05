# Fix62: smoke, faster shells, new Abrams (LOCAL TEST)

Built on Fix61 (UI unchanged: WarSkylinesII.mjs is the Fix61 bundle, B63610E8...).

## 1. Black smoke squares
Cause: the ground smoke and fire puffs used a runtime-made HDRP/Unlit "transparent" material. HDRP only sets up
transparency for materials it has validated itself, so the quads were drawn opaque. Since Fix59 the puff atlas is
premultiplied with black corners, so every puff showed as a black square (worst at night).
Also, the "Armor fire and smoke" emitter had no texture-sheet setup, so all 16 atlas frames were squeezed into each quad.

Fix:
- GroundRuntimeMaterials.EffectShader now uses Sprites/Default first. The mod's air-defence smoke already uses this
  shader and draws correctly in game.
- The atlas is straight alpha again. Transparent pixels are light grey, so mipmaps never pull in a dark rim.
- _SrcBlend is SrcAlpha.
- The armor smoke emitter picks one random atlas frame per puff and gets a random start rotation plus a slow spin.

Not verified in game. This needs a look at night near burning or damaged vehicles.

## 2. Projectile speeds (m/s)
| Weapon | Fix61 | Fix62 |
|---|---|---|
| M1A2 Abrams 120 mm | 260 | 780 (x3) |
| T-90A 125 mm | 250 | 750 (x3) |
| BMP-3 100 mm | 160 | 320 (x2) |
| BMP-3 30 mm | 230 | 460 (x2) |
| M2A3 Bradley 25 mm | 240 | 480 (x2) |
| BTR-82A 30 mm | 230 | 460 (x2) |
| Guided missiles (T-90A, BMP-3, Bradley, Stryker ATGM, TOW) | 100 | 100 (unchanged) |
| Machine guns | unchanged | unchanged |
| Howitzers / artillery (ArtilleryWeapons.cs) | unchanged | unchanged |

A 2x missile speed was tried and dropped. It made carriers skip their "Reloading missiles behind the tanks"
pull-back, which broke 2 Fix59_DirectDriveTests.

## 3. New M1A2 Abrams model
Content/GroundModels/M1A2Abrams has the latest export (Abrams_3K_Driver_Viewer_Check, Trophy APS variant):
- 75 meshes, 16,302 vertices.
- LOD0/1/2 triangles: 2996 / 1845 / 593.
- 2048 px BaseColor, Normal and MaskMap textures.

turretPivot, gunPivot and muzzleOffset are identical to the old model, so scale, aim and muzzle flash line up.
It passes Validate_Runtime_Model.py, an offline copy of GroundVehicleVisual's checks.
The native .cok prefab is not rebuilt; that needs the CS2 editor.

## 4. Tests (shared _TestBench, compared with Fix61)
- Same as Fix61 everywhere except Fix59_TacticsTests: 32/34 (Fix61 34/34).
  - Failing: "Enemy tanks stop briefly to fire" and "Enemy carriers do not lead the tanks into contact".
  - Reason: with 3x faster shells the enemy tanks kill the single player target at long range. They never need to
    halt to fire, and the carriers then keep advancing. This comes from the speed change, not a logic fault.
- Old PC TacticsTests improved: 25/26 (Fix61 24/26).
- Fix59_DirectDriveTests: 35/35.
- Known failures unchanged: Tests 43/57, Obstacles 1/2, MovementRegression exit code.

## Build
- BUILD_FIX62.ps1: dotnet build, then RegistryInjector on the pinned v0.1.1.50 baseline, then Candidate\WarSkylinesII.dll.
- Prepare_Fix62_Package.ps1 stages Staging\Fix62_SmokeShellsAbrams_TEST from Staging\Fix61_UI_TEST.
