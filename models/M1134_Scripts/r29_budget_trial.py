import bpy,bmesh,sys,json,math
from pathlib import Path
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_P0_RESTORED.blend'));rows=[]
def tree(me):return BVHTree.FromPolygons([v.co for v in me.vertices],[p.vertices[:]for p in me.polygons])
def compare(a,b):
 ta,tb=tree(a),tree(b);maximum=0
 for me,tr in[(a,tb),(b,ta)]:
  for p in[v.co for v in me.vertices]+[p.center for p in me.polygons]:
   h=tr.find_nearest(p)
   if not h:return 99
   maximum=max(maximum,h[3])
 return maximum
for o in L.runtime():
 if any(x in o.name.lower()for x in['mirror','wheel_','vision','cable eye','sleeve','collar','tube mouth','perforated web','pioneer tool carrier']):continue
 before=L.tri(o);bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000001)
 try:bmesh.ops.dissolve_limit(bm,angle_limit=.0001,verts=list(bm.verts),edges=list(bm.edges),use_dissolve_boundaries=False,delimit={'MATERIAL'})
 except:bm.free();continue
 bmesh.ops.triangulate(bm,faces=list(bm.faces));me=bpy.data.meshes.new('Exact cleanup trial');bm.to_mesh(me);bm.free();after=len(me.polygons)
 if after<before and after>0:
  err=compare(o.data,me)
  if err<1e-5:rows.append({'name':o.name,'before':before,'after':after,'saved':before-after,'sampled_surface_error_m':err})
 bpy.data.meshes.remove(me)
(O/'EXACT_CLEANUP_CANDIDATES.json').write_text(json.dumps(rows,indent=2));print('EXACT_CLEANUP_POTENTIAL',sum(x['saved']for x in rows),rows,flush=True)

