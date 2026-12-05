# Work order 8 - integrated review and experimental RC

Completed offline on 2026-11-30 in `Fix37_WorkOrder8`, based on preserved `Fix36_WorkOrder7`.

- DLL: `1D81903654A4E752D716B28B51690BD22EAC968A7F6D80DD4EE5E07DC9A83C4C`.
- UI: `3246FDAC9D6958BE2BECA3914889B10F19EBB30BA447C0F93D3DF10725B494D3`.
- Tested installer: `167F5491889B83E9FA63A2D3B01DBE0C8062001EB228383A0BBEA06B9564CB2F`.
- Status: **qualified offline release-candidate approval; native acceptance pending**.

Game/editor stayed closed. Nothing was installed into the real profile, published or written to a live save. Fix29 and work orders 1-7 remain preserved. This report does not certify a stable release.

## Courtroom findings and repairs

Independent prosecution and defense examined the actual combined code and pinned their reproductions to preserved work-order-7 DLL03AFDA2E04C6365324DDE20FEF86237A32509D032D8561213040B33129AF57AF. Both found integration defects missed by separate movement-only and in-range firing tests. Their reports and reproductions are retained under Court. An independent judge then assessed repaired code and ran pinned continuous simulations through physical impacts.

| Finding | Final correction and evidence |
|---|---|
| Travel consumed the first firing timeout | Engagement grace now starts when the actual combat target is assigned after arrival. Continuous controller+combat scenarios for BTR, T-90 and Abrams reach fire and physical armor hits without false no-solution rejection. |
| Resupply could leave all members temporarily rejected | Weapon-range updates run before the no-target early exit and clear range-dependent rejections/cooldowns. A rejected T-90 on disconnected dry islands fires its restored missile without cancelling/reissuing the order. |
| Braking at interpolation points erased road advantage | Compatible checked corridors are prefetched; braking follows actual remaining authorized distance/turns, with a bounded4-12m horizon derived from braking needs. Speed persists across matching permits; revision/cancellation/route identity still gate them. Route progress is retained when revalidating, preventing a backward move toward already passed samples. |
| Idle gate rebuilt full snapshots every rendered frame | NeedsWork uses cached Current command state, retaining the active-controller wakeup. Existing quarter-second feed/command interactions own synchronization. |
| Installer moves could cross physical volumes through junction ancestors | Source, Mods, staging and backup ancestors are checked; unsupported links are refused. Valid complete backups only are listed. |
| Complete backup/rollback integrity | Exact payload staging and post-swap verification live inside the transaction. Copy/swap/post-verification failure restores the old tree; failed restoration is reported explicitly with recoverable paths. Backup CSV uses UTF8 to preserve non-English filenames. |

The judge's final ruling is in Court/JUDGE_FINAL.md. It grants qualified offline RC approval and explicitly leaves native acceptance open. Final archive binding is recorded separately after ZIP creation, avoiding self-referential archive hashes.

## Combined offline verification

**904 checks passed:** 777 actual-DLL core/behavior checks, 41 frontend source/render-tree checks, 65 inherited fixtures and 21 isolated Windows PowerShell5.1 installer transaction checks. UI syntax, actual-DLL metadata/integration inspection and fresh host decompilation also passed as supplementary gates.

The combined suites cover ordinary complete tank/APC wave planning; invalid terrain and height layers; cancellation/repeated requests/world revisions/backoff; artillery fallback and finite shell/escort/retreat behavior; research, purchase limits, charge/refund/failure paths and save snapshots; selection/order identities; active friendly routes, range/ammunition changes, moving/destroyed targets and group cleanup; pause/reset and team separation. Integrated approach-to-fire scenarios now advance the real combat simulation throughout, rather than leaving WeaponFrame null during movement.

Straight flat fixture, configured speed12, fifteen simulated seconds: old work-order-7 road and off-road cases both traveled14.10m. Repaired fixture travels about66.24m off-road and127.07m with road speed factor1.0. This is a controlled behavior comparison, not native FPS or a guaranteed travel speed on real maps. Turns, obstacles, separation, budget pressure and braking still limit movement. Integration metrics with exact measured values and physical-hit times are in integration-results.json; the judge independently observed physical impacts for all three vehicles.

The installer tests use isolated fake user profiles in short temporary paths, never the real mod directory. They cover validation-only; fresh/replacement install; latest/named rollback; tampered/missing/extra files; traversal/duplicate manifests; running/late-starting game guards; staging/swap/post-swap corruption failures; explicit failed-restoration reporting; reparse ancestors; required COK texture caches; and complete prior-tree restoration including a non-English filename. Their script hash must match the packaged script. Native game/editor execution remains false.

The emitted assembly retains92 serialized layouts and7 registry methods, with no added game assembly references, altered resources, invalid branch targets or illegal helper private access. DLL/UI rebuild byte-for-byte. Existing configured weapons, guided ammunition, armor/damage and presentation paths are reused; no new asset or paid generation was added.

## Preservation

Preservation snapshots match Fix29(22 files), order1(22), order2(23), order3(342), order4(402), order5(472), order6(521) and order7(576). Installed DLL remains07C37A60E767B6920568A1C8D909F9DA9F309C0F6E7238344A60B7F69FA138E2 and installed UI remains22D2A5C38DDDC548ADD228D71971AACC05452929084BE0E0C8ACF313CA4F5762. Existing model files match prior evidence. No previous candidate/package folder was overwritten.

## Release-candidate delivery

Full staged runtime: project `Staging/Fix37_WO8_RC`. It contains all311 runtime files from the preserved Fix29 distribution, with only WarSkylinesII.dll and WarSkylinesII.mjs replaced. The package includes the prebuilt installer, complete-directory backup and latest/named rollback support, runtime/package manifests, release notes, readiness limits, courtroom evidence and a copied-save native checklist. Validation-only preflight verified311 payload files and COK cache headers without installation.

Archives under project `Releases`:

- War_Skylines_II_GROUND_UPDATE_1_5_Fix37_WO8_EXPERIMENTAL_RC.zip
- War_Skylines_II_GROUND_UPDATE_1_5_Fix37_WO8_Source_Evidence.zip

Each has a SHA256 sidecar. The runtime archive has exact per-file package hashes; the source/evidence archive has SOURCE-SHA256.csv. Verify_Release_Package.py independently reads and hashes every listed ZIP member, checks exact file sets, binds the tested DLL/UI/installer identities, checks the311-file payload and ensures release flags remain experimental/native-unverified. Its final output is Investigation/RELEASE_PACKAGE_VERIFICATION.json, with artifact hashes in Investigation/RELEASE_ARTIFACTS.json; these final external records avoid ZIP self-hash cycles. Consult them for completed archive verification rather than inferring it from a filename.

To reproduce: BUILD_WORK_ORDER_8.ps1, Run_Work_Order_8_Checks.py, rebuild with -Output Rebuilt/WarSkylinesII.dll, then Verify_Work_Order_8_Delivery.py. Prepare_RC_Package.py stages reviewed assets and controls; --archives creates new archives without overwriting old ones. Verify_Release_Package.py checks delivery. Source/evidence includes the baseline/donor patch workflow, fixtures, scripts and inspection tools; rebuilding needs the SDK, .NET, Node, Python, NuGet packages and game reference assemblies. GameManagedPath is configurable. Local preservation/installed-file verification is intentionally tied to this machine's historical paths.

## Loading and checks

See LOADINGS_AND_CHECKS_WO8.md/.csv. No new runtime asset scan, model set, background thread, entity discovery loop or competing target director was added. Necessary actor/order/revision/team/terrain/water/slope/range/line/separation checks remain. The measured shared planning allowance is cooperative; a native primitive or marker drawing batch cannot be preempted. No native frame-time improvement is claimed.

## Native acceptance still required

Both release blockers remain unverified: responsive/reliable spawn selection on the affected map, and successful progress from spawn to the city. Also pending are actual UI/raycast/tool behavior, native roads/bridges/terrain snapshot changes, civilian traffic, rendering/animation/effects, cold texture loading, save/load/unload and native frame/simulation performance. Military-unit separation tests do not prove native civilian-traffic avoidance. Conservative footprints and bounded firing-position proposals may fail to find a route that a different search could discover.

Use IN_GAME_ACCEPTANCE.md in the runtime package with a copied save. Older versions do not understand new player-unit kinds/research bits; rollback the save copy as well when returning to Fix29. The installer does not edit saves or launch the game.

Work order8 is the completed offline integration review/RC preparation. No further work order, game launch, live installation or publication was started.
