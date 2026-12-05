# Fix55b: direct-drive fix (own armor no longer reads as a building)
Built on Fix55.
- Bug found in game: every move order stopped at once with "Stopped by a building ahead" in open terrain. The direct-drive ground probes counted the player's own armor (the moving hull and its battalion mates, which are in the GroundDefenses list) as buildings.
- Fix: while direct drive steps the player's units, the probes ignore all of the player's mobile armor (GroundPlayerNavigationScope.IgnoredMobile); vehicle-to-vehicle spacing stays with the controller's own clearance checks. Stationary defenses (TOW etc.) are still obstacles and are driven around.
- UI: small command buttons size to their label (inline-block, auto width); the short help summary hides while the full "?" help is open.
- Tests: DirectDriveTests 29 (2 new: a packed 5-vehicle battalion drives off together; a stationary defense in the way is still driven around).
- Installer: backups now go to Downloads\War_Skylines_II_GROUND_UPDATE_1_5\WSII_Backups, outside the game's mod scan path (old backups inside the game folder were loaded by the game as extra UI modules).
Rollback: Fix55 (the build installed when this package was staged), via Rollback latest.cmd (reads WSII_Backups).
