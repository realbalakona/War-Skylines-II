# Work order 3 — artillery fallback deployment, complete offline

Candidate: `Candidate/WarSkylinesII.dll`.
SHA256: `9A4FF66B5C6BE072CE53D540146B0C575A8B542E4E18CB6184B3A21E814D48D6`.

Fix29 remains installed. This candidate is not installed or published. Cities: Skylines II and Unity remained closed. Work order 4 has not started.

## Implemented

- A failed normal armored placement/corridor search can attempt a stationary artillery fallback. It does not replace a successful normal wave, require a road connection into the city, or relax water, slope, occupancy, separation or map-boundary checks.
- User-selected composition: a random **3–6 howitzers, plus one M1A2 tank and one BTR82A APC escort**, totaling 5–8 vehicles. Every group includes 2S19 Msta-S, 2S43 Malva and PzH 2000; extra howitzers reuse those models. No Archer asset was found or invented. Existing meshes and textures are reused unchanged.
- Fallback candidates: at most 24 areas (three lanes on each cardinal side, two distance offsets). Each member must lie in the 180–1,600 m gameplay staging envelope, clear every city/protected-defense position by at least the minimum distance, and pass its own native footprint sample. This is a provisional staging envelope, not a verified artillery engagement range.
- Safety clearance comes from each model's actual metadata bounds relative to its origin, including forward barrel extent, plus 0.5 m. Formation spacing accommodates the largest radius. No partial group is published or created if one placement fails.
- Planning is resumable under the existing shared cooperative 2 ms allowance and remaining whole-search limits (250,000 primitives / 300 ms accumulated active search work). Fallback itself caps 60,000 primitives. Search state persists across updates. Failed/cancelled attempts retain the existing single-session and 30 simulation-second failure-cooldown behavior.
- Fresh city/defense snapshots are captured for fallback and checked for revision changes through metadata reading and placement. Deployment repeats terrain, height, separation, composition, cancellation and revision checks before any model factory runs.
- Native model selection supports all five fallback models without altering normal heavy/light selection. Both armor-selection branches pass through the override. The final audit caught and corrected a potential branch bypass in this hook.
- Group creation is transactional: created identities are tracked before each factory call; failure or mid-creation cancellation removes partial simulation units, restores Ready state and lets native session cleanup remove associated visuals.
- A staging role prevents these vehicles from acquiring targets, firing or roaming toward the city. Existing raid retirement/retreat infrastructure remains in place. **Artillery weapons, bombardment, escort defense behavior and model-specific armor refinement belong to work order 4 and are deliberately not implemented here.** The UI completion message states that behavior is pending.

## Offline verification

**620 checks passed: 555 actual-candidate DLL pure-core checks and 65 inherited source fixtures.** This includes all 581 earlier checks plus 39 new fallback checks. See `Investigation/WORK_ORDER_3_CHECKS.json` and `artillery-results.json` for the exact tested candidate hash and results.

New coverage includes all random counts; all three model types plus escorts; complete safe formations; full-clearance separation; sampled height; water/slope/occupied/unknown rejection; map edges and protected assets; work exhaustion; disposal; stale revisions; incomplete compositions; a safe disconnected artillery site with zero route requests; actual deployment, staging and clearing; duplicate-commit rejection; fresh placement failure; stale commit; factory-failure rollback; and cancellation before/during creation. An actual DLL raid simulation confirms the group holds position without firing during the tested pre-retreat interval.

The metadata/IL audit confirms the fallback and model-factory hooks, both model-selection branches, main-thread scheduling, existing native hooks, unchanged serialized layouts (92 types), registries (7 methods), references/resources, valid branch targets and no illegal private helper access. This inspects integration; it does not execute Unity model loading.

The clean source rebuild is byte-identical. Fingerprints confirm 22 Fix29 files, 22 work-order-1 files and 23 work-order-2 files remain unchanged. The installed DLL still has Fix29 SHA256 `07C37A60E767B6920568A1C8D909F9DA9F309C0F6E7238344A60B7F69FA138E2`. See `Investigation/DELIVERY_VERIFICATION.json` for hashes, model metadata and final closed-process check.

## Added loading and checks

| Operation | Frequency and bound | Purpose |
|---|---|---|
| Asset presence | Five required files for each of five model types, only on fallback | Fail clearly before factories if assets are missing |
| Bounds metadata | Five small model JSON reads per fallback attempt; yield between models | Conservative real mesh clearance and simple staging hitbox |
| Composition | Once per fallback attempt, 5–8 members | Random 3–6 howitzers plus both escorts |
| Snapshot | One fresh bounded city/defense copy, yielding per item | Avoid stale placement around changed assets |
| Placement | At most 24 areas, 5–8 footprints each; shared work limits | Validate the complete group without a city route |
| Final commit | Fresh safety checks, then at most eight factories | Prevent stale or partial deployment |
| Cleanup | Failed/cancelled commit and existing clear/reset paths | Remove all partial units and visuals |

No full mesh/texture assets are loaded during site search. Existing model factories load them only after a complete plan validates. There is no new thread, graph rebuild, per-frame metadata load, automatic asset generation or paid processing.

## Limits and next work

- The budget is cooperative. Individual filesystem/native sampling calls, final fresh-placement checks, Unity model/texture creation and event binding are indivisible or outside the geometry allowance. Offline tests cannot establish native frame spikes or first-load cost for 5–8 models.
- Global search cancellation or exhaustion stops safely; it does not force unvalidated artillery spawning. Fallback may also exhaust the remaining whole-search allowance, miss land outside its candidate set, or fail when no safe complete site exists. Failure does not prove the entire map is unusable.
- Actual native model loading/rendering, terrain placement on Rockcreek, automatic retries, city switches and visual destruction/cleanup remain untested in-game. Pure-core rollback and native cleanup wiring passed their respective checks; visual disposal itself was not executed.
- Unknown howitzer weapon/armor defaults are not a finished combat configuration. They are inert staging units in this work order; no claim of correct shell type, range, firing animation or escort combat is made.
- No install, publication, live-save change, editor launch or work-order-4 implementation occurred.

Reproduce with `BUILD_WORK_ORDER_3.ps1`, `Run_Work_Order_3_Checks.py`, a second build to `Rebuilt/WarSkylinesII.dll`, then `Verify_Work_Order_3_Delivery.py`. Build/test tools and the same game reference assemblies are required. Inherited reports/scripts are historical context; this report and the current hashed check records own work-order-3 status.
