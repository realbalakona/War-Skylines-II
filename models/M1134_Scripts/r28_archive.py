from pathlib import Path
import json,zipfile,hashlib,shutil
R=Path('Asset_Work/M1134').resolve();O=R/'M1134_R28_Visual_Correction'
shutil.copy2(R/'Scripts/r28_path_verification.py',O/'Scripts/r28_path_verification.py')
shutil.copy2(R/'Scripts/r28_path_verification.py',O/'History_Scripts/r28_path_verification.py')
# Final package consistency, independent of Blender's saved numeric summaries.
v=json.loads((O/'FBX_VALIDATION.json').read_text());assert[v[str(i)]['reimport']['triangles']for i in range(3)]==[6999,4051,1051]
for i in range(3):
 p=O/'CS2_Import'/f'M1134_R28_LOD{i}.fbx';assert hashlib.sha256(p.read_bytes()).hexdigest()==v[str(i)]['sha256']
for p,expected in json.loads((O/'SOURCE_HASHES.json').read_text()).items():assert hashlib.sha256(Path(p).read_bytes()).hexdigest()==expected
roots=['CS2_Import','PBR_Source','Comparisons','Scripts','History_Scripts','Verification','Source_Maps_Archive']
files=[O/'M1134_R28_EDITABLE.blend']
for folder in roots:
 for p in(O/folder).rglob('*'):
  if not p.is_file()or p.suffix in['.pyc','.blend1']or'__pycache__'in p.parts:continue
  if folder=='PBR_Source'and not any(p.name.startswith('M1134_R28_'+g+'_')for g in['Body','Fittings','Wheels','LOD1','LOD2']):continue
  files.append(p)
files.extend(p for p in O.iterdir()if p.is_file()and p.suffix in['.txt','.md','.csv','.json']and p.name not in['PACKAGE_MANIFEST.json','PACKAGE_CHECK.json'])
# Only final runtime evidence is packaged; intermediate sample renders stay in Work/Renders locally.
files.extend(p for p in(O/'Renders').iterdir()if p.is_file()and(p.name.startswith(('R27_','R28_','LOD0_','LOD1_','LOD2_'))and not any(x in p.name for x in['_Sample_','_P0_','_Baked_','_MatedWheel_'])or p.name.endswith('_ActualMaps.jpg')))
files=sorted(set(files));manifest={str(p.relative_to(O)).replace('\\','/'):{'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}for p in files};(O/'PACKAGE_MANIFEST.json').write_text(json.dumps(manifest,indent=2));files.append(O/'PACKAGE_MANIFEST.json');archive=O/'M1134_R28_CS2_Export_Review.zip'
with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6,allowZip64=True)as z:
 for p in files:z.write(p,arcname='M1134_R28/'+str(p.relative_to(O)).replace('\\','/'))
with zipfile.ZipFile(archive)as z:
 assert z.testzip()is None
 for rel,entry in manifest.items():assert hashlib.sha256(z.read('M1134_R28/'+rel)).hexdigest()==entry['sha256'],rel
sha=hashlib.sha256(archive.read_bytes()).hexdigest();(O/'M1134_R28_CS2_Export_Review.zip.sha256').write_text(sha+'  '+archive.name+'\n');check={'archive':str(archive),'bytes':archive.stat().st_size,'files':len(files),'sha256':sha,'zip_crc_test':'passed','all_manifest_hashes':'passed','FBX_hashes_match_reimported_files':True,'R26_R27_hashes_unchanged':True,'CS2_game_editor_tested':False,'exact_configuration_scale_verified':False};(O/'PACKAGE_CHECK.json').write_text(json.dumps(check,indent=2));print(json.dumps(check,indent=2),flush=True)
