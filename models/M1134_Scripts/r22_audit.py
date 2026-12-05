import bpy,ast,json,hashlib,shutil
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';out=O/'Renders';out.mkdir(parents=True,exist_ok=True);(O/'Backup').mkdir(exist_ok=True)
source=R/'M1134_R21_Hatch_Relationship/M1134_R21_OPEN_EDITABLE.blend';backup=O/'Backup/R21_OPEN_UNCHANGED.blend'
if not backup.exists():shutil.copy2(source,backup)
assert hashlib.sha256(source.read_bytes()).digest()==hashlib.sha256(backup.read_bytes()).digest()
bpy.ops.wm.open_mainfile(filepath=str(backup));s=bpy.context.scene
for o in list(s.objects):
 if o.type=='MESH'and(o.get('high_detail_source')or o.get('LOD',0)!=0):bpy.data.objects.remove(o,do_unlink=True)
parts=[o for o in s.objects if o.type=='MESH'];inventory=[]
for o in parts:
 o.hide_set(False);o.hide_render=False;o.data.calc_loop_triangles();pts=[o.matrix_world@v.co for v in o.data.vertices];lo=[min(p[i]for p in pts)for i in range(3)];hi=[max(p[i]for p in pts)for i in range(3)]
 inventory.append({'name':o.name,'group':o.get('group'),'triangles':len(o.data.loop_triangles),'bounds_min':lo,'bounds_max':hi,'dimensions':[hi[i]-lo[i]for i in range(3)],'materials':[m.name for m in o.data.materials if m],'uv_maps':[u.name for u in o.data.uv_layers]})
(O/'MESH_INVENTORY_R21.json').write_text(json.dumps(inventory,indent=2));print('Triangles',sum(o['triangles']for o in inventory),'objects',len(parts),flush=True)
for x in sorted(inventory,key=lambda x:-x['triangles'])[:35]:print(x['triangles'],x['group'],x['name'],flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Backup/R21_LOD0_ONLY.blend'))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'));studio();s.cycles.samples=24;s.render.resolution_x=1400;s.render.resolution_y=1100
views=[('Front',(0,0,1.6),(0,12,0),4.8),('Rear',(0,0,1.6),(0,-12,0),4.8),('Right',(0,0,1.6),(12,0,0),8.3),('Left',(0,0,1.6),(-12,0,0),8.3),('Roof',(0,0,1.6),(0,0,12),10.0),('Rear_Quarter',(0,0,1.6),(8,-10,6),8.7),('Front_Deck',(0,2.0,1.9),(5,9,6),4.5),('Rear_Close',(0,-2.9,1.6),(3,-7,3.5),3.6)]
for name,target,offset,scale in views:render('R21_Audit_'+name,target,offset,scale)
print('R21 complete exterior inspection renders ready',flush=True)
