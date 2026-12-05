from pathlib import Path
import json,hashlib,zipfile,struct,shutil
from PIL import Image,ImageOps,ImageDraw,ImageFont
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';V=O/'Renders';ref=O/'References';font=ImageFont.truetype(r'C:\Windows\Fonts\segoeui.ttf',30)
rows=[('M240B and rim mount','FBX_Gun_Side.png',ref/'M1134_009.jpg',(35,245,1630,1075)),('Cupola and documented open lid','FBX_Cupola_Open.png',ref/'M1134_008.jpg',(550,40,1390,1140)),('Front lamp arrangement','FBX_Left_Lights.png',ref/'M1134_098.jpg',(650,390,2080,1510)),('Rear casing and side marker','FBX_Right_Lights_Rear.png',O/'References/M1134_071.jpg',(440,220,1750,1320))]
w,h=1400,970;sheet=Image.new('RGB',(w*2,h*len(rows)),(240,241,241));draw=ImageDraw.Draw(sheet)
for row,(title,file,reference,crop)in enumerate(rows):
 for col,(label,p,region)in enumerate([('R20 — actual FBX reimport',V/file,None),('Photo reference — Buehling / Primeportal',reference,crop)]):
  im=Image.open(p).convert('RGB')
  if region:im=im.crop(region)
  im=ImageOps.contain(im,(w-24,h-95),Image.Resampling.LANCZOS);x=col*w;y=row*h;sheet.paste(im,(x+(w-im.width)//2,y+85+(h-95-im.height)//2));draw.text((x+18,y+8),title,fill=(28,34,34),font=font);draw.text((x+18,y+45),label,fill=(70,76,76),font=font)
sheet.save(V/'R20_Reference_Comparison.png')
# Keep normal viewing-size comparisons at the same camera and framing.
lodsheet=Image.new('RGB',(2100,620),(240,241,241));dr=ImageDraw.Draw(lodsheet)
validation=json.loads((O/'FINAL_FBX_VALIDATION.json').read_text());data=validation['LODs'];N=data['0']['triangles'];assert N<7000
for i in [0,1,2]:
 im=Image.open(V/('FBX_Game_Distance.png'if i==0 else'LOD'+str(i)+'_Game_Distance.png')).convert('RGB');im=ImageOps.contain(im,(680,550),Image.Resampling.LANCZOS);lodsheet.paste(im,(i*700+(700-im.width)//2,58));dr.text((i*700+16,12),f"LOD{i}: {data[str(i)]['triangles']:,} triangles",font=font,fill=(28,34,34))
lodsheet.save(V/'LOD_Comparison.png')
checks=json.loads((O/'CLEARANCE_VALIDATION.json').read_text());assert not any(checks.values())
blob=(O/'M1134_R20_LOD0.glb').read_bytes();ln=struct.unpack_from('<I',blob,12)[0];g=json.loads(blob[20:20+ln]);glb=sum(g['accessors'][p['indices']]['count']//3 for n in g['nodes']if'mesh'in n for p in g['meshes'][n['mesh']]['primitives']);assert glb==N
original=R/'M1134_R19_Focused_Rebuild/M1134_R19_EDITABLE.blend';backup=O/'Backup/R19_UNCHANGED.blend'
if original.exists():assert hashlib.sha256(original.read_bytes()).digest()==hashlib.sha256(backup.read_bytes()).digest()
(O/'BACKUP_AND_GLB_VALIDATION.json').write_text(json.dumps({'R19_backup_sha256':hashlib.sha256(backup.read_bytes()).hexdigest(),'original_R19_unchanged':True,'exported_GLB_triangles_counting_every_instance':glb},indent=2))
groups='\n'.join(f'  {k}: {v:,}'for k,v in data['0']['groups'].items());textures=json.loads((O/'NATIVE_TEXTURE_VALIDATION.json').read_text())
report=f'''M1134 R20 — cupola, mount and lights rebuild
Exported; CS2 editor/game import remains unverified.

LOD0 after final FBX reimport: {N:,} triangles, {data['0']['vertices']:,} vertices, {data['0']['materials']} materials. Zero degenerate triangles. All external image paths resolve inside CS2_Import with image searching disabled.
LOD1: {data['1']['triangles']:,}; LOD2: {data['2']['triangles']:,} exported/reimported triangles. Existing lower-LOD hull/wheel shapes were retained. Major open-hatch/cupola, lamp, gun and launcher silhouettes were inherited through selective component reduction; tiny fittings were simplified. Coincident and zero-area faces were removed. The lower LODs are about {100*data['1']['triangles']/N:.0f}% and {100*data['2']['triangles']/N:.0f}% of LOD0 rather than a whole-vehicle rebuild.

Complete LOD0 component counts:
{groups}

Changes: substantial rotating upper rim; separate fixed vision housings with recessed prisms and inner covers; documented open D-oval lid with pressed inner seat, hinge and visible handle/strap; rim-sector mount flange, rounded lower clevis, short stepped pintle and separate receiver cradle. M240B receiver/feed cover, contoured stock, shaped grip and trigger guard were rebuilt. Main lamp lens artwork and material response from R19 were retained; casings now have closed rounded backs. Amber lenses/frames use a D-shaped lower edge. Short U-yokes, folded carriers, upper hooded lights, outboard auxiliary markers and continuous guards replace the tapered pylons. Geometry was fitted to the unchanged hull surface. Local high-detail bevel/hardware sources were baked with normal strength 1; no painted dirt or AO was used to disguise forms.

User selected the documented open-hatch pose when a clear same-configuration closed exterior could not be verified. The closed lid is not claimed accurate and no functional opening animation was built. Source: PP008/016/017. The dark interior backing preserves the approved closed hull mesh; this is an exterior asset, without a modeled vehicle interior.

Launcher audit: R19 reduced several circular inner parts compared with R18. The earlier casing/pedestal/elevation geometry and UVs were restored. Tube mouth profiles were rebuilt as circular lips; their approved parent transforms were restored and inset dark backing faces aligned behind them. Inner caps/sleeves use controlled dark material. Only the casing's upward roof faces received clean paint/flat normal response to remove the black upper patches. Launcher proportions and pose were preserved. Isolated final-FBX inspection render is included. Remaining broad casing geometry is inherited, not a new launcher redesign.

Clearance checks after FBX reimport: no lid edges cross launcher geometry; no gun edges cross the lid; neither lamp guard crosses its lenses or main housings. Both sides have AO-free front/side/top inspection renders. Rendered views use emission disabled and neutral lighting. Comparisons match general side/elevation, not a calibrated photographic camera.

Hull and all eight wheels: exact editable vertex/face/UV/world-transform signature match to R19. Full FBX bounds are W 3.2400 x L 7.0735 x H 3.3740 meters. No body rescaling. Axles remain at X +/-1.2000; Y 2.0500, .6550, -.8700, -2.2650; Z .5500 m. Tire diameter remains 1.1000 m. These are preserved model/photographic estimates, not newly certified manufacturer dimensions. The separate scale report retains the earlier configuration-specific uncertainty.

Textures: new 2048-square detail atlas, existing lens/shield artwork retained. Every native material set has square, matching BaseColor/Normal/MaskMap/ControlMask/Emissive dimensions (64, 2048 or 4096 depending on the set). Inherited 4096x8192 body images were resampled to 4096x4096 copies for native import; full-resolution PBR sources are retained and packed in the editable files. This changes texture sampling, not UVs or mesh proportions. Tangent +Y normals were renormalized on resize. MaskMap RGBA = metallic / coat / unused black / glossiness (1-roughness); packing bytes verified. BaseColor is sRGB; other data maps linear. Daylight Emissive is black. No paid processing calls were used.

Limitations: estimates remain for bracket dimensions, recess depths and small fittings. Fine cables/fasteners, full interior and functional articulation are omitted or baked. Native shader assignment, recoloring/snow, in-game lamp behavior, actual LOD distances and runtime performance still require CS2 editor testing. LOD0 uses {data['0']['materials']} materials; {len(textures)} native texture sets cover the complete LOD package. This retains the established multi-material workflow and is not claimed to be a single-atlas or automatic one-click prefab import. Minor lower-LOD rack/texture differences were not reopened in this focused pass.

References: Hans-Hermann Buehling / Primeportal, photos 008, 009, 016, 017, 032, 056, 071, 098; R18 approved launcher source. PP071 verifies the rear casing and side-marker orientation. Reference photos are study/comparison material, not included in the model textures; obtain permission before redistributing comparison images.
https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/

Reproduction: Blender 5.3, meter scale 1.0. Run from the sibling Scripts directory: r20_build.py, r20_bake.py, r20_hardware_bake_repair.py, r20_round_backings.py, r20_export.py, r20_lower_lods.py, r20_native_textures.py, r20_verify_render.py, r20_freeze_sources.py, r20_package.py. Use --python-exit-code 1 and inspect logs. Backups required by build/lower-LOD steps are included. The original R19 asset and archive were left unchanged. No installed game/mod files were modified.
'''
(O/'VALIDATION_REPORT.txt').write_text(report,encoding='utf-8')
scale=(O/'Backup/BASE_SCALE_VERIFICATION.txt').read_text(encoding='utf-8-sig');(O/'REAL_WORLD_SCALE_VERIFICATION.txt').write_text('R20 FBX bounds and approved hull/wheel geometry are unchanged from the prior assessment below. The new open hatch remains within the deployed launcher height. Meter-unit export verified; exact variant dimensions remain unverified.\n\n'+scale,encoding='utf-8')
(O/'CS2_IMPORT_STEPS.txt').write_text('Exported; game import unverified.\nImport LOD0, associate LOD1/LOD2 at the shared origin and meter scale. Bind each named material set using MATERIAL_BINDINGS.json. BaseColor sRGB; Normal/MaskMap/ControlMask linear. Native square texture copies are in CS2_Import. Use the native opaque metallic/coat/gloss profile; MaskMap is R metallic, G coat, B unused, A gloss. Keep daylight emission off. Verify tangent normal import, backface culling, window/lens response, recolor and snow. Set LOD distances by screen size, then test transitions and performance in CS2. No editor or runtime validation is claimed.\n',encoding='utf-8')
Image.new('L',(2048,2048),255).save(O/'PBR_Source/M1134_R20_Details_AO_Neutral.png')
scripts=['r20_build.py','r20_bake.py','r20_export.py','r20_lower_lods.py','r20_native_textures.py','r20_verify_render.py','r20_freeze_sources.py','r20_hardware_bake_repair.py','r20_round_backings.py','r20_package.py','r20_preview.py','r19_finish_surfaces.py','r8_render_verify.py']
scriptdir=O/'Scripts';scriptdir.mkdir(exist_ok=True)
for n in scripts:shutil.copy2(R/'Scripts'/n,scriptdir/n)
excluded={'PREVIEW_Lights.png','PREVIEW_Cupola.png','PREVIEW_Gun.png','PREVIEW_Launcher.png','PREVIEW_Full.png'}
hashes={str(p.relative_to(O)):hashlib.sha256(p.read_bytes()).hexdigest()for p in O.rglob('*')if p.is_file()and p.suffix!='.blend1'and p.name!='SHA256.json'and p.name not in excluded and not p.is_relative_to(scriptdir)};(O/'SHA256.json').write_text(json.dumps(hashes,indent=2))
archive=R/'M1134_R20_7000_Exported_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5)as z:
 for p in O.rglob('*'):
  if p.is_file()and p.suffix!='.blend1'and p.name not in ['PREVIEW_Lights.png','PREVIEW_Cupola.png','PREVIEW_Gun.png','PREVIEW_Launcher.png','PREVIEW_Full.png']:
   if p.is_relative_to(scriptdir):z.write(p,Path('Scripts')/p.relative_to(scriptdir))
   else:z.write(p,Path(O.name)/p.relative_to(O))
with zipfile.ZipFile(archive)as z:assert z.testzip()is None
print(json.dumps({'archive':str(archive),'MB':round(archive.stat().st_size/1e6,1),'triangles':[data[str(i)]['triangles']for i in [0,1,2]],'native_material_sets':len(textures),'archive_CRC':'passed'},indent=2))
