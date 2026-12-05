from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageOps
import json,shutil,hashlib,zipfile,struct
R=Path(__file__).resolve().parents[1];A=R/'M1134_R23_Focused_Exterior';O=R/'M1134_R24_Tube_Guide_Repair';V=O/'Renders';F=O/'References';d=json.loads((O/'FINAL_FBX_VALIDATION.json').read_text());scale=json.loads((O/'SCALE_MEASUREMENTS.json').read_text());build=json.loads((O/'BUILD_VALIDATION.json').read_text());old=json.loads((O/'R23_TARGET_AUDIT.json').read_text());p=d['FBX_reimport'];assert p['triangles']<7000
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',34);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',26)
def cell(canvas,path,x,y,w,h,label):
 im=ImageOps.contain(Image.open(path).convert('RGB'),(w,h-65),Image.Resampling.LANCZOS);canvas.paste(im,(x+(w-im.width)//2,y+65+(h-65-im.height)//2));ImageDraw.Draw(canvas).text((x+15,y+13),label,font=font,fill=(30,38,42))
labels=[('Guide','Short rounded guide insert'),('Smoke','Bore depth and mounts'),('Bore_Axial','View directly into four bores'),('Cable','Unsupported black run removed')]
sheet=Image.new('RGB',(3200,4*1080),(241,243,242))
for i,(name,label)in enumerate(labels):
 cell(sheet,V/f'Before_{name}.png',0,i*1080,1600,1080,'R23 / '+label);cell(sheet,V/f'FBX_{name}.png',1600,i*1080,1600,1080,'R24 actual FBX / same camera')
 pair=Image.new('RGB',(3600,1280),(241,243,242));cell(pair,V/f'Before_{name}.png',0,0,1800,1280,'R23 / '+label);cell(pair,V/f'FBX_{name}.png',1800,0,1800,1280,'R24 FBX reimport');pair.save(V/f'Comparison_{name}.jpg',quality=95)
sheet.save(V/'R24_Repair_Comparison.jpg',quality=95);sheet.resize((1440,1944),Image.Resampling.LANCZOS).save(V/'R24_Comparison_Preview.jpg',quality=92)
for name in ['PP_015.jpg','PP_083.jpg','PP_057.jpg','PP_096.jpg','PP_023.jpg','PP_038.jpg']:shutil.copy2(R/'M1134_R22_Exterior_Audit/References'/name,F/name)
original=A/'M1134_R23_EDITABLE.blend';backup=O/'Backup/R23_UNCHANGED.blend';assert hashlib.sha256(original.read_bytes()).digest()==hashlib.sha256(backup.read_bytes()).digest()
inherited={}
for f in (A/'CS2_Import').glob('*.png'):
 copy=O/'CS2_Import'/f.name;assert f.read_bytes()==copy.read_bytes();inherited[f.name]=hashlib.sha256(copy.read_bytes()).hexdigest()
b=(O/'M1134_R24_LOD0.glb').read_bytes();n=struct.unpack_from('<I',b,12)[0];g=json.loads(b[20:20+n]);gt=sum(g['accessors'][q['indices']]['count']//3 for node in g['nodes']if'mesh'in node for q in g['meshes'][node['mesh']]['primitives']);assert gt==p['triangles']
(O/'BACKUP_MAP_GLB_VALIDATION.json').write_text(json.dumps({'R23_unchanged_sha256':hashlib.sha256(original.read_bytes()).hexdigest(),'protected_native_map_hashes':inherited,'GLB_triangles_all_instances':gt},indent=2))
groups='\n'.join(f'| {k} | {v:,} |'for k,v in p['groups'].items());shifts=', '.join(f"bank {x['bank']}: {x['outboard_shift_m']*1000:.1f} mm"for x in build['banks'])
report=f'''# M1134 R24 — tube, cable and guide repair

**Complete LOD0: {p['triangles']:,} exported triangles, {p['vertices']:,} vertices, {p['materials']} runtime materials. Actual FBX reimport verified; game import unverified.** R23 is preserved with a matching source backup. No paid generation, new model downloads, game launch or installed-mod changes.

## Demonstrated issues and corrections

- R23's eight smoke tubes had outer walls only. Aperture rays encountered a carrier/casing inside four bores, while four others looked through to the background. Each tube now has one deliberate flat rear base; there are no additional internal support planes or pointed fan centers. Closed carriers sit behind the rear bases. All **392 parallel aperture rays** on the final FBX hit only the intended tube bases; zero hit a carrier or casing first.
- The documented 4+4 grouping and existing axes are retained. Rear ends were moved outboard only enough to clear the casing ({shifts}); the inboard rear edge has a 4 mm casing clearance. Exterior length is retained at 0.235 m and diameter 0.084 m. These remain photo-derived dimensions. Rear bases are economical visual closures at the modeled tube ends, not a reconstruction or verification of internal weapon components. The photographs support open cylindrical mouths and external proportions, not an exact internal depth specification.
- The R23 black L-shaped run beside the pedestal entered the column and ended above the roof without a modeled connector. PP023/038 do not establish that particular exposed route or endpoint. The unsupported run is removed. This does not assert that the real vehicle has no wiring.
- PP057/096 show a compact rounded rectangular guide insert between cast side housings. R23's outer mouth was 0.248×0.330 m with approximately 0.195 m projection/depth. The replacement's outer insert is 0.200×0.240 m and its throat approximately 0.088 m deep; the large conical flare is gone. These are model measurements fitted photographically, not manufacturer component dimensions. The approved broad base, cast ribs and their hull fitting are unchanged. Side housings are closed; the exposed rope eye enters the rear recess. Hidden winch return/mechanisms are not detailed or claimed functional.

## Preserved work and file verification

{len(build['protected_signatures'])} unchanged meshes retain exact coordinates, topology, UVs, transforms and material names: hull, eight wheels, M240B/mount, lights, racks, cupola, hatches, shackles and other approved exterior work. Original native texture files match R23 byte-for-byte. Only a new 1024² affected-parts PBR atlas was added, with normal/data channels in Non-Color, tangent +Y normals at strength 1 and separate AO. Source local high-detail meshes are retained hidden in the editable Blend.

FBX reimport used image search disabled. Source and actual imported counts/bounds match; zero degenerate triangles; all BaseColor/Normal/Roughness/Metallic paths resolve inside CS2_Import. The GLB independently contains {gt:,} triangles counting every instance. Main launcher/hatch/gun static clearance tests still pass. No articulation, swept-volume or gameplay claim is made.

| Final component group | Triangles |
|---|---:|
{groups}
| **Complete LOD0** | **{p['triangles']:,}** |

The tube bodies and guide insert remain economical thin render shells. Their inside surfaces require two-sided display; rear bases are actual geometry. This is verified in Blender/FBX renders, not in a CS2 shader. The clear-bores ray tests are geometry checks and do not certify native shader culling. No approved assemblies were reduced to fund this pass.

## Evidence, references and uncertainty

Renders/Comparison_*.jpg are matched before/after crops; FBX_*.png are actual final FBX-reimport renders; FBX_Full.png is the full vehicle. Normal inspection lighting, daylight emission disabled, no AO multiplied into base color. Exact component dimensions/angles remain estimates; no new features were borrowed from another configuration. R23/R22 lower LODs remain preserved separately and were not silently relabeled as updated R24 assets.

- Hans-Hermann Buehling / Primeportal, early KZ04A7 display vehicle, PP015/083 tubes, PP057/096 guide, PP023/038 underside: https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/ . Existing photographs were reused; rights remain with the photographer.
- Scale status is documented separately in SCALE_VERIFICATION.md; engine testing in CS2_IMPORT_STATUS.md.

## Reproduction

Blender 5.3 and external Python/Pillow/numpy. With the preserved R23 folder available, run r24_audit.py, r24_build.py, r24_checks.py, r24_bake.py, r24_seat_recess.py; external r24_maps.py; inspect r24_preview.py; then r24_export_verify.py and external r24_package.py. Scripts sit beside the R24 folder. Work intermediates and the R23 backup remain in the workspace and are excluded from the archive. Existing r23_build.py/r22_bake.py/r22_finalize.py/r8_render_verify.py/r20_export.py/r21_verify.py provide reused helpers.
'''
(O/'VALIDATION_REPORT.md').write_text(report,encoding='utf-8')
rows=[]
for k in ['complete','bare_hull']:
 v=scale[k];rows.append('| '+k.replace('_',' ')+' | '+' | '.join(f'{x:.4f}'for x in v['dimensions_m'])+' |')
tires='\n'.join('| '+name+' | '+' | '.join(f'{v:.4f}'for v in info['center_m'])+' |'for name,info in sorted(scale['tires'].items()))
(O/'SCALE_VERIFICATION.md').write_text(f'''# Actual scale verification — R24

**Verified:** meter-unit source/FBX round trip at unit scale {scale['unit_scale']}; actual imported bounds, ground contact and eight tire bounding-box centers measured below. Approved hull/wheel geometry was not stretched or rescaled.

**Not verified:** exact real-world dimensional agreement with the selected early M1134 and raised launcher configuration. Meter units alone do not certify 1:1 accuracy.

| Measured after FBX reimport | Width X m | Length Y m | Vertical extent Z m |
|---|---:|---:|---:|
{chr(10).join(rows)}

Bare hull underside Z {scale['bare_hull']['min_m'][2]:.4f} m, roof Z {scale['bare_hull']['max_m'][2]:.4f} m. Component vertical extent is not height above the ground. Mirrors set the complete width, and deployed equipment sets complete height. Source and FBX dimensions agree within 0.0001 m.

| Imported tire bounds midpoint | X m | Y m | Z m |
|---|---:|---:|---:|
{tires}

The table uses tire-bounds midpoints, not engineering pivot measurements. Y/Z locate the circular tire centers; lateral X includes the modeled asymmetric tire profile and need not equal the wheel object's nominal pivot. Retained front/rear axle span along Y is 4.3150 m; successive spacings 1.3950 / 1.5250 / 1.3950 m; tire diameter 1.1000 m. These are verified model measurements and inherited photographic estimates, not newly certified manufacturer dimensions.

Prior dimension research is retained in the R22 scale assessment. U.S. Army TB 55-46-1 lists differing complete operational/reduced transport configurations (A83852), not a calibrated bare-hull drawing for this specific photographed vehicle: https://api.army.mil/e2/c/downloads/2025/08/28/938ee3d2/tb-55-46-1-2023.pdf . The model does not exactly match a uniquely established row. A matching dimensioned drawing or measured vehicle is still required for engineering-level 1:1 certification. Tube/guide component sizes in the validation report are photographic estimates.
''',encoding='utf-8')
(O/'CS2_IMPORT_STATUS.md').write_text('''# Game-import status — R24

**Exported, game import unverified.** Blender source reopening, actual FBX reimport, texture paths, scale roundtrip and static geometry checks ran. Cities: Skylines II editor import, native material appearance, culling, gameplay and LOD switching did not run. No installed mod was changed.

Files: CS2_Import/M1134_R24_LOD0.fbx; material bindings in MATERIAL_BINDINGS.json. BaseColor is sRGB; tangent Normal and masks linear. The retained export profile packs MaskMap RGBA as metallic / coat / unused zero / gloss (1−roughness). ControlMask and daylight-black Emissive are supplied, along with separate PBR source maps. This preserves the established package profile, not a certification of a selected actual CS2 shader.

Remaining integration checks:

1. Import the FBX at meter scale and its existing shared origin; confirm size against a known asset.
2. Assign the actual intended CS2 shader and maps; verify mask packing, normal orientation, glass/lens response, recoloring and emission.
3. Verify two-sided rendering for smoke shells and the guide insert. Their rear tube bases are geometry, while their thin walls rely on the material's double-sided setting.
4. Associate/review lower LODs from the preserved earlier package. They have not been relabeled or certified as R24; inspect major transitions and screen-size thresholds.
5. Check in-game placement, illumination, LOD switching and performance before distribution.
''',encoding='utf-8')
state=R.parents[1]/'PROJECT_STATE.md';text=state.read_text(encoding='utf-8');heading='## R24 tube/guide repair'
if heading in text:text=text[:text.index(heading)]
text+='\n'+heading+f''' — 17 November 2026

R23 preserved and backed up in `Asset_Work/M1134/M1134_R24_Tube_Guide_Repair/Backup/R23_UNCHANGED.blend`. Final LOD0: **{p['triangles']:,} triangles**, actual FBX reimport verified. {len(build['protected_signatures'])} approved meshes unchanged, including hull, wheels, gun/lights/racks/hatches and the guide base/ribs.

- Smoke: PP015/083; two 4-tube banks/axes retained, rear ends clear of casing, closed carriers behind rear bases. 392 actual-FBX aperture rays hit only intended tube bases. Thin shells still require a native double-sided-material check.
- Black pedestal run: removed; PP023/038 do not verify that route/end connection. No replacement connector invented.
- Guide: PP057/096; compact rounded rectangular insert replaces funnel. Model insert 0.200×0.240 m with ~0.088 m throat; photographic estimates. Exposed rope eye enters rear recess; no functional internal winch modeled.
- Texture scope: new 1024² atlas; all inherited native texture bytes unchanged. Source, FBX, GLB, PBR/native maps and matched crops in the R24 folder.
- Scale: measured imported dimensions and axle centers in `SCALE_VERIFICATION.md`; meter roundtrip verified, exact configuration-specific real-world match unresolved.
- Game: `CS2_IMPORT_STATUS.md` = exported, game import unverified. No game launch/install or paid processing.
'''
state.write_text(text,encoding='utf-8');shutil.copy2(state,O/'PROJECT_STATE.md')
S=O/'Scripts';S.mkdir(exist_ok=True);scripts=list((R/'Scripts').glob('r24_*.py'))+[R/'Scripts'/n for n in ['r23_build.py','r22_bake.py','r22_finalize.py','r8_render_verify.py','r20_export.py','r21_verify.py']]
for f in scripts:shutil.copy2(f,S/f.name)
files=[f for f in O.rglob('*')if f.is_file()and f.suffix!='.blend1'and not any(c in ['Work','Backup','Scripts','__pycache__']for c in f.relative_to(O).parts)and f.name!='SHA256.json'and not f.name.startswith(('Preview_','Inspect_'))]
(O/'SHA256.json').write_text(json.dumps({str(f.relative_to(O)):hashlib.sha256(f.read_bytes()).hexdigest()for f in files},indent=2));archive=R/'M1134_R24_Tube_Guide_Repair_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=5)as z:
 for f in files+[O/'SHA256.json']:z.write(f,Path('M1134')/O.name/f.relative_to(O))
 for f in S.iterdir():z.write(f,Path('M1134/Scripts')/f.name)
with zipfile.ZipFile(archive)as z:assert z.testzip()is None
print(json.dumps({'archive':str(archive),'MB':round(archive.stat().st_size/1e6,1),'triangles':p['triangles'],'FBX_bore_rays':392,'zip_CRC':'passed','exact_real_world_configuration_scale':'unverified','game_import':'unverified','paid_processing':0},indent=2))
