"""Write evidence-led R29 reports and matched actual-render sheets."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import csv,json,collections,hashlib,shutil
R=Path(__file__).resolve().parents[1];O=R/'M1134_R29_Accuracy_Restoration';F=O/'Renders';C=O/'Comparisons';C.mkdir(exist_ok=True)
V=json.loads((O/'FBX_VALIDATION.json').read_text());A=json.loads((O/'ATTACHMENT_APERTURE_NORMAL_CHECKS.json').read_text());S=json.loads((O/'SCALE_MEASUREMENTS.json').read_text());E=json.loads((O/'SEPARATE_ENVELOPES.json').read_text());P=json.loads((O/'SCREEN_SPACE_MEASUREMENTS.json').read_text());rows=json.loads((O/'TRIANGLES_BY_OBJECT.json').read_text());I=json.loads((O/'INDEPENDENT_SOURCE_COMPARISON.json').read_text())
try:small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',22)
except:small=ImageFont.load_default()
def photo(n):
 for folder in ['M1134_R22_Exterior_Audit','M1134_R27_Photo_Correction']:
  p=R/folder/'References'/f'PP_{n:03}.jpg'
  if p.exists():return p
 raise FileNotFoundError(n)
def sheet(name,grid,cell=(900,660)):
 w,h=cell;header=44;out=Image.new('RGB',(w*len(grid[0]),(h+header)*len(grid)),(235,235,235));d=ImageDraw.Draw(out)
 for j,line in enumerate(grid):
  for i,(p,label)in enumerate(line):
   im=Image.open(p).convert('RGB');im.thumbnail((w-12,h-12),Image.Resampling.LANCZOS);out.paste(im,(i*w+(w-im.width)//2,j*(h+header)+header+(h-im.height)//2));d.text((i*w+10,j*(h+header)+10),label,font=small,fill=(15,15,15))
 out.save(C/name,quality=95)
sheet('R29_Restored_Construction.jpg',[[(F/f'R28_{k}.png','R28 actual final Blend / before'),(F/f'R29_{k}.png','R29 final FBX reimport / after')]for k in ['Winch','Cupola','Mast']],(1100,800))
sheet('R29_Wheel_Lamp_Reference.jpg',[[(F/f'R28_{k}.png','R28 / identical camera and lighting'),(F/f'R29_{k}.png','R29 / final FBX reimport'),(photo(n),f'Full-resolution reference PP_{n:03}')]for k,n in [('Wheel',43),('Tread',45),('Headlamp',56)]],(1000,740))
sheet('R29_Exterior_Comparison.jpg',[[(F/f'R28_{k}.png','R28 / before'),(F/f'R29_{k}.png','R29 / final exported result'),(photo(n),f'Photo PP_{n:03} / viewpoint differs')]for k,n in [('Launcher',38),('ToolBoard',42),('Ramp',40),('RoofFittings',8)]],(900,660))
sheet('R29_All_Sides.jpg',[[(F/'R29_Front.png','Front'),(F/'R29_Rear.png','Rear')],[(F/'R29_Left.png','Port / tool board'),(F/'R29_Right.png','Starboard')],[(F/'R29_Top.png','Top'),(F/'R29_Main.png','Front three-quarter')]],(1050,750))
sheet('R29_Normal_On_Off.jpg',[[(F/f'R29_{k}.png',f'{k} / normal strength 1'),(F/f'R29_NormalOff_{k}.png',f'{k} / same light, normal off')]for k in ['Wheel','Headlamp','Mirror','Shoulder','Nose']],(1000,715))
sheet('R29_Gray_Inspection.jpg',[[(F/f'R29_{k}.png',f'{k} / textured'),(F/f'R29_Gray_{k}.png',f'{k} / gray, no maps or baked AO')]for k in ['Main','Shoulder','Nose','Launcher']],(1000,715))
sheet('R29_LOD_Transitions.jpg',[[(F/f'LOD{lod}_VehicleHeight{px}.png',f'LOD{lod}: {P[f"LOD{lod}_{px}"]["vehicle_height_px"]:.1f}px, {V[str(lod)]["reimport"]["triangles"]:,} tris')for lod in range(3)]for px in [300,150,60,40]],(640,480))
sheet('R29_Actual_Maps.jpg',[[(F/f'{g}_ActualMaps.jpg',f'{g}: BaseColor / tangent Normal / Roughness')]for g in ['Body','Fittings','Wheels']],(1800,650))
g=collections.defaultdict(int)
for row in rows:g[row['group']]+=row['triangles']
with(O/'TRIANGLES_BY_COMPONENT.csv').open('w',newline='')as f:
 w=csv.writer(f);w.writerow(['Original component group','Final LOD0 triangles']);w.writerows(sorted(g.items()));w.writerow(['TOTAL',sum(g.values())])
top={'all_eight_wheels':g['Wheels'],'hull_and_driver':g['Hull']+g['Driver'],'launcher_mast_and_smoke':g['Launcher']+g['R27 launcher']+g['R27 smoke'],'cupola_gun_and_mount':g['R20 Cupola']+g['R21 Cupola seat']+g['R20 Gun']+g['R20 Mount'],'racks_and_tool_carrier':g['R27 racks']+g['R23 racks']+g['R27 tool carrier']+g['R28 tool board']}
top['other_lights_guards_rear_and_fittings']=sum(g.values())-sum(top.values())
(O/'FINAL_GEOMETRY_COUNT.json').write_text(json.dumps({'authoritative':'fresh final FBX reimports','triangles':{k:v['reimport']['triangles']for k,v in V.items()},'major_allocation':top,'original_groups':g,'LOD0_runtime_meshes':V['0']['objects']},indent=2))
fmt=lambda a:' x '.join(f'{x:.3f}'for x in a)
table='\n'.join(f'| LOD{k} | {v["reimport"]["triangles"]:,} | {v["reimport"]["vertices"]:,} | {v["reimport"]["materials"]} | {fmt(v["reimport"]["dimensions_m"])} |'for k,v in V.items())
comp='\n'.join(f'| {k.replace("_"," ")} | {v:,} |'for k,v in top.items())
restore='\n'.join(f'| {name} | {item["triangles"]} |'for name,item in I['restored_components'].items())
report=f'''# M1134 R29 — correction and export report

Status: local correction/bake/export pass completed; **exported, game import unverified**. Exact selected-configuration real-world scale is unresolved. The delivered model remains a constrained RTS reconstruction, not a scan or an engineering replica.

## Actual delivered geometry

| Mesh | Exported/reimported triangles | Reimported vertices | Materials | Width x length x height (m) |
|---|---:|---:|---:|---|
{table}

LOD0 has {7000-V['0']['reimport']['triangles']} triangles of headroom. All eight wheels, launcher, M240B, cupola, smoke banks and attachments are included. Counts are from fresh empty-scene FBX imports, after triangulation; high-detail bake meshes are excluded. Baseline R28 was 6,999 / 4,051 / 1,051 with 3 / 1 / 1 materials. R26/R27/R28 canonical Blend hashes are unchanged.

## P0: lost construction restored and the cause isolated

The canonical final R28 was opened first. Only specific missing component surfaces were recovered from its earlier geometry stage as donors; the whole model was not replaced with a checkpoint. The 15 emptied parts were intact in R28_GEOMETRY_READY and already empty in R28_BUDGET_READY, before locking/baking. The old visibility pass limited rays to an outward normal hemisphere, included self-occluders, then destructively replaced each mesh with the retained face list. Reproduction rejects all faces of all 15 parts. Inward winch normals and one-sided assumptions on sheets explain false invisibility; allowing both hemispheres finds the demonstrated visible surfaces. Shared data/transform information is recorded in R28_CULLING_CAUSE_AUDIT.json. The later geometry-locking pass is not the first loss point.

The recovered cumulative history records 219 actual triangle removals at the earlier R28 budget stage and 19 later removals. A further 288 unmatched tire triangles were coordinate-only width corrections, not deletions. The old last-pass-only audit did not account for the regression.

- Winch: rebuilt the photographed vertical tapered exterior casing seated beneath the existing hood, rather than reinstating the old side-facing polygonal disk. 46 runtime triangles, with a local rounded source bake.
- Cupola: restored the two missing housing surrounds/returns and opaque vision surfaces. Fixed band, rotating rim and open lid remain separate. Dark panes are backed surfaces rather than holes showing the background.
- Mast: the old flange was hidden inside the saddle. Replaced it with an exposed annular junction seated into the shaft and saddle, 48 triangles. Exact small bracket dimensions remain photographic estimates.
- Driver panes, internal vision covers, external prisms, small bearing/outlet and three suspension sheets: retained economical nonempty representations. These are visible/underside cover silhouettes, not new internal mechanisms. Some views legitimately occlude them. Their native two-sided behavior still requires testing.

| Restored LOD0 component | Final triangles |
|---|---:|
{restore}

Preservation now checks minimum surface area as well as face count for these parts, all preexisting nonempty component names, occupied exterior surface rays, and fixed winch/cupola/mast diagnostic cameras after geometry and each LOD0 atlas bake, then after actual FBX reimport. No R29 visibility-driven whole-component culling was used. These checks catch the demonstrated loss; they do not prove visibility from every possible view or native sidedness.

## P1: representative wheel and lamp, then propagation

PP_043 supports 20 outer fasteners and 8 larger inner nuts. Their radial placement was corrected inward, separated from the smaller cover hardware. The wheel now has a flat annular lip, shallower nested recesses and compact cast cover/ears, instead of a steep bowl and oversized center. Small washers, beveled nuts and the valve fitting were seated onto actual target surfaces and baked. Source/target cage courses were split at manufactured boundaries to prevent the inner-rim black projection seam. A sample bake was inspected before propagation; final exported views verify the full-atlas result.

Each complete LOD0 wheel remains 274 triangles (124 tire +150 rim), 2,192 across all eight. Geometry was moved from low-value rear/profile courses to the visible nested rim. The 24-position tire/rim mouth is retained. Diameter1.10m, axial width0.347m, axle origins, track and ground contact are preserved authored values, not newly established real measurements. All eight receive the intended handed geometry/UV setup. The tread source uses broad staggered blocks and shoulder continuation with retained correctly oriented lettering. Fine tread is baked, with restrained rubber variation; close silhouettes remain visibly polygonal under this budget. Small cover ears and some hardware angles are photo estimates and remain economical.

Headlamps use a source-baked curved, aluminized reflector/glass composite, fine molded fluting, a rubber edge and central reflector seat. The final material is an **opaque daylight approximation** with no emission or transmission, and no painted studio catchlight. Its reflection is supplied by the neutral scene. Existing painted housings, amber shape/fan correction, marker and guards are retained. Fine lens optics and tiny clips/wiring remain simplified; this is not a verified native transparent optical shader.

## P2: focused exterior/source work

- Launcher: retained approved casing, closed sight cover, open front/rear ports and four banks of four tubes. Added/reseated photo-supported underside service-cover divisions, top-panel perimeter and useful corner fasteners in the bake. Fine underside rails/hinges/latches retain the existing simplified geometry. Hidden operating mechanisms were not invented.
- Roof/hull: retained planar shoulder/nose repairs, hatch/handle/stop geometry and photographic fastening locations. Increased UV allocation on important covers, ramp/door and casing. Added a baked backed-perforation impression to the visible between-wheel guard area; it is not claimed as exact hole count or see-through runtime metal.
- Racks/board: the real six board apertures and 14/20 rack rows remain. Retaining rods were moved to cross the lower part of the upper row as photographed; exact height/count in occluded areas stays estimated. Added seated source fastening relief on solid ligaments. Folded returns, straps and anchors retain their economical existing forms; no tools/cargo were invented.
- Rear: preserved closed ramp, inset door, existing hinges/latches/handles, empty folded carriers and lights. Refined attachment relief and UV allocation on the door/ramp/carriers. Small rod supports, folded gussets and lamp brackets remain simplified, not exhaustively rebuilt.
- Cupola/gun/mirrors: restored the vision construction while preserving the seated M240B, open lid, spring/mount and repaired rearward mirror normal maps. The small lid hinge tab visible in the cupola crop belongs to the existing open lid, not a new hole or removed pane (pixel-to-mesh inspection recorded); its fine shape is still approximate.
- Winch/exhaust/cable: restored exterior casing/outlet and relevant underside sheets, retained the asymmetric shoulder recess, guide insert and continuous cable return. No full drivetrain was added.

These are purposeful geometry/source corrections plus retained simplifications. Broad casing/hull shapes are preserved as requested; not every minor photographed fitting or weld has been reconstructed.

## Deliberate budget recovery

Rack web strips were retriangulated around the same hole coordinates/radii, saving128 triangles without closing a hole or changing surface area. Five small circular mounting feet reduced16 to12 contour points, saving20 triangles; maximum radial deviation is about0.86mm. Restorations and a16-sided visible winch spend the recovered allowance. No global decimation or emptying of visible components funds the wheel. CUMULATIVE_GEOMETRY_LEDGER.json and the recovered R28 removal ledger record each pass.

## Available validation actually performed

All three FBXs were freshly imported into empty Blender scenes. Counts, dimensions, origins, materials, relative image paths, UV presence, finite normals/tangents and duplicate/degenerate triangles were checked. Runtime source/import envelopes agree within0.1mm; retained origins agree within0.1mm. No degenerate or exact duplicate triangles were found. BaseColor is sRGB; data maps Non-Color, tangent-space Normal Map connection at strength1. The packed editable reopens with all85 file images available and packed, and all referenced high-detail sources present.

LOD0:10 TOW through-rays clear;16 smoke bores have unobstructed depth to their folded supports;68 rack openings checked at5 positions each;6 actual board openings checked. All15 restored parts retain runtime faces/area and required occupied surfaces. Gun stock/open-lid clearance is {A['gun_clearance'][0]['minimum_surface_distance_m']*1000:.1f}mm with no edge crossing. Receiver/cradle and mirror-arm contacts were rechecked. Both delivered mirror rear surfaces still sample approximately(0.502,0.502,1). Aperture tests sample useful paths, not every imaginable ray. Ground contact was sampled at7 wheel-roll angles; no functional animation/suspension is claimed.

## LODs, maps and limits

LOD1 retains R28's major geometry and gets the visible restorations and inherited shallow wheel face. 4,138 triangles is intentionally above the former approximate3,400 goal; the87-triangle increase is disclosed. LOD2 is1,073,22 above R28, from a visible far winch proxy. Its opaque continuous vision band/shaft saddle are explicit equivalents for subpixel separate housings/flange. It retains coarse wheels, backed rack/port impressions and smaller envelopes from omitted fittings. No independent rescaling occurs. Use the native-size comparison around150px vehicle height for LOD1 and40–60px for LOD2;300px is a stress view. Far-mesh front projections and removed fittings are visibly coarser at that stress size. Actual switching thresholds/performance are untested.

LOD0 uses Body4096/Fittings2048/Wheels2048 atlases; LOD1 one2048; LOD2 source1024 and native512 with renormalized downsampled normals. Separate BaseColor/Normal/Roughness/Metallic/Coat/AO are delivered. AO is an actual bake, separate from BaseColor. Native-named maps use the explicitly documented prepared metallic/coat/gloss profile, not a certified vehicle shader. See IMPORT_NOTES.txt.

**Not tested:** CS2 editor/game vehicle import, native shader/masks, thin-sheet sidedness, lights, animation, automatic LOD switching, wheel physics or performance. No game/mod was installed, launched or altered. Exact selected-configuration real-world scale is **unverified**, separately documented. No paid generation was used:0 calls,0 generation credits. Local processing does not imply zero ChatGPT usage cost.

## Complete LOD0 component allocation

| Component | Triangles |
|---|---:|
{comp}
| TOTAL | {sum(g.values()):,} |

Full object/original-group counts are in TRIANGLES_BY_OBJECT.json and TRIANGLES_BY_COMPONENT.csv. Comparison sheets show the actual exported mesh beside the canonical R28 views and saved real photographs; photograph perspective differs and is not falsely treated as calibrated orthography.
'''
(O/'VALIDATION_REPORT.md').write_text(report,encoding='utf-8')
scale=f'''M1134 R29 — REAL-WORLD SCALE / EXPORT SCALE

VERIFIED: Blender metric scale1.0; meter-unit FBX export/reimport; unchanged wheel origins/axle positions; measured component bounds. NOT VERIFIED: exact configuration-specific real-world1:1 dimensions.

Final full envelope W x L x H: {fmt(S['complete']['dimensions_m'])}m.
Bare welded hull geometry: {fmt(E['mesh_bounds']['bare_welded_hull']['dimensions_m'])}m; its Z bounds start above ground, so this is not complete vehicle height.
Hull plus primary hatch panels (mesh groups Hull/Driver): {fmt(E['mesh_bounds']['hull_and_primary_hatch_panels']['dimensions_m'])}m.
Mirrors/brackets envelope: {fmt(E['mesh_bounds']['mirrors_and_brackets']['dimensions_m'])}m.
Antennas envelope: {fmt(E['mesh_bounds']['antennas']['dimensions_m'])}m.
Raised launcher/smoke/support groups: {fmt(E['mesh_bounds']['raised_launcher_smoke_and_support']['dimensions_m'])}m.
These subassembly bounds state included meshes; they are not published real measurements. Full min/max and exclusions:SEPARATE_ENVELOPES.json.

Axle Y centers, front to rear:{E['axle_centers_Y_m']}m.
Adjacent axle spacings:{E['adjacent_axle_spacing_m']}m; front/rear axle span:{E['front_to_rear_axle_span_m']:.3f}m.
Tire OD1.10m, width0.347m, preserved authored values. Fittings and visible wheel hardware dimensions are photo estimates.

Published context from U.S.Army TB55-46-1(2023), A83852 M1134 rows, printed3-25/PDF57 and D-51/PDF661:
https://api.army.mil/e2/c/downloads/2025/08/28/938ee3d2/tb-55-46-1-2023.pdf
Row01 operational294x125x142in =7.4676x3.1750x3.6068m(LxWxH).
Row02 reduced270x112x105in =6.8580x2.8448x2.6670m.
Row04 operational320x150x140in =8.1280x3.8100x3.5560m.
These are differing equipment/shipping configurations; no calibrated match to the selected early museum hull/raised launcher/open hatch was established. They do not validate the authored axle spacing or full envelope. No independent-axis stretch was used to force a match. R28's scale caveat remains in force.
'''
(O/'SCALE_VERIFICATION.txt').write_text(scale,encoding='utf-8')
notes='''M1134 R29 — IMPORT STATUS / PREPARED MAP PROFILE
Exported, game import unverified. This is not a tested CS2 vehicle prefab.

CS2_Import contains FBX LOD0/1/2 and native-named maps. FBX is -Z forward/Yup, meter units; Blender reimport restores authored +Yfront/+Zup. Keep origins/alignment and do not normalize LOD bounds separately. LOD0 has3materials, each lowerLOD1material.

_BaseColor:sRGB RGB, A255 opaque.
_Normal:Non-Color tangent-space OpenGL+Y RGB.
_MaskMap:Non-Color Rmetallic,Gcoat,B0,Asmoothness(1-roughness).
_ControlMask:RGBA0(no recolor regions or snow-removal mask).
_Emissive:RGBblack,A255; neutral daylight lights off.
Separate standard PBR maps and real AO bake remain available. AO is not substituted into an arbitrary MaskMap channel. Lens/mirror/window treatment is opaque, not untested glass transmission. Verify sheet sidedness rather than trusting Blender's double-sided display.

Packing was checked byte-for-byte against scalar source maps. Current source checked2026-11-18:
https://github.com/Macwelshman/CS2-Combiner#packing
It documents this Building/Decal metallic/coat/gloss contract; it is not proof of a moving-vehicle shader. Official guide access returned401:
https://cs2.paradoxwikis.com/Asset_Creation_Guide
No verified native vehicle shader/import route has been selected or exercised here. Native-named means prepared naming/packing, not game certification.

Remaining actual integration steps:
1.Select a supported CS2 vehicle/prop importer and actual shader in a disposable test project. Confirm channels, normal convention, material slots and two-sided sheets before assignment.
2.Import LOD0 at1meter unit. Assign Body/Fittings/Wheels maps by prefix. Check mirrors, daylight optical response, restored vision band/winch, rack holes, smoke bores and open TOW paths.
3.Attach LOD1/2 without recentering/rescaling. Review full-vehicle comparisons near150px vehicle height forLOD1 and40-60px forLOD2; tune native switching/mips/shadows there.
4.If used as a moving unit, implement/test required prefab, pivot/traverse/elevation, wheel/steering/animation and lighting behavior. Separated rigid objects are not a tested functional rig.
5.Test actual day/night, close/far views, thin sheets and many-vehicle performance. No test here installed or altered the game/mod.
'''
(O/'IMPORT_NOTES.txt').write_text(notes,encoding='utf-8')
entries=[
('Winch casing','restored/rebuilt','PP033; AFV_m1134winch','Vertical tapered can,46tris; seated; under-hood details simplified.'),
('Vision band/opaque optics','restored','PP007/008/016/017','Missing surrounds/returns/panes restored; fixed and rotating structures distinct.'),
('Mast annular junction','replaced exposed equivalent','PP038/039; preserved saddle','48tri annulus seated at shaft/saddle; exact junction small dimensions estimated.'),
('Other emptied sheets','restored economical cover silhouettes','Independent source audit; PP044/045; driver/exhaust photos','No blind emptying; tiny undersides/cover construction and native sidedness remain simplified/untested.'),
('Wheel face','rebuilt and baked','PP043','20outer/8large inner hardware; nested rim; photo-estimated radii/cover angles;274tris perwheel.'),
('Tire','refined; propagated handed setup','PP043/044/045','Broad block/shoulder source, lettering retained; faceted close silhouette still visible.'),
('Headlight','rebaked optical composite','PP056/071/098','Curved/fluted opaque reflector; no permanent emission/transmission; fine clips/wiring simplified.'),
('Amber/housings/guard','retained','PP056/071/098','Corrected fan/coordinates, painted housing/brackets preserved; no arbitrary new lights.'),
('Launcher covers/fasteners','source/bake refinement','PP038/039/081','Service/top cover outline, corners/relief; tiny rails/hinges/latches remain simplified.'),
('Smoke banks/open ports','preserved and ray-checked','PP002/003/040; PP038','Fourbanks x4; front/rear TOW empty; carrier seating retained; no invented internals.'),
('Hatches/roof/shoulder/nose','preserved and source-refined','PP032/033/007/008; compatible AFV roof','Photo-supported covers/corner hardware; planar seam repairs retained.'),
('Racks/rods','retained holes,rod placement refined','PP041/042/087/088','14/20rows eachside photo-estimated where occluded; same holes/surface after retriangulation; tiny strap bends simplified.'),
('Pioneer carrier','preserved six real holes, source-refined','PP041/042','No painted replacement holes; seated source fastening; no tools/cargo invented.'),
('Rear ramp/door/carriers','retained structural forms,source-refined','PP003/040','Closed ramp, hinges/latches and empty carriers; minor folded lips/rod supports remain economical.'),
('M240B/mount/open hatch','preserved','PP007/008/016/017','Seated mount;119.6mm lid/stock clearance; existing hinge tab remains photo-estimated.'),
('Mirrors','R28 repair retained and rechecked','PP031','Rear normalblue~1,opaque glass; original bracket simplification retained.'),
('Cable guide/exhaust/underbody','preserved/restored','PP033/044/045; compatible AFV','Continuous eye/insert; outlet restored; minimal underside, no hidden drivetrain.'),
('Real-world selected scale','unresolved','ArmyTB55-46-1 contextual only','Meter-unit roundtrip verified; exact original-hull dimension calibration not established.'),
('Native CS2 integration','unverified','No editor/game test','Prepared maps/FBXs only; native shader, sheets, lights, LODs, animation/performance untested.'),
]
with(O/'FEATURE_EVIDENCE_LEDGER.csv').open('w',newline='',encoding='utf-8')as f:
 w=csv.writer(f);w.writerow(['Feature','Status','Evidence','Change / remaining limits']);w.writerows(entries)
(O/'REFERENCE_INDEX.txt').write_text('Selected early original-hull M1134, raised launcher, open commander hatch, closed sight cover, closed ramp, empty carriers. Tan is a material presentation; geometry follows compatible original-hull photographs.\nPrimary: https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/\nCompatible details: https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html\nSaved originals remain in sibling R22_Exterior_Audit/References and R27_Photo_Correction/References. Package comparison sheets show actual numbered photos; useful originals copied to References. Measurements of small fittings/hole counts in occluded areas remain photographic estimates.\n',encoding='utf-8')
for n in [3,7,8,16,17,31,32,33,38,39,40,41,42,43,44,45,56,71,81,87,88,98]:shutil.copy2(photo(n),O/'References'/photo(n).name)
shutil.copy2(O/'Work/SOURCE_PAIRS.json',O/'DELIVERED_SOURCE_PAIRS.json')
(O/'PROJECT_STATE.md').write_text('''# R29 final local state

Authoritative source:M1134_R29_EDITABLE.blend. Delivered FBXs:CS2_Import/M1134_R29_LOD0/1/2.fbx. Fresh-import checkpoints:Verification/LOD0/1/2_FBX_Reimport.blend.
Final counts6998/4138/1073,materials3/1/1. Canonical R28SHA6671becc40bcff9cbde890e105662c66e780ba2ebbd748ac38ebe48a711d65ab retained unchanged; R26/R27 also unchanged.
All15 emptied runtime parts have nonempty LOD0 representations. Bad R28 outward-only visibility deletion was isolated before geometry locking. No R29 whole-component visibility cull. Recovery/preservation ledgers and fixed-camera before/after sheets are delivered.
Wheel/lamp samples were baked and inspected before propagation. Full3atlases and distanceLODs rebaked; FBXs reimported and checked. Exact real-world configuration scale and native CS2 import/shader/LOD/animation/performance remain unverified. See VALIDATION_REPORT.md and SCALE_VERIFICATION.txt for explicit simplifications and evidence limits.
No paid generation, game launch or installation. R26/R27/R28 and intermediate R29work checkpoints stay intact. Use DELIVERED_SOURCE_PAIRS.json with the final packed editable for source inspection/rebaking; old History/Work scripts describe chronology and are not interchangeable final entry points.
''',encoding='utf-8')
for path,sha in json.loads((O/'SOURCE_HASHES.json').read_text()).items():assert hashlib.sha256(Path(path).read_bytes()).hexdigest()==sha,path
(O/'PRESERVED_SOURCE_HASH_CHECK.json').write_text(json.dumps({'R26_R27_R28_canonical_blends_unchanged':True,'hashes':json.loads((O/'SOURCE_HASHES.json').read_text())},indent=2))
print('R29_REPORTS_AND_MATCHED_EVIDENCE_WRITTEN',flush=True)
