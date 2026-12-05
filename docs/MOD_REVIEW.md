# Ground Update 1.5 — downloaded release review

Reviewed 2026-11-18. Release v0.1.1.50, build 0.1.1.50-early-access-unstable.20261101.
https://github.com/realbalakona/War-Skylines-II/releases/tag/v0.1.1.50

Downloaded release asset: War_Skylines_II_0.1.1.50_Early_Access_Unstable.zip (712,233,220 bytes).
SHA256 verified against GitHub asset digest:9f9c3ff2d49e7854a114afa01cb67c698736a86a668d6a77bd41085f4d6419ed.
Extracted/Verification manifest: all274 runtime file sizes/hashes verified, zero failures.
Original workspace/model work and installed game/mod unchanged. No installer or game was run.

## Evidence and source boundary

The release asset contains compiled binaries, models/textures/audio, installation scripts and playtest notes, not original editable C# source. Decompiled/ was produced locally from the actual shipped WarSkylinesII.dll using ILSpy11.2. Decompiled code is analysis material, not a verified rebuildable substitute for original source. Unresolved game types generate decompiler comments; these are not proof that the original build has invalid IL.

## System map

- WarSkylinesII/Mod.cs registers the simulation, UI, placement and presentation systems. Core bootstrap/clock support per-city lifecycle. The broader mod includes air threats, radar, interception, impact consequences, repair, world conflict/diplomacy, statistics, research, factories, funds and ammunition logistics.
- WarSkylinesII.GroundIntegration/GroundInvasionSystem.cs orchestrates ground battle lifecycle, spawn search, targeting, impacts, defenses, visuals and per-city defense persistence. Ground invasion follows AttackWaveSystem in the registered simulation order.
- GroundInvasion/InvasionWaveController.cs and GroundUnitMotion.cs manage wave state and unit motion. GridRoutePlanner and RoadNetwork supply bounded terrain/connected-road planning. This is a custom planner, not native civilian traffic AI.
- GroundWorldAdapter bridges native city terrain/water/road/building/defense data to sampling, collisions and route checks. Native building sites inform city bounds and collision geometry; traffic is used for movement constraints. City-site collection is distinct from active attack-target selection.
- GroundSimulation advances fixed-step weapon/projectile simulation (default1/120s), combines vehicle/environment sweeps, and reports pose/shot/projectile/impact events. WeaponController, WeaponMath, Ballistics and ProjectileStepper handle aim, firing, recoil, travel, guidance and hits.
- AntiTankDirector selects live invaders within sight/range, favors the retained target and heavy armor, and requires0.75s acquisition before triggering.
- GroundInvasionUISystem exposes GroundState and triggers for waves, automatic mode, pause, clear, focus, defense placement, animation mode, rotation and cancel. GroundDefensePlacementTool provides a dedicated placement/removal cursor, separate from native bulldozing.
- War UI/research/save code supplies unlocks and persisted city defense records. Existing defense/economy systems also include ammo supply, crew lifecycle and production; that does not mean ground AT has a resupply implementation.

## Actual ground release behavior inspected

- Heavy model slots:T90A and M1A2Abrams. Light rotation:BMP3,M2A3Bradley,BTR82A. Default wave composition2heavy+3light.
- Runtime wave setup uses360s timeout and90s cooldown. These values are not proof of a two-in-game-hour physical retreat. Arrival is documented as a breach/removal, not occupation.
- The orchestrator refreshes environment objects every5 simulation seconds and targeting every0.25s.
- UpdateTargets selects nearby operational native defenses, or a closer placed AT defense, using sight/friendly-obstruction checks. Acquisition uses85%of configured weapon range. Invalid ballistic/range/elevation targets receive a5s rejection. The routine holds a vehicle while it engages.
- That routine does not implement the previously discussed AA→utilities→civilian-building→car priority cycle,30s building/car alternation, independent MG target, or Bradley twin ready-missile rack. Do not assume all earlier chat requests shipped in this release.
- CreateVehicle configures one shared heavy/light weapon: reload6/1.5s, nominal range500/260m, speed180/130m/s, normalized projectile damage1/0.3. Native strategic-defense consequences have their own scaling; normalized damage is not a percentage of every building's health.
- CreateAntiTank supplies guided rounds:450m nominal range,85m/s,40deg/s guidance,7s lifetime, normalized damage1.4. Stationary/M1167 reload10/12s. Both remain fixed-position defenses.
- Playtest documents StationaryTOW research before M1167TOW, placement35000/95000, shared cap12,45degree rotation, cancellation, dedicated removal without refund, per-city position/rotation/health/mobility/reload persistence. Active waves reset on reload/city change. Ground AT crew and ammunition supply are explicitly absent in the release notes.

## Rendering and future asset integration

Extracted/Build/Content/GroundModels contains per-model model.json,meshes.bin and textures, plus native.cok assets elsewhere in Content. GroundVehicleVisual loads metric Unity-oriented transforms, rigid turret/gun/recoil parts, wheels/tracks and LODs. UnityGroundPresenter handles visual events; a native visual backend is a fallback. Two AT placeholder model directories are StationaryTOW and M1167TOW. No M1134 runtime model is included.

The R29 FBX/Blend package is authoring/export material. This released runtime uses its own model.json/GIM1 mesh representation and/or registered native assets; dropping an FBX into GroundModels is not established integration. A future M1134 addition needs deliberate conversion, pivots/muzzles/LODs/material mapping and weapon/UI registration, then live testing.

## Verification limits

This is a download/hash/package/documentation and static shipped-assembly review. No live city, install, compile, gameplay balance, navigation performance, save/reload, shader or model-animation test was performed. The decompiled architecture establishes a reliable starting map, not proof of every system's in-game correctness. Existing older local source folders were not substituted for this release.
