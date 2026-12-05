"""Package final R29 deliverables and verify actual archive bytes."""
from pathlib import Path
import json,zipfile,hashlib,shutil
R=Path(__file__).resolve().parents[1];O=R/'M1134_R29_Accuracy_Restoration'
V=json.loads((O/'FBX_VALIDATION.json').read_text());assert[V[str(i)]['reimport']['triangles']for i in range(3)]==[6998,4138,1073]
assert[V[str(i)]['reimport']['materials']for i in range(3)]==[3,1,1]
for i in range(3):
 p=O/'CS2_Import'/f'M1134_R29_LOD{i}.fbx';assert hashlib.sha256(p.read_bytes()).hexdigest()==V[str(i)]['sha256']
for p,expected in json.loads((O/'SOURCE_HASHES.json').read_text()).items():assert hashlib.sha256(Path(p).read_bytes()).hexdigest()==expected,p
q=json.loads((O/'EDITABLE_REOPEN_CHECK.json').read_text());assert not q['unresolvable']and not q['not_packed']and not q['missing_high_source_objects']and q['LOD0_triangles']==6998
for log,marker in [('validate.log','ATTACHMENT_AND_SAMPLED_NORMAL_CHECKS_PASSED'),('additional_checks.log','MATERIAL_PIPELINE_PASSED'),('packaged_script_audit.log','DELIVERED_REBAKE_SOURCE_GRAPH_VERIFIED'),('relative_reopen.log','EDITABLE_REOPEN_PATHS_AND_SOURCES_VERIFIED'),('saved_stage_gate.log','R29_SAVED_PRE_POST_BUDGET_GEOMETRY_VERIFIED')]:
 text=(O/'Work'/log).read_text();assert marker in text and 'Traceback'not in text,log
files=[O/'M1134_R29_EDITABLE.blend']
for folder in ['CS2_Import','PBR_Source','Comparisons','Scripts','Verification','Source_Maps_Archive','References']:
 for p in(O/folder).rglob('*'):
  if not p.is_file()or p.suffix in ['.pyc','.blend1']or'__pycache__'in p.parts:continue
  if folder=='PBR_Source'and not any(p.name.startswith('M1134_R29_'+g+'_')for g in ['Body','Fittings','Wheels','LOD1','LOD2']):continue
  files.append(p)
files.extend(p for p in O.iterdir()if p.is_file()and p.suffix in ['.txt','.md','.csv','.json']and p.name not in ['PACKAGE_MANIFEST.json','PACKAGE_CHECK.json'])
files.extend(p for p in(O/'Renders').iterdir()if p.is_file()and(p.name.startswith(('R28_','R29_','LOD0_','LOD1_','LOD2_'))and not any(x in p.name for x in ['_Sample_','_P0_','_SavedStage_','_After_','_PreExport_','_Final_FBX_'])or p.name.endswith('_ActualMaps.jpg')))
files=sorted(set(files));manifest={str(p.relative_to(O)).replace('\\','/'):{'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}for p in files};(O/'PACKAGE_MANIFEST.json').write_text(json.dumps(manifest,indent=2));files.append(O/'PACKAGE_MANIFEST.json')
archive=O/'M1134_R29_CS2_Export_Review.zip'
with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6,allowZip64=True)as z:
 for p in files:z.write(p,arcname='M1134_R29/'+str(p.relative_to(O)).replace('\\','/'))
with zipfile.ZipFile(archive)as z:
 assert z.testzip()is None
 for rel,entry in manifest.items():assert hashlib.sha256(z.read('M1134_R29/'+rel)).hexdigest()==entry['sha256'],rel
sha=hashlib.sha256(archive.read_bytes()).hexdigest();(O/'M1134_R29_CS2_Export_Review.zip.sha256').write_text(sha+'  '+archive.name+'\n')
check={'archive':str(archive),'bytes':archive.stat().st_size,'files':len(files),'sha256':sha,'zip_crc_test':'passed','all_manifest_hashes':'passed','FBX_hashes_match_independently_reimported_files':True,'canonical_R26_R27_R28_unchanged':True,'packed_editable_reopens':True,'native_CS2_editor_game_import_tested':False,'exact_selected_configuration_scale_verified':False,'paid_generation_calls':0};(O/'PACKAGE_CHECK.json').write_text(json.dumps(check,indent=2));print(json.dumps(check,indent=2),flush=True)
