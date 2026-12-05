from pathlib import Path
import json,hashlib,csv,shutil
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';v=json.loads((O/'FBX_VALIDATION.json').read_text());s=json.loads((O/'SCALE_MEASUREMENTS.json').read_text());a=json.loads((O/'ATTACHMENT_APERTURE_NORMAL_CHECKS.json').read_text());ledger=json.loads((O/'TRIANGLES_BY_OBJECT.json').read_text());groups=v['0']['reimport']['groups'];tri=v['0']['reimport']['triangles'];counts=[v[str(i)]['reimport']['triangles']for i in range(3)];sha=hashlib.sha256((R/'M1134_R26_Defect_Repair/M1134_R26_EDITABLE.blend').read_bytes()).hexdigest();assert sha==a['R26_SHA256']
rows=[
('Smoke count and arrangement','corrected','PP002 / PP014 / PP015 / PP077 / PP083','Four distinct banks of four; rear-facing group confirmed in opposite-side photograph. Real annular mouths and seated folded carriers. Bank3 moved aft after interference tests.','Count high confidence; exact centers/cant/length photo-fitted, not measured.'),
('Rack perforations','corrected; count partly unresolved','PP002 / PP033 / PP038 / PP041 / PP042 / PP087 / PP088','Upper 14 x diameter 122 mm, lower 20 x 84 mm per side in fitted model. Upper 12-sided and lower 8-sided holes are actual apertures. All 68 checked.','Counts include partially covered end/strap positions; no fully unobstructed orthogonal view establishes every hidden hole. Diameters/pitch estimates.'),
('Rack rods, returns and straps','corrected','PP002 / PP033 / PP041 / PP042','Rods reach end supports; folded depth retained; three retainers on negative-X tool side and two on opposite side; round 116 mm foot washers. Small fastener/pressed relief baked.','Stand-off and strap widths estimated.'),
('Launcher broad enclosure','retained and refined by bake','PP038 / PP039 / PP081','Approved pitched twin enclosure, end-plate outlines and raised pose retained. Underside service covers/rails, supported perimeter hardware and panel relief authored locally.','Not an entirely new enclosure. Fine fasteners and obscure rear/side contours remain economical; no engineering calibration.'),
('Launcher mast/support','corrected','PP012 / PP023 / PP038 / PP039','Overwide shaft reduced from 820 to 459.2 mm by photo ratio; height retained. Upper annular junction/flange and photographed stud pattern represented. Saddle/bearing retained.','Diameter is a photographic estimate, not a verified physical dimension.'),
('Sensor protective door','baked/refined','PP014 / PP083','Closed door retained, with hinge/latch/top fitting/short lead relief; no invented exposed optics.','Small offsets estimated. No deployment mechanism or operational animation.'),
('Main TOW apertures','retained; regression repaired','PP003 / PP081','Empty/open front and rear ports, liners and collars retained. Lower-LOD simplification is forbidden on enclosure/collars/liners after a failed trial obstructed a port. Ten through-rays clear in each final LOD.','Dark interior can obscure the far end in oblique camera views; no solid caps were added.'),
('Hull shoulder and nose','retained','R26 repair / PP032 / PP033','Approved hull positions and planar shoulder/nose repairs retained. Texture-free gray inspections and textured normal-on/off comparisons supplied.','No unsupported reshaping or independent axis stretching.'),
('Hull covers and shallow fittings','baked/simplified','PP032 / PP033 / PP044 / PP045','Existing cover layout reused; purposeful local relief and visible perforated guard source; no decorative all-over bolt grid.','Broad armor remains economical; not every weld or label reconstructed.'),
('Driver hatch/viewer','retained/refined','PP032 / PP077 / PP092 / AFV driver','Existing hatch and vision bodies retained, local corner fittings and viewer connector/short lead source added.','Some tiny hardware remains baked/simplified; no glazed enclosure or later hull.'),
('Engine grille','baked/refined','PP032 / PP092','Opaque shallow backing and frame retained; louver source supplemented with fine crossmesh.','Fine mesh reduced to texture detail; not transparent into an empty hull.'),
('Roof hatches','retained/refined','PP007 / PP008 / PP012 / PP016 / PP017 / PP019 / PP023 / PP024 / PP093','Existing gunner/loader hatch, hinge and spring silhouettes retained. Local spring winding, discrete hardware and cover relief baked.','Open commander lid is the documented presentation; no guessed closed lid.'),
('Wire cutters','corrected','PP031 / PP032 / PP033','Two photographed upright hooked sheet fittings modeled, distinct from antennas.','Heights and coordinates photo estimates; exterior visual props only.'),
('Winch/exhaust','retained/refined','PP033 / AFV winch / AFV exhaust','Winch casing given elliptical profile within existing footprint; open recess retained. Exhaust identity/asymmetry retained without importing museum screen/armor.','Internal winch and unseen exhaust structure omitted.'),
('Front guide and cable','retained/refined by source','PP057 / PP078 / PP096','Open guide, cast ribs/base and continuous cable-return eye retained; local relief transferred from retained source.','No invented crossed wire, exposed free cable tail or new internal mechanism.'),
('Mirrors','corrected','PP031 / PP032','Rounded rectangular heads, inset optical region, pressed rim source, narrower round arms. Rearward-facing opaque mirror response. Both assemblies have arm contact; front/side/top views supplied.','Deployed presentation fitted using construction visible in folded reference; not a measured hinge mechanism.'),
('Front lighting','retained/refined','PP056 / PP071 / PP098','Housing depth/profile preserved with controlled sector reduction and baked detail. Fixed studio catchlights removed from source lens color; fine lens fluting and local lead source; daylight nonemissive.','Opaque reflector fallback; actual CS2 headlight behavior not implemented/tested.'),
('Cupola and open hatch','retained/refined','PP007 / PP008 / PP016 / PP017','Separate rim, vision band, seat and lid retained; hardware relief consolidated into atlas; interior economical.','Prism tint opaque fallback; no full crew compartment.'),
('M240B and mount','retained/refined','PP007 / PP008','Recognizable external assemblies retained, low-value bevels moved to bake. Receiver/cradle and flange/rim contact rechecked. Stock-to-lid clearance 119.6 mm.','No unsupported ammunition box, belt or internals.'),
('Rear ramp and personnel door','retained/refined','PP003 / PP040 / AFV rear/hatch','Existing principal latch/hinge/handle forms retained with local detail sources. Ramp stays closed.','No interior reconstruction.'),
('Rear carriers','corrected; fine lips baked','PP003 / PP040','Empty folded carriers rebuilt with angled cheeks, floor and front restraint; small lips/strap-loop source for bake.','Fine top returns and loops do not all have separate LOD0 silhouette geometry; no invented cargo.'),
('Rear lighting','corrected/refined','PP003 / PP040','Additional supported upper round red-lens carriers; existing lower red/clear units retained; seals baked instead of redundant rings.','Nonemissive inspection only; blackout/reverse behaviors unassigned.'),
('Pioneer tool board','corrected; recesses baked','PP033 / PP041 / PP042; opposite side PP002','One-sided shaped board, retainers and tether. Final board seated outside actual vertical side plate; initial hull-only fit was occluded and corrected.','Six shallow recess/frame impressions are baked, not true see-through holes. No guessed tools.'),
('Wheels','refined with controlled retessellation','PP033 / PP043 / PP044 / PP045','Eight axle centers, tire diameter/track, main tread/shoulder circles and outer lip retained. Interior/rim sampling saves 320 triangles. Side-specific reusable bake includes 20 outer/8 inner fasteners, tread and readable photographed lettering.','242 triangles per wheel; close silhouettes remain faceted. Baked high source is economical relief, not a fully detailed replacement wheel.'),
('Visible underbody','retained/simplified','PP033 / PP044 / PP045','Existing wheel-well/underbody mass retained; visible perforated guard relief added to source.','56 LOD0 triangles; no full suspension/drivetrain reconstruction. Hidden mechanisms deliberately omitted.'),
('Antennas','retained/refined','PP087','Supported count/locations retained; capped feet, tapered whips and base relief.','Fine spring/connector/cable detail simplified; no added extra whips.'),
('Material workflow','corrected/consolidated','Actual source-node inspection / local bakes','Three opaque runtime atlases: body 4096, fittings 2048, wheels 2048. Linear normal/data maps, sRGB color; local normal/AO bakes, no lighting multiplied into color.','Mostly flat paint response intentionally restrained; no camouflage/unit marks invented. Three materials does not establish actual draw-call count.'),
('Scale','unresolved exact calibration','Army TB55-46-1 p3-25 and D-51 / selected photo vehicle','Meter units and actual final FBX dimensions verified; current hull/axles retained.','Transport rows include different armor/equipment/removal states. Exact early-display 1:1 agreement not externally verified.'),
('CS2 vehicle shader/import','unverified','Official guide access returned 401; community exporter author README inspected','Prepared native-named maps plus separate PBR sources, explicit assumed packing and integration checklist.','No CS2 editor/game import, shader, vehicle prefab, animation or LOD switching tested. Two-sided sheet behavior must be confirmed.')]
text='''# R27 evidence and completion ledger

Selected configuration: early original-hull KZ04A7 display vehicle, raised empty launcher, closed sight cover, open commander lid, tan presentation. Physical front +Y, up +Z. Reference photographs remain the authority; positions derived from photographs are estimates.

| Area | Status | Evidence | Delivered representation | Limits / unresolved evidence |
|---|---|---|---|---|
'''+''.join('| '+' | '.join(row)+' |\n'for row in rows)
(O/'EVIDENCE_AND_COMPLETION.md').write_text(text,encoding='utf-8')
scale=f'''# Scale verification — separate from export validity

**Exact real-world 1:1 calibration remains unverified.** No axis was stretched to force a transport envelope.

Actual final FBX0 dimensions, X width / Y length / Z height: {s['complete']['dimensions_m'][0]:.3f} × {s['complete']['dimensions_m'][1]:.3f} × {s['complete']['dimensions_m'][2]:.3f} m, including deployed mirrors, raised launcher and fittings. Ground minimum Z = {s['complete']['min_m'][2]:.3f} m. Bare hull width/length/vertical extent: 2.720 / 6.830 / 1.590 m; roof Z2.130, underside Z0.540. Hull extent is not full vehicle height.

All eight tires retain the approximately 1.100 m bounding diameter and 0.347 m width. Axle centers Y +2.050, +0.655, −0.870, −2.265 m. Consecutive spacings: 1.395 / 1.525 / 1.395 m; first-to-last axle span4.315 m. These are model measurements and photo-derived baseline values, not certified manufacturer measurements.

U.S. Army TB55-46-1 (2023), actual PDF page57 / printed3-25 and page661 / printedD-51, LIN A83852:

| Equipment/shipping row | L / W / H inches | Converted meters | Why it cannot calibrate this mesh directly |
|---|---|---|---|
| 01 operational | 294 / 125 / 142 | 7.4676 / 3.1750 / 3.6068 | Complete equipment envelope; precise hardware/presentation differs. |
| 02 reduced technical manual | 270 / 112 / 105 | 6.8580 / 2.8448 / 2.6670 | Remarks require removing blast plate, lowering station and removing antenna; not this raised display. |
| 04 operational | 320 / 150 / 140 | 8.1280 / 3.8100 / 3.5560 | Different armor/rear cargo-shelf configuration. |

The source remarks explicitly distinguish equipment removal and armor/cargo shelf states. A matching surveyed vehicle or dimensioned early-original-hull drawing is still needed to verify bare-hull width, axle spacing and deployed height. The launcher mast diameter459.2 mm, rack hole diameters122/84 mm and small fittings are photographic estimates.

Source: https://api.army.mil/e2/c/downloads/2025/08/28/938ee3d2/tb-55-46-1-2023.pdf . Local evidence: References/ARMY_DIMENSION_ROWS.json, References/Army_Table_3-25.png. SCALE_MEASUREMENTS.json contains independent FBX measurements. Unit-scale1 roundtrips passed; that establishes export units, not exact real-vehicle accuracy.
'''
(O/'SCALE_VERIFICATION.md').write_text(scale,encoding='utf-8')
report=f'''# M1134 R27 local completion / validation

**Exported; CS2 game import unverified. Exact real-world scale calibration unverified.** Local correction, baking, export and available validation are complete. This is a restrained RTS asset, not an engineering replica. Read EVIDENCE_AND_COMPLETION.md for itemized limitations instead of treating numeric passes as visual proof.

## Delivered budget

| LOD | Actual final FBX triangles | Reimport vertices | Materials |
|---|---:|---:|---:|
'''+''.join(f"| {i} | {counts[i]:,} | {v[str(i)]['reimport']['vertices']:,} | {v[str(i)]['reimport']['materials']} |\n"for i in range(3))+f'''
LOD0 has {7000-tri} triangles of headroom and recovers {7811-tri} triangles against the reported7,811 checkpoint. Corrected rack counts and the fourth smoke bank first raised construction to8,389; final output is{8389-tri:,} below that construction stage despite additional needed fittings. No global LOD0 decimation was applied.

| LOD0 component group | Triangles |
|---|---:|
'''+''.join(f'| {group} | {n} |\n'for group,n in groups.items())+f'''
Every exported wheel and attachment is counted. All eight wheel pairs total1,936 (242 each). Fine source geometry is excluded. TRIANGLES_BY_OBJECT.json supplies every object count.

Budget recovery used manual profile/ring retopology, thin stamped fittings, conservative hidden-face probes and bounded per-component reductions; original shapes remain in editable source meshes. Source ledgers are in Work/*.json. Wheels retain diameter, track, axle positions, main shoulder circles and rim outer lip; interior tessellation changed, so the exact old wheel topology is not claimed unchanged. Tiny redundant carrier/cradle slivers were removed. Remaining tiny hard-face UV/normal cases were corrected with a flat-paint atlas patch, preserving useful bakes and giving valid tangents. Exact per-face actions are recorded in TANGENT_FINISH_REPAIRS.json.

LOD1 and LOD2 deliberately remain heavier than the former3,407/957 targets. A more aggressive3,582/2,276 trial passed numerical checks but visibly distorted guards, hull joins and hatch structures, so it was rejected. The delivered levels protect structural parts, use controlled coarser wheel profiles, omit small fittings and bound remaining reductions by sampled surface error. LOD2 remains heavier because: it retains68 real rack perforations, all16 smoke mouths and unobstructed TOW ports. Its perforated racks, all sixteen smoke mouths, wheel cross-sections, launcher enclosure, cupola and unchanged hull structure consume much of the budget. Exact counts by LOD/component are in FBX_VALIDATION.json; this is an explicit quality-over-target-count deviation, not a claim that the old low targets were achieved. Far-LOD rack/muzzle circles use fewer sectors; tiny hardware is omitted. It is suitable only at small projected sizes; enlarged LOD2 close-ups are not a quality claim. Matching canvas-size comparisons are representative Blender views, not measured CS2 switch thresholds.

## Actual checks

- R26 SHA256 is still `{sha}`; original file untouched.
- All three final FBXs independently imported into fresh Blender5.3.0 scenes. Counts agree with source; bounds roundtrip tolerance below0.1 mm; object-origin error0. Actual front/up convention retained; FBX uses −Z forward / Y up conversion.
- Zero degenerate triangles, nonfinite coordinates, missing UV layers or exact duplicate faces within objects. LOD0 also has no exact coincident triangles across objects. Deliberate mounting overlaps exist; no claim of a globally manifold vehicle made from disconnected fitted sheets.
- All3LODs:16 smoke bores ×13 sampled rays reach only the corresponding rear carrier, and10 TOW through-rays pass freely. All68 rack holes pass center/interior web rays. These samples do not constitute an exhaustive all-angle mathematical collision certificate.
- LOD0 stock-to-hatch surface separation119.622 mm, no crossing. Receiver/cradle and flange/rim attachment overlaps present. Mirror heads contact arms. ATTACHMENT_APERTURE_NORMAL_CHECKS.json contains results.
- FBX tangent elements exported; independently recalculated loop tangents finite/nonzero and orthogonal to normals (see TANGENT_VALIDATION.json). No zero face normals.
- BaseColor sRGB; normal/roughness/metallic non-color. Blender's raw FBX importer additionally creates an alpha texture image tagged Non-Color. Verification explicitly restores color interpretation and removes unnecessary opaque-alpha links. This correction is documented, not represented as an untouched raw-import pass.
- Three opaque material atlases, actual local selected-to-active normal and AO bakes after frozen triangulation. Body4096²; fittings/wheels2048². AO kept separate and never multiplied into base color. Painted armor nonmetallic; opaque reflector/mirror/prism fallback. Black Emissive is deliberate daylight default.
- Matching R26/R27 gray and textured views, actual map sheets, normal-on/off views and final FBX-based LOD comparisons included. Photos and model camera fits are approximate perspective comparisons, not calibrated photogrammetry.

## Remaining evidence and deliberate simplifications

Four smoke groups are supported by opposite photographs; bank positions/cant remain photo estimates. Rack layout14upper/20lower is a fitted reconstruction, with occluded positions still uncertain; it is not falsely labeled a completely verified count. Lower holes retain8-sided LOD0 outlines. Fine rear-carrier returns, many fasteners, tool-board recesses and spring/perforation detail are baked. Underbody56triangles is economical; close wheel silhouettes and some tiny fixtures remain visibly simplified. No new cargo, unit markings, ammunition belt or hidden mechanisms invented.

CS2 editor/game, selected vehicle shader, two-sided sheet handling, dynamic lights, LOD thresholds, wheel/launcher animation and in-game performance were **not tested**. No installed mod changed. The official asset guide returned401; native packing was checked against the independent exporter author's documented contract, not certified against a running vehicle importer. See CS2_IMPORT_README.md.

Paid generation/processing calls:0. Billed generation credits:0; this does not imply zero ChatGPT usage cost.
'''
(O/'VALIDATION_REPORT.md').write_text(report,encoding='utf-8')
(O/'PROJECT_STATE.md').write_text(f'''# R27 saved state — 2026-11-17

Canonical final local asset: M1134_R27_EDITABLE.blend. FinalFBXs: CS2_Import/M1134_R27_LOD0/1/2.fbx. Counts {counts}. R26 SHA unchanged {sha}.

Status: locally corrected, baked, exported and independently reimport-verified; CS2 editor/game import unverified; exact real-world1:1 scale unverified. Read VALIDATION_REPORT.md, EVIDENCE_AND_COMPLETION.md, SCALE_VERIFICATION.md and CS2_IMPORT_README.md before integration.

Final phases included four-bank photo verification, aperture/attachment seating, restoring the tool board outside the retained side plate, final-triangulation baking, closing the high-detail hub source, and final tiny tangent/sliver repairs, plus separately rebaked lower-LOD wheels. Final source includes the high-detail sources, hidden lower LODs and packed resources. CurrentWork/R27_BAKED.blend is the pre-final tangent-cleanup stage; the editable release is canonical.

Use final_roundtrip/validate scripts against delivered FBXs for verification. Do not overwrite R26 or installed game. No paid services used. Photographic uncertainty remains on partly covered rack positions, exact dimensions and small hardware offsets. Reference locations: ../M1134_R22_Exterior_Audit/References and References/. All feature-to-photo notes are in EVIDENCE_AND_COMPLETION.md.
''',encoding='utf-8')
print('REPORTS_WRITTEN',counts,tri)
