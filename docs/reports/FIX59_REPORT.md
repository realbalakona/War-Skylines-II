# Fix59: the battle (on top of Fix58)

Source: cloud commit 7953eb2, applied by hand on the PC in GitHub_Review\...\Fix59_Battle (all 8 file hashes match the cloud source).

## Howitzers fire back
Every simulation step GroundCoreOptimizationDriver.Resolve replaced the battery's laid aim point with a line-of-sight point on the enemy hull plus its live velocity, so the ballistic solver never had a solution and player batteries never fired. Artillery now keeps its laid point (BatteryFireTests: PzH2000 fires at 1.2 km behind a wall, at 2 km on a stationary and a moving tank, 2S19 at 3.4 km).

## Less smoke
Crews no longer screen at every hit: machine guns, artillery and cannon rounds bouncing off a tank never trigger smoke; a holed vehicle screens 60% of the time, armour that stopped a tank round or missile 30%, a ricochet 10%. Only one screen per 160 m per side at a time. Screens are smaller (15 m), shorter (24 s), thinner and lower.

## Battle line
A battalion in contact forms a staggered line facing the enemy: tanks 50 m apart, alternately 10 m forward and back; carriers up to 70 m behind the tanks (within their missile reach), waiting behind the tanks while their missiles reload. After two shots a vehicle moves about 20 m to an alternate firing position and back (shoot and scoot). Carriers attacking with tanks no longer race ahead of them; enemy carriers ahead of their tanks stop and wait.

## Smoke looks
Puff atlas 128 px per frame (was 32) with soft lumpy noise, premultiplied colour and mipmaps; every puff starts at a random angle and slowly rolls.

## Models (cut, never the M1A2 Abrams)
LOD0 triangles: T-90A 9992->2488, BMP-3 9984->2452, BTR-82A 9976->2596, M2A3 9990->2446, PzH2000 9976->2480, 2S19 9936->2418, 2S43 9898->2595, M1134 6998->2608, M1167 4998->2596, Stationary TOW 1068 (unchanged). LOD1 and LOD2 cut too (ModelCut\TRIANGLES.csv). Only meshes.bin and model.json are replaced; textures unchanged.

## Tests (PC)
BattlePositionTests 17/17, BatteryFireTests 4/4, Fix59_TacticsTests 34/34, Fix59_DirectDriveTests 35/35, HullTests 28/28, GroundResearchTests 52/52, Fix55Tests 53/53, DirectDriveTests 29/29, GroundCommand 39, NavigationOutcome 4, PlayerArmor 59, PlayerOrder 62, all 0 FAIL.
Old PC TacticsTests 24/26: the "every hit smokes" check (changed on purpose) and "Enemy carriers do not lead the tanks into contact" (see RELEASE_INFO knownFailure).
Inherited regressions identical to Fix58 except Tests 43/57 (was 42/57). RuntimeTests 8/8, allocations 0 bytes.

## Rollback
Run "Rollback latest.cmd" with the game closed: it restores the whole previous mod folder (Fix57c DLL 97FE3A9E..., mjs 15020F67..., and its uncut ground models) from WSII_Backups.
