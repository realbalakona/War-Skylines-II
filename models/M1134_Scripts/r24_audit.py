import bpy,ast,json,hashlib,shutil,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];A=R/'M1134_R23_Focused_Exterior';O=R/'M1134_R24_Tube_Guide_Repair';O.mkdir(exist_ok=True)
for f in ['Backup','Work','Renders','References','PBR_Source','CS2_Import','Verification']:(O/f).mkdir(exist_ok=True)
src=A/'M1134_R23_EDITABLE.blend';bak=O/'Backup/R23_UNCHANGED.blend'
if not bak.exists():shutil.copy2(src,bak)
assert hashlib.sha256(src.read_bytes()).digest()==hashlib.sha256(bak.read_bytes()).digest();bpy.ops.wm.open_mainfile(filepath=str(bak));s=bpy.context.scene
for ob in list(s.objects):
 if ob.type=='MESH'and ob.get('high_detail_source'):bpy.data.objects.remove(ob,do_unlink=True)
parts=[o for o in s.objects if o.type=='MESH']
def bvh(obs):
 vs=[];fs=[];owners=[]
 for o in obs:
  start=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices)
  for p in o.data.polygons:fs.append(tuple(start+i for i in p.vertices));owners.append(o.name)
 return BVHTree.FromPolygons(vs,fs),owners
def sig(o):return hashlib.sha256(str(([tuple(v.co)for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons],[[tuple(u.uv)for u in layer.data]for layer in o.data.uv_layers],list(map(tuple,o.matrix_world)),[m.name for m in o.data.materials])).encode()).hexdigest()
changed=lambda o:o.name.startswith(('Smoke bank ','Cable guide flared exit casing','Cable guide bore depth','Cable guide side roller housing','Visible supported cable','ETS supported external connection'))
protected={o.name:sig(o)for o in parts if not changed(o)}
result={'protected_signatures':protected,'targets':{},'tube_bores':{}}
for o in parts:
 if changed(o):
  o.data.calc_loop_triangles();pts=[o.matrix_world@v.co for v in o.data.vertices];lo=[min(p[i]for p in pts)for i in range(3)];hi=[max(p[i]for p in pts)for i in range(3)];result['targets'][o.name]={'triangles':len(o.data.loop_triangles),'vertices':[list(p)for p in pts],'faces':[list(f.vertices)for f in o.data.polygons],'bounds_m':[lo,hi],'matrix_world':[list(r)for r in o.matrix_world]}
for tube in [o for o in parts if o.name.startswith('Smoke bank ')and'open tube'in o.name]:
 c=Vector(tube['lathe_center']);axis=Vector(tube['lathe_axis']).normalized();u=axis.cross(Vector((0,0,1))).normalized();v=axis.cross(u);end=c+axis*.235;tree,owners=bvh([o for o in parts if o!=tube]);hits={};depth=[];count=0
 for i in range(-4,5):
  for j in range(-4,5):
   if i*i+j*j>16:continue
   p=end+axis*.001+u*(i*.007)+v*(j*.007);hit,normal,index,dist=tree.ray_cast(p,-axis,.27);count+=1
   if hit is not None:hits[owners[index]]=hits.get(owners[index],0)+1;depth.append(dist)
 result['tube_bores'][tube.name]={'sample_rays':count,'first_hit_owners':hits,'hit_depth_range_m':[min(depth),max(depth)]if depth else None,'outer_shell_faces_only':all(len(f.vertices)==4 for f in tube.data.polygons)}
cable=bpy.data.objects['ETS supported external connection'];ps=json.loads(cable['tube_points']);tree,owners=bvh([o for o in parts if o!=cable]);result['black_cable']={'points_m':ps,'endpoint_nearest_surface_m':[tree.find_nearest(Vector(p))[3]for p in [ps[0],ps[-1]]],'photos':['PP023','PP038'],'supported_route_verified':False}
(O/'R23_TARGET_AUDIT.json').write_text(json.dumps(result,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R23_LOD0_ONLY.blend'));print('R24 audit saved; protected',len(protected),'meshes',result['tube_bores'],flush=True)
