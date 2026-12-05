# Fix42 battery and friendly placement

## Spawn planning

The artillery fallback prefers a position about 2 km from the city edge. It tests cardinal and diagonal approaches across multiple distance bands, checks complete separated footprints, and requires an eligible target in game range for every gun. Terrain, water, slope and occupancy checks remain active. The artillery engagement range is now 2.4 km in the game to support the preferred staging distance.

Ordinary armored invasions still evaluate all twelve map-edge lanes before choosing a route or using the artillery fallback on a stable snapshot. Long approaches can fit the bounded coarse search grid. When map data changes mid-search, the current search can restart up to three times against new data, including manual searches. The existing shared per-frame planning budget and fresh deployment checks remain in use. Repeated revision changes and genuinely unavailable terrain still fail safely.

## Stationary battery and escorts

The circle is anchored to the original howitzer positions and has a fixed 260 m radius. Howitzers hold their deployment positions. At wave expiry, survivors are removed in place and the normal cooldown starts. Ordinary armored waves retain their existing retreat behavior.

Escorts plan and move together, preserve footprint separation, and remain within the circle. Valid moves follow sampled terrain. In combat, the pair only relocates when the new position increases the number of escorts with usable range and a clear shot. When no such position is available, the escorts hold and retry after a delay.

## Friendly armor placement

Ground Invasion now includes placement buttons for the BTR-82A, T-90A and M1A2 Abrams. These use the existing research, affordability, capacity and placement workflow. Research remains in Acquisitions > Offense.

## Verification scope

Offline checks include open, coastal, hilly, small, island, narrow-bench, diagonal-only and edge-city layouts, a retry after a transient revision and a bounded long-range search. Additional checks exercise the battery lifecycle, escort formation, refusal to shuttle between ineffective firing positions, and actual generated UI buttons. Live map coverage, performance, and native collisions and audio remain playtest checks. The game and editor were kept closed for verification and packaging. Fix41 remains installed.
