# Work order 4 — artillery and escort behavior, complete offline

Date: 2026-11-30. Separate candidate: `Fix33_WorkOrder4/Candidate/WarSkylinesII.dll`.

SHA256: `04029D8E9D8A6620B4B482CD2108D5939ED0F68A3E8F120C8415DACF24308790`.

Fix29 remains installed. This candidate is **not installed or published**. The game and Unity editor remained closed. Work order 5 has not started.

## Implemented

**Artillery.** Native fallback groups now activate their combat behavior after deployment. The previous staging-only path remains safe before activation and in the existing staging regression fixtures. All three existing howitzers use a distinct appended ArtilleryShell category: unguided, gravity-affected HE rounds, controlled high-arc aiming, finite ammunition, individual reloads, recoil, muzzle flash/smoke, shell flight and impact events. They do not receive an invented machine gun or missile launcher.

| Model | HE caliber represented | Starting game ammunition | Reload in simulation seconds |
|---|---|---|---|
| 2S19 Msta-S | 152 mm | 24 | 8 |
| 2S43 Malva | 152 mm | 18 | 10 |
| PzH 2000 | 155 mm | 30 | 6 |

These ammunition, reload, velocity and protection values are **gameplay tuning**, not verified service capacities or real fire-control data. There is no automatic resupply in this order. Depleted howitzers hold until destruction or the existing retreat.

Targets must be valid, damage-eligible player buildings/defenses or stationary player ground defenses, 180–1,600 m away. Civilian cars and moving targets are excluded from bombardment. Existing city-damage permission and authoritative native targetability are respected. Ranking reuses the current threat/value facts, including radar/AT priorities, with commitment stability and shared-target penalties.

The existing controller animates aiming and recoil; the existing projectile simulation handles flight, swept collision and impact. A dedicated analytic high-arc solution applies only to marked artillery definitions; ordinary weapons keep their original intercept solver. The existing armor, fire, ammunition-cookoff, destruction and native building-impact systems remain in use. Howitzers receive light gameplay protection instead of the unknown-heavy-model MBT fallback. Their conservative model-bounds collision representation from order 3 remains a simplification.

**Firing safety.** Aiming alone cannot authorize a shot. A shared-budget job validates the actual aligned muzzle's curved path against terrain, buildings and vehicles. Segment sweep radius includes a curvature margin. Authorization is short-lived, tied to target/muzzle position and invalidated by world changes. Ammunition is consumed only when the existing simulation accepts a projectile; a full projectile pool does not consume a shell. Impossible elevation and blocked trajectories back off and allow alternative targets.

**Presentation reuse.** The new shell category uses the existing shell mesh/tracer, muzzle/explosion effects and shell impact consequence route. It explicitly avoids the missile/default and autocannon-size fallback. Sound reuses the existing cached `M1A2Abrams_TankShell.wav` as a placeholder heavy-gun report; no authentic new artillery recording is claimed or loaded. Actual native presentation remains untested.

**Escorts.** The M1A2 and BTR retain their existing tank-shell/autocannon, ammunition and armor configurations. They acquire nearby player defensive threats within 200 m of the fixed formation center, rather than attacking civilian city buildings. Obstructed engagements can attempt one of three short, physically checked local intercepts. Each guard remains within 120 m of its deployment position and within the formation boundary. Movement reuses the existing movement/separation checks; generic city-repath/recovery attempts are disabled during these local intercepts. A blocked intercept holds and retries with backoff. Guards stop pursuit when threats depart and remain local if the howitzers are lost.

**Lifecycle.** Existing two-in-game-hour retreat, exit despawn, destruction and cancellation paths are reused. Retreat disarms the battery and cancels combat planning before existing retreat movement runs. Clear, full-group loss, finish and native reset cancel jobs and remove target references. A normal armored wave bypasses the new battery override and retains its existing behavior. Random composition stays 3–6 howitzers plus the tank and APC, with all three howitzer models represented.

## Efficiency and added checks

- No new model, texture, audio file or per-frame asset discovery was introduced. Order 3's fallback metadata/preflight and model loading remain unchanged. Shell sound shares the existing clip cache.
- One resumable target scan is scheduled per battery, normally every two simulation seconds; at most 4,096 rotating site entries and 256 current player AT entries are inspected per native pass. A 24-entry shortlist is kept; scores are calculated once per offered candidate rather than repeatedly querying facts during insertion. Larger cities may take multiple passes to expose a target.
- Trajectory validation yields per sweep, at most 160 segments per job. It runs when a loaded gun is aligned, not every physics tick. Failed targets have an eight-second rejection window; failed arc/intercept work has retry delays. Intercepts have three candidates, bounded segment checks and a 20-second movement limit.
- Artillery planning is pumped through the existing cooperative 2 ms render-frame budget, before optional road refresh so it is not starved by rebuilding. It adds no background Unity/ECS access or road graph rebuild.
- Target existence/position is refreshed at four checks per simulation second per member. Escort line checks are cached for 0.25 seconds or refreshed after relevant movement. Firing kinematic objects are reused. Formation size remains bounded at eight.
- Ordinary controller, collision, final deployment and native terrain/asset primitives retain their existing costs. The cooperative allowance is **not** a hard whole-frame cap. No native frame-performance measurement was made.

## Verification

**678 offline checks passed:** the previous 620 plus 58 actual-candidate artillery/escort checks. Breakdown: 613 actual-DLL pure-core checks and 65 source fixtures. The exact tested hash is recorded in `Investigation/WORK_ORDER_4_CHECKS.json` and `artillery-combat-results.json`.

The new scenarios cover dedicated shell profiles, high-arc arrival, ordinary-solver equivalence, eligibility/minimum and maximum range, moving/car/team rejection, actual projectile hits, numeric elevation/recoil/muzzle-effect frames, ammunition and reloads, exhaustion/cookoff eligibility, collision-blocked arcs, target removal, howitzer and full-group losses, pause, clear, shared-budget exhaustion, projectile-pool limits, world revision, radar priority reuse and impossible-elevation backoff. They also cover actual escort firing/damage, local interception, leash enforcement, abandoning departed threats, the maximum six-howitzer group, alternative targets after blockage, two-hour retreat, survivor exit despawn and final cleanup.

The metadata/IL audit checks artillery/native dispatch, shot tagging, accepted-shot ammunition accounting, shared scheduling, reset/clear/finish hooks and the unchanged ordinary solver path. No illegal helper private access, invalid branch targets, added assembly references, donor leaks, resource changes, serialized layout changes (92 types) or registry changes (7 methods) were found. Original weapon enum values remain unchanged; ArtilleryShell is appended at value 6.

A second build matches byte-for-byte. Preservation fingerprints match all recorded files: Fix29 22, order 1 22, order 2 23, and the complete captured order-3 candidate 342. The installed DLL remains Fix29 SHA256 `07C37A60E767B6920568A1C8D909F9DA9F309C0F6E7238344A60B7F69FA138E2`. See `Investigation/DELIVERY_VERIFICATION_WORK_ORDER_4.json`.

## Files and reproduction

- New runtime source: `Source/ArtilleryWeapons.cs`, `Source/ArtilleryCombat.cs`, `Source/GroundArtilleryCombatNative.cs`.
- Integration changes: `Source/GroundArtilleryNative.cs`, `Source/GroundArrivalDriver.cs`, `Source/GroundIncrementalNative.cs`, `Patcher/Program.cs` and `IntegrityAudit/Program.cs`.
- New checks: `ArtilleryCombatTests/Program.cs`, `Run_Work_Order_4_Checks.py`, `Verify_Work_Order_4_Delivery.py`.
- Build: `BUILD_WORK_ORDER_4.ps1`; then run `Run_Work_Order_4_Checks.py`. Build again with `-Output Rebuilt/WarSkylinesII.dll`, then run `Verify_Work_Order_4_Delivery.py`. Matching SDK/game reference assemblies are required. Local formatting tooling does not participate in runtime.

Inherited reports are historical context. This report, current `VALIDATION.json`, hashed work-order-4 checks and delivery verification describe the new candidate.

## Remaining native checks and deliberate limits

The editor/game was not launched. Actual model aiming axes/traverse, recoil attachment, shell visibility, muzzle effects, reused audio, native building damage/visual destruction, terrain placement, automatic waves, performance and full native retreat still need a copied-save playtest. Offline numeric frames are not rendered animation proof. No guarantee of lag-free native behavior or release readiness is made.

This is a simplified game artillery implementation: no real ballistic tables, full fire-control simulation, new custom effects, automatic resupply or newly implemented vehicle blast-fragment system. Vehicle hits use the existing direct-hit armor system; native site consequences use the existing shell-impact bridge. The conservative howitzer hitbox/protection profiles are not verified detailed armor maps. Local intercepts deliberately hold when none of their three safe connectors works rather than launch a broad city-route search.

No player research, purchases, placement changes, selection circles, player attack commands, installation or publication was added. **Stop here; work order 5 requires the user's next instruction.**
