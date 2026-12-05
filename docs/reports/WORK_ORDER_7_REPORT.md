# Work order 7 - player attack-order execution

Completed offline on 2026-11-30. Separate candidate: `Fix36_WorkOrder7`, based on preserved work order 6. Stop before work order 8.

DLL SHA256: `03AFDA2E04C6365324DDE20FEF86237A32509D032D8561213040B33129AF57AF`  
UI SHA256: `3246FDAC9D6958BE2BECA3914889B10F19EBB30BA447C0F93D3DF10725B494D3`

## Result

The player can enable selection, click a placed BTR-82A, T-90A or M1A2 Abrams, then click the enemy formation circle. The recorded order now executes. The controller chooses a surviving hostile member in that formation, plans a safe firing approach, advances, stops and engages through the existing weapon and armor/damage simulation. The circle remains a non-damageable order indicator.

The current target is retained while usable. A destroyed/removed member causes selection of another surviving member in the same formation. Target movement is followed with a positional tolerance; an approach is replanned when its goal no longer fits the current engagement envelope or sustained progress fails. Weapon-range changes, including ready guided ammunition depletion, cancel obsolete planning before movement continues.

Cancelled/replaced orders stop their old motion, fire intent and planning jobs. Exiting selection retains the order. Removed or destroyed friendlies lose control state. Destroyed/expired formations complete and clear the order, with a completion message. Session/city/reset/destruction hooks dispose jobs and stop movement. Orders remain session-only; existing placed-unit saves capture the updated position/rotation/condition through the established save path. No new saved layout or automatic restoration of attack orders was added.

Stationary TOW, Humvee and M1134 defenses retain their original automatic defense behavior. Unordered player tanks/APCs also retain automatic stationary defense. Ordered armor is filtered out of that director before the friendly controller runs, so two systems do not compete for its target. Friendlies never join enemy wave membership, automatic city attacks, breach counting or enemy retreat/despawn logic. Pursuing an explicitly ordered surviving retreating enemy is still an attack order, not an inherited retreat rule.

## Movement and safety

- Uses the existing resumable, travel-weighted `GroundTravelRoute` planner: road cost/speed preference and safe off-road travel. Water, buildings, unsafe slopes and disconnected height layers remain rejected.
- Reuses one available road snapshot per world revision and each unit's current route. No per-frame road rebuild or entity-discovery query was added.
- Tries four bounded firing-position proposals around the chosen member. Goal reservations separate simultaneous friendly approaches. A bounded search failure is not proof that every location on the map is unreachable.
- Validates short movement corridors of at most four meters through the incremental terrain sampler before consuming them. World revisions invalidate corridor permits. Swept military-unit separation checks protect motion against tracked friendly armor and active enemy hulls.
- Excludes only the current moving friendly from terrain-obstacle checks during one navigation primitive. The thread-local scope restores on normal completion, yielding, exceptions and disposal. Other defenses remain obstacles.
- Turns toward the validated path, with acceleration/braking and conservative turn-in-place behavior, rather than steering freely outside the checked corridor. Existing pose application receives real speed/engine state for track/wheel animation. Budgeted terrain fitting updates stance; yaw changes preserve existing tilt.
- Stops and fires using existing aiming, line checks, elevation/range limits, cooldowns, projectiles, finite guided ammunition, recoil/effects and armor penetration/damage. It neither invents rounds nor applies direct damage. Main-shell/autocannon/guided choices remain the model's existing configuration.
- Uses retry delays for blocked or incomplete requests and temporary per-member rejection. Budget exhaustion and unavailable road snapshots retain distinct status messages. Mobility-disabled units hold and can still engage a valid in-range target.

The shared two-millisecond render-frame planning allowance is cooperative. A native terrain/LOS/job-completion call cannot be preempted. Each friendly route comparison also has bounded work; if comparison stops after a safe incumbent was validated, that route may be used after freshness checks instead of restarting. This provides a safe weighted candidate, not a claim of globally shortest travel time. Request-level work and expansion bounds prevent indefinite searches.

## Loading and recurring checks

| Work | When / bound |
|---|---|
| Models, textures, audio | No new assets or load path; existing player models and effects |
| Selection/circle snapshots | Existing quarter-second feed and command interactions; simulation reuses that command snapshot |
| Unit/target references | Existing tracked lists; at most 12 friendly input slots and 256 enemy input slots, with placed armor capped at 6 |
| Target selection | New/lost/rejected member, not a full-map scan; retains a usable current target |
| Firing line/armor aim | Quarter-second cadence, or meaningful origin/target movement; current range checked before firing |
| Route work | Only an active order needing an approach; resumable scheduler shares the existing frame budget |
| Road copy | Shared per revision when needed, with work bounds; no duplicate entity collection |
| Movement | Consumes a validated short corridor; pairwise separation uses tracked military units |
| Stance fitting | Up to five times per simulation second, only for moving units when budget remains |
| Cleanup | Cancellation/replacement/loss/reset; empty controllers invalidate remaining queued work |

A native integration error disables this order executor for that session, logs once and leaves units holding with a visible status; the original automatic-defense director remains available. Normal planning failures use retry statuses rather than pausing the whole ground battle.

## Offline evidence

**865 checks passed:** previous 804 plus 58 actual-candidate player-order checks and three additional frontend checks. Breakdown: 759 actual-DLL core checks, 41 frontend source/render-tree checks and 65 inherited fixtures. UI syntax, the actual DLL metadata audit and fresh decompilation of the integrated host also passed; these supplementary checks are not counted as game playtests.

Focused scenarios cover actual route progress; several friendly units; swept separation; maintaining target identity; changing/moving targets; cancelling, replacing and exiting selection; pauses; water, slope and building rejection; changed-world permits; route reuse; blocked requests and retry backoff; range/ammunition changes; mobility loss; removed/destroyed units and formations; same-team exclusion; native-sampler exceptions; and cleanup. Actual offline combat fires BTR autocannon rounds, T-90 guided/cannon rounds and Abrams shells through the existing simulation, with impacts and armor damage on suitable targets.

The emitted integration is checked separately from pure controller tests. It executes friendly orders before the single authoritative combat advance, filters the old director, keeps commands active through the host idle gate, updates moving visuals, and resets with the host. The audit checks scoped self-exclusion, shared budgeting, snapshot reuse, absence of entity discovery/background threads/direct damage/enemy lifecycle calls, helper access, branch targets, and placement of the new step outside enumerator try/finally regions. Modified branch encodings are widened before writing. Fresh host decompilation contains no control-flow/stack error markers.

No serialized layout changes (92 types), registry changes (7 methods), assembly-reference additions, resource changes or unrelated original-field changes were reported. DLL and UI rebuild byte-for-byte.

Preservation hashes match Fix29 (22 files), order 1 (22), order 2 (23), order 3 (342), order 4 (402), order 5 (472) and order 6 (521). Existing model files and installed Fix29 DLL/UI remain unchanged. Game/editor stayed closed. No save, installation, publication or release-package operation was performed.

## Deliverables and reproduction

- Candidate: `Candidate/WarSkylinesII.dll` and matching `Candidate/WarSkylinesII.mjs`.
- Core: `Source/GroundPlayerAttackController.cs`.
- Native bridge: `Source/GroundPlayerOrdersNative.cs`.
- Existing selection/terrain integration: `Source/GroundCommandState.cs`, `Source/GroundCommandsNative.cs`, `Source/GroundSurfaceDriver.cs`.
- UI: `UI/GroundCommands.js`, `Build_Player_Attack_UI.py`.
- Build/integration: `BUILD_WORK_ORDER_7.ps1`, `Patcher/Program.cs`, `IntegrityAudit/Program.cs`.
- Tests: `PlayerOrderTests`, existing suites and `UI/GroundCommandTests.cjs`.
- Evidence: `Investigation/WORK_ORDER_7_CHECKS.json`, `player-order-results.json`, `Investigation/ground-command-ui-results.json`, `Investigation/integrity-workorder7.json`, `Investigation/PLAYER_NATIVE_DECOMPILE.json` and `Investigation/DELIVERY_VERIFICATION_WORK_ORDER_7.json`.

Build with `BUILD_WORK_ORDER_7.ps1`, run `Run_Work_Order_7_Checks.py`, rebuild with `-Output Rebuilt/WarSkylinesII.dll`, then run `Verify_Work_Order_7_Delivery.py`. The build emits both DLL and matching UI. Historical reports/build scripts remain for traceability and are not the current build route.

## Remaining native verification

CS2 editor/game testing was not performed. Actual UI/input behavior, roads/bridges/slopes/building snapshot changes, native civilian traffic interaction, path responsiveness, vehicle pose/animation/effects, save/load, unload and frame performance remain unverified. The military separation tests do not establish native civilian-traffic avoidance. The conservative footprint and bounded four-position search can report no usable approach even where a different strategy might succeed. Movement pauses for short-corridor validation and uses turn-in-place simplification; actual smoothness must be assessed in-game.

No real-world model-scale or armor-data accuracy claim was added. Offline numeric and simulation passes do not establish release readiness. This is the completed offline work-order-7 candidate, not a tested native release. **Work order 8, its courtroom review and release-candidate preparation have not started.**
