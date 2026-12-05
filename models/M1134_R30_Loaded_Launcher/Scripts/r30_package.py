from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,shutil,zipfile,hashlib
R=next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1]);O=R/'M1134_R30_Loaded_Launcher';OLD=R/'M1134_R29_Accuracy_Restoration';v=json.loads((O/'FBX_VALIDATION.json').read_text())
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',28);small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',22)
sheet=Image.new('RGB',(2200,1440),(238,238,238));d=ImageDraw.Draw(sheet)
for row,side in enumerate(['Front','Rear']):
 for col,prefix in enumerate(['Before','R30']):
  im=Image.open(O/'Renders'/f'{prefix}_{side}.png').convert('RGB');im.thumbnail((1090,670));sheet.paste(im,(col*1100,row*720+50));d.text((col*1100+20,row*720+12),f'{side}: '+('R29 empty launcher'if col==0 else'R30 sealed loaded rounds'),font=font,fill=(20,20,20))
sheet.save(O/'Renders/Loaded_Before_After.jpg',quality=95)
ref=Image.new('RGB',(1800,1100),(239,239,239));d=ImageDraw.Draw(ref)
photos=[('DVIDS_181217_2009.jpg',(170,390,545,840)),('DVIDS_181219_2009.jpg',(915,155,1240,465))]
for i,(file,crop)in enumerate(photos):
 im=Image.open(O/'References'/file).crop(crop);im.thumbnail((830,850));ref.paste(im,(i*900+(900-im.width)//2,95));d.text((i*900+25,25),'Army / Victor Ayala, 2009 - encased TOW round',font=small,fill=(20,20,20))
d.text((30,1000),'Photo evidence: sealed end faces and molded rims. Small retaining-tab count and depth remain estimates.',font=small,fill=(20,20,20));ref.save(O/'Renders/Loaded_Round_Reference_Details.jpg',quality=95)
for script in ['r30_build.py','r30_merge_maps.py','r30_finish.py','r30_package.py','r30_inspect.py','r30_uv_probe.py','r30_lod_probe.py','r30_delivery_check.py']:shutil.copy2(R/'Scripts'/script,O/'Scripts'/script)
for script in ['r29_lib.py','r8_render_verify.py','r22_finalize.py','r20_export.py']:shutil.copy2(R/'Scripts'/script,O/'Scripts'/script)
# Packaged entry points locate their sibling R29 source even when invoked from
# the delivered Scripts subfolder. Helper function extraction uses this bundle.
root_expr="next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1])"
for f in (O/'Scripts').glob('*.py'):
 if f.name.startswith('r30')or f.name=='r29_lib.py':
  t=f.read_text();t=t.replace('R=next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1])',f'R={root_expr}')
  if f.name=='r29_lib.py':t=t.replace("(R/'Scripts'/file).read_text()","(Path(__file__).resolve().parent/file).read_text()")
  f.write_text(t)
shutil.copy2(OLD/'CUMULATIVE_GEOMETRY_LEDGER.json',O/'R29_PRIOR_GEOMETRY_LEDGER.json')
source=json.loads((O/'SOURCE_PRESERVATION.json').read_text());s=v['0']['reimport'];dims=' × '.join(f'{a:.6f}'for a in s['dimensions_m'])
report=f'''# M1134 R30 — loaded launcher variant

Status: locally modeled, baked, FBX-exported and independently reimported. Game import unverified.

The two ready rounds are represented in their encased, sealed external state. The visible ends have recessed diaphragms, a rolled/molded rim profile and baked small retaining tabs. No exposed pointed noses or invented internal mechanisms were added. This is a visual asset change, not firing/ammunition programming.

## References and evidence limits

- Army Infantry School ST 3-22.6: explicitly describes two rounds in the launcher and ten stowed: https://rdl.train.army.mil/catalog-ws/view/100.ATSC/7CCC1E21-A843-4C0C-BE73-C65A2498A0F8-1300778269471/3-22.6/ST3_22x6.pdf
- Army / Victor Ayala, 17 June 2009, encased round exterior: https://www.dvidshub.net/image/181217/tow-missile-range-joint-readiness-training-center
- Same photo series showing the loaded vehicle: https://www.dvidshub.net/image/181219/tow-missile-range-joint-readiness-training-center
- Saved museum PP_039 and PP_081 support the existing empty ETS enclosure. Later 2024 photography was used as an empty-state comparison, not to transfer later vehicle equipment.
- Major sealed-case appearance and attachment relationship are photograph supported. Exact seal/rim depth, individual retaining-tab count, fit within the already authored ports, front-versus-rear fine construction and serial stencils are not engineering-verified. Eight small tabs are an economical visual estimate. Unreadable serial markings were omitted. The concealed length of the case and missile internals are omitted from runtime geometry; only externally visible loaded ends are modeled. The two ends of each round share a separate root in the editable scene.

## Preservation and budget

R29 remains unchanged: SHA256 {source['sha256_after']}.
All R29 runtime mesh coordinates, topology and transforms were checked unchanged. Six empty tube/rim meshes (144 triangles total) remain intact in the excluded `REFERENCE ONLY - R29 empty launcher` collection. They have explicit loaded equivalents (144 triangles total), rather than emptied mesh datablocks. Winch, restored vision sections, annular flange, mirrors, wheels, gun, cupola, racks and hull are untouched.

| LOD | R29 baseline | R30 fresh FBX triangles | Runtime materials |
| --- | ---: | ---: | ---: |
| 0 | 6,998 | {v['0']['reimport']['triangles']:,} | 3 |
| 1 | 4,138 | {v['1']['reimport']['triangles']:,} | 1 |
| 2 | 1,073 | {v['2']['reimport']['triangles']:,} | 1 |

LOD0 added loaded exteriors: front 46 + rear 26 triangles per round, 144 total. No global decimation or whole-component visibility culling. LOD1 adds four 8-sided disks (24 triangles); LOD2 four 6-sided disks (16 triangles). Other distance-LOD geometry is retained. Their optional detail is intentionally filtered away at distance.

## Textures

Three LOD0 atlases retained: Body4096, Fittings2048, Wheels2048. Selected-to-active local source bakes are supplied at512 for each end; delivered body atlas allocation is272pixels for a front tile and164pixels for a rear tile, shared between the identical rounds. Lower LODs retain their single atlases. Existing occupied UVs were raster checked; new pixels use unused padded squares. All pixels outside the recorded squares remain byte-identical to R29. No wheel maps or mirror-normal regions were rebaked.

BaseColor sRGB; tangent-space +Y Normal and other data maps Non-Color. Opaque, non-emissive daylight finish. Separate AO, Roughness, Metallic and Coat maps supplied. Prepared MaskMap channels remain R=Metallic,G=Coat,B=0,A=1-Roughness; ControlMask is zero; Emissive black. This preserves the prior documented opaque import profile, not a certified native vehicle shader contract. Native vehicle shader/mask interpretation still requires editor testing.

## Actual checks

All three FBXs were imported into fresh factory scenes. Counts, dimensions, material totals, image paths, UVs, finite normal/tangent bases, duplicate/degenerate faces, retained component presence and origins were checked. Twenty center/off-center loaded-end ray probes pass per LOD. All new end pieces occupy their expected front/rear locations. Existing gun/hatch and wheel geometry/transforms are unchanged, preserving the prior authored clearance and stance. Fresh-import close-up and full-vehicle renders were inspected; the rear inserts were reseated after an initial edge-clearance problem. Matching R29/R30 views use the same framing and lighting.

LOD0 FBX measured X/Y/Z bounds: {dims}m. Source-to-FBX dimensions and origin errors are below0.1mm. Authored orientation remains +Y vehicle-forward, Z-up in Blender; FBX export uses -Z-forward/Y-up and reimports to the same Blender coordinates. These are mesh measurements and roundtrip checks. Exact selected-configuration real-world scale remains unverified; the asset was not rescaled.

CS2 editor/game import, actual vehicle shader/masks, animation, launch/reload state switching, native thin-sheet sidedness, LOD switching and performance were not tested. No game or mod was installed or changed. No paid calls:0credits.

## Files

Packed editable Blend, GLB preview, three FBXs with adjacent native-named prepared maps, separate PBR/source bakes, comparison/full-vehicle renders, scripts and JSON verification are included. Rebuilding from the correction scripts requires the sibling original R29 folder and the original helper scripts in the asset workspace. The editable Blend itself contains the final model and packed dependencies.
'''
(O/'VALIDATION_REPORT.md').write_text(report,encoding='utf-8')
(O/'PROJECT_STATE.md').write_text('''# R30 saved state

Final source: M1134_R30_EDITABLE.blend. Loaded/sealed TOW-round exterior variant based on final R29. R29 untouched. Final fresh-FBX counts:6998/4162/1089, materials3/1/1. No other original runtime mesh geometry changed; six old empty bore/rim meshes remain nonempty but explicitly excluded, replaced by144triangles of loaded exterior ends. No paid generation, game launch or install. Exact configuration-specific scale and CS2 import remain unverified. Read VALIDATION_REPORT.md and the replacement/preservation ledgers for the visible-only round representation and photographic estimates.
''',encoding='utf-8')
(O/'IMPORT_NOTES.txt').write_text('''EXPORTED, GAME IMPORT UNVERIFIED
Use CS2_Import/M1134_R30_LOD0.fbx with LOD1/LOD2 and their adjacent atlas maps.
Set opaque paint/container materials. Normal and data maps:Non-Color. BaseColor:sRGB.
Prepared opaque MaskMap profile:R metallic,G coat,B0,A smoothness. Vehicle-specific native shader verification is still required; do not assume a filename certifies compatibility.
ControlMask0,Emissiveblack. No daytime emission or transparency. AO separate.
In the actual editor:verify scale/orientation and origins, bind the native vehicle shader, confirm its channel semantics, set thin-sheet sidedness, configure LOD distances, and test light/launch/reload state changes and performance.
The static model includes loaded sealed container ends. It contains no functional ammunition, deployment, firing or resupply implementation.
The original empty launcher remains in R29. Its six intact former tube/rim objects also remain in the editable reference collection, excluded from this loaded export.
''',encoding='utf-8')
print('R30_REPORTS_AND_COMPARISONS_WRITTEN')
