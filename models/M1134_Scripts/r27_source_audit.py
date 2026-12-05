import bpy,json,hashlib,shutil,ast
from pathlib import Path
R=Path(__file__).resolve().parents[1];A=R/'M1134_R26_Defect_Repair';O=R/'M1134_R27_Photo_Correction'
for n in ['Work','References','Renders','CS2_Import','PBR_Source','Verification','Scripts']:(O/n).mkdir(parents=True,exist_ok=True)
src=A/'M1134_R26_EDITABLE.blend';sha=hashlib.sha256(src.read_bytes()).hexdigest()
bpy.ops.wm.open_mainfile(filepath=str(src));scene=bpy.context.scene
objects=[o for o in scene.objects if o.type=='MESH'];visible=[o for o in objects if not o.hide_render];hidden=[o for o in objects if o.hide_render]
def record(o):
 e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=e.to_mesh();me.calc_loop_triangles();n=len(me.loop_triangles);e.to_mesh_clear()
 return {'name':o.name,'triangles':n,'LOD':o.get('LOD'),'high_detail_source':o.get('high_detail_source',False),'group':o.get('group'),'materials':[m.name for m in o.data.materials if m]}
data={'source_sha256':sha,'visible':[record(o)for o in visible],'hidden':[record(o)for o in hidden]};data['visible_triangles']=sum(o['triangles']for o in data['visible']);assert data['visible_triangles']==6987
(O/'SOURCE_AUDIT.json').write_text(json.dumps(data,indent=2))
backup=O/'Work/R26_UNCHANGED.blend'
if not backup.exists():shutil.copy2(src,backup)
for o in hidden:bpy.data.objects.remove(o,do_unlink=True)
for o in list(scene.objects):
 if o.type in ['LIGHT','CAMERA']:bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R26_LOD0_BASE.blend'))
print('R27_SOURCE_AUDITED',sha,'visible',len(visible),'triangles',data['visible_triangles'],'hidden',len(hidden),'hidden_HP',sum(o['high_detail_source']for o in data['hidden']),'hidden_lods',sum(o['LOD']in[1,2]or'_LOD'in o['name']for o in data['hidden']),flush=True)
