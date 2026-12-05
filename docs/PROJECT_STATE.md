# Current reviewed update — Fix22 completion repairs

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix22_CompletionRepairs`.
Latest complete package: `War_Skylines_II_GROUND_UPDATE_1_5_Reviewed_Fix22.zip`. It supersedes the preserved Fix21 package after completion audit found incomplete installer rollback and large-population candidate expiry. Both are repaired, including battle-clock rebase, bounded closer-candidate admission and invalid-position rejection. Models/textures/audio/UI/native library remain unchanged.

354 actual-DLL behavioral checks,48 controlled source checks,9 isolated Windows installer tests and42 emitted integration contracts pass.92 serialized types and7 registry methods preserve their cumulative metadata/body contracts. All311 packaged/installed runtime files are freshly matched; packaged installer matches the tested script.

Court verdict: original Fix21 required changes; repaired Fix22 has qualified offline approval. Two independent agents supplied original findings/evidence, then hit the workspace spending cap; parent completed repairs and the final judge review. No independent third-agent sign-off or native game certification is claimed. See stage COURT_VERDICT.md and REPORT.md.

KEEP THE GAME CLOSED per latest explicit user choice. Native save/traffic/rendering/FPS tests and the large first-time texture-load profiling remain pending. No native performance gain is claimed. Earlier sources and packages are preserved.

---

# Current reviewed update — Fix21; offline pass complete

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix21_KnownProjectileImpact`.
Latest complete runtime ZIP: `War_Skylines_II_GROUND_UPDATE_1_5_Reviewed_Fix21.zip` (311 runtime files verified). Includes combined Fix15–21 repairs. Models, textures, audio, UI and native library are unchanged. Earlier sources and archives are preserved.

354 actual-DLL behavioral checks,40 controlled source-harness checks and42 emitted integration contracts pass. The final identified routine impact lookup now uses the known projectile directly; external/manual fallback remains unchanged. All21 runtime texture maps were decoded for duplicate analysis; no same-resolution/color-space identical maps were found for exact sharing. Images were not changed.

Latest explicit user choice: KEEP THE GAME CLOSED; FINISH OFFLINE WORK ONLY. Do not launch CS2 unless the user changes this instruction. Native texture-load timing/GPU residency, FPS and gameplay/save/traffic verification remain pending. The large texture-load footprint is not solved by these offline checks. No native performance gain is claimed.

The identified offline code optimization pass is complete. See stage REPORT.md, INSTALLATION_RECORD.json and Verification/package.json. The full ZIP has a prebuilt installer; older full archives remain older versions.

---

# Current reviewed update — Fix20

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix20_RuntimeWorkReduction`.
Complete runtime package: `War_Skylines_II_GROUND_UPDATE_1_5_Reviewed_Fix20.zip` (all311 runtime files verified after packaging). This contains the combined Fix15–20 repairs, including save restoration, armor-face continuation, range prefilter, car geometry reuse, chunked discovery and the remaining runtime work reductions. Existing model, texture, audio, UI and native-library files are unchanged.

345 actual-DLL behavioral checks,40 controlled source-harness checks and42 emitted contracts pass. Earlier sources/packages are preserved. Native game/editor testing and cold texture-load/FPS profiling remain pending; the game was not launched. M1134 texture residency remains approximately452MiB nominal, not measured VRAM. Do not interpret this as a solved native performance problem.

See stage REPORT.md, INSTALLATION_RECORD.json and Verification/package.json. The complete ZIP has its own prebuilt installer and does not require chaining delta ZIPs. Previous full-release archives remain older versions. Sources and reproducible patch tools remain in the local stage.

---

# Current patch — Fix19 chunked car discovery

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix19_ChunkedCarDiscovery`. 337 actual-DLL checks,42 emitted contracts,11 cache harness checks and12 discovery harness checks pass. Full matching-entity copy removed from discovery; metadata still scales with chunk count. Earlier repairs preserved. Game not launched; native traffic/performance testing remains pending. Fix19 is a separate delta ZIP; prior full archives remain unchanged. See stage REPORT.md.

---

# Current patch — Fix18 car geometry preparation

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix18_CarGeometryCache`. 337 actual-DLL checks, 42 emitted contracts and 11 source-harness checks pass. Car native geometry reads are reused per ECS update with live validity guards. Earlier repairs preserved. Game not launched; native traffic/scheduling/performance testing remains pending. Citywide discovery query-copy and other performance work remain outstanding. Fix18 has a separate delta ZIP; full older releases remain unchanged. See stage REPORT.md.

---

# Current patch — Fix17 range prefilter

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix17_RangePrefilter`.337 behavioral checks and42 integration checks pass. Fix15 and Fix16 repairs are preserved. Range prefilter is complete; car-query and other performance work remain pending. Game not launched. See stage REPORT.md and INSTALLATION_RECORD.json. Existing full-release archives remain unchanged; Fix17 is a separate delta package.

---

# Current patch — Fix16 hull-entry armor

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix16_HullEntryArmor`. Both confirmed correctness repairs are installed; 328 behavioral checks and 42 integration contracts pass. Native game testing remains pending. Performance fixes remain outstanding. See stage REPORT.md and INSTALLATION_RECORD.json. Fix14 full archive is unchanged; Fix15/Fix16 have separate delta packages. Game was not launched.

---

# Current patch — Fix15 save restoration

Installed and backed up: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix15_SaveRestoration`. See its REPORT.md. 319 behavioral checks and 42 integration checks pass. Only the first correctness repair is complete; armor-face and performance fixes remain pending. The Fix14 full ZIP remains the prior release; Fix15 has a separate delta ZIP. Game was not launched.

---

# War Skylines II — Ground Update1.5 workspace

Current local update: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix14_ATModelsArmor`. Detailed M1167 and separate M1134 AT models, missile racks, research/placement and shared directional armor/component damage are integrated and installed. The previous Fix13 build is fully backed up.

The exact final SDK-processed DLL passes318 offline checks,42 managed integration contracts,14 UI checks and431 selected IL checks. Official component registration rebuilt90→93 while preserving previous type hashes. See `INTEGRATION_REPORT.md` and `INSTALLATION_RECORD.json` in that stage. Armor protection/compartments are gameplay estimates. Unity license blocked editor testing; native CS2 play testing remains pending. Keep the game closed unless the user changes that instruction.

Latest package: `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix14_ATModelsArmor/War_Skylines_II_GROUND_UPDATE_1_5.zip`. Final/WarSkylinesII.dll is authoritative; Patch/WarSkylinesII.dll is an intermediate checkpoint.

Older factory/M1134 authoring material below is retained unchanged. Historical paths may contain the former `War_Skylines_II_FACTORY_ECONOMY` name. Current root: `%USERPROFILE%\Downloads\War_Skylines_II_GROUND_UPDATE_1_5`.

---

# M1134 exterior reference audit — R22

Updated: 16 November 2026. Work is local to `Asset_Work/M1134/M1134_R22_Exterior_Audit`. No installed game/mod changes are authorized by this asset pass.

## Source and configuration

- Baseline: R21 early original-hull M1134, Primeportal display vehicle **KZ04A7**, raised ETS, M240B, open commander's lid, closed driver/gunner/loader hatches for the delivered static display. The latter closed hatch outlines are cross-checked with original-hull museum photographs. This combination is a documented-component reconstruction, not a claim that one photograph records the exact complete pose.
- Preserve all eight approved wheel meshes, faces, UVs, transforms and materials. R21 original and its archive remain intact; working backup: `Asset_Work/M1134/M1134_R22_Exterior_Audit/Backup/R21_OPEN_UNCHANGED.blend`.
- Primeportal, Hans-Hermann Buehling: https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/ . Existing downloaded photographs reused first. **EXIF DateTimeOriginal in PP015/032/041 records 4 August 2006**; the image-edit timestamp is 14 August 2006. Treat this as photographic metadata, not a manufacturer configuration certificate. Baseline is therefore the 2006 original-hull display vehicle.
- AFV Database, Chris Conners: https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html . Page last updated **12 September 2023**; the museum rear image's **EXIF capture date is 29 April 2023**, distinct from its July edit timestamp. The page also contains explicitly dated 2012/2014/2015 operational photographs and a printed 2002 caption. These are different vehicles/configurations. Borrow only structural features independently compatible with the baseline; do not transfer slat armor, DEK plates, later exhaust mesh cages or equipment packages.
- Tank-Masters, Ralph Zwilling: https://tank-masters.de/?page_id=776 . Page credited **5 June 2013**, describes various exercises; **TM001 EXIF records 9 December 2006 and TM004 records 17 June 2007**. These are different exercise vehicles/configurations. Use as an external arrangement check, not a source for unconfirmed additions to KZ04A7. Full available image metadata is recorded in `References/PHOTO_DATES.json`.
- Reference directory: `Asset_Work/M1134/M1134_R22_Exterior_Audit/References`. `PP_###.jpg` = Primeportal photo number; `AFV_m1134*.jpg` = source filename; `TM_001..004.jpg` = Tank-Masters header gallery. Saved HTML records the supplementary captions.

## Checklist

Statuses describe the inspected R21 mesh and the delivered R22 representation. **Present** does not imply engineering dimensions. Photo-derived sizes remain estimates. The mesh inventory contains all 274 source objects, including parts hidden in the previous hero camera.

| Area / feature | R21 status | R22 status | R22 action / representation | Supporting photograph |
|---|---|---|---|---|
| Main headlamp bowls and reflector lenses | Present | Present | Retain lens artwork/depth; economical 20-sided bowl, original rounded source retained for bake | PP056, PP098 |
| Amber indicator outline/frame | Present | Present | Retain D-profile and placement; dissolve redundant axial loop, not perimeter | PP098 |
| Upper blackout housings/slits | Present | Present | Retain housing; replace buried slit-box sides with front surfaces | PP056, PP098 |
| Outboard side markers | Present | Present | Retain outward orientation | PP071 |
| Lamp guards and welded feet | Present | Present | Retain continuous guards; remove only reviewed buried foot faces | PP056, PP071, PP098 |
| Lamp yokes/pivots/carriers | Present | Present | Retain depth/attachment; reviewed occluded faces removed | PP071, PP098 |
| Front cable-guide housing/base | Inaccurate | Present | Rebuild shaped hood and broad notched base | PP057, PP096 |
| Visible front cable loop | Missing | Present | Add static supported cable loop; rope relief can be baked | PP057, PP096 |
| Deck grab handles and lifting fittings | Present | Present | Retain major fitted grabs; shallow mounting/washer relief belongs in bake | PP031, PP032, PP057 |
| Front towing lugs | Present | Present | Retain attachment lugs | PP032 |
| Front towing shackles | Inaccurate | Present | Replace three disconnected bars with continuous shaped U assemblies | PP032 |
| Front access cover | Present | Present | Retain geometry; purposeful perimeter/fastener relief, no invented lettering | PP093, PP096 |
| Driver's main hatch | Present | Present | Preserve outline and location | PP093, AFV_m1134driver |
| Driver hatch hinges | Present | Present | Retain, audit seating | PP093 |
| Driver hatch handle | Inaccurate | Present | Entire old handle was buried in its lid; raise a connected handle onto the surface | PP093 |
| Driver viewing assembly | Inaccurate | Present | Add compact center viewer, remove duplicate middle tile, retain side panes | PP077, PP078 |
| Viewer protective hoop/support | Missing | Present | Add supported hoop, keep optics recessed | PP078 |
| Driver hatch stop/locking details | Uncertain | Uncertain | Only clearly visible shallow pads/fasteners represented; no invented mechanism | PP093, PP078 |
| Cupola fixed seat and vision housings | Present | Present | Preserve eight recessed housings; retain economical bearing-seat silhouette | PP007, PP016, PP017 |
| Cupola rotating upper rail | Present | Present | Keep substantial section and gun relationship; 16-sided perimeter with high-detail bake source | PP009, PP017 |
| Commander's lid, hinge location, opening direction | Present | Present | Keep R21 refitted rear hinge and open static pose; preserve lid perimeter | PP008, PP016; AFV_m1134hatch |
| Lid pressed inner panel | Present | Present | Transfer shallow relief to normal map, preserve external edge thickness | PP008 |
| Lid operating handle / retaining strap | Present | Present | Retain | PP008 |
| Cupola hinge springs | Missing | Present | Add economical spring envelope, bake actual local coil source | PP008, PP016, AFV_m1134hatch |
| Lid latches / minor catches | Uncertain | Uncertain | Bake clearly identified fittings only; exact catch dimensions unresolved | PP008 |
| M240B receiver/feed cover | Present | Present | Preserve silhouette; bake defined cover edges, latch and photographed hardware | PP009, PP007 |
| M240B stock, grip, trigger guard | Present | Present | Retain shapes/material separation; economical guard, local round bake source | PP009 |
| Gun's compact pivot/rim flange | Present | Present | Preserve R21 pose and physical connection; simplify small round sections selectively | PP009, PP017 |
| Gun/hat​​ch/launcher relationship | Present | Present | Retain R21 clearance correction; recheck after changes | PP032, PP033, PP081 |
| ETS main casing / roof lip | Present | Present | Preserve broad configuration; shallow access boundaries/fasteners baked | PP014, PP038, PP081, PP083 |
| Exposed front sensor discs | Inaccurate | Not fitted to this configuration | Remove: these conflict with the selected closed protective-door reference pose | PP014, PP015, PP083 |
| Sensor protective door and hinges | Missing | Present | Restore distinct reference-supported closed cover, seated on casing | PP014, PP015, PP083 |
| Open sensor door / exposed optic configuration | Not fitted to this configuration | Not fitted to this configuration | Do not combine with chosen closed-cover presentation | PP014, PP083 |
| Forward tube rims / dark interiors | Present | Present | Preserve circular openings; 16-sided lips, local source rebake | PP081 |
| Rear tube collars | Present | Present | Economical circular collars retained; no internal mechanisms | PP003, AFV_m1134rearhatch2 |
| ETS underside/cradle | Present | Present | Remove buried faces only; bake shallow access seams | PP023, PP038 |
| ETS pedestal / mounting foot | Present | Present | Retain support mass; circular base/fastener relief baked where shallow | PP012, PP023, PP038 |
| Visible ETS external connection | Missing | Present | Add one restrained, supported static run | PP023, PP038 |
| Eight smoke-launcher tubes / two banks | Missing | Present | Eight open exterior shells with inset dark surfaces and seated common carriers; thin walls require double-sided display | PP015, PP083 |
| Forward polygonal gunner hatch (removed in prior pass) | Missing | Present | Genuine hatch confirmed; restore closed plate, hinges and handle in correct roof region | AFV_m1134topfront, AFV_m1134turretfront; PP077, PP081 |
| Rear hexagonal loader hatch | Missing | Present | Restore separate aft hatch, hinge housing, handle and spring envelope | AFV_m1134rearhatch1/2; PP003, PP040 |
| Port exhaust deflector | Missing | Present | Add downturned shaped hood and dark outlet, not a mirrored accessory | PP033; AFV_m1134exhaust |
| Port winch shoulder hood/capstan | Missing | Present | Add correctly oriented vertical drum and protective structure above second axle | PP033; AFV_m1134winch |
| Side emergency-access panel | Present | Present | Existing shallow panel retained; improve latch/hinge relief through bake | PP033, PP041, PP042 |
| Side tool/access panels | Present | Present | Bake supported cover boundaries, hinge and latch patterns; no readable invented text | PP041, PP042 |
| Rack channels / depth / folded returns | Present | Present | Preserve full 3D rack mass; do not replace with painted lines | PP033, PP041, PP042 |
| Rack perforations | Present | Present | Preserve real mesh openings and back surfaces; appearance checked under neutral fill; aperture count remains simplified (six per row), not a hole-for-hole match | PP041, PP042 |
| Rack vertical retainers | Present | Present | Retain; mounting relief baked | PP033, PP041, PP042 |
| Rack attachment plates/brackets | Present | Present | Retain substantial end/lower supports | PP033, PP040 |
| Side steps | Uncertain | Uncertain | No unsupported freestanding rung added; existing support/recess structure retained | PP033, PP040 |
| Minor hoses/cables on sides | Uncertain | Uncertain | Add only photographed defined runs; no decorative hanging cables | PP031, PP041, PP042 |
| Rear ramp and inset personnel door | Present | Present | Preserve ramp/door shape; enrich shallow hardware in bake | PP003, PP040; AFV_m1134rear |
| Rear ramp gasket | Inaccurate | Present | Reduce approximately 47-mm side band to a restrained ~6-mm model margin | AFV_m1134rear |
| Ramp hinge blocks | Present | Present | Retain and inspect | PP003, PP040 |
| Rear door hinges / handles | Missing | Present | One centered upper grab and two vertically spaced door hinges, placed from the rear reference | AFV_m1134rear |
| Rear door latch/locking rods | Inaccurate | Present | Replace old block with compact pivot, lever and horizontal rod; bake shallow hardware | AFV_m1134rear |
| Rear lamps | Inaccurate | Present | Round red lenses in existing housings; fine relief/guards baked where shallow | PP003, PP040; AFV_m1134rear |
| Rear stowage trays | Missing | Present | Add folded trays with true side/bottom depth | PP003, PP040; AFV_m1134rear |
| Rear towing fittings | Missing | Present | Add lower exterior towing eyes | PP040 |
| Rear mudflaps | Present | Present | Preserve | PP003, PP040 |
| Antenna feet / whips | Present | Present | Preserve positions; foot hardware relief baked | PP019, PP024, PP087 |
| Roof-to-rear hinge/spring connection | Missing | Present | Add rear loader hinge-spring envelope, bake coil detail | AFV_m1134rear, AFV_m1134rearhatch1 |
| Wheel/tire/rim geometry | Present | Present | Protected exactly; no triangle, UV or placement changes | Approved R21; PP033 |
| Prominent panel fasteners / washers | Inaccurate | Present | Bake reference-grouped hardware at real cover/attachment edges; no uniform dot scatter | PP023, PP032, PP041, PP042, PP096 |
| Welds and shallow panel relief | Uncertain | Uncertain | Panel relief baked from local sources; individual weld beads remain unresolved and were not invented | PP038, PP041, PP042 |
| Unit names, labels, serial markings | Uncertain | Uncertain | No invented text or borrowed museum unit markings | PP032; AFV_m1134rear |
| Slat armor, DEK, later exhaust mesh cage | Not fitted to this configuration | Not fitted to this configuration | Exclude from the selected display vehicle | Compare baseline PP033 with AFV and Tank-Masters variants |
| Extra personal gear / fuel cans / arbitrary roof plates | Not fitted to this configuration | Not fitted to this configuration | Do not add without baseline evidence | PP003, PP032, PP033 |

## Execution state

- Audit and organized local correction pass completed. R21 source and archive preserved; approved eight-wheel geometry, UVs, transforms and texture bytes verified unchanged.
- Local high-detail sources baked to an affected-parts 2048² atlas, plus body-detail normal deltas composed onto inherited maps. AO remains separate. Repair projection and material artifacts were corrected before final export.
- Actual final FBX reimports: LOD0 **6,995 triangles / 5,059 vertices / 11 materials**; LOD1 **3,568**; LOD2 **1,669**. Zero degenerate triangles; native texture paths resolve without image search. GLB instance count also 6,995.
- Lower LODs inherit major hatches, sensor cover, smoke banks and substantial fittings; their inherited hull/wheels were retained. They are not newly optimized to earlier 2,500/1,000 targets. Fine R22 relief is principally a LOD0 improvement.
- Final FBX bounds: width **3.240 m**, length **7.191 m**, height **3.374 m**. Rear trays change external bounds; bare hull and axle geometry remain unchanged. Meter-unit export is verified; exact variant-specific 1:1 dimensional certification is unresolved.
- Front, both sides, rear, roof, weapon/detail and wireframe renders inspected from the actual reimport. Matching game-distance LOD renders included. No lid/gun or main-launcher edge crossings; 317 rays per tube aperture do not hit the lid. These are static visual checks, not animation/swept-volume certification.
- Remaining estimates: minor catches, exact weld beads, cable routes, bracket dimensions, hatch angles. Six rack apertures per row and inherited economical hull/launcher contours remain simplifications. No invented unit labels. Smoke-tube thin walls need double-sided shader verification.
- Status: **exported, game import unverified**. No CS2 editor material/LOD-switching test, game launch, installation or paid processing was performed.
- Evidence: `Renders/R22_Reference_Audit_Comparison.jpg`, `Renders/R22_Corrections.jpg`, `Renders/R22_LOD_Game_Distance.jpg`; data: `FINAL_FBX_VALIDATION.json`, `FINAL_INSPECTION.json`, `VALIDATION_REPORT.md`, `REAL_WORLD_SCALE_VERIFICATION.md`.

## Reproduction and output paths

- Scripts: `Asset_Work/M1134/Scripts/r22_*.py`.
- References: `Asset_Work/M1134/M1134_R22_Exterior_Audit/References/`.
- Inventory: `MESH_INVENTORY_R21.json`; geometry budget: `BUDGET_AUDIT.json`; working source under `Work/`.
- Preserve R21 open/closed source assets and archives. Do not run older build scripts over them.


## R23 focused correction pass — 16–17 November 2026

Base and backup: R22 retained unchanged; `Asset_Work/M1134/M1134_R23_Focused_Exterior/Backup/R22_UNCHANGED.blend`. Final: 6,982 LOD0 triangles after actual FBX reimport; editable Blend, GLB, native/PBR maps and corrected-area crops in the R23 folder. Wheels, hull (apart from requested ramp hinges), lights, M240B and gun mount protected. No game/editor test or installed-mod change.

| Requested area | Final status | Evidence / representation |
|---|---|---|
| Front shackles and webs | Present, rebuilt | PP032; forged U form, pin and cast support |
| Side racks | Present, refined | PP033/041/042; deeper returns, two internal retainers / three bays; real but simplified perforations |
| Cable guide | Present, rebuilt | PP057/096; broad forked base, bell exit, ribs; fitted to actual hull slope |
| Cupola black patches | Repaired projection artifact | Normal OFF and gray diagnosis; 50 mm reprojection cage; normal strength 1 |
| Smoke banks | Present, regrouped | PP015/083; staggered 4+4, angles estimated; thin-wall shader check pending |
| Rear roof/ramp hardware | Present, rebuilt | AFV rearhatch1/rear; broad hinge barrel, supports, hinge leaves and latch silhouette |

References reused from R22 and copied to `R23_Focused_Exterior/References`. Detailed counts/reallocation: `BUILD_AUDIT.json` and `VALIDATION_REPORT.md`. Final verification: `FINAL_FBX_VALIDATION.json`. R22 lower LODs are preserved; they were not relabeled as updated R23 assets. Exact variant dimensions, functional animation and native CS2 shader/LOD behavior remain unverified.


## R24 tube/guide repair — 17 November 2026

R23 preserved and backed up in `Asset_Work/M1134/M1134_R24_Tube_Guide_Repair/Backup/R23_UNCHANGED.blend`. Final LOD0: **6,999 triangles**, actual FBX reimport verified. 299 approved meshes unchanged, including hull, wheels, gun/lights/racks/hatches and the guide base/ribs.

- Smoke: PP015/083; two 4-tube banks/axes retained, rear ends clear of casing, closed carriers behind rear bases. 392 actual-FBX aperture rays hit only intended tube bases. Thin shells still require a native double-sided-material check.
- Black pedestal run: removed; PP023/038 do not verify that route/end connection. No replacement connector invented.
- Guide: PP057/096; compact rounded rectangular insert replaces funnel. Model insert 0.200×0.240 m with ~0.088 m throat; photographic estimates. Exposed rope eye enters rear recess; no functional internal winch modeled.
- Texture scope: new 1024² atlas; all inherited native texture bytes unchanged. Source, FBX, GLB, PBR/native maps and matched crops in the R24 folder.
- Scale: measured imported dimensions and axle centers in `SCALE_VERIFICATION.md`; meter roundtrip verified, exact configuration-specific real-world match unresolved.
- Game: `CS2_IMPORT_STATUS.md` = exported, game import unverified. No game launch/install or paid processing.


## R25 final focused pass — 17 November 2026

LOD0/1/2 actual FBX triangles: 6995 / 3409 / 957. Shoulder coplanarity/inboard closure repaired; genuine outlet/access preserved. Launcher state empty/open at both ends, PP081/003; near-flush discs removed, bores lined through. Continuous exposed rope eye replaces coarse V. Attachment detail, opposite and underside views inspected; rack-foot contact confirmed. Canonical map/material prefixes and RGBA channel bytes verified against maintained exporter contract; official wiki HTTP401. Actual CS2 editor/game import untested. Mesh bounds and real-world sources separated in R25 output; exact 1:1 calibration unresolved. R24 preserved.

## R26 defect repair — 17 November 2026

Source/FBX 6987 / 3407 / 957 triangles. R25 preserved. Shoulder planar/split-normal repair, plain corner bake cleanup, matched rear flange/liner and seated flange, rack baked-border cleanup, dedicated hull UV/bake, receiver cradle seating. Wheels unchanged; stock-hatch119.6mm. Reports and FBX verification in M1134_R26_Defect_Repair. Game/editor untested.


## M1134 R27 delivery — 2026-11-17

R27 package: Asset_Work/M1134/M1134_R27_Photo_Correction; archive: Asset_Work/M1134/M1134_R27_Export_Package.zip. Final counts6994/5393/3817. R26 unchanged. Three FBXs independently reimported; aperture, attachment, UV/tangent and packed-resource checks passed. Lower levels intentionally heavier than prior targets after rejecting damaged silhouettes; separate wheel bakes fix projection. CS2 import/game and exact real-world scale unverified. Read R27 PROJECT_STATE.md and completion/scale/import reports before integration.

## Ground Update 1.5 — Fix23 missile attachment (2026-11-27)

Current installed/package successor is `GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix23_MissileAttachment`. M1134 LOD0 loaded missiles converted from hull to gun-local coordinates and attached to the aiming pivot; source exporter classification also corrected. Exactly two runtime assets changed, DLL/textures/lower LODs unchanged. Complete ZIP: `War_Skylines_II_GROUND_UPDATE_1_5_Reviewed_Fix23.zip`. Backup and all311-file package/installation readbacks verified. Read revision `PROJECT_STATE.md` and `Court/JUDGMENT.md` for evidence and scope. CS2 remains closed; native gameplay/editor validation pending.

## Fix24 navigation filter — 2026-11-27
Current installed/package successor: GitHub_Review/Ground_Update_v0.1.1.50_20261118/Fix24_CityNavigation. Navigation now reuses player-building targeting policy, excluding map-native buildings from city sites and obstacles. Confirmed code defect repaired; exact shoreline stall still needs native retest. 402 existing checks+10 source-policy checks pass; DLL backup recorded,311 installed files verified, Fix23 missile assets unchanged. No game launched. See revision REPORT.md and PROJECT_STATE.md.

