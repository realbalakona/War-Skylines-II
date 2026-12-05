from pathlib import Path
import json,hashlib,zipfile,struct,shutil,math
from PIL import Image,ImageDraw,ImageFont,ImageOps
R=Path(__file__).resolve().parents[1];O=R/'M1134_R21_Hatch_Relationship';A=R/'M1134_R20_Rebuild';V=O/'Renders';F=O/'References'
d=json.loads((O/'FINAL_FBX_VALIDATION.json').read_text());build=json.loads((O/'BUILD_VALIDATION.json').read_text());old=json.loads((O/'R20_RELATIONSHIP_AUDIT.json').read_text());ex=d['exports'];font=ImageFont.truetype(r'C:\Windows\Fonts\segoeui.ttf',28)
def cell(sheet,path,rect,label,crop=None):
 x,y,w,h=rect;im=Image.open(path).convert('RGB')
 if crop:im=im.crop(crop)
 im=ImageOps.contain(im,(w-12,h-55),Image.Resampling.LANCZOS);sheet.paste(im,(x+(w-im.width)//2,y+49+(h-55-im.height)//2));ImageDraw.Draw(sheet).text((x+12,y+7),label,font=font,fill=(29,35,39))
sheet=Image.new('RGB',(2400,1400),(242,243,242))
for row,pose in enumerate(['R20','R21_OPEN']):
 for col,view in enumerate(['Front','Side','Top']):cell(sheet,V/f'{pose}_{view}.png',(col*800,row*700,800,700),('R20 before'if row==0 else'R21 open — FBX reimport')+' / '+view)
sheet.save(V/'Hatch_Relationship_Before_After.png');sheet.resize((1500,875)).save(V/'Hatch_Relationship_Preview.png')
refs=Image.new('RGB',(2000,1750),(242,243,242))
cell(refs,V/'R21_OPEN_Reference_Front.png',(0,0,1000,770),'R21 — assemblies together; approximate camera')
cell(refs,F/'M1134_032.jpg',(1000,0,1000,770),'Primeportal 032 — same display vehicle',(410,55,1160,575))
cell(refs,V/'R21_CLOSED_Cupola.png',(0,770,1000,900),'R21 — closed presentation, recessed seat')
cell(refs,F/'m1134hatch.jpg',(1000,770,1000,900),'Conners / Army Collection — closed cupola')
ImageDraw.Draw(refs).text((15,1695),'Museum ETS is stowed: that photo supports the hatch seat, not the raised-launcher height.',font=font,fill=(45,49,49));refs.save(V/'Hatch_Reference_Comparison.png');refs.resize((1400,1225)).save(V/'Hatch_Reference_Preview.png')
options=Image.new('RGB',(2200,1000),(242,243,242))
for i,pose in enumerate(['OPEN','CLOSED']):cell(options,V/f'R21_{pose}_Full.png',(i*1100,0,1100,1000),f'{pose.title()} presentation — {ex[pose+"_LOD0"]["triangles"]:,} triangles')
options.save(V/'Presentation_Options.png')
texture_hashes={}
for folder in ['CS2_Import','PBR_Source']:
 for p in (O/folder).glob('*.png'):
  original=A/folder/p.name
  if original.exists():assert hashlib.sha256(p.read_bytes()).digest()==hashlib.sha256(original.read_bytes()).digest()
  texture_hashes[str(p.relative_to(O))]=hashlib.sha256(p.read_bytes()).hexdigest()
(O/'UNCHANGED_TEXTURE_HASHES.json').write_text(json.dumps(texture_hashes,indent=2))
glb={}
for pose in ['OPEN','CLOSED']:
 b=(O/f'M1134_R21_{pose}_LOD0.glb').read_bytes();n=struct.unpack_from('<I',b,12)[0];g=json.loads(b[20:20+n]);count=sum(g['accessors'][p['indices']]['count']//3 for node in g['nodes']if'mesh'in node for p in g['meshes'][node['mesh']]['primitives']);assert count==ex[pose+'_LOD0']['triangles']<7000;glb[pose]=count
original=A/'M1134_R20_EDITABLE.blend';backup=O/'Backup/R20_LOD0_UNCHANGED.blend'
if original.exists():assert hashlib.sha256(original.read_bytes()).digest()==hashlib.sha256(backup.read_bytes()).digest()
(O/'BACKUP_GLB_VALIDATION.json').write_text(json.dumps({'R20_source_unchanged_sha256':hashlib.sha256(backup.read_bytes()).hexdigest(),'actual_GLB_triangles_every_instance':glb},indent=2))
counts='\n'.join(f"{pose}: "+', '.join(f"LOD{i} {ex[f'{pose}_LOD{i}']['triangles']:,}"for i in [0,1,2])for pose in ['OPEN','CLOSED'])
groups='\n'.join(f'  {name}: {count:,}'for name,count in ex['OPEN_LOD0']['groups'].items())
report=f'''M1134 R21 — HATCH / LAUNCHER RELATIONSHIP
Status: exported and Blender FBX-reimport verified; CS2 editor/game import UNVERIFIED.

Finding
R20 had no lid/launcher mesh intersection (sampled minimum surface clearance approximately {old['sampled_surface_clearance_m']:.3f} m), but the lid crossed the forward centerline of one tube. It was not solely overlap from the presentation camera. The combined front views also exposed reversed lateral placement of the sight and twin-tube casing: the sight belongs on the commander's-cupola side, with the tubes across the centerline. Individual isolated close-ups had concealed this relationship.

Corrections
- Corrected the entire launcher's lateral handedness about the vehicle centerline, including casing, optics, tube fronts/backs, pedestal and cradle. Width, length, height and forward orientation were retained; normals/winding were corrected after reflection. No independent launcher rescaling or arbitrary lateral translation was used.
- Kept the cupola's location and fixed vision structure. Retained the rear hinge and rearward opening direction. Recessed the hinge below the upper gun rail, consistent with the closed-cupola photograph. Hinge center in model meters: X {build['hinge_m'][0]:.4f}, Y {build['hinge_m'][1]:.4f}, Z {build['hinge_m'][2]:.4f}.
- R20's closed lid outline extended beyond its own circular seat. Refit the lid's D-profile to a 0.370 m perimeter radius inside the existing 0.383 m inner rail radius, keeping its 0.046 m maximum edge thickness. Added a three-triangle fixed rear hinge shelf. This is seat-fitting supported by the photographs; these values are estimates, not manufacturer hatch dimensions.
- Open display angle is 100 degrees from closed (photographic estimate, not a measured mechanical stop). The gun/compact rim mount and rotating upper rail were posed 20 degrees around the existing ring to clear the refitted lid. Their mesh detail, topology and UVs were preserved by a rigid transform; fixed vision housings were not rotated. This is a static display pose, not a tested animation.
- Closed presentation uses the same hinged lid seated below the rail. Its exterior grab handle follows the closed-cupola photograph and reuses the original handle's LOD0 triangle allocation. The unseen interior handle is omitted from this presentation. No mechanisms or interior were added.

Verification
{counts}
Both LOD0 GLBs also contain 6,997 triangles counting every instance. FBX triangle counts match source counts; zero degenerate triangles. Texture paths resolve within CS2_Import with automatic image search disabled. LOD0 has {ex['OPEN_LOD0']['materials']} materials. Both poses have identical bounds: width 3.2400 x length 7.0735 x height 3.3740 m after actual FBX reimport.

Open lid / launcher sampled surface clearance: {ex['OPEN_LOD0']['clearance_checks']['sampled_lid_launcher_clearance_m']:.3f} m. This is a sampled estimate, not a certified minimum. Bidirectional edge/triangle checks find no lid/launcher or lid/gun crossing. Each tube aperture was checked with 317 forward rays; zero hit the lid in either pose. This is a geometric visual-clearance check, not a functional weapon simulation.

Complete LOD0 component triangles
{groups}

Preservation
Hull, all eight wheels and both light assemblies (geometry, faces, UVs and world placement) hash-match the R20 source. Gun/mount details are rigidly reposed only; inverse-transform position error is below 0.000002 m. All existing PBR artwork and CS2 texture bytes are unchanged and hashed. No broad remodelling, new paid processing, game launch or installed-mod edits occurred. R20 folder and original archive remain available.

Reference evidence and uncertainty
Primary: Hans-Hermann Buehling / Primeportal walkaround, same KZ04A7 display vehicle, photos 001, 008, 017, 032, 033, 081 and 083. Whole-vehicle 001/032 and side 033 establish lateral arrangement and relationship; 008/017 support rear hinge, open direction and the rail.
https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/
Closed seat and exterior handle: Chris Conners, M1134 at the US Army Armor and Cavalry Collection, m1134hatch.jpg; m1134topfront.jpg also shows both assemblies. The museum ETS is STOWED. Only the hatch's recessed seating and exterior features were reused; its launcher elevation and unrelated armor were not copied. This supports a closed presentation, but the exact raised/closed combination is not claimed as one matched photograph.
https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html
https://afvdatabase.com/usa/pics/m1134atgm/m1134hatch.jpg
Hinge coordinates, lid dimensions and display angles remain photographic/model-fit estimates. The cameras are approximately matched, not calibrated photogrammetry. The approved simplified hull and launcher casing remain. Functional articulation and full closed/open swept-volume validation were not requested or performed. Minor inherited lower-LOD differences remain.

Files and remaining engine checks
M1134_R21_OPEN_EDITABLE.blend and CLOSED_EDITABLE.blend include full-resolution packed PBR images and matching LOD1/2 collections hidden by default. Matching OPEN/CLOSED FBXs for LOD0/1/2 are in CS2_Import; there are separate textured LOD0 GLBs. Native maps retain R20 filenames to preserve established material bindings. BaseColor/Normal/MaskMap/ControlMask/Emissive and separate PBR sources are included. Native shader assignment, in-game material appearance and LOD switching remain UNTESTED; choose one pose per prefab, never load both on top of each other.

Reproduction
Blender 5.3, meters, unit scale 1.0. With this folder and sibling Scripts folder, run r21_build.py then r21_verify.py; r21_relationship_views.py makes the matching orthographic inspection views. Run r21_package.py with Python/Pillow for sheets and packaging. The unchanged R20 source and lower FBX inputs are in Backup. r20_export.py and r8_render_verify.py are supplied only for their reused helpers. No paid calls were used.
'''
(O/'VALIDATION_REPORT.txt').write_text(report,encoding='utf-8')
scale_backup=O/'Backup/R20_SCALE_VERIFICATION.txt'
if not scale_backup.exists():shutil.copy2(A/'REAL_WORLD_SCALE_VERIFICATION.txt',scale_backup)
source_scale=scale_backup.read_text(encoding='utf-8-sig');(O/'REAL_WORLD_SCALE_VERIFICATION.txt').write_text('R21: actual FBX bounds are W 3.2400 / L 7.0735 / H 3.3740 m in both poses. Approved hull and axle geometry are unchanged. Hatch coordinates are model-fit estimates; no new manufacturer dimensional certification is claimed. Earlier source assessment follows.\n\n'+source_scale,encoding='utf-8')
(O/'CS2_IMPORT_STEPS.txt').write_text('EXPORTED; GAME IMPORT UNVERIFIED\nChoose OPEN or CLOSED. Import that pose\'s LOD0 FBX at meter scale and shared origin; associate the matching LOD1/2, never both poses together. Bind the retained R20-named maps using MATERIAL_BINDINGS.json. BaseColor sRGB; normal/data maps linear. MaskMap RGBA retains the existing metallic/coat/unused/gloss packing; ControlMask and black daylight Emissive are unchanged. Test the selected actual CS2 shader, normals, glass/lenses, backface culling, recoloring/snow and emission in the editor. Set screen-size LOD distances and inspect transitions/performance. No game/editor testing was performed.\n',encoding='utf-8')
(O/'References/SOURCES.txt').write_text('Photo study/comparison only; no photographic textures were applied to the model. Primeportal / Hans-Hermann Buehling: https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/ . Closed-cupola photos Chris Conners / AFV Database: https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html . Additional study photos Neil Baumgardner / WarWheels: https://warwheels.net/M1134ATGMstrykerBaumgardner.html . Photos remain their authors\' work; comparison images are not a license to redistribute those photographs.\n',encoding='utf-8')
scripts=['r21_build.py','r21_verify.py','r21_relationship_views.py','r21_package.py','r20_export.py','r8_render_verify.py'];S=O/'Scripts';S.mkdir(exist_ok=True)
for name in scripts:shutil.copy2(R/'Scripts'/name,S/name)
excluded={'Work','Scripts'}
files=[p for p in O.rglob('*')if p.is_file()and p.suffix!='.blend1'and not any(x in excluded for x in p.relative_to(O).parts)and not p.name.startswith('R21_Test_')and p.name!='SHA256.json']
(O/'SHA256.json').write_text(json.dumps({str(p.relative_to(O)):hashlib.sha256(p.read_bytes()).hexdigest()for p in files},indent=2))
archive=R/'M1134_R21_Hatch_Options_Exported_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5)as z:
 for p in files+[O/'SHA256.json']:z.write(p,Path(O.name)/p.relative_to(O))
 for p in S.iterdir():z.write(p,Path('Scripts')/p.name)
with zipfile.ZipFile(archive)as z:assert z.testzip()is None
print(json.dumps({'archive':str(archive),'MB':round(archive.stat().st_size/1e6,1),'counts':counts,'CRC':'passed','R20_preserved':True},indent=2))
