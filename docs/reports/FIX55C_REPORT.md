# Fix55c: R-key rotation and ghost vehicles when placing a battalion
Built on Fix55b (includes its direct-drive fix and the installer backup folder outside the game).
- Rotation is a keybind, not a button: R rotates the unit being placed 45 degrees, Shift+R rotates back. The two "Rotate" buttons are removed from the placement toolbar; it shows the hint "R: rotate 45° · Shift+R: rotate back" (Cancel stays).
- Placing a battalion or artillery battery now shows a tinted ghost of every vehicle (tanks, APCs or howitzers) at the exact spot and heading it will be placed, green when the site is valid and red when not. The ghosts turn with R and follow the cursor; the slot rings stay as a thin footprint. The single lead-tank preview in the middle is gone.
- Ghosts are the same runtime models the single-unit placement preview uses (tinted, alpha .45; how see-through they look depends on the model's material). They are created once per placement and disposed when the tool closes.
- Tests: new UI/Fix55cUiTests.cjs (3 checks: no rotate buttons, hint shown, Cancel kept).
Not testable offline: the ghost models and their tint/transparency in game, and the R / Shift+R keys. Needs an in-game check.
Rollback: Fix55 (the build installed when this package was staged).
