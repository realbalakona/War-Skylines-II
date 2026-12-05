# Fix54: Armored battalions and direct driving

## What changed
- **Battalions.** One purchase places a whole battalion of 5 vehicles:
  - Eastern battalion: 2 T-90A, 2 BMP-3 and 1 BTR-82A. Needs the T-90A research. Costs 365,000.
  - Western battalion: 2 M1A2 Abrams and 3 M2A3 Bradley. Needs the Abrams research. Costs 485,000.
  - BMP-3 and Bradley are now in the game, but only as battalion members.
  - Ground units share 12 slots (the save holds 12 records), so 2 full battalions fit.
- **Selection.**
  - Clicking a vehicle selects its whole battalion. Shift+click adds or removes another battalion.
  - SELECT ALL ARMOR selects every vehicle.
  - The selection gets an attack order on an enemy circle, or a move order on terrain (formation of up to 6 abreast).
- **Direct driving instead of route planning.**
  - Orders start on the first frame, with no planning delay.
  - Speeds: tanks 13 m/s, light vehicles 16 m/s, 85% of that off-road.
  - Faster acceleration and turning.
- **Drawn routes.** Ctrl+click terrain adds waypoints, shown as a green line. The vehicles drive the route point by point. CLEAR DRAWN ROUTE removes it.
- **Obstacles.** Vehicles steer around buildings with a short look-ahead. A vehicle never drives into water or a building and stops at the map edge. If no way around is found, the status says "Stopped by X ahead. Ctrl+click a route around it."

## Cloud tests (all pass)
| Suite | Checks |
|---|---|
| DirectDriveTests (new) | 27 |
| PlayerArmorTests (Fix54) | 57 |
| GroundCommandTests | 39 |
| PlayerOrderTests | 62 |
| Fix54UiTests.cjs | 14 |
| GroundCommandTests.cjs | 23 |
| PlayerArmorTests.cjs | 28 |

Timings from DirectDriveTests:
- A 300 m move takes about 25 s.
- A battalion move in formation takes about 22 s.
- An attack fires within about 11 s.

## Notes
- No new ECS components and no save-layout change, so RegistryInjector accepts the build and saves stay loadable after a rollback.
- Battalion grouping is not saved. After a load, armor standing within 30 m is regrouped automatically.
