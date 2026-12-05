# Fix57: combat model, tactics, ground research and UI polish (combined update on top of Fix55d)

Built and tested in the cloud on top of the Fix55b source; merged onto Fix55d on the PC.

## Part 1: armor, hull and damage (GroundFixes/GroundHullSystem.cs, new)
- Armor zones per vehicle: turret front, mantlet, turret side/rear/roof, hull upper and lower front, front side, side, lower side, rear, roof, floor; separate KE and CE values; reactive tiles on the T-90A that are used up; penetration falls off with range.
- Internal layout: driver, gunner, commander, loader, ammo racks (T-90 carousel, Abrams bustle with blow-out panels), fuel cells, engine, transmission, breech, turret drive, optics, missile launcher, carried troops.
- A penetration traces a behind-armor ray with spall; components take damage. Ammo hits can cook off (catastrophic on carousel tanks, vented on the Abrams), fuel hits start fires that spread, engine fires, crew bail out.
- Crew and component losses slow aiming and reloading (Efficiency), stop the main gun or missile (CanFireMain/CanFireMissile), or immobilize the vehicle.
- Damage notes (Brief) are shown in the battalion list and the ground status ("detail").

## Part 2: tactics for both sides (GroundFixes/GroundTactics.cs, new)
- Gun dispersion with short halts to fire; vehicles turn their front armor to the main threat.
- Threat targeting (ATGM carriers and tanks first, missiles against armor, guns against light vehicles).
- Bounding overwatch, carriers stay behind tanks, flanking moves, smoke screens when engaged at a disadvantage (SmokeEnabled switch for tests), knocked-out crews abandon the vehicle.
- GroundHullSystem.NeedsWithdraw(v): the player's vehicle can no longer fight or is burning. Wire it into Fix55d's return-home (see instructions).

## Part 3: research for every ground unit (GroundFixes/GroundResearch.cs, new)
- New research entries: BMP-3 (needs BTR-82A), M2A3 Bradley (needs BMP-3), Eastern armored battalion (T-90A and BMP-3), Western armored battalion (Abrams and Bradley), 2S19 Msta-S battery (T-90A), PzH 2000 battery (Abrams and Msta-S battery).
- No new save fields: the game's ECS registry refuses a changed WarSavePreferences layout, so ground research lives in spare bits of existing fields. Owned bits: CommandResearchMask bits 24-29. Running project: PendingCommandBit bits 24-29, due time in DefenseResearchDue. Command research keeps bits 0-23; older builds strip the rest, so a rollback is safe.
- WarSavePreferences.GroundResearchMask, GroundResearchBit and CommandResearchPending are properties over those bits. The field list and the serialized data are the same as release (110 values); only SchemaVersion goes from 24 to 25, as the marker that the bits are valid.
- Saves below schema 25 are migrated: T-90A owners keep the eastern units, Abrams owners keep the western ones. A schema 25 save never gets free research from the tanks it owns.
- Defense and offense research share one slot; a ground project is shown to the UI as defenseResearchBit = int.MinValue | bit. Command research runs alongside, as before.
- BMP-3 and Bradley can be placed on their own (kinds 9 and 10). Battalions and batteries need their research (GroundBattalionCatalog.Allowed).
- Ground status gains groundResearchMask and armorKinds (owned/place/reason per kind).

## Part 4: UI (ui/)
- Acquisitions > Offense is a research tree in the Defense style: every ground unit has its own node, picture, requirements, cost and RESEARCH button.
- Defense page gains Armor, Formations and Artillery cards with pictures and the same PLACE flow as air defense (one placement flow for everything). Deployed-forces overview with slots, COMMAND and REMOVE UNIT.
- Restyled placement panel (picture, heading, hints; R and Shift+R rotate, no rotate buttons) and a cleaner Ground Invasion page.
- Pictures are rendered from the mod's own GroundModels by Render_Fix57_Art.py (needs Python with numpy and Pillow). Without pictures, the cards fall back to the old previews.

## Tests (cloud)
- New: GroundResearchTests 52 (includes a save round trip through the game's reader and writer, old-save migration and the no-new-fields check), HullTests 24, TacticsTests 24, UI Fix57UiTests 19.
- ECS layout check: all 92 component and buffer types have the same fields as the Fix55b release build.
- Existing suites pass: PlayerArmor 59, Fix55 33, GroundCommand, DirectDrive, PlayerOrder, NavigationOutcome.

## Known limits
- Hull damage is not saved; after loading, damaged vehicles keep their health but internal damage resets.
- Placement of single BMP-3 and Bradley through the placement tool and ghosts is untested in game.
