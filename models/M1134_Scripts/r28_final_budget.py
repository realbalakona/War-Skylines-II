import bpy,sys,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_OPEN_BOARD.blend'));obs=L.runtime();vs=[];fs=[];owner=[]
for o in obs:
 off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices)
 for p in o.data.polygons:fs.append(tuple(off+i for i in p.vertices));owner.append((o.name,p.index))
bt=BVHTree.FromPolygons(vs,fs);dirs=[Vector((x,y,z)).normalized()for x in[-1,0,1]for y in[-1,0,1]for z in[-1,0,1]if x or y or z];candidates=[]
for o in obs:
 if o.get('double_sided_required')or any(k in o.name.lower()for k in['wheel','rack','smoke','mirror','hull','armor','lens','optic','sleeve','collar','tow tube','cradle','rim gun flange','winch rope','cable guide','tool carrier','tether']):continue
 for f in o.data.polygons:
  ps=[o.matrix_world@o.data.vertices[i].co for i in f.vertices];c=sum(ps,Vector())/len(ps);normal=(o.matrix_world.to_3x3()@f.normal).normalized();samples=[c]+[p*.8+c*.2 for p in ps];visible=False
  for d in dirs:
   if normal.dot(d)<.02:continue
   for p in samples:
    hit,n,index,dist=bt.ray_cast(p+d*.00003,d,50)
    if hit is None:visible=True;break
   if visible:break
  if not visible:candidates.append((f.area,o.name,f.index))
total=sum(L.tri(o)for o in obs);chosen={}
for area,name,index in sorted(candidates):
 if total<=6999:break
 chosen.setdefault(name,[]).append(index);total-=1
for name,indices in chosen.items():
 o=bpy.data.objects[name];old=o.data;kept=[f for f in old.polygons if f.index not in indices];me=bpy.data.meshes.new(name+' visibility audited');me.from_pydata([v.co for v in old.vertices],[],[f.vertices[:]for f in kept]);me.update()
 for m in old.materials:me.materials.append(m)
 uv=me.uv_layers.new(name='UV0_CS2');normals=[]
 for a,b in zip(kept,me.polygons):
  b.material_index=a.material_index;b.use_smooth=a.use_smooth
  for x,y in zip(a.loop_indices,b.loop_indices):
   if old.uv_layers:uv.data[y].uv=old.uv_layers.active.data[x].uv
   normals.append(old.corner_normals[x].vector.copy())
 if normals:me.normals_split_custom_set(normals)
 o.data=me
# Retain exact tire width and axle/track dimensions from R27.
for o in list(bpy.context.scene.objects):
 if o.type!='MESH'or not(o.name.startswith('Wheel_')and o.name.endswith('Tire')or o.name.startswith('HP R28 round Wheel_')and o.name.endswith('Tire')):continue
 center=o.location.copy()if not o.get('high_detail_source')else Vector(((-1 if'Wheel_L'in o.name else 1)*1.2,2.05,.55));axis=Vector((-1,0,0))if'Wheel_L'in o.name else Vector((1,0,0))
 for v in o.data.vertices:
  p=o.matrix_world@v.co
  if abs((p-center).dot(axis)-.174)<.00001:v.co=o.matrix_world.inverted()@(p+axis*.003)
 o.data.update()
report={'method':'26 outward view directions at centroid and four 80%-inset corner samples, runtime occluders including own other faces; protected hull/wheels/ports/mirrors/contact chain untouched','candidate_faces':len(candidates),'removed':chosen,'final_triangles':sum(L.tri(o)for o in L.runtime())};(O/'HIDDEN_FACE_AUDIT.json').write_text(json.dumps(report,indent=2));assert report['final_triangles']<=7000,report['final_triangles'];bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_FINAL_GEOMETRY.blend'));print('R28_FINAL_GEOMETRY',report['final_triangles'],'removed',sum(map(len,chosen.values())),flush=True)
