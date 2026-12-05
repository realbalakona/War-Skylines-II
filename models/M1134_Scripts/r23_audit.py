import bpy, ast, json, hashlib, shutil
from pathlib import Path
R=Path(__file__).resolve().parents[1]; A=R/'M1134_R22_Exterior_Audit'; O=R/'M1134_R23_Focused_Exterior'; O.mkdir(exist_ok=True)
for f in ['Backup','Work','Renders','References','PBR_Source','CS2_Import','Verification']:(O/f).mkdir(exist_ok=True)
source=A/'M1134_R22_EDITABLE.blend'; backup=O/'Backup/R22_UNCHANGED.blend'
if not backup.exists():shutil.copy2(source,backup)
assert hashlib.sha256(source.read_bytes()).digest()==hashlib.sha256(backup.read_bytes()).digest()
bpy.ops.wm.open_mainfile(filepath=str(backup)); s=bpy.context.scene
for o in list(s.objects):
 if o.type=='MESH'and(o.get('high_detail_source')or any(c.name.startswith('LOD')for c in o.users_collection)):bpy.data.objects.remove(o,do_unlink=True)
parts=[o for o in s.objects if o.type=='MESH']; result=[]
for o in parts:
 o.hide_set(False);o.hide_render=False;o.data.calc_loop_triangles();p=[o.matrix_world@v.co for v in o.data.vertices];lo=[min(v[i]for v in p)for i in range(3)];hi=[max(v[i]for v in p)for i in range(3)]
 result.append({'name':o.name,'group':o.get('group'),'triangles':len(o.data.loop_triangles),'bounds_min':lo,'bounds_max':hi,'materials':[m.name for m in o.data.materials if m]})
(O/'R22_INVENTORY.json').write_text(json.dumps(result,indent=2));print('TOTAL',sum(x['triangles']for x in result),flush=True)
for x in result:
 if x['group']not in ['Wheels','R20 Lights','R20 Gun','R20 Lens']:print(x['triangles'],x['name'],x['bounds_min'],x['bounds_max'],flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R22_LOD0_ONLY.blend'))
