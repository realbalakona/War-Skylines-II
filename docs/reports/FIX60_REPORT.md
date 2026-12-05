# Fix60: Esc closes the War Room (on top of Fix59)

## What changes
- While the War Room is open, Esc no longer opens the game's pause menu.
- Esc on the World Map goes back to the War Room; Esc on any other War Room page closes the War Room.
- With the War Room closed, Esc works as in the base game. Typing in a text box (city search) is not affected.

## How
- Backend (WarSkylinesII/UI/WarRoomEscapeGuard.cs, new): while the War Room is open, every vanilla input action named "Pause Menu" is blocked with an InputManager action barrier. The Esc key is read from the keyboard and counted in a new binding, WarSkylinesII.WarRoomEscape. Barriers are released when the War Room closes, when a game or the main menu loads, and when the system is destroyed.
- WarDebugUISystem: creates the guard and binding, updates it at the start of every OnUpdate (only while the War Room is open in a loaded city).
- UI (Build_Fix60_UI.js, applied to the Fix59 bundle): the War Room reacts to each new count; the old World Map keydown listener is removed so one press is never handled twice.
- No ECS components or save fields changed (registry injector: 92 components, 64 systems, same as Fix59).

## Tests (PC)
- Fix60UiTests: 10/10 on the Fix60 bundle (7 fail on the Fix59 bundle, as expected).
- Bundle syntax check (node --check) passes. DLL builds with 0 errors.
- In game (to check): open War Room, press Esc -> War Room closes, no pause menu. World Map -> Esc -> War Room -> Esc -> closed. Esc with the War Room closed -> pause menu as usual. WarSkylinesII.log should show "WAR ROOM ESC GUARD Fix60: barrier on .../Pause Menu".

## Rollback
Run "Rollback latest.cmd" with the game closed: it restores the previous mod folder (Fix59) from WSII_Backups.
