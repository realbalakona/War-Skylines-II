from pathlib import Path
import json,hashlib,zipfile,shutil,time
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';Z=R/'M1134_R27_Export_Package.zip';root=Path('Asset_Work/M1134');files={}
def add(p,arc):
 p=Path(p)
 if p.is_file():files[str(arc).replace('\\','/')]=p
for p in O.iterdir():
 if p.suffix in ['.md','.json','.blend','.txt']and p.name not in ['PACKAGE_CHECK.json','DELIVERY_MANIFEST.json']:add(p,root/O.name/p.name)
for folder,patterns in [('CS2_Import',['*.fbx','*.png']),('PBR_Source',['*.png']),('Verification',['LOD*_FBX_Reimport.blend']),('Comparisons',['*.jpg','*.png'])]:
 for pat in patterns:
  for p in (O/folder).glob(pat):add(p,root/O.name/folder/p.name)
for p in (O/'Renders').iterdir():
 if p.suffix.lower()not in['.png','.jpg']:continue
 if (p.name.startswith(('R26_','R27_','LOD'))and'Construction'not in p.name)or'ActualMaps'in p.name:add(p,root/O.name/'Renders'/p.name)
for name in ['MANUAL_RETOPOLOGY','TARGETED_REDUCTION','FITTING_EFFICIENCY','OCCLUSION_AUDIT','FINAL_GEOMETRY_LEDGER','HIGH_DETAIL_SOURCES','TOOL_BOARD_SEATING','PRIMARY_CONSTRUCTION']:
 add(O/'Work'/f'{name}.json',root/O.name/'Work'/f'{name}.json')
for folder in [O/'References',R/'M1134_R22_Exterior_Audit/References']:
 for p in folder.iterdir():
  if p.suffix.lower()in['.jpg','.png','.json','.pdf']:add(p,root/folder.parent.name/'References'/p.name)
source=R/'M1134_R26_Defect_Repair/M1134_R26_EDITABLE.blend';add(source,root/'M1134_R26_Defect_Repair'/source.name);add(R/'M1134_R26_Defect_Repair/Audit_Clearance/audit.py',root/'M1134_R26_Defect_Repair/Audit_Clearance/audit.py')
scriptnames=['r20_export','r23_build','r8_render_verify','r22_finalize','r24_checks','r27_source_audit','r27_primary','r27_retopology','r27_optimize','r27_fitting_efficiency','r27_occlusion_audit','r27_finish_geometry','r27_high_details','r27_smoke_seating','r27_board_seating','r27_bake','r27_wheel_cap_source','r27_pack_maps','r27_export','r27_refresh_editable','r27_tangent_finish','r27_final_roundtrip','r27_validate','r27_lod_wheel_normals','r27_lod_wheel_bake','r27_lod_ground_phase','r27_export_existing','r27_render','r27_extra_views','r27_delivery_check','r27_pack_verification','r27_scale_source','r27_comparisons','r27_reports','r27_package']
for n in scriptnames:add(R/'Scripts'/f'{n}.py',root/'Scripts'/f'{n}.py')
assert hashlib.sha256(source.read_bytes()).hexdigest()=='de8cc1f11e3a1028eb6845e1eb07e6f1d5b0b94dbe27a72d5fb96dd52927ac88'
for name,marker in [('package_roundtrip.log','FINAL_FACTORY_REIMPORT'),('package_checks.log','R27_ATTACHMENTS_AND_APERTURES_CHECKED'),('package_verify_blends.log','PORTABLE_VERIFICATION_SCENES_PACKED')]:
 t=(O/'Work'/name).read_text();assert marker in t and'Traceback'not in t,name
v=json.loads((O/'FBX_VALIDATION.json').read_text());t=json.loads((O/'TANGENT_VALIDATION.json').read_text());assert v['0']['reimport']['triangles']<=7000;assert all(not r['invalid_tangents']for r in t.values())
manifest={'status':'Exported; CS2 game import unverified. Exact real-world scale unverified.','triangles':{k:x['reimport']['triangles']for k,x in v.items()},'files':[{'path':arc,'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}for arc,p in sorted(files.items())]};mp=O/'DELIVERY_MANIFEST.json';mp.write_text(json.dumps(manifest,indent=2));add(mp,root/O.name/mp.name)
with zipfile.ZipFile(Z,'w',zipfile.ZIP_DEFLATED,compresslevel=6)as z:
 z.writestr('START_HERE.txt','M1134 R27\n\nOpen Asset_Work/M1134/M1134_R27_Photo_Correction/M1134_R27_EDITABLE.blend.\nFBX and prepared textures: CS2_Import.\nRead VALIDATION_REPORT.md, EVIDENCE_AND_COMPLETION.md, SCALE_VERIFICATION.md and CS2_IMPORT_README.md.\nMatched comparisons: Comparisons.\nLocal reproduction scripts retain their project-relative locations in Asset_Work/M1134/Scripts.\nR26 source is included unchanged for reproducibility.\n\nCS2 editor/game import and exact real-world scale have NOT been verified.\n')
 for arc,p in sorted(files.items()):z.write(p,arc)
with zipfile.ZipFile(Z)as z:bad=z.testzip();assert bad is None;members=len(z.infolist())
check={'archive':str(Z.resolve()),'bytes':Z.stat().st_size,'sha256':hashlib.sha256(Z.read_bytes()).hexdigest(),'members':members,'zip_crc':'passed','R26_unchanged':True,'triangles':manifest['triangles']};(O/'PACKAGE_CHECK.json').write_text(json.dumps(check,indent=2));print(json.dumps(check),flush=True)
