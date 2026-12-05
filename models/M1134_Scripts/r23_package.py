from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageOps
import json,shutil,hashlib,zipfile,struct
R=Path(__file__).resolve().parents[1];A=R/'M1134_R22_Exterior_Audit';O=R/'M1134_R23_Focused_Exterior';V=O/'Renders';F=O/'References'
d=json.loads((O/'FINAL_FBX_VALIDATION.json').read_text());a=json.loads((O/'BUILD_AUDIT.json').read_text());p=d['FBX_reimport'];assert p['triangles']<7000
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',35);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',27)
names=[('Shackle','Towing shackles and attachment webs'),('Rack','Rack depth, bays and retainers'),('Guide','Cable-guide housing and mounting base'),('Cupola','Cupola seat / projection repair'),('Smoke','Staggered smoke-tube groups'),('Rear','Rear roof hinge and spring silhouette'),('Ramp','Ramp latch and door hinges')]
def cell(canvas,path,x,y,w,h,label):
 im=ImageOps.contain(Image.open(path).convert('RGB'),(w,h-64),Image.Resampling.LANCZOS);canvas.paste(im,(x+(w-im.width)//2,y+64+(h-64-im.height)//2));ImageDraw.Draw(canvas).text((x+15,y+13),label,font=font,fill=(31,37,42))
board=Image.new('RGB',(2800,4*1020),(241,243,242))
for i,(name,label)in enumerate(names):
 pair=Image.new('RGB',(3600,1280),(241,243,242));cell(pair,V/f'Before_{name}.png',0,0,1800,1280,'R22 before / '+label);cell(pair,V/f'FBX_{name}.png',1800,0,1800,1280,'R23 actual FBX / same camera and lighting');pair.save(V/f'Comparison_{name}.jpg',quality=95)
 cell(board,V/f'FBX_{name}.png',(i%2)*1400,(i//2)*1020,1400,1020,label)
cell(board,V/'FBX_Rack_Opposite.png',1400,3060,1400,1020,'Opposite-side rack / actual FBX')
board.save(V/'R23_Corrected_Areas.jpg',quality=94);board.resize((1400,2040),Image.Resampling.LANCZOS).save(V/'R23_Crops_Preview.jpg',quality=92)
diag=Image.new('RGB',(3600,1260),(241,243,242));cell(diag,V/'FBX_Cupola.png',0,0,1800,1260,'Repaired normal ON / strength 1');cell(diag,V/'FBX_Cupola_NormalOff.png',1800,0,1800,1260,'Normal OFF / same lighting');diag.save(V/'Cupola_Normal_Verification.jpg',quality=95)
# Archive only relevant existing photographs; no new research or paid assets.
refs=['PP_032.jpg','PP_033.jpg','PP_041.jpg','PP_042.jpg','PP_057.jpg','PP_096.jpg','PP_015.jpg','PP_083.jpg','AFV_m1134rearhatch1.jpg','AFV_m1134rear.jpg']
for name in refs:shutil.copy2(A/'References'/name,F/name)
original=A/'M1134_R22_EDITABLE.blend';backup=O/'Backup/R22_UNCHANGED.blend';assert hashlib.sha256(original.read_bytes()).digest()==hashlib.sha256(backup.read_bytes()).digest()
b=(O/'M1134_R23_LOD0.glb').read_bytes();n=struct.unpack_from('<I',b,12)[0];g=json.loads(b[20:20+n]);gt=sum(g['accessors'][q['indices']]['count']//3 for node in g['nodes']if'mesh'in node for q in g['meshes'][node['mesh']]['primitives']);assert gt==p['triangles']
native_hashes={}
for f in(A/'CS2_Import').glob('*.png'):
 target=O/'CS2_Import'/f.name;assert f.read_bytes()==target.read_bytes();native_hashes[f.name]=hashlib.sha256(target.read_bytes()).hexdigest()
(O/'BACKUP_TEXTURE_GLB_VALIDATION.json').write_text(json.dumps({'R22_original_sha256':hashlib.sha256(original.read_bytes()).hexdigest(),'backup_matches':True,'all_inherited_native_maps_unchanged':native_hashes,'GLB_all_instances_triangles':gt},indent=2))
ledger='\n'.join(f"| {x['step']} | {x['change']:+,} |"for x in a['steps'])
cleanup=-sum(v.get('duplicate_triangles',0)+v.get('hidden_triangles',0)for v in a['post_face_cleanup'].values());bevel=-sum(v.get('shallow_bevel_triangles_moved_to_bake',0)for v in a['post_face_cleanup'].values());refchange=json.loads((O/'REFERENCE_FINALIZATION.json').read_text())['change'];net=p['triangles']-6995
groups='\n'.join(f'| {k} | {v:,} |'for k,v in p['groups'].items())
report=f'''# M1134 R23 — focused exterior correction pass

**LOD0 exported and actually FBX-reimport verified; Cities: Skylines II import unverified.** R22 is preserved as the source and unchanged backup. No installed-mod edits, game launch, paid generation or new downloaded model assets were used.

## Result and verification

- Complete LOD0: **{p['triangles']:,} triangles**, **{p['vertices']:,} vertices**, **{p['materials']} runtime materials**. All wheels, weapons and attachments count; evaluated triangulation and actual FBX/GLB instance counts agree. Zero degenerate triangles.
- {d['protected_meshes_UVs_transforms_material_names_unchanged']} protected meshes retain exact geometry, faces, UVs, transforms and material names. This includes all eight wheels, approved hull except the explicitly requested ramp hinges, all lights/lenses, M240B and gun mount. Inherited native texture bytes match R22. Material node graphs used for temporary baking were restored; final materials resolve on actual FBX reimport with image search disabled.
- Bounds after FBX reimport: width **{p['dimensions_m'][0]:.4f} m**, length **{p['dimensions_m'][1]:.4f} m**, height **{p['dimensions_m'][2]:.4f} m**. Meter unit scale is verified; axle positions and hull were not rescaled. New shackles change external front extent. Exact early-M1134 dimensional certification remains unresolved, as in R22.
- Main launcher/lid/gun edge checks pass; 317 forward rays per tube opening do not hit the lid. These static checks are not deployment-animation or swept-volume certification.

## Six corrections

1. Larger forged U-shaped towing shackles, transverse pins and cast attachment webs replace the small loops and generic rectangular lugs. PP032 supports their external shape; dimensions are photographic estimates.
2. Rack depth increased from approximately 0.18 m to 0.295 m between web/return edges, with two photographed internal retainers forming three bays per side, folded returns and seated mounting feet. Retainers have 6 mm geometric edge thickness. True perforation openings remain; six apertures per row are still an economical simplification, not a hole-for-hole reproduction. PP033/041/042.
3. Rebuilt flared cable-guide exit, recessed bore, side housings, diagonal cast ribs and broad forked mounting base. Complete assembly is rigidly fitted to the actual approved hull slope, with restrained spacer clearance. Fine washers and shallow relief are baked. PP057/096.
4. Black cupola rectangles were normal-map projection misses, not openings. The lower eight-sided seat has a 0.452 m source radius; its flat-face midpoint falls about 34.4 mm inside the circular source, exceeding the old 25 mm cage. A 50 mm cage and clean outward-facing source repair all six texture regions. Normal-map strength stays 1. The ON/OFF comparison is included; the normal map was not simply disabled.
5. Eight smoke tubes now form two staggered four-tube groups with distinct forward/outward axes and proper relative heights. They have eight-sided silhouettes, supporting carriers, and round local bake sources. PP015/083 supports visible grouping and relative inclination; exact angles remain estimated. Thin tube shells require a double-sided material; actual engine culling is untested.
6. Broader rear roof hinge/spring barrel, cast supports and exposed ends replace the small envelope. Ramp/door hardware has distinct hinge barrels, leaves, latch shaft and shaped operating lever. Fine spring relief is baked. AFV rearhatch1 and rear photographs support compatible structural details; their stowed launcher configuration was not copied.

## Reallocation

| Geometry step | Triangle change |
|---|---:|
{ledger}
| Duplicate/concealed-face cleanup | {cleanup:+,} |
| Shallow tube-rim bevel transferred to bake, circular bores retained | {bevel:+,} |
| Solid cable cut-end closure | +3 |
| Reference retainer correction and physical folded edges | {refchange:+,} |
| **Net from R22 6,995** | **{net:+,}** |

Shallow cupola interior surrounds use baked relief on solid backing planes; the outer frame and recess geometry remain. Lid edge relief and the 13 mm tube-rim outer bevel use local retained sources. Covered rim undersides and reviewed buried faces were removed. No global decimation, wheel reduction or light/gun simplification was used.

| Final source group | Triangles |
|---|---:|
{groups}
| **Total** | **{p['triangles']:,}** |

## Materials, evidence and limits

One new 2048² affected-parts atlas contains BaseColor, tangent Normal, Roughness, Metallic, Coat and separate AO. Fine fasteners, spring relief and shallow edges are locally modeled/baked. The existing maps remain unchanged. Native MaskMap RGBA retains metallic/coat/unused-zero/gloss (1−roughness); ControlMask and black daylight Emissive are included. Channel interpretation has not been tested in a selected CS2 shader. Normal/data maps are Non-Color; normal strength 1. Neutral daylight comparisons do not multiply AO into base color and disable emission.

Renders/Comparison_*.jpg provide full 1800-pixel before/after panels under identical lighting. FBX_*.png are actual FBX-reimport crops; FBX_Full.png is the full vehicle. No unrelated whole-vehicle reshaping was performed. R22 lower LODs remain preserved; this focused delivery revises LOD0. Their major detail transitions require an integration review before production use, and they are not relabeled as newly verified R23 LODs.

Minor fitting dimensions/angles remain photographic estimates. Rack aperture count and inherited hull/launcher contours remain simplified. No functional mechanisms, engineering accuracy or game-tested behavior are claimed.

Reference photos reused: Hans-Hermann Buehling / Primeportal 2006 KZ04A7 display vehicle; compatible structural closeups by Chris Conners / AFV Database. Rights remain with the photographers; the reference copies are for this study, not a redistribution license.

- https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/
- https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html

## Reproduce

Blender 5.3, external Python with Pillow/numpy. Keep Scripts beside the R23 output folder. Start with r23_audit.py using existing R22, then r23_before.py and r23_hidden_audit.py. Run r23_build.py, r23_budget.py, r23_bake.py, r23_seat_reproject.py, r23_fit.py, r23_finish_repair.py, r23_reference_finalize.py; external r23_maps.py; inspect using r23_preview.py; then r23_export_verify.py. Render-only r23_shackle_framing.py and r23_detail_framing.py produce the complete matched crops. Finish with external r23_package.py. The editable Blend retains hidden high-detail sources. Existing r22_bake.py/r22_finalize.py/r8_render_verify.py/r20_export.py/r21_verify.py supply reused helpers. Work intermediates are regenerated and excluded from the archive. The preserved R22 source and backup remain in the workspace.
'''
(O/'VALIDATION_REPORT.md').write_text(report,encoding='utf-8')
state=R.parents[1]/'PROJECT_STATE.md';text=state.read_text(encoding='utf-8');heading='## R23 focused correction pass'
if heading in text:text=text[:text.index(heading)]
text+='\n'+heading+f''' — 16–17 November 2026

Base and backup: R22 retained unchanged; `Asset_Work/M1134/M1134_R23_Focused_Exterior/Backup/R22_UNCHANGED.blend`. Final: {p['triangles']:,} LOD0 triangles after actual FBX reimport; editable Blend, GLB, native/PBR maps and corrected-area crops in the R23 folder. Wheels, hull (apart from requested ramp hinges), lights, M240B and gun mount protected. No game/editor test or installed-mod change.

| Requested area | Final status | Evidence / representation |
|---|---|---|
| Front shackles and webs | Present, rebuilt | PP032; forged U form, pin and cast support |
| Side racks | Present, refined | PP033/041/042; deeper returns, two internal retainers / three bays; real but simplified perforations |
| Cable guide | Present, rebuilt | PP057/096; broad forked base, bell exit, ribs; fitted to actual hull slope |
| Cupola black patches | Repaired projection artifact | Normal OFF and gray diagnosis; 50 mm reprojection cage; normal strength 1 |
| Smoke banks | Present, regrouped | PP015/083; staggered 4+4, angles estimated; thin-wall shader check pending |
| Rear roof/ramp hardware | Present, rebuilt | AFV rearhatch1/rear; broad hinge barrel, supports, hinge leaves and latch silhouette |

References reused from R22 and copied to `R23_Focused_Exterior/References`. Detailed counts/reallocation: `BUILD_AUDIT.json` and `VALIDATION_REPORT.md`. Final verification: `FINAL_FBX_VALIDATION.json`. R22 lower LODs are preserved; they were not relabeled as updated R23 assets. Exact variant dimensions, functional animation and native CS2 shader/LOD behavior remain unverified.
'''
state.write_text(text,encoding='utf-8');shutil.copy2(state,O/'PROJECT_STATE.md')
(O/'CS2_IMPORT_STATUS.txt').write_text('EXPORTED, GAME IMPORT UNVERIFIED\nR23 focuses LOD0. Import CS2_Import/M1134_R23_LOD0.fbx at meter scale/shared origin. Bind maps from MATERIAL_BINDINGS.json: BaseColor sRGB; tangent normal and masks linear; MaskMap RGBA metallic/coat/unused/gloss. Verify the selected actual CS2 shader, culling, control mask and emission in the editor. Smoke tubes and selected thin metal returns require double-sided display. R22 lower LODs are preserved separately, not silently relabeled or certified against R23. Review visible major shape transitions before production. No game/mod was launched or altered.\n',encoding='utf-8')
S=O/'Scripts';S.mkdir(exist_ok=True)
scripts=list((R/'Scripts').glob('r23_*.py'))+[R/'Scripts'/n for n in ['r22_bake.py','r22_finalize.py','r8_render_verify.py','r20_export.py','r21_verify.py','r19_finish_surfaces.py']]
for f in scripts:shutil.copy2(f,S/f.name)
files=[f for f in O.rglob('*')if f.is_file()and f.suffix!='.blend1'and not any(c in ['Work','Backup','Scripts']for c in f.relative_to(O).parts)and f.name!='SHA256.json'and not f.name.startswith(('Preview_','Inspect_','Framing_'))]
(O/'SHA256.json').write_text(json.dumps({str(f.relative_to(O)):hashlib.sha256(f.read_bytes()).hexdigest()for f in files},indent=2))
archive=R/'M1134_R23_Focused_Exterior_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=5)as z:
 for f in files+[O/'SHA256.json']:z.write(f,Path('M1134')/O.name/f.relative_to(O))
 for f in S.iterdir():z.write(f,Path('M1134/Scripts')/f.name)
with zipfile.ZipFile(archive)as z:assert z.testzip()is None
print(json.dumps({'archive':str(archive),'MB':round(archive.stat().st_size/1e6,1),'LOD0_triangles':p['triangles'],'zip_CRC':'passed','R22_preserved':True,'paid_operations':0},indent=2))
