# Work order 5 — player armor research and placement, complete offline

Separate candidate: `Fix34_WorkOrder5`. Date: 2026-11-30.

- DLL SHA256: `AFD79CE78D6D3CB319B7E62C21C6C1630D28D70F342A4F13BBD446CB5DB64686`.
- UI SHA256: `FE00BF631BE05F23401B1530CE3F732C6314B888B17AE9ADBE97D7B7791BB8E1`.

The game/editor stayed closed. Nothing was installed, published or written to a live save. Fix29 remains installed. Fix29 and work orders 1–4 are preserved. Work order 6 has not started.

## Implemented

The existing Acquisitions > Offense page now contains an armored-unit research branch and placement controls. It uses these exact enemy-wave models:

| Unit | Requires | Research cost, hard difficulty | Research time before settings modifiers | Placement cost |
|---|---|---:|---:|---:|
| BTR-82A | None | 90,000 | 4 game hours | 45,000 |
| T-90A | BTR-82A | 220,000 | 8 game hours | 110,000 |
| M1A2 Abrams | T-90A | 300,000 | 10 game hours | 150,000 |

Existing difficulty, procurement-discount, research-time and unlimited-economy rules apply through the existing city research path. Research uses the current shared project slot; it does not add a separate overlapping queue. The last three positive acquisition bits are assigned without renumbering old unlocks. All runtime mask gates preserve them, including save deserialization, UI state, acquisition and debug wipe.

Unlocked units can be purchased and placed through the existing ground tool: model preview, valid/blocked tint, terrain/occupancy/slope/map/road checks, rotation, right-click/Escape cancellation and deletion. Clicking PLACE selects the preview; it does not charge or immediately spawn a unit. The same `GroundDefense` binding handles new kinds 4–6 and removal kind 0. No extra binding or polling system was added.

Limits are 3 of each type, 6 player armored units overall, within the existing 12 shared ground-unit save/placement slots. UI checks are mirrored by native checks. Backend unlock, funds and site validation remain authoritative. Conservative placement radii include the existing models' barrel extents: BTR 4.58 m, T-90 6.90 m, Abrams 6.67 m. The placement footprint marker uses the same catalog radius.

Placement creates a Defender-team unit using the existing registered models, weapon definitions, ammunition logic, armor profiles, damage and destruction systems. Main hull/turret/track fitting follows the corresponding enemy class; BTR wheel hitboxes are retained. The T-90 keeps its finite guided-round pool and existing paid resupply path. Existing cannon/autocannon ammunition behavior is preserved rather than inventing a new shell inventory.

These units defend their placed positions against hostile wave vehicles through the existing armor-aware director. They are not inserted into the enemy wave, city-approach planner or two-hour enemy retreat membership. Selection circles, player movement and attack orders are not part of this order.

## Purchase, cancellation and persistence

New armored purchases use a shared transaction helper called by the actual native placement path. Validation precedes creation; creation precedes the atomic funds charge. A funds race removes the unpaid unit. Post-charge failure removes the unit and refunds the purchase; compensation steps run independently so a cleanup exception cannot skip the refund attempt. A reserved-ID cleanup also covers late weapon/armor registration failures before the legacy factory returns. Compensation persistence remains best effort if the underlying game storage or economy service itself fails.

The existing tool's cancellation/input guards and deletion path are retained. Cancellation never reaches purchase; deletion persists removal and gives no refund, matching existing ground defenses. The existing create/charge/persist paths are reused without an installer or automatic deployment.

Ground record kinds 4–6 are accepted by the existing position/rotation/health/reload record validator. Armor snapshots accept the new kinds; T-90 guided ammunition snapshots use kind 5 and capacity 4. Existing save buffers, serializers and component field layouts remain unchanged. Original record kinds and unlock bits retain their meanings.

The binary layout is unchanged, but older mod versions do not understand the new kinds/unlock bits. After future testing, roll back using the earlier copied save if you need to return to Fix29; do not assume an older build preserves newly saved player-unit data. No save was opened or changed during this work.

## Offline evidence

**751 checks passed:** previous 678, plus 50 actual-candidate player-unit/purchase checks and 23 frontend checks. Breakdown: 663 actual-DLL pure-core checks, 23 actual-candidate UI source/render-tree checks and 65 inherited source fixtures. The complete UI candidate also passes `node --check`.

New checks cover exact model/kind/bit mappings, prerequisites, locked/unlimited restrictions, funds, shared/per-type caps, model/weapon/team parity, new armor snapshot capture/restore, finite T-90 missile restoration, one charge per successful placement, cancellation/invalid placement, model failure, funds races, persistence refunds and independent refund compensation. Actual offline simulations show the BTR autocannon, Abrams cannon and T-90 cannon/guided configuration engaging enemy armor and applying existing damage while remaining outside enemy movement/retreat membership.

UI checks exercise unlock/prerequisite/busy/affordability/cap/readiness states, the real difficulty and procurement cost calculation, research and placement callbacks, removal, toolbar labels and integration into the shipped module. UI costs, identifiers, bits, dependencies, models and hours are compared against the catalog emitted by the actual candidate DLL. These are functional render-tree checks, not screenshots from CS2.

The metadata/IL audit checks catalog dispatch, transaction use, factory armor/fitting, existing registry registration, placement binding reuse, tool footprint mapping, ammunition registration and preservation of new research bits. There are no remaining old 28-bit mask gates, illegal helper private accesses, invalid branches, added assembly references, resource changes, serialized field/layout changes (92 types) or type-registry changes (7 methods). Save-kind mapping is called only by the existing record/snapshot capture/restore sites; it does not alter vehicle visual classification.

Both DLL and UI rebuild byte-for-byte. Preservation hashes match Fix29 (22 recorded files), order 1 (22), order 2 (23), order 3 (342) and order 4 (402). Installed DLL/UI hashes remain Fix29's. Existing model files match prior verification; the T-90 also matches the preserved Fix29 package. See `Investigation/DELIVERY_VERIFICATION_WORK_ORDER_5.json`.

## Files and loading

- Runtime catalog/transaction/configuration: `Source/PlayerArmorCatalog.cs`.
- Native placement, profile registration, limits, fitting and cleanup: `Source/GroundPlayerArmorNative.cs`.
- Existing T-90 guided-ammunition integration: `Source/GroundPlayerArmorAmmo.cs`.
- Target-value cost mapping: `Source/GroundTargetNative.cs`.
- Integration/audit: `Patcher/Program.cs`, `IntegrityAudit/Program.cs`.
- Frontend: `UI/PlayerArmor.js`, `Build_Player_Armor_UI.py`, `Candidate/WarSkylinesII.mjs`.
- Tests: `PlayerArmorTests`, `UI/PlayerArmorTests.cjs`, `Run_Work_Order_5_Checks.py`.

There are no new model/texture/audio assets, entity-discovery loops, navigation requests, planner jobs, background threads or polling feeds. The frontend subscribes to the existing GroundState binding. Cap/count checks inspect at most the existing 12 deployed ground units. Model loading occurs through the existing preview/placement path, and the existing military research service owns timing and payment. Native loading/frame costs are not measured.

Reproduce with `BUILD_WORK_ORDER_5.ps1`, then `Run_Work_Order_5_Checks.py`. Build again with `-Output Rebuilt/WarSkylinesII.dll` and run `Verify_Work_Order_5_Delivery.py`. The build emits both DLL and matching UI. It needs the existing SDK/game reference assemblies and Python; the UI source baseline is included in `Baseline`. Historical reports and one-shot integration scripts are not the current build instructions.

## Remaining native verification / next order

Actual CS2 UI appearance, click/raycast handling, preview tint/rotation/cancellation, model animation/materials, native funds/persistence service failures, full city save/reload, deletion/destruction visuals and native performance remain unverified because the game/editor stayed closed. Core snapshots and save integration wiring passed offline checks; that is not a completed native save/load test. Existing model scale and real-world armor accuracy were not revalidated or changed.

No installation/publication package was prepared for this unfinished series. Deliverables are the separate candidate DLL/UI, source, scripts and evidence in this folder. **Stop before work order 6.**
