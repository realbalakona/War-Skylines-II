# Fix55d: selection bar, Alt hotkeys, batteries in battalions, artillery firing, return to base
Built on Fix55c (includes the Fix55b drive fix and the Fix55c R-key rotation / ghost preview).

## Selection and the command panel
- Selecting (Alt+N, clicking a vehicle, SELECT in the list) no longer shows a panel over the map. Only a slim bar sits at the bottom centre (max 640rem): "<group> · N vehicles · Click ground: move · Ctrl+click: route · Backspace: undo · Esc: exit", plus a second line only while a route is drawn or an order is running, and a small × to exit. The map stays clickable.
- SELECT / + ADD / GO TO in the list close the War Skylines window so the map is visible.
- The command panel and the battalion cards use small side-by-side buttons in rows (no more full-width bars). Each card: one header line (name · Alt+N · alive), status, one row of buttons, the vehicle line.

## Hotkeys
- Alt+1..9 select the groups in list order, batteries included (with the user's city: Alt+1 = Battalion 3, Alt+2 = Battery 4). Shift+Alt+N adds/removes. Battery rows show their Alt key.

## Batteries
- Batteries can be selected and moved: click terrain and the howitzers drive there (they hold fire while moving).
- Click an enemy circle with a battery selected: fire mission. The howitzers shell that formation first (moving or not) while it is alive and within 3.6 km; if it is farther, they first drive to 3 km from it. Without a mission they fire automatically.
- Each battery attaches to the nearest battalion that has no battery (on placement, after a load, or when a battalion is placed later). Selecting the battalion also selects its howitzers; a move order puts them about 100 m behind the battalion's destination; an attack order makes the tanks/APCs attack and gives the howitzers a fire mission on that formation. Guard mode keeps them back. The battery row shows "Attached to Battalion N" with DETACH / ATTACH; the battalion row lists the howitzers. The attachment is rebuilt from positions after a load (no room in the save record).

## Artillery firing
- Friendly howitzers: they skipped any target moving faster than 1.5 m/s, so an advancing column was never engaged. They now engage moving targets, aiming where the target will be when the shell lands (lead from velocity and the shell's flight time), and re-lay only when that point moves 15 m so the gun can settle and fire. Shell charge allows up to 230 m/s so 3.6 km (also uphill) is reachable.
- Enemy howitzers: no shot was ever logged. The likely cause found in the code: every shot is checked along its whole arc and cancelled if anything is touched, including the last stretch where the shell comes down onto the target (terrain or buildings around a target in a town). A cancelled shot also blocks that target for 8 s, so a battery could keep cancelling forever. The landing stretch (last sixth of the flight) is no longer checked. This was NOT proven in game. Both enemy and friendly batteries now write a status line to the mod log every 15 s (GROUND ARTILLERY STATUS / PLAYER BATTERY STATUS: targets, aim, reload, shots, reasons for cancelled shots), so the next test shows the exact cause if they still do not fire.

## Return to base
- Home = where a unit stands (and faces) while no enemy is on the map; moving a unit in peacetime moves its home. Every unit that went out during a fight (attack, move order, guard engagement, fire mission) drives back home when the last enemy formation is gone, shows "Returning to base" and turns to its home heading on arrival. After a load, home is rebuilt from the current position.

## Tests
- Fix55Tests 49 (16 new: hotkey order with batteries, battery selection, battalion + attached howitzers, 100 m escort offset, fire mission, out-of-range move, forced target, moving column at 2 km, stationary target at 3.3 km, return to base, home heading, peacetime home update).
- Fix55cUiTests 13 (10 new: slim bar, no panel in selection mode, battery Alt label / attach / DETACH, list SELECT closes the window, inline buttons).
Not testable offline: enemy battery firing in game, camera, hotkeys, attachment after load. Check the mod log lines named above.
Rollback: Fix55c (the build installed when this package was staged).
