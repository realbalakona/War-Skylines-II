# Work order1 — complete offline

Implemented only the12-candidate placement stage in Fix30_WorkOrder1. Fix29 sources, patcher and runtime DLL remain byte-for-byte preserved; Fix29 remains installed. No installation, publication, game launch, game interaction or save modification was performed. The game was already running; it was left untouched rather than closing an unsaved city.

## Delivered behavior

- Three stable lane identities on each north/south/east/west side of built-up city bounds, with outside-city buffer. No fixed city-center circle or32-direction outer search remains.
- Public code-level SpawnPlacementSettings: minimum180m, maximum900m, initial outward offset450m, inward step150m, maximum2adjustment rounds after the initial12checks. Four survivors is the goal; fewer than2triggers bounded adjustment; a single safe area remains usable. No new settings UI was added.
- Conservative distance envelope measures city/player-defense positions and includes full formation extent. Actual footprint occupancy checks still use native terrain/building sampling. Distances are relative to recorded asset positions, not an engineering outline of every building.
- Actual terrain/map limits include the entire vehicle footprint; no clamping out-of-map candidates into city. Known finite terrain, water, slope and occupancy rules remain hard constraints.
- Every accepted area has separately spaced validated positions for all requested vehicles, using the largest vehicle clearance. This conservative first implementation uses a line across the side; it can reject narrow irregular areas that a more elaborate formation might fit.
- Overlapping accepted areas are deduplicated; invalid maps/cities/configuration and changing terrain revisions fail explicitly. Cancellation/disposal cannot report success.
- Native search filters placements before copying roads or requesting routes. The old route planner receives only survivors and their validated placement seeds; it cannot wander into unfiltered spawn positions. Bounded one-summary diagnostics record candidate IDs, positions, rounds and rejection reasons.
- Placement work yields through the existing cooperative frame budget. No route calculation is performed by SpawnPlacementFilter itself.

## Verification

559offline checks pass:494actual-DLL pure-core checks and65source fixtures. Includes19new placement cases: city-bound generation/deduplication, full formation/separation, coast, map edge, no dry ground, bounded inward adjustment, player-defense proximity, hard slope/occupancy rejection, revision invalidation, cancellation, empty city and invalid settings. Existing540checks were rerun, including prior repairs, complete L-road deployment/movement and blocked arrivals. Actual assembly audit confirms placement integration and seed handoff, old hooks, serialized layouts/resources and valid helper access. Source rebuild is byte-identical.

## Not started

Work order2 is NOT started. Existing expensive route search, route optimization and city-anchor probing remain after the new filter. No median-route selection, new routing limits, artillery fallback, research units or command UI was added. This stage alone does not establish that the reported five-minute native search is fixed. Existing road refresh still shares/sometimes consumes the geometry budget, and world changes can invalidate a placement snapshot.

Candidate is for review/handoff, not installed or published. Native performance and actual map behavior remain unverified. Next action requires the user's instruction for work order2; stop here.
