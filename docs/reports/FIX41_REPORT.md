# Fix41 armor orders and artillery

## Player orders and Offense

Fix40 could accept a formation order and then reject the intended enemy as a line-of-sight blocker. Player armor now uses the combat world's target-aware check. The controller retries from other firing positions when the first position cannot support a shot. Command mode accepts terrain clicks as move orders and formation clicks as engage orders.

Offense now presents five equipment cards with images, descriptions, research and placement. M1167 and M1134 share their existing Defense unlocks and native placement gates. Their placed-position behavior remains in use. The BTR-82A, T-90A and Abrams are the player-commandable units.

## Ground routes and escorts

The Fix40 Rockcreek session showed five viable placement groups out of twelve. Route results reported GridSpanLimit or SearchRegionsExhausted, followed by deployment of a fallback battery. Those results establish a route-search failure in that session.

Fix41 keeps all twelve placement checks, the shared cooperative 2 ms per-frame budget, and the 800 m staging buffer. Road shoulder samples can use adjoining terrain when pavement ends. Water depth, grade and footprint clearance still apply. Once a fallback site is found, one optional budgeted pass checks whether an escort can route toward the city. A forward post is assigned only after its local connector passes validation. Failed or exhausted optional route work still allows a safe fallback battery to deploy. Both escorts can intercept threats and regroup within the 260 m battery area and 170 m individual leash. Vehicles face the city at deployment.

## Artillery tuning

The PzH 2000 uses 6 simulation seconds, the 2S19 Msta-S 7.5, and the 2S43 Malva 8.5 per reload. These approximate published maximum rates as time between game shots. Actual cadence also depends on aim, ammunition, trajectory checks and a shared 0.45-second volley spacing.

- [KNDS PzH 2000](https://knds.com/en/products/systems/pzh-2000)
- [Rostec 2S19 Msta-S](https://rostec.ru/en/media/news/rostec-has-fielded-a-new-batch-of-the-msta-s-and-akatsia-self-propelled-guns/)
- [Rostec 2S43 Malva](https://rostec.ru/media/news/rostekh-peredal-minoborony-pervuyu-partiyu-samokhodnykh-kolesnykh-gaubits-malva/)

The shell uses the existing rebound/recoil frames, a visible trail on the simulated projectile, muzzle dust, an impact flash and a dust burst. Artillery playback gain is multiplied by 1.45 and capped at one after the existing volume controls. The projectile has a game damage value of 1.8 and an impact visual multiplier of 0.38. Targeted city damage uses the existing CS2 direct-hit consequence and city-damage setting. The blast and damage are gameplay approximations.

## Offline validation

The automated simulations include player travel, water rejection, target-aware firing at a staged howitzer, volley spacing, physical projectile impacts and escort progress through repeated threat scans. UI checks exercise previews, shared research state and placement routing. The emitted DLL is checked for native hook bindings and access. No editor/game session was run. Rockcreek routing performance, click-to-fire gameplay, and Unity audio and effects require the next in-game test.
