# Work order2 — complete offline; stop before order3

Candidate SHA256:`A3C53B943EC05B2A68F0A732068A470E6B2BB1E754A4C4FB6572FAC2B8A0D8CA`. Separate revision Fix31_WorkOrder2. Fix29 and work order1 sources/patchers/DLLs are preserved by fingerprint. Fix29 remains installed; this candidate was not installed or published. The game was already running and was left untouched. No game/editor launch, native playtest or save change was performed.

## Implemented

- Work order1's safe placement survivors feed the new selector. Invalid/stale placement snapshots are rejected before route work.
- At most12areas and8bounded endpoint samples per area. Endpoints are outside/near the selected city-edge asset and still subject to terrain checks. One reachability request per eligible area: validated direct corridor first, connected-road fallback, then bounded unweighted terrain-grid fallback. No full road/offroad fastest-route comparison before spawning.
- Road connectivity is copied once from the currently published graph and reused. Search does not wait indefinitely for an in-progress rebuild. Graphs larger than12000nodes skip graph copying and use physical reachability fallback; they are not assumed disconnected. Native road rebuilding receives at most0.5ms of the cooperative allowance while a spawn search is active, preserving time for that search.
- Corridor uses the largest vehicle footprint. Every formation member gets a separately sampled spawn, separation check and safe connector to the shared corridor. Straight separated egress is preserved before merging, and connectors are checked against the other initial vehicle footprints. A failed member rejects the whole proposal; no partial group counts as success.
- Complete proposals are sorted by actual corridor length with deterministic candidate-ID ties. Odd count selects the middle; even count alternates lower/upper middle by wave parity; one valid proposal is usable. If a work limit stops examination early, the median is among completed verified proposals, not untested areas.
- Selector limits:4096total expanded nodes,768per candidate,180000iterator primitives and200ms accumulated active geometry work. Native whole-search wrapper additionally caps250000primitives/300ms accumulated active work, including placement and graph-copy phases. These are cooperative work limits, not hard wall-clock/frame-time guarantees. Partial/unverified work is disposed; only finished current-revision formations may be selected.
- Selected plans require terrain-revision agreement again at actual model commit, in addition to existing fresh placement/separation checks. Models remain created only after complete validation.
- Manual and automatic requests retain their shared single-session entry, queued cancellation, pause behavior and30simulation-second failure cooldown. Failed candidates are not repeatedly searched within an attempt. UI exposes phase/approach/route/sample progress; progress log is bounded to one summary per two real seconds plus completion/rejection summaries.

## Offline verification

581checks pass:516actual-DLL pure-core checks and65source fixtures. Includes22new selector checks,19work order1checks and the full previous540checks. Actual-DLL metadata audit confirms native placement/selector integration, bounded native wrapper, preserved old hooks/layouts/registries/resources, no private helper violations, no added dependency references and valid branches. Source rebuild matches byte-for-byte.

New tests cover median parity, sorting, single approach, complete formation, unsafe endpoints, primitive/expansion limits, cancellation, stale world/placement, failed member and actual stale-commit rejection before model creation. The selected five-unit formation is also committed through the actual DLL and physically reaches separate city approaches in the offline simulation.

Representative synthetic four-area flat scenario:4reachability requests,0expanded nodes,43453iterator steps,14.99ms accumulated core work; lengths160/260/360/460m. This is not a native-frame measurement or a controlled before/after Rockcreek benchmark. Tests use generous CPU allowance for deterministic non-timing behavioral cases; a separate check verifies this flat case also fits the production default limits.

## Limits and handoff

Bounded search may miss a valid winding route or another city endpoint; failure means no route verified under these limits, not proof of geographical disconnection. Oversized road graphs fall back conservatively. Terrain/object/road revision changes can invalidate work and cause a safe cooldown/retry. Existing native terrain primitives, object discovery/cache refresh, model creation, legacy combat/emergency/retreat searches and GC can still add cost outside/inside indivisible primitives. Actual-map spawn success, subsequent city arrival, native cancellation/pause/city-switch behavior and real frame performance remain unverified.

No artillery fallback, escorts, Offense research, unit commands or other later work orders were started. Do not begin work order3 until instructed by the user. No new installer/publication package was created for this unfinished series; Fix29 remains the installed version.
