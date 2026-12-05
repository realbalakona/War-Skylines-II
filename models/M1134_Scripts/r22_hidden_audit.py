import bpy,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';bpy.ops.wm.open_mainfile(filepath=str(O/'Backup/R21_LOD0_ONLY.blend'));parts=[o for o in bpy.context.scene.objects if o.type=='MESH'];vs=[];fs=[]
for o in parts:
 off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(off+i for i in p.vertices)for p in o.data.polygons)
tree=BVHTree.FromPolygons(vs,fs);directions=[Vector((math.sqrt(1-(z:=1-2*(i+.5)/100)**2)*math.cos(i*2.399963),math.sqrt(1-z*z)*math.sin(i*2.399963),z))for i in range(100)];directions +=[Vector(x)for x in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]]
result={};total=0
for o in parts:
 if o.get('group')=='Wheels'or any(k in o.name.lower()for k in ['rack','vision','glass','lens','optic','tube mouth','sleeve','cap','shadow','backing','fixed hatch hinge seat']):continue
 hidden=[]
 for p in o.data.polygons:
  pts=[o.matrix_world@o.data.vertices[i].co for i in p.vertices];c=sum(pts,Vector())/len(pts);samples=[c]+[c*.08+v*.92 for v in pts];visible=False
  dirs=[(o.matrix_world.to_3x3()@p.normal).normalized()]+directions
  for point in samples:
   if any(tree.ray_cast(point+d*.00008,d,50)[0]is None for d in dirs):visible=True;break
  if not visible:hidden.append(p.index)
 if hidden:
  count=sum(len(o.data.polygons[i].vertices)-2 for i in hidden);total+=count;result[o.name]={'faces':hidden,'triangles':count}
print('Conservatively protected candidates',total,flush=True)
for k,v in sorted(result.items(),key=lambda p:-p[1]['triangles'])[:45]:print(v['triangles'],k,flush=True)
(O/'HIDDEN_FACE_CANDIDATES.json').write_text(json.dumps({'triangles':total,'objects':result,'method':'all samples occluded in 107 sphere/normal directions; protected wheels, optics, racks and intentional backing. Candidates require review.'},indent=2))
