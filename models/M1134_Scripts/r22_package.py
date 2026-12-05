from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps
import json, shutil, hashlib, zipfile, struct
R=Path(__file__).resolve().parents[1]; O=R/'M1134_R22_Exterior_Audit'; F=O/'References'; V=O/'Renders'; A=R/'M1134_R21_Hatch_Relationship'
ex=json.loads((O/'FINAL_FBX_VALIDATION.json').read_text())['LODs']; qa=json.loads((O/'FINAL_INSPECTION.json').read_text()); src=json.loads((O/'SOURCE_VALIDATION.json').read_text())
assert ex['0']['triangles']==6995 and src['all_eight_wheels_exact_match']
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',31); small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',25); title=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',44)
def cell(sheet,path,rect,label,crop=None):
 x,y,w,h=rect; im=Image.open(path).convert('RGB')
 if crop:im=im.crop(crop)
 im=ImageOps.contain(im,(w-30,h-74),Image.Resampling.LANCZOS); sheet.paste(im,(x+(w-im.width)//2,y+65+(h-74-im.height)//2)); ImageDraw.Draw(sheet).text((x+15,y+13),label,font=font,fill=(30,37,40))
rows=[
 ('Front — PP032 / 2006 display vehicle','PP_032.jpg','FBX_Front.png','Front / actual FBX reimport'),
 ('Port side — PP033 / 2006','PP_033.jpg','FBX_Left.png','Port side / preserved approved hull and wheels'),
 ('Starboard — PP002 / same display vehicle','PP_002.jpg','FBX_Right.png','Starboard / closed protective sensor cover'),
 ('Rear structure — Conners / museum 2023','AFV_m1134rear.jpg','FBX_Rear.png','Rear / compatible ramp and external hardware'),
 ('Roof layout — Conners / museum, ETS stowed','AFV_m1134topfront.jpg','FBX_Roof.png','Roof / gunner and aft loader hatches restored'),
 ('Front fittings — PP096 / baseline vehicle','PP_096.jpg','FBX_Front_Detail.png','Cable guide, deck handles, driver viewer'),
 ('Light cluster — PP098 / baseline vehicle','PP_098.jpg','FBX_Light_Close.png','Preserved lens; inspected housing and guard'),
 ('Cupola / M240B — PP009','PP_009.jpg','FBX_Gun_Cupola.png','Rim mount and documented open lid retained'),
 ('ETS / smoke banks — PP083','PP_083.jpg','FBX_Roof_Weapons.png','Closed cover, eight exterior smoke tubes'),
 ('Winch shoulder — Conners / structural check','AFV_m1134winch.jpg','FBX_Side_Detail.png','Port hood/capstan; no later mesh cage copied'),
 ('Rear hatch — Conners / structural check','AFV_m1134rearhatch1.jpg','FBX_Rear_Detail.png','Loader hatch and ramp / shallow hardware bake')]
sheet=Image.new('RGB',(3000,180+len(rows)*630+110),(241,243,242)); dr=ImageDraw.Draw(sheet)
dr.text((25,18),'M1134 R22 | exterior audit | 6,995 exported triangles',font=title,fill=(25,34,39))
dr.text((25,86),'Photographs left / actual FBX-reimport renders right. Approximate views; cameras are not calibrated.',font=font,fill=(54,61,63))
for i,(label,ref,model,mlabel) in enumerate(rows):
 y=180+i*630; cell(sheet,F/ref,(0,y,1500,630),label); cell(sheet,V/model,(1500,y,1500,630),mlabel)
 dr.line((0,y,3000,y),fill=(186,194,195),width=2)
dr.text((25,sheet.height-85),'Photos: H.-H. Buehling / Primeportal; Chris Conners / AFV Database. Museum views support structure, not raised ETS height.',font=small,fill=(50,57,60))
sheet.save(V/'R22_Reference_Audit_Comparison.jpg',quality=94)
sheet.resize((1350,round(sheet.height*.45)),Image.Resampling.LANCZOS).save(V/'R22_Comparison_Preview.jpg',quality=91)
# Meaningful before/after views share the same source camera and lighting.
before=Image.new('RGB',(2800,2900),(241,243,242)); dr=ImageDraw.Draw(before); dr.text((22,12),'R21 baseline / R22 corrected source — identical cameras',font=title,fill=(30,37,40))
for i,name in enumerate(['Full','Roof_Weapons','Rear_Detail']):
 old=A/'Renders'/f'R21_OPEN_{name}.png'
 # R22 pre-export neutral renders are the final geometry; roof/rear have R21 audit equivalents.
 if name=='Roof_Weapons':old=O/'Renders/R21_Audit_Front_Deck.png'
 if name=='Rear_Detail':old=O/'Renders/R21_Audit_Rear_Close.png'
 if name!='Full':continue
 cell(before,old,(0,100,1400,900),'R21 / before')
 cell(before,V/'R22_Full.png',(1400,100,1400,900),'R22 / corrected source')
# Dedicated final detail evidence avoids suggesting unmatched crop cameras are identical.
cell(before,V/'FBX_Roof_Weapons.png',(0,1020,1400,900),'Final FBX / restored hatches, cover and tubes')
cell(before,V/'FBX_Rear_Detail.png',(1400,1020,1400,900),'Final FBX / door, trays, lights and towing eyes')
cell(before,V/'FBX_Side_Detail.png',(0,1940,1400,900),'Final FBX / port shoulder fittings')
cell(before,V/'FBX_Front_Detail.png',(1400,1940,1400,900),'Final FBX / shaped guide and driver area')
before.save(V/'R22_Corrections.jpg',quality=94); before.resize((1400,1450)).save(V/'R22_Corrections_Preview.jpg',quality=91)
lodsheet=Image.new('RGB',(2700,690),(241,243,242))
for i in range(3):cell(lodsheet,V/f'FBX_LOD{i}_Game_Distance.png',(i*900,0,900,690),f'LOD{i} / {ex[str(i)]["triangles"]:,} triangles / same framing')
lodsheet.save(V/'R22_LOD_Game_Distance.jpg',quality=95)
# Check actual GLB instances, not only unique meshes.
b=(O/'M1134_R22_LOD0.glb').read_bytes(); n=struct.unpack_from('<I',b,12)[0]; g=json.loads(b[20:20+n]); count=sum(g['accessors'][p['indices']]['count']//3 for node in g['nodes'] if 'mesh' in node for p in g['meshes'][node['mesh']]['primitives']); assert count==6995
# Preserve lower LOD input files for reproducibility, without changing R21.
for lod in [1,2]:shutil.copy2(A/f'CS2_Import/M1134_R21_OPEN_LOD{lod}.fbx',O/f'Backup/R21_OPEN_LOD{lod}.fbx')
backup=O/'Backup/R21_OPEN_UNCHANGED.blend'; original=A/'M1134_R21_OPEN_EDITABLE.blend'
assert hashlib.sha256(backup.read_bytes()).digest()==hashlib.sha256(original.read_bytes()).digest()
wheel_hashes={}
for folder in ['CS2_Import','PBR_Source']:
 for p in (O/folder).glob('M1134_R20_Surface_01_*.png'):
  prior=A/folder/p.name
  if prior.exists():assert p.read_bytes()==prior.read_bytes(); wheel_hashes[str(p.relative_to(O))]=hashlib.sha256(p.read_bytes()).hexdigest()
(O/'BACKUP_GLB_WHEEL_VALIDATION.json').write_text(json.dumps({'R21_source_unchanged_SHA256':hashlib.sha256(backup.read_bytes()).hexdigest(),'actual_GLB_triangles_all_instances':count,'source_wheel_geometry_UV_transforms_exact':True,'unchanged_wheel_texture_hashes':wheel_hashes},indent=2))
# Checklist now records final mesh status as well as original findings.
state=R.parents[1]/'PROJECT_STATE.md'
text=state.read_text(encoding='utf-8')
text=text.replace('Add reference-supported exterior hinge pads and upper grabs','One centered upper grab and two vertically spaced door hinges, placed from the rear reference')
text=text.replace('Preserve main latch; bake shallow associated hardware only','Replace old block with compact pivot, lever and horizontal rod; bake shallow hardware')
text=text.replace('Add exterior tubes and mounting shoes; bake fine mouth-wall thickness','Eight open exterior shells with inset dark surfaces and seated common carriers; thin walls require double-sided display')
text=text.replace('| Welds and shallow panel relief | Missing | Restrained local source geometry and bake, only at supported seams |','| Welds and shallow panel relief | Uncertain | Panel relief baked from local sources; individual weld beads remain unresolved and were not invented |')
text=text.replace('Statuses describe the actual R21 mesh, then the R22 correction/representation.','Statuses describe the inspected R21 mesh and the delivered R22 representation.')
if '| R22 status |' not in text:
 lines=[]
 for line in text.splitlines():
  if line.startswith('| Area / feature |'):line=line.replace('| R22 action / representation |','| R22 status | R22 action / representation |')
  elif line=='|---|---|---|---|':line='|---|---|---|---|---|'
  elif line.startswith('|'):
   cells=[x.strip() for x in line.strip('|').split('|')]
   if len(cells)==4:
    status='Uncertain' if cells[1]=='Uncertain' else 'Not fitted to this configuration' if cells[1]=='Not fitted to this configuration' else 'Present'
    if cells[0]=='Exposed front sensor discs':status='Not fitted to this configuration'
    if cells[0]=='Rack perforations':cells[2]+='; aperture count remains simplified (six per row), not a hole-for-hole match'
    cells.insert(2,status);line='| '+' | '.join(cells)+' |'
  lines.append(line)
 text='\n'.join(lines)+'\n'
start=text.index('## Execution state'); end=text.index('## Reproduction and output paths',start)
text=text[:start]+'''## Execution state

- Audit and organized local correction pass completed. R21 source and archive preserved; approved eight-wheel geometry, UVs, transforms and texture bytes verified unchanged.
- Local high-detail sources baked to an affected-parts 2048² atlas, plus body-detail normal deltas composed onto inherited maps. AO remains separate. Repair projection and material artifacts were corrected before final export.
- Actual final FBX reimports: LOD0 **6,995 triangles / 5,059 vertices / 11 materials**; LOD1 **3,568**; LOD2 **1,669**. Zero degenerate triangles; native texture paths resolve without image search. GLB instance count also 6,995.
- Lower LODs inherit major hatches, sensor cover, smoke banks and substantial fittings; their inherited hull/wheels were retained. They are not newly optimized to earlier 2,500/1,000 targets. Fine R22 relief is principally a LOD0 improvement.
- Final FBX bounds: width **3.240 m**, length **7.191 m**, height **3.374 m**. Rear trays change external bounds; bare hull and axle geometry remain unchanged. Meter-unit export is verified; exact variant-specific 1:1 dimensional certification is unresolved.
- Front, both sides, rear, roof, weapon/detail and wireframe renders inspected from the actual reimport. Matching game-distance LOD renders included. No lid/gun or main-launcher edge crossings; 317 rays per tube aperture do not hit the lid. These are static visual checks, not animation/swept-volume certification.
- Remaining estimates: minor catches, exact weld beads, cable routes, bracket dimensions, hatch angles. Six rack apertures per row and inherited economical hull/launcher contours remain simplifications. No invented unit labels. Smoke-tube thin walls need double-sided shader verification.
- Status: **exported, game import unverified**. No CS2 editor material/LOD-switching test, game launch, installation or paid processing was performed.
- Evidence: `Renders/R22_Reference_Audit_Comparison.jpg`, `Renders/R22_Corrections.jpg`, `Renders/R22_LOD_Game_Distance.jpg`; data: `FINAL_FBX_VALIDATION.json`, `FINAL_INSPECTION.json`, `VALIDATION_REPORT.md`, `REAL_WORLD_SCALE_VERIFICATION.md`.

'''+text[end:]
state.write_text(text,encoding='utf-8'); shutil.copy2(state,O/'PROJECT_STATE.md')
groups='\n'.join(f'| {k} | {v:,} |' for k,v in ex['0']['groups'].items())
report=f'''# M1134 R22 — exterior audit and correction pass

**Exported; game import unverified.** The pass restores documented major fittings; it is not a claim of engineering-level accuracy or an exhaustive replica of every bolt.

## Selected configuration and evidence

Early original-hull KZ04A7 display vehicle, raised ETS, M240B and rearward open commander's lid. Primeportal PP015/032/041 capture metadata is 4 August 2006. The separately photographed compatible closed gunner/loader hatches are used as structural evidence, not proof of one exact complete display pose.

- [Hans-Hermann Buehling / Primeportal](https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/): primary arrangement, lights, cupola, roof, side racks, rear, ETS cover and two four-tube smoke banks.
- [Chris Conners / AFV Database](https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html): original-hull structural details and closed hatches. Rear museum photo capture metadata is 29 April 2023. The museum ETS is stowed; its height was not copied to the raised launcher.
- [Ralph Zwilling / Tank-Masters](https://tank-masters.de/?page_id=776): external cross-check only. Page date 2013 is not the photo date; available files include December 2006 and June 2007. No later armor, exhaust mesh cage or arbitrary accessories were transferred.

Every checklist row and its exact local photo identifier is in PROJECT_STATE.md. Saved metadata and HTML are under References. Photographs retain their authors' rights; this private study package does not grant redistribution rights for them.

## Meaningful corrections

- Restored the genuine forward gunner hatch previously removed as an unsupported plate, plus the aft hexagonal loader hatch, supported hinges, handles and economical spring envelopes.
- Replaced contradictory exposed sensor discs with the documented closed protective door; restored eight smoke-launcher exterior shells in two banks, their common carriers, and one defined ETS external connection.
- Corrected the buried driver handle and center viewing structure; rebuilt the cable-guide hood/base and visible cable loop; replaced disconnected towing bars with continuous U shackles.
- Added the port exhaust deflector and correctly oriented external winch capstan/hood. Preserved full rack depth and approved wheels.
- Corrected the rear door's single centered grab, two vertically spaced hinges and latch/rod silhouette; added substantial folded trays and towing eyes; rounded rear red lenses with dark seals; narrowed the oversized ramp gasket.
- Baked defined cover edges, hinge/latch and attachment relief from local modeled sources. No scratch scatter or invented markings. Repaired normal projection at the cupola bearing seat and incorrect plain-region colors on smoke tubes/rear lenses before export.

## Actual file verification

| LOD | Triangles | Vertices | Runtime materials |
|---|---:|---:|---:|
| 0 | {ex['0']['triangles']:,} | {ex['0']['vertices']:,} | {ex['0']['materials']} |
| 1 | {ex['1']['triangles']:,} | {ex['1']['vertices']:,} | {ex['1']['materials']} |
| 2 | {ex['2']['triangles']:,} | {ex['2']['vertices']:,} | {ex['2']['materials']} |

Counts include every exported instance after triangulation, including all eight wheels. LOD0 GLB independently contains {count:,} triangles. Every FBX was actually reimported with image search disabled: counts and dimensions match the export source, zero degenerate triangles, and required native image paths resolve. Tangent normal nodes use Non-Color data at strength 1. Editable source has packed images and hidden matching lower-LOD collections.

All eight original wheel meshes, faces, UVs and transforms match exact source signatures; wheel texture files match R21 byte-for-byte. LOD0 material count increased from ten to eleven to isolate body-normal changes from the wheel material.

Main launcher/lid/gun bidirectional edge checks found no crossing. Each forward tube aperture was sampled with 317 rays; zero hit the lid. Sampled lid-to-main-launcher separation: {qa['clearances']['sampled_lid_launcher_clearance_m']:.3f} m, not a certified global minimum. New mounting contact and clearance were visually inspected from front/side/roof/detail views. Intentional mounting overlaps are retained. Thin single-wall smoke tubes require a double-sided shader; actual CS2 culling remains untested.

### Complete LOD0 component counts

| Source component group | Triangles |
|---|---:|
{groups}
| **Total** | **6,995** |

Wheels use 2,256 triangles (eight complete tire/rim assemblies); the remaining 4,739 cover hull, weapons, lights and fittings. Reviewed hidden faces, redundant axial loops, shallow lid geometry and small curved sections funded additions; no global vehicle decimation was used. High-detail local bake sources are hidden and excluded from all exports.

## Textures and remaining limitations

New affected-parts atlas: 2048×2048 BaseColor, tangent Normal, Roughness, Metallic, Coat and separate AO. Body normals retain inherited source resolution and are composed using reoriented normal mapping; native body maps are 4096². See MATERIAL_BINDINGS.json and TEXTURE_RESOLUTIONS.md for every actual native binding and resolution. BaseColor is sRGB; normal/mask data are linear. MaskMap = R metallic, G coat, B unused zero, A gloss (1−roughness). ControlMask and non-emissive daylight Emissive are supplied. These preserve the existing export profile; they have not been certified against an actual CS2 shader in the editor.

The approved economical hull and main ETS casing were preserved. Racks retain substantial geometry but only six apertures per row; minor retainers, exact weld beads/catches, every fastener, and obscured cable routing remain simplified or uncertain. New bracket/hatch coordinates and display angles are photographic estimates. Tiny new rear hardware shares a constant-paint UV patch intentionally. It does not have unique detailed texel area. No functional articulation, weapon mechanism, full swept-volume animation test or engineering accuracy is claimed.

Lower LODs inherit the major restored assemblies and remain lighter than LOD0. Their counts rose from R21's 3,051/1,377 to 3,568/1,669 because those missing silhouettes are now included. They were not subjected to a separate optimization campaign or forced to earlier 2,500/1,000 targets during this LOD0-focused task. Small inherited differences remain; inspect R22_LOD_Game_Distance.jpg at its actual screen size. Native CS2 material assignment, backface behavior, light emission and in-game LOD switching are **untested**.

No paid processing calls, generation credits, game launch or installed-mod edits were used. R21 source backup hash verified unchanged; earlier archives remain in place.
'''
(O/'VALIDATION_REPORT.md').write_text(report,encoding='utf-8')
bounds=qa['component_bounds']; dim=ex['0']['dimensions_m']
scale=f'''# Real-world scale assessment — R22

**Meter-unit FBX round trip verified. Exact dimensional certification for this early M1134 configuration remains unverified.** Approved hull and axle positions were preserved; no bounding-box stretching was performed.

Measured after actual final FBX reimport (width X / length Y / vertical extent Z):

| Assembly | Width m | Length m | Vertical extent m |
|---|---:|---:|---:|
| Entire static deployed vehicle | {dim[0]:.4f} | {dim[1]:.4f} | {dim[2]:.4f} |
'''
for k,v in bounds.items():scale+='| '+k.replace('_',' ')+' | '+' | '.join(f'{x:.4f}' for x in v['dimensions_m'])+' |\n'
scale+='''
Vertical extent of an isolated component is not its height above ground. Bare-hull underside is approximately Z 0.540 m and roof Z 2.130 m; complete vehicle top Z 3.374 m. Mirrors set full width. Rear trays and the shaped front shackle silhouette increase external length from R21's 7.0735 m to 7.1910 m without changing the hull.

Retained measured axle centers: X ±1.2000 m; Y 2.0500, 0.6550, −0.8700, −2.2650 m; Z 0.5500 m. Front/rear span 4.3150 m; successive spacing 1.3950 / 1.5250 / 1.3950 m. Tires are 1.1000 m diameter and approximately 0.3470 m wide. These are model/photographic estimates, not verified manufacturer measurements. All wheel geometry and transforms were protected in this task.

The existing reference assessment cites U.S. Army TB 55-46-1 (2023), printed p.3-25 / PDF p.57, A83852: index01 operational 294×125×142 in (7.4676×3.1750×3.6068 m); index02 reduced 270×112×105 in (6.8580×2.8448×2.6670 m). Other listed armor/cargo configurations have different bounds. These describe complete transport/equipment states, not a dimensioned bare hull or the selected 2006 display vehicle with deployed ETS.

Source: https://api.army.mil/e2/c/downloads/2025/08/28/938ee3d2/tb-55-46-1-2023.pdf . The inherited source assessment is preserved in Backup/R21_SCALE_ASSESSMENT.txt. It does not uniquely calibrate this photographic configuration. A dimensioned original-hull M1134 drawing or corroborated vehicle measurements is still needed to certify axle spacing, tire size, hull bounds and deployed launcher height. The model is not claimed to exactly match the Army transport row.

All LODs retain the same origin and unit scale. LOD1 inherited tire simplification extends approximately 16 mm below zero; LOD2 bottoms approximately 7 mm above zero and omits mirrors. These inherited bounds differences are disclosed rather than moving the approved LOD0 geometry. Do not auto-center each LOD separately.
'''
(O/'REAL_WORLD_SCALE_VERIFICATION.md').write_text(scale,encoding='utf-8'); shutil.copy2(A/'REAL_WORLD_SCALE_VERIFICATION.txt',O/'Backup/R21_SCALE_ASSESSMENT.txt')
bindings=json.loads((O/'MATERIAL_BINDINGS.json').read_text()); lines=['# Actual native texture bindings','', '| Material | BaseColor px | Normal px | MaskMap px |','|---|---|---|---|']
for bind in bindings:
 sizes=['×'.join(map(str,Image.open(O/'CS2_Import'/bind['maps'][k]).size)) for k in ['BaseColor','Normal','MaskMap']]
 lines.append('| '+bind['material']+' | '+' | '.join(sizes)+' |')
(O/'TEXTURE_RESOLUTIONS.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
(O/'CS2_IMPORT_STEPS.txt').write_text('EXPORTED, GAME IMPORT UNVERIFIED\n1. Import CS2_Import/M1134_R22_LOD0.fbx as an opaque static vehicle/prop using meter scale, shared original origin and no automatic per-LOD centering.\n2. Bind LOD1 and LOD2 from the matching R22 files. Their inherited fine simplifications differ; choose screen-size thresholds in the actual editor.\n3. Assign materials from MATERIAL_BINDINGS.json. BaseColor sRGB, tangent normal and other data linear. MaskMap RGBA = metallic/coat/unused/gloss; this is the existing package profile, not a shader certification. Check selected CS2 shader channel interpretation before use.\n4. Verify tangent orientation, glass/reflector treatment, recoloring, snow/control mask, backface culling and separate emission. Smoke shells and selected thin fittings need double-sided display. Daylight renders disable emission; Emissive maps are included separately.\n5. Inspect LOD0 detail placement, all LOD transitions at normal screen sizes, scale next to a known object and runtime performance. No CS2 editor or in-game test was performed. No installed game/mod files were changed.\n',encoding='utf-8')
(F/'SOURCES_AND_RIGHTS.txt').write_text('Reference-only photographic study. Images are not model textures and retain their authors\' rights. No redistribution license is implied.\nPrimeportal / Hans-Hermann Buehling: https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/\nAFV Database / Chris Conners: https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html\nTank-Masters / Ralph Zwilling: https://tank-masters.de/?page_id=776\nSee PROJECT_STATE.md and PHOTO_DATES.json for configuration/date distinctions.\n',encoding='utf-8')
# Correct stale pre-export wording without altering any geometry.
sv=json.loads((O/'SURFACE_REPAIR_VALIDATION.json').read_text());sv['smoke_tubes']='dark exterior metal; open single-wall shells with inset shadows; double-sided display required'; (O/'SURFACE_REPAIR_VALIDATION.json').write_text(json.dumps(sv,indent=2))
(O/'REPRODUCE.txt').write_text('LOCAL REPRODUCTION — Blender 5.3 and external Python with Pillow/numpy\nKeep M1134/Scripts adjacent to M1134/M1134_R22_Exterior_Audit when unpacking. Scripts derive paths from that layout. Run Blender scripts with blender --background --python <script>; run external image/map scripts with Python. No paid operations. Preserve Backup.\nOrder: r22_build.py, r22_optimize.py, r22_bake.py; r22_support_repair.py is idempotent and only needed if an old low carrier is encountered. Then r22_body_bake.py; external r22_maps.py; external r22_atlas_io.py prepare; Blender r22_surface_repair.py; external r22_atlas_io.py write; external r22_maps.py; Blender r22_finalize.py. Inspect neutral results before r22_export.py. Then r22_verify_views.py and external r22_package.py.\nThe included final editable Blend also retains local high-detail sources for inspection/rebake. Work intermediates are excluded from the archive and are recreated by the pipeline. Root PROJECT_STATE.md is optional in a newly unpacked reproduction; use the delivered copy. r22_audit.py is an original discovery record and expects the full preceding workspace; rebuilding final geometry starts at r22_build.py using the supplied R21_LOD0_ONLY backup and existing audit JSON.\n',encoding='utf-8')
S=O/'Scripts'; S.mkdir(exist_ok=True)
scripts=list((R/'Scripts').glob('r22_*.py'))+[R/'Scripts'/n for n in ['r20_export.py','r20_lower_lods.py','r8_render_verify.py','r21_verify.py','r19_finish_surfaces.py']]
for p in scripts:shutil.copy2(p,S/p.name)
# Final package excludes large transient bake work and automatic blend1 backups.
files=[p for p in O.rglob('*') if p.is_file() and p.suffix!='.blend1' and not any(x in ['Work','Scripts'] for x in p.relative_to(O).parts) and p.name not in ['SHA256.json'] and not p.name.startswith(('Inspect_','Small_','Actual_FBX_Contact','Final_Detail_Contact','PP002_Preview'))]
(O/'SHA256.json').write_text(json.dumps({str(p.relative_to(O)):hashlib.sha256(p.read_bytes()).hexdigest() for p in files},indent=2))
archive=R/'M1134_R22_Exterior_Audit_Exported_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
 for p in files+[O/'SHA256.json']:z.write(p,Path('M1134')/O.name/p.relative_to(O))
 for p in S.iterdir():z.write(p,Path('M1134/Scripts')/p.name)
with zipfile.ZipFile(archive) as z:assert z.testzip() is None
print(json.dumps({'archive':str(archive),'MB':round(archive.stat().st_size/1e6,1),'LOD_triangles':{k:v['triangles'] for k,v in ex.items()},'CRC':'passed','R21_backup':'hash matched','paid_operations':0},indent=2))
