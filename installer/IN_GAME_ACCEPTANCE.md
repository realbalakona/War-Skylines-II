# Copied-save native acceptance checklist

Record map/save, game version, revision and DLL hash from RELEASE_INFO.json. Keep an untouched save backup. Install with the game/editor closed; test a single enabled WSII copy. These items are pending, not claimed passes.

- [ ] Load the copied affected Rockcreek save; confirm no missing models/materials and reasonable cold-load behavior.
- [ ] Record baseline FPS/simulation responsiveness and log errors before launching a wave.
- [ ] Launch one manual test wave. Record elapsed search time, worst visible spike, final reason and complete deployed count. Smooth frames alone do not establish acceptable search time.
- [ ] Repeat manual requests, cancellation and city reload. Confirm no overlapping searches or stale progress.
- [ ] Enable automatic waves. Repeat at least three searches and record successes/failures and search duration.
- [ ] Follow each ordinary tank/APC from spawn to the city: roads preferred when useful, safe off-road shortcuts, no water entry, layer jumps, shoreline stalls or endless circling.
- [ ] Test a disconnected approach. Expect a safely separated group of 3-6 howitzers plus tank/APC escorts only if a complete fallback fits; otherwise a clear failure and cooldown.
- [ ] Check artillery arcs, finite ammunition, reload/effects; escorts stay local. Test losses, clear and two-hour retreat/exit behavior.
- [ ] Offense research: BTR then T-90 then Abrams; locked/funds/limit checks; valid/invalid placement, rotation, cancellation, purchase charged once, deletion.
- [ ] Select each friendly armored type and order a formation outside range. Confirm sustained movement, actual firing on arrival, configured rounds, impacts/damage and recoil/effects.
- [ ] Check several friendlies together, road/off-road speed difference, obstructed firing positions, moving enemies, target losses and repeated/replaced/cancelled orders.
- [ ] Deplete/resupply T-90 missiles; confirm usable range and approach update without reissuing orders. Fixed AT defenses retain automatic behavior.
- [ ] Test pause/unpause, demolition/tool/UI click conflicts, enemy artillery circles, destroyed/deleted friendlies, removed formations and city changes.
- [ ] Inspect civilian traffic, bridges, slopes, newly placed obstacles and tight streets. Military-unit separation tests do not establish native civilian-traffic avoidance.
- [ ] Save/reload the copied save: player positions/condition/research persist; session-only attack orders do not resurrect. Verify no stale circles or targets.
- [ ] Close the game, exercise rollback, and use the pre-candidate save if returning to Fix29. Verify no duplicate runtime remains in Mods.

For each failure preserve logs, the displayed search reason, a close view and a map overview. Do not publish as stable until both spawn responsiveness/reliability and travel-to-city blockers are resolved by native evidence.

- [ ] Fix38 clearance: order friendly units across stacked roads in both directions with another military unit on the other level. Repeat with a same-level blocker and a ramp up to that level.

- [ ] Fix39: verify a normal wave spawns near a map edge, follows a safe route and fires without a ground update error. Verify the artillery fallback and escorts respect the 800 m buffer. Record launch time, planner diagnostics and arrival or retreat.

- [ ] Fix40: verify the log accounts for all 12 edge approaches before selection or fallback. Record time to 12/12 and check for frame spikes.

- [ ] Fix41: click terrain to move a placed tank, then engage the artillery ring. Verify the Offense carrier research and placement cards, repositioning and regrouping, and a complete volley from muzzle to impact.

- [ ] Fix42: verify artillery staging near 2 km where a safe site exists, plus a shorter staging distance on a constrained map. Trigger a map revision during a manual search, verify the retry, and watch the fixed circle and paired escorts through expiry. Place all three researched mobile units from Ground Invasion.

- [ ] Fix43: let a manual search span ordinary map refreshes. Verify progress reaches 12/12 before a fresh formation proof or artillery fallback. Add an obstruction before deployment and verify the final proof rejects the changed route. Repeat with automatic waves and a map that needs the preferred 2 km fallback.

- [ ] Fix44: on Rockcreek and one large city (road graph above 12000 points) launch a manual wave. In the log, check GROUND PLACEMENT FILTER shape/commonRejection per lane and GROUND APPROACH RESULTS roadPoints>0 and rasterSamples. Verify 5/5 deploy without severe frame spikes and that the wave drives to the city. Repeat with automatic waves.

- [ ] Fix45: as Fix44; also check rasterMoveSamples in GROUND APPROACH RESULTS and that no wave is routed through walls or fences.
- [ ] Fix44 (carried): on Rockcreek and one large city (road graph above 12000 points) launch a manual wave. In the log, check GROUND PLACEMENT FILTER shape/commonRejection per lane and GROUND APPROACH RESULTS roadPoints>0 and rasterSamples. Verify 5/5 deploy without severe frame spikes and that the wave drives to the city. Repeat with automatic waves.

- [ ] Fix46: verify a wave that needs a long drive does not retreat before reaching the city (retreat 2 h after arrival, 4 h cap), that player armor orders follow roads in a large city, and that combat reroutes use distant roads.
- [ ] Fix45 (carried): as Fix44; also check rasterMoveSamples in GROUND APPROACH RESULTS and that no wave is routed through walls or fences.
- [ ] Fix44 (carried): on Rockcreek and one large city (road graph above 12000 points) launch a manual wave. In the log, check GROUND PLACEMENT FILTER shape/commonRejection per lane and GROUND APPROACH RESULTS roadPoints>0 and rasterSamples. Verify 5/5 deploy without severe frame spikes and that the wave drives to the city. Repeat with automatic waves.

- [ ] Fix47: time the first and second manual wave (GROUND INCREMENTAL searchMs, gridBuildMs, fieldSearchMs); check vehicles sit flat on gentle ground without rolling or spinning, and that artillery escorts move at a normal pace.
- [ ] Fix46 (carried): verify a wave that needs a long drive does not retreat before reaching the city (retreat 2 h after arrival, 4 h cap), that player armor orders follow roads in a large city, and that combat reroutes use distant roads.
- [ ] Fix45 (carried): as Fix44; also check rasterMoveSamples in GROUND APPROACH RESULTS and that no wave is routed through walls or fences.
- [ ] Fix44 (carried): on Rockcreek and one large city (road graph above 12000 points) launch a manual wave. In the log, check GROUND PLACEMENT FILTER shape/commonRejection per lane and GROUND APPROACH RESULTS roadPoints>0 and rasterSamples. Verify 5/5 deploy without severe frame spikes and that the wave drives to the city. Repeat with automatic waves.

- [ ] Fix48: at 1x, 2x and 3x game speed check tanks move proportionally faster and stop when paused; check the second wave deploys without a hitch.
- [ ] Fix47 (carried): time the first and second manual wave (GROUND INCREMENTAL searchMs, gridBuildMs, fieldSearchMs); check vehicles sit flat on gentle ground without rolling or spinning, and that artillery escorts move at a normal pace.
- [ ] Fix46 (carried): verify a wave that needs a long drive does not retreat before reaching the city (retreat 2 h after arrival, 4 h cap), that player armor orders follow roads in a large city, and that combat reroutes use distant roads.
- [ ] Fix45 (carried): as Fix44; also check rasterMoveSamples in GROUND APPROACH RESULTS and that no wave is routed through walls or fences.
- [ ] Fix44 (carried): on Rockcreek and one large city (road graph above 12000 points) launch a manual wave. In the log, check GROUND PLACEMENT FILTER shape/commonRejection per lane and GROUND APPROACH RESULTS roadPoints>0 and rasterSamples. Verify 5/5 deploy without severe frame spikes and that the wave drives to the city. Repeat with automatic waves.

- [ ] Fix49: create ModsData\WarSkylinesII\GroundSnapshots\REQUEST.txt, launch a test wave, and check a ground-snapshot_*.wsgs file and .txt summary appear.
- [ ] Fix48 (carried): at 1x, 2x and 3x game speed check tanks move proportionally faster and stop when paused; check the second wave deploys without a hitch.
- [ ] Fix47 (carried): time the first and second manual wave (GROUND INCREMENTAL searchMs, gridBuildMs, fieldSearchMs); check vehicles sit flat on gentle ground without rolling or spinning, and that artillery escorts move at a normal pace.
- [ ] Fix46 (carried): verify a wave that needs a long drive does not retreat before reaching the city (retreat 2 h after arrival, 4 h cap), that player armor orders follow roads in a large city, and that combat reroutes use distant roads.
- [ ] Fix45 (carried): as Fix44; also check rasterMoveSamples in GROUND APPROACH RESULTS and that no wave is routed through walls or fences.
- [ ] Fix44 (carried): on Rockcreek and one large city (road graph above 12000 points) launch a manual wave. In the log, check GROUND PLACEMENT FILTER shape/commonRejection per lane and GROUND APPROACH RESULTS roadPoints>0 and rasterSamples. Verify 5/5 deploy without severe frame spikes and that the wave drives to the city. Repeat with automatic waves.

- [ ] Fix54: buy an Eastern and a Western battalion; click selects a whole battalion, Shift+click adds/removes, move/attack/drawn routes work as in Fix54.
- [ ] Fix55: the battalion list shows strength, status and SELECT / + ADD / GO TO / GUARD / REINFORCE; Alt+1..4 and Alt+A select, Backspace undoes a route point. Guarding battalions engage enemies within 350 m and return; HOLD POSITION stays put. Lose a vehicle and REINFORCE it (70% price). Place a Western (2x PzH 2000) and an Eastern (2x 2S19) battery; they fire on stationary enemies within 3.6 km, enemy howitzers first. The enemy alert banner appears with GO TO ENEMY / SEND NEAREST. Placement shows a ring per vehicle. Save/load keeps battalion numbers. Roll back to Fix53c and confirm the save still loads (battery howitzers are dropped).
- [ ] Fix55b: select a whole battalion standing packed together and click open terrain: all 5 vehicles drive off (no "Stopped by a building ahead"). A placed TOW or other stationary defense in the path is still driven around. Command buttons fit their labels; the short help line hides while the "?" help is open. After installing, Mods\..\WarSkylinesII_Local_Backups is not recreated; the backup is in Downloads\...\WSII_Backups.
- [ ] Fix55c: while placing any unit, R rotates 45 degrees and Shift+R rotates back; the toolbar has no rotate buttons, only the hint. Placing a battalion or battery shows a tinted ghost tank/APC/howitzer at every vehicle spot (green when valid, red when not), turning with R; ghosts disappear when the tool is cancelled or the units are placed.
- [ ] Fix55d: Alt+1..9 selects the groups in list order (batteries too) and opens no panel; only a slim bar shows at the bottom. A battery attaches to the nearest battalion: selecting the battalion selects its howitzers, a move puts them ~100 m behind, an attack gives them a fire mission. A battery selected alone drives where clicked. Friendly howitzers fire on advancing columns. Enemy howitzers fire (check the mod log GROUND ARTILLERY STATUS lines if not). After the wave every unit that went out returns to base and faces its home heading.
- [ ] Fix57: Acquisitions > Offense is a research tree (BMP-3, Bradley, battalions, batteries each need research; old saves keep units they already had). Defense page has Armor, Formations and Artillery cards with pictures. Hits show damage notes (ammo, fuel, crew, engine) in the list; a burning or disarmed vehicle withdraws home (Withdrawing: ...). Enemy tanks are harder to kill and use cover, bounds and smoke. Save, reload and check research and battalions are kept; roll back to Fix55c and confirm the save still loads.
