import bpy,ast,json,shutil,math
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];A=R/'M1134_R25_Final';O=R/'M1134_R26_Defect_Repair'
for folder in ['Work','Renders','CS2_Import','PBR_Source','Verification','Scripts']: (O/folder).mkdir(parents=True,exist_ok=True)
backup=O/'Work/R25_UNCHANGED.blend'
if not backup.exists():shutil.copy2(A/'M1134_R25_EDITABLE.blend',backup)
bpy.ops.wm.open_mainfile(filepath=str(A/'Verification/LOD0_FBX_Reimport.blend'))
parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
dump=[]
for o in parts:
 p=[o.matrix_world@v.co for v in o.data.vertices]
 dump.append({'name':o.name,'group':o.get('group'),'triangles':len(o.data.polygons),'bounds':[[min(v[i]for v in p),max(v[i]for v in p)]for i in range(3)],'smooth':sum(f.use_smooth for f in o.data.polygons),'custom_normals':o.data.has_custom_normals,'materials':[m.name for m in o.data.materials]})
(O/'Work/MESH_INVENTORY.json').write_text(json.dumps(dump,indent=2))
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
out=O/'Renders';studio();s.cycles.samples=20;s.render.resolution_x=1400;s.render.resolution_y=1000
views=[('Shoulder',(1.25,1.35,1.92),(6,-5,3),2.5),('Corner',(1.04,2.95,1.05),(5,7,1),2),('Rims',(-.17,-2.25,3.01),(-3,-6,1.8),1.55),('Racks',(-1.45,-1.80,1.8),(-7,3,2),3.8)]
links=[]
for m in {m for o in parts for m in o.data.materials if m and m.use_nodes}:
 bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
 if bs:
  for l in list(bs.inputs['Normal'].links):links.append((m,l.from_socket,l.to_socket));m.node_tree.links.remove(l)
 # No explicit ambient occlusion node is allowed in this diagnostic.
 for n in m.node_tree.nodes:
  if n.type=='AMBIENT_OCCLUSION':n.inputs['Distance'].default_value=0
for name,target,off,field in views:render('R25_NoNormal_NoAO_'+name,target,off,field)
for m,fr,to in links:m.node_tree.links.new(fr,to)
for name,target,off,field in views:render('R25_Textured_'+name,target,off,field)
print('DIAGNOSTIC_COMPLETE',flush=True)
