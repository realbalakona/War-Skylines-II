# Fix61: UI overhaul (on top of Fix60)

Includes everything in Fix60 (Esc closes the War Room instead of opening the game menu).

## What changes
- **Ground Forces tab.** War Room tab 3 is now "Ground Forces". Armor, Formations and Artillery moved here from the Defense page, each with a PLACE button (or RESEARCH if the unit is not researched yet). A "First battle" checklist (research, place, give an order, launch a wave) shows until it is done or hidden with ×.
- **Jump buttons.** Pages link to each other instead of making you hunt: Defense → RESEARCH / GROUND FORCES, empty lists and "more units coming soon" → RESEARCH, a researched Offense unit → PLACE IN GROUND FORCES, War Room home → GROUND FORCES. Acquisitions remembers the last tree you looked at; the Offense tree is labelled "Ground Forces".
- **War Room hotkey.** One key opens and closes the War Room. The mod picks the first key the game is not using, in this order: Ctrl+W, F8, F7, Ctrl+Shift+W, F6 (Shift+W was dropped because Shift is the camera speed key). The chosen key is shown on the War Room launcher and close button tooltips, and logged as "WAR ROOM HOTKEY Fix61: ... opens the War Room". It does nothing while typing in a text box.
- **Ground status everywhere.** War Room home has a ground war strip (status, wave, enemy vehicles, your units, losses, GO TO ENEMY). The launcher has a new "Ground War" quick panel (6th toggle) with the same figures.
- **One in-world mode bar.** Placing, removing and commanding units share one bar at the bottom centre: what you are doing, the unit, the key hints (LMB, R, Shift+R, Esc...) and CANCEL / EXIT. Blocked spots turn the bar red with the reason.
- **Enemy alert.** Uses the mod's colours and can shrink to a small pill instead of only closing.
- **Defense page.** Only defence categories. Anti-tank gets its own summary row; other categories get Resupply Now in the first row. STATISTICS and WAVE HISTORY are buttons in one tools row.
- **Settings.** New "Ground War" card under Campaign: Automatic Waves and Animated Vehicle Models.

## How
- UI: Build_Fix61_UI.js patches the Fix60 bundle and adds UI/Fix61Ground.js (navigation, Ground Forces page, mode bar, strip, quick panel, settings card, alert).
- Backend: new WarSkylinesII/UI/WarRoomHotkey.cs; WarDebugUISystem adds bindings WarRoomToggle (press counter) and WarRoomHotkey (key label). The quick-panel mask is now 6 bits (old saves load unchanged; the ground panel's position is kept for the session only).
- No ECS components or save fields changed (registry injector: 92 components, 64 systems, same as Fix59/Fix60).
- New text is English only for now.

## Tests (PC)
- Fix61UiTests: 29/29 on the Fix61 bundle (crashes on the Fix60 bundle, as expected). Includes the Fix60 Esc checks with the new navigation.
- Fix57UiTests: 19/19 on the Fix61 bundle. Bundle syntax check passes. DLL builds with 0 errors.
- In game (to check): press the hotkey (see the launcher tooltip) to open/close the War Room; Ground Forces tab places units; jump buttons land on the right page; mode bar while placing, removing and commanding; ground quick panel from the launcher; Esc still closes the War Room.

## Rollback
Run "Rollback latest.cmd" with the game closed: it restores the previous mod folder from WSII_Backups.
