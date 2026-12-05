from pathlib import Path
from PIL import Image,ImageOps,ImageDraw,ImageFont
import json,shutil,numpy as np,zipfile,hashlib
R=Path(__file__).resolve().parents[1];O=R/'M1134_R25_Final';D=O/'CS2_Import';P=O/'PBR_Source';V=O/'Renders';d=json.loads((O/'FBX_VALIDATION.json').read_text());a=json.loads((O/'BUILD_VALIDATION.json').read_text());sc=json.loads((O/'SCALE_MEASUREMENTS.json').read_text());bindings=json.loads((O/'MATERIAL_BINDINGS.json').read_text())
checks=[]
for b in bindings:
 stem=b['material'];base=Image.open(D/b['BaseColor']);size=base.size;mask=np.array(Image.open(D/b['MaskMap']).convert('RGBA'));assert mask.shape[:2]==size[::-1]and not mask[:,:,2].any()
 for k in ['BaseColor','Normal','MaskMap','ControlMask','Emissive']:
  im=Image.open(D/b[k])
  # Normalize inherited RGB normals without changing their RGB data.
  if k=='Normal' and im.mode=='RGB':im.convert('RGBA').save(D/b[k]);im=Image.open(D/b[k])
  assert im.size==size and im.mode=='RGBA';assert b[k]==f'{stem}_{k}.png'
 for key,path in [('BaseColor',b['BaseColor']),('Normal',b['Normal'])]:shutil.copy2(D/path,P/f'{stem}_{key}.png')
 for key,arr in [('Roughness',255-mask[:,:,3]),('Metallic',mask[:,:,0]),('Coat',mask[:,:,1])]:Image.fromarray(arr).save(P/f'{stem}_{key}.png')
 Image.new('L',size,255).save(P/f'{stem}_AO.png');checks.append({'material':stem,'size':size,'five_maps_RGBA8':True,'blue_mask_zero':True,'normal_format':'OpenGL +Y','AO':'white unbaked fallback'})
(O/'FINAL_TEXTURE_CHECKS.json').write_text(json.dumps(checks,indent=2))
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',32)
def cell(sheet,name,x,y,w,h,label):
 im=ImageOps.contain(Image.open(V/name).convert('RGB'),(w-20,h-60),Image.Resampling.LANCZOS);sheet.paste(im,(x+(w-im.width)//2,y+60+(h-60-im.height)//2));ImageDraw.Draw(sheet).text((x+12,y+12),label,font=font,fill=(30,38,42))
sheet=Image.new('RGB',(3000,4400),(242,243,241));cell(sheet,'LOD0_Full.png',0,0,3000,1100,'R25 / complete LOD0 / 6,995 triangles')
for i,(l,r,ll,rr)in enumerate([('Before_Shoulder.png','Final_Shoulder.png','R24 shoulder / coplanar seam','R25 / closed inboard boundary, opening preserved'),('Final_Launcher.png','Final_Launcher_Rear.png','Empty launcher / front bores','Empty launcher / rear bores'),('Final_Guide.png','Mirror_Side.png','Continuous rope eye / return enters rear recess','Mirror arm / actual reimport, side view'),('Final_Opposite.png','Final_Underside.png','Opposite side inspected','Underside inspected')]):
 y=1100+i*825;cell(sheet,l,0,y,1500,825,ll);cell(sheet,r,1500,y,1500,825,rr)
sheet.save(V/'R25_Inspection_Sheet.jpg',quality=94);sheet.resize((1350,1980),Image.Resampling.LANCZOS).save(V/'R25_Preview.jpg',quality=92)
lods=Image.new('RGB',(2700,800),(242,243,241))
for i in range(3):cell(lods,f'LOD{i}_Full.png',i*900,0,900,800,f'LOD{i} / '+str(d['LODs'][str(i)]['reimport']['triangles'])+' triangles')
lods.save(V/'LOD_Comparison.jpg',quality=95)
for name in ['PP_081.jpg','PP_003.jpg','PP_057.jpg','PP_096.jpg','AFV_m1134winch.jpg','AFV_m1134exhaust.jpg']:shutil.copy2(R/'M1134_R22_Exterior_Audit/References'/name,O/'References'/name)
rows='\n'.join('| '+str(i)+' | '+str(d['LODs'][str(i)]['reimport']['triangles'])+' | '+' / '.join(f'{x:.4f}'for x in d['LODs'][str(i)]['reimport']['dimensions_m'])+' |'for i in range(3))
(O/'VALIDATION_REPORT.md').write_text(f'''# M1134 R25 — final focused pass

Exported; CS2 editor and in-game testing **not performed**. R24 and its backup remain intact. No paid processing, new model generation or installed-game changes.

| LOD | Actual FBX triangles | Imported width / length / height m |
|---|---:|---|
{rows}

All three final FBXs were actually reimported with texture search disabled: counts and dimensions match their sources; zero degenerate triangles; all referenced images resolve. Front remains Blender +Y, up +Z; FBX forward −Z/up Y. Copies retain the shared scene coordinate frame and component transforms; no LOD was individually centered or rescaled. Small lower-LOD bounds differences arise from simplified/omitted fittings and wheel profiles. LOD1 retains more attachment geometry than a 2,500-triangle target; LOD2 is below 1,000. These are measured deliverables, not estimated counts.

Corrections:
- Cable-guide diagonals were the two sides of a coarse V-shaped eye. Replaced with one continuous U-shaped exposed rope eye; its two ends enter the existing rear recess. Reference PP057/096 supports the exposed eye; hidden winch return/mechanisms remain unmodeled.
- Winch/exhaust shoulder top faces overlapped the roof at Z 2.130 m. Tops now clear that plane by 6 mm, with missing inboard boundaries closed and clean paint shading. Genuine outboard winch access and exhaust outlet remain open. No hull proportion change.
- PP081 and the same display vehicle's rear PP003 support an empty/open launcher state. Removed two near-flush front discs and lined the bores continuously to the rear. Both ends remain open; nine sampled through-rays per bore are unobstructed. No missiles, internal mechanisms or generic circular covers were invented.
- Corrected smoke groups retained. The final LOD0 repeats the 392-ray clear-bore check. Carrier rear seating is unchanged; no new smoke/hatch positioning.
- Mirror arms, lamp guards, shackle pins, retainers, hinges and gun mount inspected in actual FBX detail renders, opposite side and underside. No additional demonstrated defect was found. Retainer vertices alone suggested a gap; edge/foot tests confirm three intersections at each seated foot, so the approved racks were preserved.

LOD0 has {a['stats']['triangles']} triangles. Outside the named repair meshes, source coordinates/UVs/transforms were checked against {len(a['protected'])} protected signatures before export triangulation. Material names were standardized solely for texture discovery. Wheels, hull proportions, gun, cupola, lights, racks and hatch shapes were preserved.

Materials: canonical material/map prefixes now match exactly. All five runtime maps per material are square RGBA8 at matching resolution. MaskMap R=metallic, G=coat, B=0, A=1−roughness; ControlMask RGB=color masks, A=snow removal; Normal=OpenGL +Y; Emissive RGB with opaque alpha. Existing snow-removal controls are retained, not mistaken for opacity. Black emission is a daylight default; a night-light behavior was not configured. Native packed pixels were computed/decoded and checked, not merely renamed. Separate canonical BaseColor/Normal/Roughness/Metallic/Coat/AO source sets are included. AO is white/unbaked for these canonical source sets; it is not presented as a new AO bake.

Channel evidence checked 17 November 2026: maintained exporter implementation/documentation by its author, https://github.com/Macwelshman/MW-CS2-PBR-Material#exporting-a-cs2-texture-set . This is a community opaque-material contract, not official vehicle-shader certification. The official wiki returned HTTP 401, so direct current first-party documentation could not be independently checked. The actual selected CS2 shader, thin-shell two-sided rendering, recoloring/snow, night emission, LOD switching and performance still require editor/game testing.

Real-world dimension sources are in REAL_WORLD_DIMENSION_SOURCES.md; actual measured bounds in MESH_BOUNDS.json. Meter-unit roundtrip is verified. Exact configuration-specific 1:1 dimensional calibration remains unverified. Bracket/guide and internal bore shapes remain photographic approximations; no engineering accuracy claimed.

Reproduce locally: r25_audit.py → r25_build.py → external Python r25_maps.py → Blender r25_export.py → r25_attachments.py → r25_contact_detail.py → r25_mirrors.py → external r25_package.py. Reused helper scripts are supplied alongside. Renders use neutral lighting without AO multiplied into base color. No paid calls were used.
''',encoding='utf-8')
shutil.copy2(O/'SCALE_MEASUREMENTS.json',O/'MESH_BOUNDS.json')
(O/'REAL_WORLD_DIMENSION_SOURCES.md').write_text('''# Sources versus measured mesh bounds

Measured FBX bounds, tire bounding-box midpoints and axle Y positions are in MESH_BOUNDS.json. These are measurements of the model, not manufacturer specifications. Bare hull is approximately 2.720 × 6.830 × 1.590 m vertical extent, roof Z 2.130 m, underside Z 0.540 m. Tires and axle placement retain prior photographic estimates. Full source/FBX meter-unit roundtrip is verified; exact 1:1 agreement is not certified.

U.S. Army TB 55-46-1 (2023), A83852, printed p.3-25: transport rows differ by equipment state. Prior assessment records operational 294×125×142 in and reduced 270×112×105 in; these are complete equipment/transport envelopes, not bare-hull or deployed-launcher dimensions uniquely matching the selected display vehicle. https://api.army.mil/e2/c/downloads/2025/08/28/938ee3d2/tb-55-46-1-2023.pdf

Visual configuration: early original-hull KZ04A7 display vehicle, Hans-Hermann Buehling / Primeportal (2006 metadata). PP081 front and PP003 rear support empty launcher apertures. AFV Database museum photographs support compatible winch/exhaust structure, not identical deployed height or unrelated armor. Photo-derived component sizes are estimates. A matching dimensioned drawing or surveyed vehicle is still required for exact calibration.

https://www.primeportal.net/apc/hans-hermann_buhling/stryker_atgm/
https://afvdatabase.com/usa/pics/m1134atgm/m1134atgm.html
''',encoding='utf-8')
(O/'IMPORT.md').write_text('''# CS2 import — exported, game import unverified

Import CS2_Import/M1134_R25_LOD0.fbx at meter scale/shared origin. Associate matching LOD1 and LOD2. Materials and five-map prefixes match (M1134_R25_M##); see MATERIAL_BINDINGS.json. BaseColor is sRGB; normal/mask data linear. Use the documented opaque metallic/coat/gloss profile only with a compatible shader. Check two-sided smoke shells and guide insert, glass/lenses, control-mask snow/recoloring, emission and LOD thresholds in the real editor. No editor/game test or installation was performed. The default Emissive maps are black; night functionality is not implied. The community channel contract was checked and native bytes validated; official wiki access was unavailable (HTTP401).
''',encoding='utf-8')
state=R.parents[1]/'PROJECT_STATE.md';txt=state.read_text(encoding='utf-8');header='## R25 final focused pass'
if header in txt:txt=txt[:txt.index(header)]
txt+='\n'+header+' — 17 November 2026\n\nLOD0/1/2 actual FBX triangles: 6995 / 3409 / 957. Shoulder coplanarity/inboard closure repaired; genuine outlet/access preserved. Launcher state empty/open at both ends, PP081/003; near-flush discs removed, bores lined through. Continuous exposed rope eye replaces coarse V. Attachment detail, opposite and underside views inspected; rack-foot contact confirmed. Canonical map/material prefixes and RGBA channel bytes verified against maintained exporter contract; official wiki HTTP401. Actual CS2 editor/game import untested. Mesh bounds and real-world sources separated in R25 output; exact 1:1 calibration unresolved. R24 preserved.\n';state.write_text(txt,encoding='utf-8');shutil.copy2(state,O/'PROJECT_STATE.md')
S=O/'Scripts';S.mkdir(exist_ok=True)
scripts=list((R/'Scripts').glob('r25_*.py'))+[R/'Scripts'/n for n in ['r24_checks.py','r23_build.py','r20_export.py','r8_render_verify.py','r22_finalize.py']]
for f in scripts:shutil.copy2(f,S/f.name)
files=[]
for f in O.rglob('*'):
 if not f.is_file()or f.suffix=='.blend1'or any(x in ['Work','Backup','Scripts','__pycache__']for x in f.relative_to(O).parts)or f.name in ['SHA256.json','Inspect.jpg']:continue
 if f.parent==D and f.suffix=='.png'and not f.name.startswith('M1134_R25_M'):continue
 if f.parent==P and not f.name.startswith('M1134_R25_M'):continue
 files.append(f)
(O/'SHA256.json').write_text(json.dumps({str(f.relative_to(O)):hashlib.sha256(f.read_bytes()).hexdigest()for f in files},indent=2));archive=R/'M1134_R25_Final_Exported_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=5)as z:
 for f in files+[O/'SHA256.json']:z.write(f,Path('M1134')/O.name/f.relative_to(O))
 for f in S.iterdir():z.write(f,Path('M1134/Scripts')/f.name)
with zipfile.ZipFile(archive)as z:assert z.testzip()is None
print(json.dumps({'archive':str(archive),'MB':round(archive.stat().st_size/1e6,1),'triangles':{i:d['LODs'][i]['reimport']['triangles']for i in ['0','1','2']},'CRC':'passed','CS2_tested':False},indent=2))
