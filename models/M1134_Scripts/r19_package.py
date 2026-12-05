from pathlib import Path
import json,shutil,hashlib,zipfile,struct
import numpy as np
from PIL import Image,ImageOps,ImageDraw,ImageFont
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';V=O/'Renders';S=R/'Delivery';D=S/O.name
fbx=json.loads((O/'FBX_VALIDATION.json').read_text());lod=json.loads((O/'LOWER_LOD_VALIDATION.json').read_text());N=fbx['after']['triangles']
audit=json.loads((O/'BUILD_AUDIT.json').read_text());audit.setdefault('initial_build_groups',audit['groups']);audit['groups']=fbx['after']['groups'];audit['triangles']=N;(O/'BUILD_AUDIT.json').write_text(json.dumps(audit,indent=2))
for p in [D,D/'CS2_Import',D/'PBR_Source',D/'Renders',D/'Verification',D/'Backup',D/'Work',S/'Scripts']:p.mkdir(parents=True,exist_ok=True)
font=ImageFont.truetype(r'C:\Windows\Fonts\segoeui.ttf',26);small=ImageFont.truetype(r'C:\Windows\Fonts\segoeui.ttf',20)
def sheet(file,items,columns=2,cell=(900,675)):
 w,h=cell;rows=(len(items)+columns-1)//columns;im=Image.new('RGB',(w*columns,h*rows),(239,240,240));draw=ImageDraw.Draw(im)
 for i,(title,path,crop)in enumerate(items):
  image=Image.open(path).convert('RGB')
  if crop:image=image.crop(crop)
  image=ImageOps.contain(image,(w-20,h-62),Image.Resampling.LANCZOS);x=(i%columns)*w;y=(i//columns)*h;im.paste(image,(x+(w-image.width)//2,y+49+(h-62-image.height)//2));draw.text((x+18,y+10),title,fill=(35,40,40),font=font)
 im.save(V/file)
ref=Path(r'%USERPROFILE%\Downloads\AT_Asset_Pair\References\Primeportal')
sheet('Lamp_Before_After.png',[('Before — R18',V/'Before_Lamp.png',None),('After — R19, FBX reimport',V/'After_Lamp.png',None)])
sheet('Gun_Before_After.png',[('Before — R18',V/'Before_Gun.png',None),('After — R19, FBX reimport',V/'After_Gun.png',None)])
sheet('Lamp_Reference_Comparison.png',[('Photograph — Buehling / Primeportal',ref/'M1134_098.jpg',(650,390,2080,1510)),('R19 — comparable angle, FBX reimport',V/'After_Lamp.png',None)])
sheet('Gun_Reference_Comparison.png',[('Photograph — Buehling / Primeportal',ref/'M1134_009.jpg',(35,245,1630,1075)),('R19 — same general side, FBX reimport',V/'After_Gun.png',None)])
sheet('Lamp_Full_Review.png',[('Before — R18',V/'Before_Lamp.png',None),('After — R19, FBX reimport',V/'After_Lamp.png',None),('Reference — comparable view',ref/'M1134_098.jpg',(650,390,2080,1510))],3)
sheet('Gun_Full_Review.png',[('Before — R18',V/'Before_Gun.png',None),('After — R19, FBX reimport',V/'After_Gun.png',None),('Reference — general side view',ref/'M1134_009.jpg',(35,245,1630,1075))],3)
sheet('Lamp_Geometry_Inspection.png',[(s+' — '+view+' / AO textures off',V/('Solid_'+s+'_'+view+'.png'),None)for s in ['R','L']for view in ['Front','Side','Top']],3,(650,500))
sheet('Front_Wire_Inspection.png',[('Solid, AO textures off',V/'Solid_L_Front.png',None),('Triangulated FBX wire',V/'Wire_Lamp.png',None)])
# Purposeful channel previews; actual texture files are supplied separately, without remapping.
sheet('Detail_Texture_Maps.png',[(k,O/'PBR_Source'/('M1134_R19_Details_'+k+'.png'),None)for k in ['BaseColor','Normal','Roughness','Metallic']],2,(700,745))
sheet('LOD_Game_Distance_Comparison.png',[(label,V/file,None)for label,file in [(f'LOD0 — {N:,} triangles','After_Game_Distance.png'),(f"LOD1 — {lod['1']['triangles']:,} triangles",'LOD1_Game_Distance.png'),(f"LOD2 — {lod['2']['triangles']:,} triangles",'LOD2_Game_Distance.png')]],3,(700,560))
protected=json.loads((O/'PROTECTED_GEOMETRY.json').read_text());assert fbx['after']['triangles']<5000 and protected['editable_Hull_Wheels_vertices_faces_UVs_transforms_exact_match']
bindings=json.loads((O/'MATERIAL_BINDINGS.json').read_text());stems={a['maps'].removesuffix('_*')for a in bindings}|{'M1134_R19_Inherited_LOD1','M1134_R19_Inherited_LOD2'}
mask_backup=O/'Work/Pre_Canonical_MaskMaps';mask_backup.mkdir(exist_ok=True)
for stem in stems:
 p=O/'CS2_Import';path=p/(stem+'_MaskMap.png');old=Image.open(path).convert('RGBA');target=old.size
 if not (mask_backup/path.name).exists():shutil.copy2(path,mask_backup/path.name)
 metallic=Image.open(p/(stem+'_Metallic.png')).convert('L').resize(target,Image.Resampling.NEAREST);roughness=Image.open(p/(stem+'_Roughness.png')).convert('L').resize(target,Image.Resampling.NEAREST);coatfile=p/(stem+'_Coat.png');coat=Image.open(coatfile).convert('L').resize(target,Image.Resampling.NEAREST)if coatfile.exists()else old.getchannel('G')
 Image.merge('RGBA',(metallic,coat,Image.new('L',target,0),ImageOps.invert(roughness))).save(path)
for file in (O/'CS2_Import').iterdir():
 if file.suffix.lower()=='.fbx'or any(file.name.startswith(x+'_')for x in stems):shutil.copy2(file,D/'CS2_Import'/file.name)
# Validate packed channel bytes directly, including alpha, not just Blender image declarations.
packing=[]
for stem in sorted(stems):
 mask=D/'CS2_Import'/(stem+'_MaskMap.png');rough=D/'CS2_Import'/(stem+'_Roughness.png');metal=D/'CS2_Import'/(stem+'_Metallic.png')
 im=Image.open(mask);assert im.mode=='RGBA',(mask,im.mode);a=np.asarray(im);r=np.asarray(Image.open(rough).convert('RGB'));m=np.asarray(Image.open(metal).convert('RGB'))
 r=np.asarray(Image.fromarray(r).resize(im.size,Image.Resampling.NEAREST));m=np.asarray(Image.fromarray(m).resize(im.size,Image.Resampling.NEAREST));ar=a;am=a
 errM=int(np.abs(am[:,:,0].astype(int)-m[:,:,0]).max());errG=int(np.abs(ar[:,:,3].astype(int)-(255-r[:,:,0].astype(int))).max());assert errM<=2 and errG<=2,(stem,errM,errG);packing.append({'set':stem,'RGBA':True,'metallic_max_byte_error_at_source_sampling':errM,'gloss_max_byte_error_at_source_sampling':errG,'size':list(im.size)})
(O/'TEXTURE_PACKING_BYTE_CHECK.json').write_text(json.dumps(packing,indent=2))
for file in (O/'PBR_Source').glob('*.png'):
 if 'Details'in file.name or any(file.name.startswith(x+'_')for x in stems):shutil.copy2(file,D/'PBR_Source'/file.name)
for stem in stems:
 for key in ['BaseColor','Normal']:
  p=D/'CS2_Import'/(stem+'_'+key+'.png')
  if p.exists():shutil.copy2(p,D/'PBR_Source'/p.name)
# Neutral source AO is explicit: no stronger AO was baked to conceal construction.
Image.new('L',(2048,2048),255).save(D/'PBR_Source/M1134_R19_Details_AO_Neutral.png')
for file in ['M1134_R19_EDITABLE.blend','M1134_R19_ALL_LODS_EDITABLE.blend','M1134_R19_LOD0.glb']:
 shutil.copy2(O/file,D/file)
blob=(D/'M1134_R19_LOD0.glb').read_bytes();chunk=struct.unpack_from('<I',blob,12)[0];gltf=json.loads(blob[20:20+chunk]);glbtris=sum(gltf['accessors'][p['indices']]['count']//3 for n in gltf['nodes']if'mesh'in n for p in gltf['meshes'][n['mesh']]['primitives']);assert glbtris==N
(D/'Verification/GLB_EXPORTED_INDEX_COUNT.json').write_text(json.dumps({'triangles_counting_every_mesh_node_instance':glbtris,'method':'Exported GLB index accessor counts, all instanced mesh nodes','not_a_CS2_import_test':True},indent=2))
for file in O.glob('*.json'):shutil.copy2(file,D/file.name)
for file in ['M1134_R18_EDITABLE_UNCHANGED.blend']:
 shutil.copy2(O/'Backup'/file,D/'Backup'/file)
for file in ['Geometry_High_Source.blend','Local_Optical_Source.blend']:
 shutil.copy2(O/'Work'/file,D/'Work'/file)
for file in O.joinpath('Verification').glob('LOD*_FBX_Reimport.blend'):shutil.copy2(file,D/'Verification'/file.name)
for file in V.glob('*.png'):
 if file.name.startswith(('After_','Before_','Solid_','Wire_','Lamp_','Gun_','Front_','Detail_','FBX_Game','FBX_Full','LOD')):shutil.copy2(file,D/'Renders'/file.name)
shutil.copytree(O/'Optional_Night_Emission',D/'Optional_Night_Emission',dirs_exist_ok=True)
scripts=['r19_build.py','r19_bake.py','r19_optical_source.py','r19_finish_surfaces.py','r19_restore_portable_source.py','r19_clean_bake_edges.py','r19_final_detail_bake.py','r19_bracket_finish.py','r19_seat_supports.py','r19_gun_final_forms.py','r19_export.py','r19_lower_lods.py','r19_render_verify.py','r19_compare_and_audit.py','r19_texture_audit.py','r19_lod_review.py','r19_delivery_check.py','r8_render_verify.py','r19_package.py']
for name in scripts:shutil.copy2(R/'Scripts'/name,S/'Scripts'/name)
scale=Path(r'%USERPROFILE%\Downloads\AT_Asset_Pair\M1134_CS2_R12\REAL_WORLD_SCALE_VERIFICATION.txt').read_text(encoding='utf-8-sig');(D/'REAL_WORLD_SCALE_VERIFICATION.txt').write_text('R19 measured FBX bounds: width 3.2400 m / length 7.0735 m / height 3.3740 m.\nApproved hull and wheel geometry is byte-for-byte unchanged in the editable source.\nThe original dimensional assessment below remains applicable; exact configuration-specific 1:1 accuracy is NOT certified.\n\n'+scale,encoding='utf-8')
report=f'''M1134 R19 — focused exterior revision
Status: exported, game import unverified.

Reconstructed rounded lamp bowls and restrained bezels; recessed daylight reflector/lens fallback; shallow molded amber lenses; chamfered auxiliary housings; folded supports; continuous swept guards with hull-fitted feet. Refined M240B receiver profile, separate tapered top cover, exterior trigger guard, rounded perforated heat shield, shaped stock and compact pintle. No internal weapon mechanisms. Fine receiver/indicator relief was baked from local high-detail geometry; normal strength remains 1. Stock and narrow gun fittings were simplified to fund the major gun silhouette additions.

Actual FBX reimport: LOD0 {N:,} triangles / {fbx['after']['vertices']:,} vertices / {fbx['after']['materials']} materials / zero degenerate triangles.
Breakdown: wheels 2,256; hull 418; launcher 498; new lamps 536; M240B {fbx['after']['groups']['R19 M240B']}; new gun mount 60; cupola 80; other fittings, driver, side equipment and underbody 1,008.
Full bounds: W 3.2400 x L 7.0735 x H 3.3740 meters. Wheel/axle dimensions and external equipment estimates are documented separately.
Hull and eight wheel objects: exact editable vertex, face, UV and transform match to the R18 backup. Unwanted roof plate stays absent.
Conservative guard/lamp clearance: approximately 25 mm on both sides. Front/side/top solid and wire views supplied with AO textures disabled. Daylight emission is zero. Actual opaque lenses use a locally rendered glass-over-reflector source; they are not transparent game glass.

Lower LODs inherit major lamp/gun/cupola corrections only: LOD1 {lod['1']['triangles']:,}; LOD2 {lod['2']['triangles']:,} triangles, verified by FBX reimport. These are focused inheritance exports, above the older optimization targets. No broad lower-LOD rack/texture revision was attempted. Small inherited ground-height and removed-fitting bounds differences remain.

Textures: new detail atlas 2048 x 2048; inherited base/normal body atlas 4096 x 8192; inherited scalar maps vary (including constant 1x1 maps). Separate PBR maps retained. CS2 MaskMap is RGBA metallic / coat / unused black / glossiness (1-roughness), with byte-level packing checks. Normal maps are tangent +Y, Non-Color. ControlMask RGB is neutral; daylight Emissive is black; optional emission supplied separately.

Remaining limits: main lamps retain a 16-segment silhouette at extreme close range; auxiliary housings and receiver controls remain simplified. Reference comparisons match general view and scale, not calibrated camera intrinsics; the reference protective guard's exact projection differs. The photographed smaller secondary side lamp is omitted. Fine baked details fade at RTS distance. Real-world exact dimensional accuracy remains unverified. The rectangular inherited atlas, multiple material sets, texture-size consistency and native importer requirements require CS2 editor testing; this is not certified as a one-click native import package. No installed game/mod changed.

References: Hans-Hermann Buehling, Primeportal M1134 walkaround: photos 056/098 (lamps and mounts), 009 (M240B and cupola mount), 032 (bilateral front arrangement). Body/launcher reference configuration was preserved from the existing approved model. Local detail shapes are photographic estimates, not measured drawings.
https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/
Comparison photographs are reference material, not included in the vehicle textures; assess their license before redistributing comparison sheets.

Reproduction: Blender 5.3; run scripts from the parent Scripts directory. Original sources are in Backup/ and Work/. Core sequence: build, bake, optical_source, finish_surfaces, restore_portable_source, clean_bake_edges, final_detail_bake, bracket_finish, seat_supports, gun_final_forms, export, lower_lods, package. Use --python-exit-code 1 and inspect the log. lower_lods currently names the original R12 source path and needs that source or its relocated equivalent. Export and verification scripts can run directly from the supplied editable asset without rebuilding. Run the package stage after export to canonicalize CS2 MaskMap bytes from the PBR maps, preserve alpha and avoid inherited image color/alpha transformations. The staged FBX files were independently reimported with external image searching disabled; all textures resolved inside the delivery folder.

Paid generation/processing: none. Actual billed generation credits: 0.
'''
(D/'VALIDATION_REPORT.txt').write_text(report,encoding='utf-8')
(D/'CS2_IMPORT_STATUS_AND_STEPS.txt').write_text('UNTESTED IN CS2. No game was launched or modified.\n1. Choose the intended native opaque mesh shader/import route. Do not substitute HDRP MaskMap channels.\n2. Import FBX LOD0 and associate LOD1/LOD2 with the same origin and meter scale. Verify axis orientation against the FBX inspection scenes.\n3. Match each material slot to its named texture stem; see FBX_VALIDATION.json and MATERIAL_BINDINGS.json. Assign BaseColor sRGB; Normal/MaskMap/ControlMask linear; tangent +Y normal import.\n4. Verify the inherited 4096x8192 atlas and mixed constant/scalar map resolutions against the importer. Repack or resize copies if it requires square same-size maps; preserve source UVs and compare any texture loss.\n5. Set daylight Emissive black. Optional night emission requires the actual CS2 material lighting setup.\n6. Inspect lamp highlights, alpha/opacity, recolor, snow, wheel shading and material culling in daylight.\n7. Set LOD distances by screen size and inspect switching in the actual editor/game. The Blender game-distance frame is representative only.\n8. Native material, LOD switching and runtime performance checks remain unverified.\n',encoding='utf-8')
hashes={str(p.relative_to(D)):hashlib.sha256(p.read_bytes()).hexdigest()for p in D.rglob('*')if p.is_file()and p.name!='SHA256.json'};(D/'SHA256.json').write_text(json.dumps(hashes,indent=2))
archive=R/'M1134_R19_Exported_Game_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5)as z:
 for p in S.rglob('*'):
  if p.is_file():z.write(p,p.relative_to(S))
print(json.dumps({'archive':str(archive),'bytes':archive.stat().st_size,'LOD0_triangles':N,'mask_sets_verified':len(packing)},indent=2))
