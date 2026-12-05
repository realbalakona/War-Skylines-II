from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageOps
import json,shutil,zipfile,hashlib
R=Path(__file__).resolve().parents[1];O=R/'M1134_R26_Defect_Repair';A=R/'M1134_R25_Final';V=O/'Renders';S=O/'Scripts';S.mkdir(exist_ok=True)
d=json.loads((O/'FBX_VALIDATION.json').read_text());checks=json.loads((O/'ATTACHMENT_AND_WHEEL_CHECKS.json').read_text());bind=json.loads((O/'MATERIAL_BINDINGS.json').read_text());used={m['material']for m in bind}
assert all(checks['wheel_triangles_unchanged'].values())and d['0']['reimport']['triangles']<7000
font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',34)
def pair_sheet(names,filename,gray=False):
 sheet=Image.new('RGB',(2800,len(names)*1080),(244,245,243));draw=ImageDraw.Draw(sheet)
 for i,name in enumerate(names):
  for j,version in enumerate(['R25','R26']):
   file=(f'{version}_Gray_{name}.png'if gray else f'R25_Textured_{name}.png'if version=='R25'else f'R26_{name}.png')
   im=ImageOps.contain(Image.open(V/file).convert('RGB'),(1400,1000));sheet.paste(im,(j*1400+(1400-im.width)//2,i*1080+70))
   draw.text((j*1400+20,i*1080+16),f'{version} / {name}'+(' / gray, no maps or AO'if gray else''),font=font,fill=(30,35,40))
 sheet.save(V/filename,quality=95)
pair_sheet(['Shoulder','Corner'],'R26_Armor_Comparison.jpg');pair_sheet(['Rims','Racks'],'R26_Rim_Rack_Comparison.jpg');pair_sheet(['Shoulder','Corner','Rims','Racks'],'R26_Geometry_Diagnostics.jpg',True)
rows='\n'.join(f"| LOD{i} | {d[str(i)]['reimport']['triangles']:,} |"for i in range(3))
(O/'VALIDATION_REPORT.md').write_text(f'''# R26 focused defect repair

R25 preserved. Actual final FBX reimports passed count, dimension and material-path checks; zero degenerate triangles. Game/editor import remains untested.

| Export | Triangles |
|---|---:|
{rows}

Diagnosis and repairs:
- Shoulder: artifacts remained with maps removed. The front shoulder plates contained nonplanar quadrilaterals; up to 11.135 mm local best-fit-plane correction, with parallel inner faces, geometric split normals and usable UVs. No overall hull/axle adjustment.
- Lower nose: imported averaged normals and a contaminated normal bake exaggerated corner scalloping. Restored hard armor boundaries, rebuilt hull UVs, locally rebaked existing reference-supported side covers, and excluded cross-surface cage hits from plain armor regions. Neutral gray override renders remove ALL texture/normal/AO contributions for inspection; physical illumination/shadows remain.
- Rear tube rims: the 10-sided collars overlapped 12-sided liners, while casing holes also had 12 sides. Liners now match the collars at their exact ten-segment seam. The outer flange encloses the casing aperture and seats in its rear face; no alternating exposed triangles. Polygonal silhouette remains intentional. Both ends remain open.
- Racks: faulty baked normal/color border fields removed from rack members. Original perforations, channel openings, returns and retainer geometry retained. Deep channels and holes remain naturally dark. Fine rack surface relief is simplified rather than retaining invalid baked borders.
- Gun: stock/hatch clearance remains 119.6 mm, with no crossings. Upper cradle surfaces now physically meet the receiver; both sides have ten sampled edge crossings at intentional mounting overlap. Lower clevis/flange/rim also connect. The weapon pose is preserved.
- All 16 tire/rim mesh parts retain the same triangulated world geometry after FBX roundtrip (0.1 mm comparison quantization). Mirrors remain unchanged: no budget spent on secondary redesign.

Dedicated hull normal atlas: 2048 square, existing photographed covers/fasteners/latches rebaked locally with 20-pixel padding. Plain replacement paint set: 64 square; other maps retained from R25. Separate PBR maps included. AO sources are white/unbaked fallbacks, not a claimed new AO bake. Material count: {d['0']['reimport']['materials']}. Painted surfaces remain nonmetallic.

Five-map channel contract remains the R25 documented opaque profile: MaskMap R metal/G coat/B zero/A smoothness; ControlMask RGB color masks/A snow removal; OpenGL +Y Normal. Native maps checked RGBA8, matching per-set square sizes and mask blue zero. This is export validation, not certification of the actual CS2 shader.

Shared coordinate frame, meter units, FBX forward -Z/up Y retained. Source/reimport bounds match within 0.1 mm. Real-world reference dimensions are documented separately; no new claim of configuration-specific engineering scale. Lower LODs regenerated from corrected geometry; economical reductions remain visually approximate and game switching untested.

Reproduce with existing R25 beside this package: r26_diagnose.py, r26_repair.py, r26_finish_source.py, r26_seat_cradle.py, external Python r26_maps.py, Blender r26_export.py, r26_validate_detail.py, external Python r26_package.py. Helpers and scripts included. Local Blender only, zero paid generation. No installed game or mod changes.
''',encoding='utf-8')
shutil.copy2(A/'REAL_WORLD_DIMENSION_SOURCES.md',O/'REAL_WORLD_DIMENSION_SOURCES.md')
shutil.copy2(O/'SCALE_MEASUREMENTS.json',O/'MESH_BOUNDS.json')
(O/'IMPORT.md').write_text('Exported; CS2 editor/game import unverified. Import CS2_Import/M1134_R26_LOD0.fbx with matching LOD1/LOD2 at meter scale and shared origins. Retained materials deliberately retain M1134_R25_M## prefixes; use each material\'s matching five maps. New paint/hull materials use R26 prefixes. BaseColor sRGB; normal/mask data linear. Channel contract and remaining shader, culling, emission, snow/recoloring and LOD-switch tests remain as documented in the R25 import guide. No game launch or installation performed.\n',encoding='utf-8')
state=R.parents[1]/'PROJECT_STATE.md'
if '## R26 defect repair'not in state.read_text(encoding='utf-8'):
 with state.open('a',encoding='utf-8')as f:f.write('\n## R26 defect repair — 17 November 2026\n\nSource/FBX 6987 / 3407 / 957 triangles. R25 preserved. Shoulder planar/split-normal repair, plain corner bake cleanup, matched rear flange/liner and seated flange, rack baked-border cleanup, dedicated hull UV/bake, receiver cradle seating. Wheels unchanged; stock-hatch119.6mm. Reports and FBX verification in M1134_R26_Defect_Repair. Game/editor untested.\n')
for f in(R/'Scripts').glob('r26_*.py'):shutil.copy2(f,S/f.name)
for n in ['r8_render_verify.py','r22_finalize.py','r24_checks.py','r20_export.py','r19_finish_surfaces.py']:shutil.copy2(R/'Scripts'/n,S/n)
shutil.copy2(O/'Audit_Clearance/audit.py',S/'r26_clearance_helpers.py')
files=[]
for f in O.rglob('*'):
 if not f.is_file()or any(x in ['Work','Verification','Audit_Clearance','Audit_Texture','__pycache__']for x in f.relative_to(O).parts)or f.suffix=='.blend1'or f.name in ['SHA256.json','Diagnostic_Contact.jpg']:continue
 if f.parent in [O/'CS2_Import',O/'PBR_Source']and f.suffix=='.png'and not any(f.name.startswith(stem+'_')for stem in used):continue
 files.append(f)
(O/'SHA256.json').write_text(json.dumps({str(f.relative_to(O)):hashlib.sha256(f.read_bytes()).hexdigest()for f in files},indent=2))
archive=R/'M1134_R26_Defect_Repair_Import_Unverified.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=5)as z:
 for f in files+[O/'SHA256.json']:
  dest=Path('M1134/Scripts')/f.name if f.parent==S else Path('M1134')/O.name/f.relative_to(O);z.write(f,dest)
with zipfile.ZipFile(archive)as z:assert z.testzip()is None
print('PACKAGED',archive,archive.stat().st_size,'CRC passed',flush=True)
