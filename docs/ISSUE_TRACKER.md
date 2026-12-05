# Reviewed ground-release fixes

Recovered from the original issue-list answer in this chat (2026-11-18). The user has now authorized proceeding sequentially through 6, 7, 8 and the remaining list, rather than stopping after each fix. Preserve isolated patch/source/test checkpoints. Do not confuse offline validation with a running-game test.

1. No-shot engagement watchdog — Fix01 implemented; offline verified.
2. Directional route-progress detection — Fix02 implemented; offline verified. Generic permanent-obstacle limit remains disclosed.
3. Building/car attacks and AA -> utilities -> civilian -> car priorities — Fix03 implemented; offline verified.
4. Model-specific weapons, Bradley missiles, damage, effects/sounds — Fix04 implemented; offline verified. Audio is synthesized placeholder; ground supply integration remains separate.
5. Awareness beyond firing range and stable validated firing approaches — Fix05 implemented; offline verified. Latest installed baseline SHA256 b9c20a309a06ba5b9a01bc6cdb295c3aa8166992dda3e669d2ba29cb4bfa9d2a.
6. Target assignment and several sensible road approaches to reduce convergence — next. Fix05 provides soft approach reservations but not full firing assignment or alternate road corridors.
7. Actual retreat after two in-game hours, then despawn after exit. Replace the old 360-simulation-second/arrival removal behavior for surviving invaders.
8. Improve separated spawn selection/diagnostics so one difficult slot does not repeatedly reject an entire wave.
9. Consistent destruction sequence and short-lived wreck feedback; inspect black-box/material risks. Live black-box validation must remain explicit.
10. Finite AT ammunition and resupply rules, using existing gameplay systems where supported.
11. Avoid every-tick persistence; changed-state saving and measured local navigation/collision/model-loading work. Native large-city profiling remains a game test.
12. Live regression: damaged AT save/reload, city switching, placement/removal, bridges, congested roads and repeated waves. Earlier user instruction was not to launch the game; resolve the live-test handoff after the concrete combined update is ready rather than claiming these were tested offline.

Fixes 1-5 are cumulatively installed with a verified backup; see their INSTALLATION_RECORD.json files. Do not launch, publish, or integrate M1134 authoring assets as part of ordinary build/installation work. User authorized installing local updates while the game is closed; preserve backups and verify current installed hashes first.

## Latest continuation

Fixes6-11are implemented and cumulatively installed, with214passing offline checks and292selected managed methods verified. Installed DLL SHA256 9bb0675c3c811d8d2269d95bcf3eff103c82b34bdf016a89e4fd41c98dd57d89. See Fix11_PersistenceProfiling/PROJECT_STATE.md. Item12is pending live testing and resolution of the previous no-launch instruction. No claim of live native save/load, rendering, bridges, congestion or FPS verification.

## Adversarial review repairs installed

All six admitted review issues and the connected Clear-wave AT lock are repaired in Fix12_ReviewCorrections. Installed DLL f9a40945bb3801b566b87a1658f79030bf37cb8a4583920a9c34aa1cb1f39688;261 offline checks,19 native managed integration contracts,337 selected IL methods. Complete old Fix11 backup hash verified. See Fix12_ReviewCorrections/SIX-REVIEW-REPAIRS.md. User chose to keep game closed and test personally; original issue12/native playtesting remains unverified. Earlier stage assertions are historical and were superseded by the restarted review and these repairs.

## Remaining wreck identity repair installed

Fix13_WreckIdentity repairs the post-repair judge review's bounded quick-reset wreck-ID collision.271 offline checks,20 native managed-code contracts and360 selected IL methods pass. Installed DLL: 08842f4b698e818d680cfbe23961ab3f6eee4c2503d5ca2da809b62177148833. Complete prior Fix12 backup independently verified. See Fix13_WreckIdentity/WRECK-IDENTITY-REPAIR.md. Game kept closed; native play test remains pending. Earlier review verdicts and manifests are historical checkpoints.

## AT model and armor integration installed

Fix14_ATModelsArmor integrates the approved M1167 and M1134 R30, new Stryker research/placement/ammunition, directional armor and persistent component fire/cookoff. Final DLL d061cecdc760a656609611719fcae5c2a5bcf1a40b91326a3eb8ce57badd8d7e.318 offline/42 managed-code/14 UI checks pass; official registry90→93 with old hashes retained.311 installed files verified,290 prior files backed up. Actual Unity/CS2 testing remains pending; editor license was unavailable. INTEGRATION_REPORT.md and FINAL_RESULT.json are authoritative.
