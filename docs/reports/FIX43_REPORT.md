# Fix43 continuous spawn search

## Search continuity

Fix42 incremented its general world revision on scheduled object refreshes, even if the building footprints stayed the same. The reported Rockcreek search used up its full restart allowance during these updates.

Fix43 keeps one search cursor from the first placement test through all twelve approach decisions. Formation proposals cannot deploy directly. Manual or automatic waves reach 12/12 before ranking complete routes or evaluating artillery. Player cancellation and city unload still discard their jobs.

## Final verification

The candidate checks current spawn footprints, separation, city clearance, and every route segment on all five unit routes. It uses a separate geometry revision that changes when tracked obstacle footprints change or actual road geometry is published. Ordinary refreshes of identical geometry leave that revision alone. A geometry change during final verification retries the affected proof. If a proposal fails, the planner tries the other completed proposals and then the artillery fallback. The existing immediate spawn check before vehicle creation still runs.

## Artillery

Fallback still prefers 2 km. It separately verifies the current battery footprints, city clearance, target eligibility and range. An optional escort connector can be dropped if it is no longer safe. The battery does not depend on that connector for deployment.

## Offline validation

Tests exercise all twelve approaches under continuous revision changes, genuine geometry changes during final verification, a newly blocked route and newly occupied spawn, and 2 km artillery fallback and revalidation. Installer transaction checks use isolated temporary profiles and simulated process states. No game or editor session was launched for verification. Rockcreek gameplay, current native map refresh timing, and frame performance remain unverified. Fix42 remains installed.
