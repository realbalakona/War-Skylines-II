# Fix53: artillery effects and vehicle suspension feel (local build, 2026-12-02)

Built on the PC from the Fix52 source project (copied to `Fix53_ArtilleryEffects`; Fix52 left untouched).
Presentation only: no simulation, damage, targeting, ballistics or navigation code was changed.

Candidate `WarSkylinesII.dll` SHA256: `861528D7B56DA3CE2C2482E25BA642FA05DD539FD9B645CEC880DCBCDB970A27`

## What changed

| Area | Before | Fix53 |
|---|---|---|
| Howitzer firing | 12 small dust puffs at turret height | Muzzle fireball, smoke ball pushed down the bore, a ring of blast dust thrown out along the ground under and ahead of the muzzle (stronger forward), dust lifted all round the hull, and grit thrown out that falls back under gravity |
| Tank main gun firing | Flash and smoke only | Same plus a smaller blast-dust ring in front of the tank and a short muzzle fireball |
| Howitzer shell tracer | 0.35 s thin trail, removed at impact | Brighter, wider tapered tracer with a 1.1 s trail; it is moved to the impact point and kept until the trail fades, so the streak visibly reaches the target. Faint smoke puffs every 12 m mark the whole arc for a few seconds |
| Howitzer shell impact | 18 dust puffs and a small flash (plus the existing explosion sprite) | Fireball, 28 dirt and debris pieces thrown out ballistically (each lives its exact flight time back to the ground), a 24-puff ground blast ring, and a rising smoke column that lingers for 6-9 s. The existing explosion sprite and impact consequences are unchanged |
| Vehicle hull | Rigid, follows the simulation pose exactly | Drawn hull rides a damped spring (1.5 Hz, damping 0.38): nose dips when braking and lifts when accelerating, the body rolls out of turns, and gun recoil rocks it (howitzer strongest, tank gun medium, autocannon slight). Tilt is capped at about 2.9 degrees |

Physics notes: shells already flew on true ballistic arcs (gravity and drag) and still do. Debris, grit and dust use real gravity
(9.81 m/s2) and air drag. The suspension is a spring-damper driven by the vehicle's measured acceleration, turn rate and recoil.
Vehicle driving itself stays on the scripted steering model (not Unity rigid-body physics), so navigation, collisions and the
offline navigation checks are unaffected.

Budgets: shared emitters per battle are capped (dust 1200, smoke 500, fire 300, debris 700, trail 800 particles); when a cap is
reached new particles are dropped, never the game frame.

## Checks (Run_Fix52_Checks.py on this build)

- All suites pass with the same counts as Fix52, except:
  - NavigationOutcomeTests 3/4: the same pre-existing failure as Fix52 (five-vehicle L-road wave does not arrive within 600 s).
  - EquivalenceWithFix51: 61 unreviewed differences, all in the changed presentation members
    (`GroundVehicleVisual` suspension/Kick/ApplyPose, `UnityGroundPresenter` effects and ProjectileMoved/Removed/SetPaused/OnDestroy,
    `GroundInvasionSystem.Fired`). This check exists to prove the Fix52 source conversion; a feature build is expected to differ.

## Rebuild b: arrival release fix and build-script fix (2026-12-02)

Candidate `WarSkylinesII.dll` SHA256: `D198161F6AE016FE722799E1CB19525006405FEC774A6280F74579454D29770C`

- `GroundArrivalDriver.PlanArrival`: after `ReleaseAfterFailures` (4) failed arrival plans, the slot is no longer `Managed`, so the
  vehicle returns to ordinary route following instead of waiting forever (cloud diagnosis; cloud reported 0/120 failures).
- `BUILD_FIX52.ps1`: `Sha` now uses `Get-FileHash -LiteralPath`, so the relative `Baseline\WarSkylinesII.dll` resolves against the
  PowerShell location (verified by building with the .NET process directory set to %TEMP%).
- On this PC NavigationOutcomeTests still fails: 3 passes in 40 runs. The local failure is a different case. Unit 100001 stalls in
  the L-road corridor at (53.7, 81.2), 46 m from the objective, i.e. outside the 35 m arrival ring, so the arrival driver never
  manages it and the new release never fires. Every repath from that point to the objective (100, 80) fails with
  `SearchRegionsExhausted` (62 requests, 0 applied over 600 s), so the unit stays `AttackBlocked` ("Approach blocked; retrying").
  The other four units reach their slots by t=120 s. Needs a follow-up in GroundMotionDriver/GroundTravelRoute search from a
  stalled corridor position.
- Full checks: same as above, EquivalenceWithFix51 now lists 64 differences (61 presentation + 3 for the arrival fix:
  `GroundArrivalDriver.ReleaseAfterFailures`, `PlanArrival`, and the type metadata).

## Rebuild c: corridor-centre repath origin (2026-12-02)

Candidate `WarSkylinesII.dll` SHA256: `0EA2CCC38260B13251F0450A2CA9A005172A4659A51B41672815715BD0FE478E`

- `GroundMotionDriver.Search`: adds the middle of the passable span across (and along) the hull as an extra search origin, with
  shorter steps off a wall when the straight segment to the centre is blocked. This fixes the stall from rebuild b: a vehicle
  pressed against a corridor edge could not start a grid search (`SearchRegionsExhausted`, 0 expansions). The edited file
  matches the cloud copy byte for byte (SHA256 639FBAF0...6C9580).
- NavigationOutcomeTests on this PC: **40/40 passes** (the wave arrives at t=116 s).
- Full checks: 1109 checks, every suite passes; only EquivalenceWithFix51 lists differences, 71 in total
  (61 presentation, 3 arrival release, 7 for the corridor-centre origin: `CentreStep`, `CentreSteps`, `CentreFractions`,
  `Centred`, `Search`, the static constructor and type metadata).

## In game, please check

- Fire a howitzer battery: dust ring at the gun, smoke ball, the hull rocking back, a tracer you can follow to the target,
  and an explosion with flying dirt and a smoke column.
- Watch tanks brake, accelerate and turn: small pitch and roll, no jitter, no sinking into the ground.
- Large fight: frame time should stay close to Fix52.
