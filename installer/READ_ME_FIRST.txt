EXPERIMENTAL RELEASE CANDIDATE - NATIVE GAMEPLAY NOT VERIFIED

War Skylines II Ground Update 1.5, Fix59 (howitzers fire back, less smoke, staggered battle line, softer smoke and cut ground models, see FIX59_REPORT.md) on Fix58 (richer combat effects and less lag, see FIX58_REPORT.md) on Fix57 (armor and hull damage, tactics, research for every ground unit and UI polish, see FIX57_REPORT.md; includes Fix55b, Fix55c and Fix55d), with Fix53c plus Fix54 armored battalions and direct driving, and the Fix55 battalion list, guard mode, reinforcement, artillery batteries and enemy alert (see FIX55_REPORT.md).
This experimental candidate includes work orders 1-8 and fixes through Fix58.

1. Fully extract this ZIP to a short normal folder, for example Downloads\WSII_RC.
   Do not run it from inside WinRAR or another archive viewer.
2. Keep Cities: Skylines II and the Unity editor closed while installing/rolling back.
3. Disable duplicate subscribed/local WSII copies before your test.
4. Run Install RC.cmd. The ready-built package requires no SDK compilation.
   A complete previous installation is backed up outside Mods before replacement.
5. Use a copied save for the native acceptance checklist. The installer does not launch the game.

Rollback latest.cmd restores the most recent complete backup (the Fix55 install this package replaces) and first backs up
what it replaces. Backups: Downloads\War_Skylines_II_GROUND_UPDATE_1_5\WSII_Backups (outside the game folder, so the game never loads them).
For a specific backup: powershell -File INSTALL-LOCAL.ps1 -ListBackups, then
powershell -File INSTALL-LOCAL.ps1 -RestoreBackup "the listed backup name".
To validate without installing: powershell -File INSTALL-LOCAL.ps1 -ValidateOnly.
Linked/junction directories on the install/source path are unsupported and rejected.

New player research bits/unit save kinds are not understood by Fix29. If rolling
back the mod, use the earlier copied save as well; do not assume old versions
preserve new player units/research. Saves are never edited by this installer.

Read RELEASE_NOTES.md, RELEASE_READINESS.md and IN_GAME_ACCEPTANCE.md.
Nothing has been installed or published merely by preparing this package.
