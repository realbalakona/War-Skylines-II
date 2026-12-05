# Work order 6 - unit selection and formation indicators

Completed offline on 2026-11-30 in the separate `Fix35_WorkOrder6` candidate. Stop before work order 7.

DLL SHA256: `6102B841A5EDACB0C13356A586329A2B2740D5E21DD7186FF239095303448639`  
UI SHA256: `3DD9547B3A89216BC4AD5F530C06693BC57C3A0D9FB02624195187ABB0290F9A`

## Implemented

- Stable runtime formation identity and an enclosing ground circle based on all surviving wave members and their footprints. Artillery formations include howitzers and escorts. Movement and leader loss retain identity; a new wave receives a new identity.
- Explicit SELECT ARMORED UNIT mode in ground operations and armored acquisitions, plus a compact active-tool toolbar. Select a placed friendly BTR-82A, T-90A or Abrams, then click inside the enemy formation circle to record an order.
- Blue selection indicator, red enemy indicator and amber assigned-formation/connector indicators. Indicators are non-targetable renderers, with no physics collider or damageable entity.
- Per-unit order replacement, selected-order cancellation, and Escape/right-click exit. Exiting deselects and retains issued orders. Re-enter selection and select the unit to view/cancel its order.
- Removed/destroyed friendly units and expired formations lose their orders. City/session/reset/unload cleanup disposes indicator objects/materials and clears runtime command state. Formation IDs are not reused after reset.
- Existing UI-focus, mouse-over-UI, tool permission, raycast and activation-delay guards run before command clicks. Selection branches return before site validation, purchase or deletion. Activating placement or demolition leaves command mode.

This order records and displays intent only. It does not route, move, aim or fire units in response to an order. Existing stationary automatic defense remains active. Work order 7 execution has not started. Orders and selection are session-only, not a new saved command format; existing placed-unit persistence is unchanged.

## Scope and efficiency

The current wave controller has one active formation at a time, so native rendering draws one enclosing enemy circle, one optional selected-unit circle and one optional order connector. The reusable core supports up to eight groups, twelve friendly slots and 256 members per group. These bounds do not add simultaneous waves.

The existing GroundState feed refreshes every 0.25 real seconds; no new polling/binding/system was added. Clicks refresh the small snapshot from already tracked units. There is no entity-discovery query, route request, graph rebuild, new model/texture/audio loading, background thread or collider creation in command code. Selection skips model-preview loading.

Indicator drawing uses the existing shared frame planning budget and charges elapsed work. With no visible group/selection, it skips terrain access. At most two 97-point circles and a two-point connector sample the existing terrain/water surface adapter per drawing update. It does not perform occupancy or route sampling. Expired indicators hide before the budget gate. The budget is cooperative: an individual native terrain/job-completion call cannot be preempted and actual frame cost is unmeasured. Indicator creation/render errors log once, dispose indicators and disable selection until reset rather than allowing invisible commands.

## Verification

**804 offline checks passed**: the previous 751 plus 38 actual-candidate command-state checks and 15 frontend checks. Overall breakdown is 701 actual-DLL core checks, 38 frontend source/render-tree checks and 65 inherited fixtures. UI syntax and the separate metadata/integration audit also passed; they are not counted as gameplay tests.

New checks cover enclosing member/clearance bounds; movement and leader-loss identity; full artillery/escort membership; invalid and duplicate inputs; bounded work; selected-unit identity; per-unit order replacement/cancellation; UI/other-tool gates; reset/deletion cleanup; string IDs in the UI; existing trigger dispatch; visible stage-six limitations; and no simulation mutation from recording an order. The existing spawn, shared scheduler, road/offroad, targeting, artillery, purchase, save-snapshot and arrival suites still pass.

The actual DLL audit confirms the command input branch follows the existing UI/raycast guards and returns before purchase, native request/feed/reset hooks exist, indicator work uses the shared budget, and command helpers contain no route/discovery/movement/combat calls. It reports no illegal helper access, invalid branches, new assembly references, changed resources or changed serialized layouts (92 types)/registry methods (7).

Both DLL and UI rebuild byte-for-byte. Preservation snapshots match Fix29 (22 files), order 1 (22), order 2 (23), order 3 (342), order 4 (402) and order 5 (472). Installed DLL/UI remain Fix29; existing model files are unchanged. No game/editor was launched, installation or publication performed, or live save edited.

## Evidence and reproduction

- `Source/GroundCommandState.cs`: bounded identity, selection and order store.
- `Source/GroundCommandsNative.cs`: tracked snapshots, native input, lifecycle and indicators.
- `UI/GroundCommands.js`, `Build_Ground_Commands_UI.py`: frontend additions using existing bindings.
- `Patcher/Program.cs`, `IntegrityAudit/Program.cs`: native integration and metadata checks.
- `GroundCommandTests`, `UI/GroundCommandTests.cjs`: focused executable tests.
- `Investigation/WORK_ORDER_6_CHECKS.json`: full test summary.
- `ground-command-results.json`, `Investigation/ground-command-ui-results.json`: focused results tied to candidate hashes.
- `Investigation/integrity-workorder6.json`: actual DLL audit.
- `Investigation/DELIVERY_VERIFICATION_WORK_ORDER_6.json`: preservation, installed-file and repeat-build verification.

Build with `BUILD_WORK_ORDER_6.ps1`; run `Run_Work_Order_6_Checks.py`. Build again with `-Output Rebuilt/WarSkylinesII.dll`, then run `Verify_Work_Order_6_Delivery.py`. Builds emit matching DLL and UI. Historical build scripts/reports remain for traceability; use the work-order-6 instructions for this candidate.

## Native tests still required

Actual CS2 indicator visibility/shader colors, terrain/bridge projection, UI layout, paused-world interaction, input/raycast/tool switching, city unload, lifecycle behavior and frame cost have not been tested in the editor/game. Offline control render trees and IL checks cannot establish those outcomes. Existing scale/model realism and native weapon presentation were not revalidated in this order.

Deliverables are `Candidate/WarSkylinesII.dll`, `Candidate/WarSkylinesII.mjs`, source, scripts and evidence in this folder. No release/install package was prepared for this unfinished series. **Work order 6 is complete offline; wait for the user's instruction before work order 7.**
