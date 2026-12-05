# Fix55: Battalion controls, guard mode, reinforcement, artillery batteries and enemy alert
Built on Fix54 (battalions and direct driving).
- Battalion list in the command panel: strength, status, SELECT, + ADD / − REMOVE, GO TO, GUARD: ON / HOLD POSITION, REINFORCE n · price.
- Free slots on the battalion card; enemy alert banner (GO TO ENEMY, SEND NEAREST BATTALION, SEND SELECTED); help folded behind "?"; UNDO ROUTE POINT and Backspace; placement preview rings for every vehicle.
- Hotkeys: Alt+1..4 select a battalion, Shift+Alt adds/removes, Alt+A selects all armor, Backspace removes the last route point.
- Guard mode (default on): engages formations within 350 m, then returns; player orders win; cancel quiets the current formation.
- Reinforce destroyed members at 70% of their share. Battalion numbers saved inside the existing save record.
- Artillery batteries (2 slots): Western 2x PzH 2000 (380,000, Abrams research), Eastern 2x 2S19 Msta-S (300,000, T-90A research). Fire automatically within 3.6 km, enemy howitzers first, moving targets skipped; 1 round per 15 s resupply.
- Enemies now value BMP-3, Bradley and howitzers by price.
Rollback: Fix53c/Fix54 drop battery howitzers from a save; battalion numbers are ignored by older builds.
Not testable offline: live firing, camera moves, hotkeys, ring visuals. Needs an in-game check.
