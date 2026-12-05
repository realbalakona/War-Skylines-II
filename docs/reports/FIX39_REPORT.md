# Fix39 firing and map-edge spawns

The Rockcreek log from December 1 records three accepted placement areas and zero complete routes. The approach search made one route request and reached its work limit. It also logged one rejected city endpoint. Placement rejected slopes, water and one candidate beyond the old distance limit. Tree and rock props were outside the navigation obstacle checks. The artillery fallback deployed three howitzers and two escorts in 3.43 seconds, including 1.25 seconds for vehicle creation. The first reported firing error followed at 20:07:49.

The firing repair changes the patch to map only enum value loads. The original enum address now flows directly to the constrained label conversion. The compiled-method audit verifies both paths at the site of the reported exception.

Regular waves use twelve lanes distributed along the map bounds with bounded insets for finding driveable ground. The maximum distance from the city has been removed. A validated common route and a connector for each vehicle are required. Long direct routes use checked segments and shared geometry. An expensive candidate has its own work limit so other lanes can be considered. The existing per-frame planning budget remains 2 ms and total search work for long routes can take more frames.

The artillery formation has an 800 m minimum buffer from tracked buildings and defenses, accounting for the unit footprint, and must remain within staging range of its target. Both branches keep water, slope, building and defense clearance. The test suite includes a validated five-vehicle route over 9 km, farther city endpoint probes and rejected near-city artillery placements. It does not test Rockcreek or the Unity firing presentation live.

The existing two-hour retreat clock still starts on deployment. Long drives can run into it, so the offline route test cannot establish arrival before retreat.
