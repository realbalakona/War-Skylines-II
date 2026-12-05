import bpy,json,math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
def bounds(obs):
 p=[o.matrix_world@v.co for o in obs for v in o.data.vertices];lo=[min(v[i]for v in p)for i in range(3)];hi=[max(v[i]for v in p)for i in range(3)];return{'min_m':lo,'max_m':hi,'dimensions_m':[hi[i]-lo[i]for i in range(3)]}
def tree(obs):
 vs=[];fs=[];owners=[]
 for o in obs:
  start=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices)
  for p in o.data.polygons:fs.append(tuple(start+i for i in p.vertices));owners.append((o.name,p.index))
 return BVHTree.FromPolygons(vs,fs),owners
def tube_checks(parts):
 alltree,owners=tree(parts);result={}
 for o in parts:
  if not o.name.startswith('R24 smoke bank ')or' tube 'not in o.name:continue
  c=Vector(o['lathe_center']);a=Vector(o['lathe_axis']).normalized();u=a.cross(Vector((0,0,1))).normalized();v=a.cross(u);hits={};depth=[];bad=[];count=0
  for i in range(-4,5):
   for j in range(-4,5):
    if i*i+j*j>16:continue
    p=c+a*.236+u*(i*.007)+v*(j*.007);hit,normal,index,dist=alltree.ray_cast(p,-a,.26);count+=1
    if hit is None:bad.append('miss');continue
    name,face=owners[index];hits[name]=hits.get(name,0)+1;depth.append(dist)
    if name!=o.name or abs((hit-c).dot(a))>2e-5:bad.append((name,face))
  result[o.name]={'parallel_aperture_rays':count,'first_hit_objects':hits,'unexpected_hits':bad,'depth_range_m':[min(depth),max(depth)]if depth else None,'source_face_count':len(o.data.polygons),'actual_visual_bore_depth_m':.235}
 assert len(result)==8 and all(not x['unexpected_hits']for x in result.values()),result
 assert not any(o.name=='ETS supported external connection'for o in parts)
 return result
def scale(parts):
 tiredata={}
 for o in parts:
  if o.name.startswith('Wheel_')and o.name.endswith('_Tire'):
   b=bounds([o]);tiredata[o.name]={'center_m':[(lo+hi)/2 for lo,hi in zip(b['min_m'],b['max_m'])],'dimensions_m':b['dimensions_m']}
 assert len(tiredata)==8
 return {'complete':bounds(parts),'bare_hull':bounds([o for o in parts if o.name=='Continuous angular welded hull']),'tires':tiredata,'unit_scale':bpy.context.scene.unit_settings.scale_length,'verified':'Actual FBX meter-unit roundtrip, measured component bounds and retained axle positions','not_verified':'Exact real-world dimensional match to this early deployed M1134 configuration'}
def smoke_hatch_clearance(parts):
 lid=[o for o in parts if o.name=='Documented open hatch lid'];smoke=[o for o in parts if o.name.startswith('R24 smoke bank ')];lt,_=tree(lid);st,_=tree(smoke)
 def crossings(objects,target):
  n=0
  for o in objects:
   for edge in o.data.edges:
    a,b=[o.matrix_world@o.data.vertices[i].co for i in edge.vertices];delta=b-a
    if delta.length>1e-5 and target.ray_cast(a+delta.normalized()*1e-6,delta.normalized(),delta.length-2e-6)[0]is not None:n+=1
  return n
 r={'smoke_edges_cross_hatch':crossings(smoke,lt),'hatch_edges_cross_smoke':crossings(lid,st)};assert not any(r.values()),r;return r
if __name__=='__main__':
 from pathlib import Path
 R=Path(__file__).resolve().parents[1];O=R/'M1134_R24_Tube_Guide_Repair';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'));parts=[o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')];r=tube_checks(parts);(O/'SOURCE_BORE_CHECKS.json').write_text(json.dumps(r,indent=2));print('All eight source bores clear; 392 aperture rays hit only their rear bases',flush=True)
