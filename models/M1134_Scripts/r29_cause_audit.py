import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
R=L.R;O=L.O;review=R/'Independent_Review_R28';names=[r['name']for r in json.loads((review/'emptied_runtime_components.json').read_text())];states={};files=['R28_GEOMETRY_READY.blend','R28_BUDGET_READY.blend','R28_READY_FOR_BAKE.blend','R28_FINAL_GEOMETRY.blend']
for f in files:
 bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R28_Visual_Correction/Work'/f));states[f]={n:L.tri(bpy.data.objects[n])for n in names}
bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R28_Visual_Correction/Work/R28_GEOMETRY_READY.blend'));parts=L.runtime();vs=[];fs=[];owners=[]
for ob in parts:
 off=len(vs);vs.extend(ob.matrix_world@v.co for v in ob.data.vertices)
 for p in ob.data.polygons:fs.append(tuple(off+i for i in p.vertices));owners.append(ob.name)
bt=BVHTree.FromPolygons(vs,fs);dirs=[Vector((x,y,z)).normalized()for x in[-1,0,1]for y in[-1,0,1]for z in[-1,0,1]if x or y or z];data={}
for name in names:
 ob=bpy.data.objects[name];center=sum((ob.matrix_world@v.co for v in ob.data.vertices),Vector())/len(ob.data.vertices);outward=opposite=0;hitowners={};inwardness=[];faces=[]
 for f in ob.data.polygons:
  points=[ob.matrix_world@ob.data.vertices[i].co for i in f.vertices];c=sum(points,Vector())/len(points);n=(ob.matrix_world.to_3x3()@f.normal).normalized();inwardness.append(n.dot(c-center));old_visible=False;two_visible=False
  for d in dirs:
   samples=[c]+[p*.8+c*.2 for p in points]
   for p in samples:
    hit,no,idx,dist=bt.ray_cast(p+d*.00003,d,50)
    if n.dot(d)>.02:
     if hit is None:old_visible=True
     else:hitowners[owners[idx]]=hitowners.get(owners[idx],0)+1
    if hit is None:two_visible=True
  outward+=old_visible;opposite+=two_visible;faces.append({'face':f.index,'old_outward_test_visible':old_visible,'two_hemisphere_test_visible':two_visible,'world_normal':list(n),'center':list(c)})
 ps=[ob.matrix_world@v.co for v in ob.data.vertices];data[name]={'triangles':L.tri(ob),'shared_mesh_users':ob.data.users,'matrix_determinant':ob.matrix_world.to_3x3().determinant(),'old_visible_faces':outward,'two_sided_visible_faces':opposite,'old_hit_owners':hitowners,'mean_normal_dot_radial':sum(inwardness)/len(inwardness),'bounds':[[min(p[k]for p in ps),max(p[k]for p in ps)]for k in range(3)],'faces':faces,'materials':[m.name for m in ob.data.materials]}
(O/'R28_CULLING_CAUSE_AUDIT.json').write_text(json.dumps({'stage_counts':states,'component_diagnostics':data,'method':'Exact old 26-direction per-face visibility test compared with both hemispheres; no geometry edited.'},indent=2));print('CAUSE_AUDIT',[(n,d['old_visible_faces'],d['two_sided_visible_faces'],d['mean_normal_dot_radial'])for n,d in data.items()],flush=True)
