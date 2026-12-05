from pathlib import Path
import json,hashlib,collections,csv,shutil,math
from PIL import Image,ImageDraw,ImageFont
R=Path(__file__).resolve().parents[1];O=R/'M1134_R28_Visual_Correction';C=O/'Comparisons';C.mkdir(exist_ok=True);F=O/'Renders';V=json.loads((O/'FBX_VALIDATION.json').read_text());A=json.loads((O/'ATTACHMENT_APERTURE_NORMAL_CHECKS.json').read_text());S=json.loads((O/'SCALE_MEASUREMENTS.json').read_text());P=json.loads((O/'SCREEN_SPACE_MEASUREMENTS.json').read_text());rows=json.loads((O/'TRIANGLES_BY_OBJECT.json').read_text())
for path,expected in json.loads((O/'SOURCE_HASHES.json').read_text()).items():assert hashlib.sha256(Path(path).read_bytes()).hexdigest()==expected,path
(O/'PRESERVED_SOURCE_HASH_CHECK.json').write_text(json.dumps({'R26_and_R27_unchanged':True,'hashes':json.loads((O/'SOURCE_HASHES.json').read_text())},indent=2))
try:font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',25);small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',19)
except:font=small=ImageFont.load_default()
def photo(num):
 for folder in[R/'M1134_R22_Exterior_Audit/References',R/'M1134_R27_Photo_Correction/References']:
  p=folder/f'PP_{num:03}.jpg'
  if p.exists():return p
 raise FileNotFoundError(num)
def sheet(name,grid,cell=(700,540),header=40):
 w,h=cell;im=Image.new('RGB',(w*len(grid[0]),(h+header)*len(grid)),(237,237,237));d=ImageDraw.Draw(im)
 for j,line in enumerate(grid):
  for i,(path,label)in enumerate(line):
   src=Image.open(path).convert('RGB');src.thumbnail((w-12,h-12),Image.Resampling.LANCZOS);x=i*w+(w-src.width)//2;y=j*(h+header)+header+(h-src.height)//2;im.paste(src,(x,y));d.text((i*w+12,j*(h+header)+8),label,font=small,fill=(20,20,20))
 im.save(C/name,quality=95)
sheet('R28_All_Sides.jpg',[[ (F/'R28_Front.png','Front'),(F/'R28_Rear.png','Rear')],[(F/'R28_Left.png','Left / tool board side'),(F/'R28_Right.png','Right')],[(F/'R28_Top.png','Top'),(F/'R28_Main.png','Complete vehicle')]],(1050,740))
sheet('R28_Reference_Sample_Comparison.jpg',[[ (F/f'R27_{key}.png','R27 / identical camera and light'),(F/f'R28_{key}.png','R28 / final FBX reimport'),(photo(n),f'Real vehicle PP_{n:03} / geometry reference') ]for key,n in[('Wheel',43),('Headlamp',56),('ToolBoard',42)]],(850,630))
sheet('R28_Exterior_Comparison.jpg',[[ (F/f'R27_{key}.png','R27 / identical camera and light'),(F/f'R28_{key}.png','R28 / final FBX reimport'),(photo(n),f'Photographic reference PP_{n:03}') ]for key,n in[('Launcher',38),('Ramp',40),('RoofFittings',92),('Mirror',31)]],(850,620))
sheet('R28_Normal_On_Off.jpg',[[ (F/f'R28_{key}.png',f'{key} / normal strength 1'),(F/f'R28_NormalOff_{key}.png',f'{key} / same view, normals off') ]for key in['Wheel','Headlamp','Mirror','Shoulder','Nose']],(1000,715))
sheet('R28_Gray_Diagnostics.jpg',[[ (F/f'R28_{key}.png',f'{key} / final textured'),(F/f'R28_Gray_{key}.png',f'{key} / gray, no texture or baked AO') ]for key in['Main','Shoulder','Nose','Launcher']],(1000,715))
# Native-size screens: do not enlarge the vehicle when presenting LOD comparisons.
sheet('R28_LOD_Transitions.jpg',[[ (F/f'LOD{lod}_VehicleHeight{px}.png',f'LOD{lod}: {P[f"LOD{lod}_{px}"]["vehicle_height_px"]:.1f}px high, {V[str(lod)]["reimport"]["triangles"]:,} tris')for lod in range(3)]for px in[300,150,60,40]],(640,480))
# No textures are inferred from a file name: sheets show actual final maps.
sheet('R28_Map_Overview.jpg',[[ (F/f'{g}_ActualMaps.jpg',f'{g}: actual BaseColor / Normal / Roughness') ]for g in['Body','Fittings','Wheels']],(1800,650))
# Component counts from the independent final FBX import.
g=collections.defaultdict(int)
for row in rows:g[row['group']]+=row['triangles']
with(O/'TRIANGLES_BY_COMPONENT.csv').open('w',newline='')as f:
 w=csv.writer(f);w.writerow(['Component group','LOD0 exported triangles']);w.writerows(sorted(g.items()));w.writerow(['TOTAL',sum(g.values())])
(O/'FINAL_GEOMETRY_COUNT.json').write_text(json.dumps({'authoritative':'final independent FBX reimports','triangles':{k:v['reimport']['triangles']for k,v in V.items()},'LOD0_by_original_component_group':g,'LOD0_runtime_meshes':V['0']['objects'],'historical':'Earlier geometry checkpoints and ledgers record intermediate counts; they are not final deliverables.'},indent=2))
fmt=lambda a:' x '.join(f'{x:.3f}'for x in a)
summary='\n'.join(f'| LOD{k} | {v["reimport"]["triangles"]:,} | {v["reimport"]["vertices"]:,} | {v["reimport"]["materials"]} | {fmt(v["reimport"]["dimensions_m"])} |'for k,v in V.items())
component='\n'.join(f'| {key} | {val:,} |'for key,val in sorted(g.items()))
report=f'''# M1134 R28 validation and change report

Status: exported and independently checked in Blender; game import unverified. This is a constrained RTS asset revision, not an engineering reconstruction or a claim that every photographed fine fitting has been reproduced.

## Delivered geometry

| Level | Exported triangles | Reimported vertices | Runtime materials | Width x length x height, m |
|---|---:|---:|---:|---|
{summary}

LOD0 includes all eight wheels, gun, mount, cupola, entire launcher and attachments. No high-detail sources are exported. All modifiers/triangulation are counted. Original sources R26 and R27 match their saved SHA256 hashes. The installed game/mod was not changed. Paid processing calls: 0; billed generation credits: 0.

## Demonstrated repairs

- Both reversed mirror source panes were corrected and rebaked. Final FBX glass-face samples 10/13 on both mirrors are approximately (0.502, 0.502, 1.000), replacing R27's inverted blue-zero normal. Runtime strength is 1. No whole-atlas channel inversion was used.
- Clean source/target plate pairs replace contaminated shoulder and wheel-arch edge normals. Gray and normal-on/off comparisons are included.
- Wheel fronts and rims received additional visible contour allocation, nested recess geometry, source-baked washers/hex nuts, valve relief and controlled tire/shoulder tread. PP_043 supports the visible outer/inner fastening pattern; hidden fastener details remain estimates. Tire and rim front courses now share 24 matching positions, removing the rubber wedges exposed by mismatched polygon courses. Low-value hidden rear aperture/profile geometry funds the repair. Diameter 1.10 m and all axle origins remain unchanged.
- Source tread faces were repaired, and procedural lens coordinates are frozen before exploded source joining. Source joining had changed their coordinate bounds; increasing global normal strength was not the fix.
- Main lamps use a mildly curved optical surface, fluted normal detail, nonemissive opaque reflector response and painted housings. Amber fan shading was corrected. Fine molded optical detail remains simplified.
- The pioneer carrier now has six genuine openings, with the existing body backing visible through them, instead of nearly invisible painted pocket cues. It retains the asymmetrical arrangement, circular retainer, anchored lead and empty equipment state. Opening dimensions are photo estimates.
- The rear-facing smoke bank's arbitrary spade support was replaced by the photographed rectangular carrier and returns. All four banks of four open tubes remain. Perimeter/service-cover source detail was seated onto actual launcher surfaces; roof/rear fastener sources were similarly seated. Many fine divisions remain baked and intentionally subtle.
- Rack upper-hole sectors were reduced where the close-scale gain was lower than on wheels; fitted 14/20 hole counts and different row pitch/diameters remain. Five mounting feet now have circular contours and baked fastening relief.

## Export checks actually run

Each final FBX was imported in an empty scene. Counts, dimensions, finite normals/tangents, UV presence, materials, image paths and object origins were checked. No zero-area triangles or coincident duplicate faces remain. Per-LOD source/import dimensions agree within 0.1 mm. Material color-space interpretation was explicitly restored for inspection: sRGB BaseColor and Non-Color data maps. The FBX importer may require the same color-space/alpha attention in other software.

LOD0 checks: 10 clear TOW through-rays; 16 smoke muzzles with unobstructed bore depth; 68 rack openings checked with five rays each; all six carrier openings checked; repeated-wheel UVs match on each side. The gun stock remains {A['gun_clearance'][0]['minimum_surface_distance_m']*1000:.1f} mm from the open lid, with no crossing. Mount and mirror contacts remain seated attachment overlaps, rather than an assertion that every component is a single watertight welded mesh. Thin sheets require an appropriate two-sided material in the target editor; that behavior is untested.

## LOD reductions and limits

LOD1 is {V['1']['reimport']['triangles']:,}, above the approximate 3,400 goal. It retains physical simplified rack perforations, four smoke banks, recognizable mount/hatch geometry, and the original casing topology. A test reduction distorted the casing and produced a roof projection error; its complete major shape was retained and rebaked. This is an explicit budget deviation.

LOD2 is {V['2']['reimport']['triangles']:,}, slightly above 1,000. It uses eight-sided compound wheels, folded rack sheets and opaque dark-backed impressions for holes/bores, compact smoke-bank envelopes, and simplified lights/cupola. No unverified alpha cutout is used. Larger silhouettes take priority over an exact round number. Its shorter envelope follows omitted towing/guard/antenna microfittings, not a rescaled body or changed root. All retained component/wheel origins remain aligned.

The same 640 x 480 canvas, camera, lighting and framing were used for each LOD, at measured LOD0 vehicle heights 300/150/60/40 px. These numbers describe the vehicle, not canvas dimensions. Start review around 150 px for LOD1 and 40-60 px for LOD2; thresholds require native testing. The 300-px far-mesh render is a stress view, not a recommended transition. Wheel roll was sampled at seven angles; maximum sampled ground gap is about 18.7 mm in LOD1 and 41.9 mm in LOD2. No functional rolling/suspension or animation correctness is claimed.

## Materials and remaining limitations

LOD0 uses Body4096, Fittings2048 and Wheels2048 atlases; LOD1 one2048 atlas. LOD2 has a1024 PBR source bake and512 native textures with renormalized downsampled normals. Separate AO is an actual source bake, not white placeholder and not painted into BaseColor. MaskMap is R=Metallic, G=Coat, B=0, A=1-Roughness; ControlMask is zero; Emissive is black. See IMPORT_NOTES.txt for source links and the unverified shader boundary.

The finish stays clean tan. Some casing, ramp, hatch, carrier, gun, guard and small fitting construction is retained/simplified; shallow fasteners are not all readable at game distance. The amber optics and opaque mirror/headlamp response are approximations. Hidden rack counts, bracket dimensions, material coefficients and exact early-configuration dimensional calibration remain uncertain. The package is not a completed CS2 vehicle prefab: native import, vehicle-specific shader/masks, lighting, automatic LOD switching, animation and performance have not been tested. Real-world scale status is explained separately in SCALE_VERIFICATION.txt.

## LOD0 component allocation

| Original component group | Triangles |
|---|---:|
{component}
| TOTAL | {sum(g.values()):,} |
'''
(O/'VALIDATION_REPORT.md').write_text(report,encoding='utf-8')
scale=f'''M1134 R28 — SCALE VERIFICATION

Meter units and final FBX roundtrip: VERIFIED.
Exact dimensions of this specific early original-hull vehicle/equipment pose: NOT VERIFIED.

Final measured full envelope (W x L x H): {fmt(S['complete']['dimensions_m'])} m.
Bare main hull mesh bounds (not ground-to-roof vehicle height): {fmt(S['bare_hull']['dimensions_m'])} m.
The bare hull Z extent is only the hull geometry's own vertical span, beginning above ground. Do not call it the complete cabin/roof height.

Published independent source: U.S. Army TB55-46-1, 2023, A83852 M1134 rows, printed3-25/PDF page57 and D-51/PDF page661.
https://api.army.mil/e2/c/downloads/2025/08/28/938ee3d2/tb-55-46-1-2023.pdf
Operational row01: 294 x125 x142 inches =7.4676 x3.1750 x3.6068 m (L x W x H).
Reduced row02: 270 x112 x105 inches =6.8580 x2.8448 x2.6670 m.
Operational row04: 320 x150 x140 inches =8.1280 x3.8100 x3.5560 m.
The bulletin explicitly distinguishes configuration and removed equipment. Those shipping/operational envelopes do not establish the bounds of this photographed early vehicle with raised TOW launcher, open hatch, mirrors and selected fittings. They were not used to stretch independent axes to force a match.

Tire mesh diameter:1.10m; axial width:0.347m. These are retained authored dimensions, not newly verified manufacturer specifications. Rack, launcher, mount, light and fitting sizes remain photograph-derived estimates. Wheel origins/axle locations are retained from R27 and are recorded in SCALE_MEASUREMENTS.json and ATTACHMENT_APERTURE_NORMAL_CHECKS.json.

Conclusion: real-unit modeled and export-scale verified; configuration-specific real-world dimensional accuracy unresolved. A matching original-hull drawing or calibrated measurement is still required for a stronger1:1 claim.
'''
(O/'SCALE_VERIFICATION.txt').write_text(scale,encoding='utf-8')
notes='''M1134 R28 — IMPORT NOTES
Status: exported, game import unverified. Nothing has been installed or published.

Files: CS2_Import/M1134_R28_LOD0.fbx, LOD1.fbx, LOD2.fbx. FBX conversion is -Z forward/Y up; independent Blender reimport restores +Y front/+Z up. Units are meters. Origins/scale match across retained assemblies. Do not independently normalize each LOD's bounding box.

Materials: LOD0 Body/Fittings/Wheels; lower levels use one atlas each. Assign matching prefixes. BaseColor is sRGB; all other maps are data/Non-Color. Normal is tangent-space OpenGL+Y. Keep the neutral daylight comparison nonemissive. Windows/headlights/mirrors are opaque approximations; transparency is not assumed. Set appropriate two-sided rendering for thin rack/smoke sheets if supported. No shader workaround was tested.

Prepared native map profile:
_BaseColor RGB paint/color, A255 opaque.
_Normal tangent+Y RGB.
_MaskMap Rmetallic, Gcoat, B0 unused, Agloss(1-roughness).
_ControlMask RGBA zero: no recoloring masks/snow removal.
_Emissive black RGB, A255: daylight lights off.
Separate AO and scalar Roughness/Metallic/Coat remain available; no arbitrary AO channel is substituted into MaskMap.

Packing was checked byte-for-byte against the source scalar maps. The map layout matches this tool author's documented Building/Decal packing contract:
https://github.com/Macwelshman/CS2-Combiner#packing
This is not proof of the selected game vehicle shader. The official asset guide returned401 during verification:
https://cs2.paradoxwikis.com/Asset_Creation_Guide
The official custom-assets diary describes building/prop import; it does not establish this moving-vehicle shader route:
https://www.paradoxinteractive.com/games/cities-skylines-ii/news/adding-custom-assets

Remaining integration steps:
1. In a supported CS2 editor, choose the actual intended vehicle/prop importer and shader. Confirm supported channels, normal handedness, coat/gloss treatment and two-sided thin-sheet rendering before assigning maps.
2. Import LOD0 at1meter unit. Assign three materials by prefix. Inspect neutral-daylight glass, mirrors, lamps, rack holes, smoke bores and open TOW paths.
3. Attach LOD1/2 without recentering/rescaling. Review measured comparisons as a starting point: around150px vehicle height for LOD1,40-60px for LOD2. Verify actual switching, shadows and mip behavior in the editor.
4. If configured as a moving unit, implement and test the game's animation/pivot/prefab requirements. Rigid mesh separation and retained origins are not a tested traverse/elevation or deployment animation.
5. Test near/far cameras, day/night, wheel rotation/contact, lighting and many-vehicle performance in a disposable test project. No performance or vehicle-prefab compatibility claim is made here.
'''
(O/'IMPORT_NOTES.txt').write_text(notes,encoding='utf-8')
# A concise feature ledger keeps retained work distinct from new corrections.
entries=[
('Mirrors','visually corrected','PP031','Reverse pane winding corrected, normal bake sampled after FBX; pressing/back/opaque glass retained.'),
('Shoulder/nose edges','visually corrected','PP032/033','Contaminated source normal removed; approved planar/seam geometry retained.'),
('Wheel face','visually corrected','PP043','Layered recess and matched front edge; source bolts/washers/valve baked. Hidden specifics remain estimates.'),
('Tire shoulders/tread','visually corrected','PP043/044/045','Rounder visible courses, shoulder-block normal source, controlled rubber; fine sidewall remains simplified.'),
('Main/amber lights','visually corrected','PP056/071/098','Curved lens, fluted source, painted casing, fan shading corrected; molded fine lens pattern simplified.'),
('Pioneer board','visually corrected','PP041/042','Six real openings, retained empty state, retainer/lead endpoints; dimensions photo-estimated.'),
('Smoke banks','retained/already present','PP002/003/040 and PP002_smoke_crop','All four banks of four preserved; not reduced to three.'),
('Rear-facing smoke carrier','visually corrected','PP002/038/039','Rectangular returned carrier replaces generic spade support; exact concealed attachment uncertain.'),
('Launcher panels/fasteners','intentionally simplified','PP038/039/081','Sources seated and rebaked; broad approved form retained. Fine casing features remain subtle in some views.'),
('Mast/flange/saddle','retained/already present','PP012/023/038/039','Narrower mast and seated assembly retained; detailed hardware baked/simplified.'),
('TOW state','retained/already present','PP014/015/038','Empty/open ports both ends; through-rays verified. Closed sight cover has no invented exposed lenses.'),
('Rack perforations','retained/already present','PP033/041/042','14upper/20lower each side retained; hidden positions/counts remain photo-estimated.'),
('Rack feet/rods/straps','visually corrected','PP041/042/087/088','Round foot contours and source washers improved; retained row/rod/strap layout. Further small folds simplified.'),
('Rear ramp/door/carriers','intentionally simplified','PP003/040','Approved closed ramp, hinge/latch structures and empty carriers retained; seated source fasteners rebaked.'),
('Rear lamps','retained/already present','PP003/040','Upper and lower units retained; none claimed as permanently illuminated.'),
('Driver/viewer/roof hatches','intentionally simplified','PP007/012/092/093','Approved hatch/vision forms retained; source cover fastening relief rebaked. Tiny springs/leads not exhaustively reconstructed.'),
('Cupola/open lid','retained/already present','PP007/008/016/017','Fixed band, rotating rim, open lid and mount retained; inner structure economical.'),
('Gun/mount','retained/already present','PP007','Approved exterior and seated cradle retained;119.6mm stock/lid clearance independently rechecked.'),
('Cable guide/continuous eye','retained/already present','PP057/078/096','Earlier continuous return and compact insert retained; no arbitrary crossed guide geometry added.'),
('Towing/steps/antenna/cutters','retained/already present','PP031/032/033','Photographed supported fittings retained; no arbitrary extra equipment.'),
('Between-wheel guards/underbody','intentionally simplified','PP044/045','Existing visible underbody retained; hidden machinery not expanded.'),
('Tan PBR finish','visually corrected','Selected clean reference presentation','Paint/rubber/optical responses separated; actual normal/roughness maps shown; no heavy dirt or painted studio light.'),
('Exact real scale','unresolved','ArmyTB55-46-1','Meter-unit FBX scale checked, exact selected-configuration dimensions not established.'),
('Native CS2 import/shader/LOD','unresolved','Official guide401; actual editor not exercised','No editor/game test. Import steps and packing boundary explicitly documented.'),
('Paid generation','optional/not applicable','Local Blender/Python workflow','0calls,0generation credits.'),
]
with(O/'FEATURE_EVIDENCE_LEDGER.csv').open('w',newline='',encoding='utf-8')as f:
 w=csv.writer(f);w.writerow(['Feature','Status','Supporting photo/source','Result and limitation']);w.writerows(entries)
(O/'REFERENCE_INDEX.txt').write_text('Primary selected configuration: early original-hull museum vehicle, tan material presentation. Photo geometry and paint state are distinguished.\nhttps://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/\nOther configuration checks: https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html and https://tank-masters.de/?page_id=776\nSaved original photographs remain in ../M1134_R22_Exterior_Audit/References and ../M1134_R27_Photo_Correction/References. Comparison sheets identify source image numbers.\n',encoding='utf-8')
# Keep final source pairing available beside the packed editable for reproducible rebakes.
shutil.copy2(O/'Work/R28_SOURCE_PAIRS.json',O/'DELIVERED_SOURCE_PAIRS.json')
print('R28_REPORTS_AND_COMPARISON_SHEETS_WRITTEN',flush=True)
