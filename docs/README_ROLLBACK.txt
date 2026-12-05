War Skylines II local install backups
=====================================

Policy (2026-12-05): keep only TWO builds - the installed one and ONE backup.

Installed now (2026-12-05 23:37): Fix62 soft smoke, faster tank/APC shells, new Abrams model
  from Staging\Fix62_SmokeShellsAbrams_TEST, DLL 3734ECA5ADFC..., mjs B63610E844A3...

The one backup here:
  WarSkylinesII_20261205_233756_171_57c53989 = the Fix61 build that Fix62 replaced
  (DLL 6C81052AC705..., mjs B63610E844A3..., 311 files)

Each backup folder holds:
  Content\             the complete Mods\WarSkylinesII folder that was replaced
  BACKUP-SHA256.csv    the SHA256 of every file in Content
  BACKUP_INFO.json     when it was made

Roll back (game closed):
  Run "Rollback latest.cmd" in Staging\Fix62_SmokeShellsAbrams_TEST. INSTALL-LOCAL.ps1 -Rollback picks the
  newest complete backup in THIS folder (by name) and backs up what it replaces first.
  Other options: INSTALL-LOCAL.ps1 -ListBackups / -RestoreBackup "<name>".

By hand:
  1. Move %USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\WarSkylinesII
     somewhere OUTSIDE ...\Cities Skylines II (otherwise the game loads it too).
  2. Copy the backup's Content folder to that Mods\WarSkylinesII path.
  3. Optionally compare hashes with BACKUP-SHA256.csv.

Keep this folder outside the game folder: the game loads every mod copy it finds there.
After each successful install, INSTALL-LOCAL.ps1 now deletes all backups except the newest one.
