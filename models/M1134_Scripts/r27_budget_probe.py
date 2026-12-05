import bpy,bmesh,json,math
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R26_LOD0_BASE.blend'));obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
def tri(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
before=sum(tri(o)for o in obs);candidates={};coplanar={}
for o in obs:
 if o.get('group')in['Wheels','Hull']or o.name.startswith(('Receiver supported','TOW','Rear tube','M240B')):continue
 vs=[];fs=[]
 for other in obs:
  if other==o:continue
  k=len(vs);vs.extend(other.matrix_world@v.co for v in other.data.vertices);fs.extend(tuple(k+i for i in p.vertices)for p in other.data.polygons)
 tree=BVHTree.FromPolygons(vs,fs);hidden=[]
 for p in o.data.polygons:
  points=[o.matrix_world@o.data.vertices[i].co for i in p.vertices];c=sum(points,Vector())/len(points);tests=[c]+[c*.15+v*.85 for v in points];buried=True
  for q in tests:
   nearest=tree.find_nearest(q)
   if not nearest or nearest[0]is None or (q-nearest[0]).dot(nearest[1])>-.001:buried=False;break
  if buried:hidden.append(p.index)
 if hidden:candidates[o.name]=hidden
 # Estimate only: dissolving strictly planar redundancies, never global decimation.
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.dissolve_limit(bm,angle_limit=.00001,verts=list(bm.verts),edges=list(bm.edges),use_dissolve_boundaries=False,delimit={'MATERIAL','UV','SHARP'});bm.calc_loop_triangles();new=sum(len(f.verts)-2 for f in bm.faces)
 if new<tri(o):coplanar[o.name]=tri(o)-new
 bm.free()
(O/'Work/BUDGET_CANDIDATES.json').write_text(json.dumps({'baseline':before,'buried_faces_unverified':candidates,'planar_redundancy_estimates':coplanar},indent=2));print('BUDGET_PROBE',sum(len(v)for v in candidates.values()),sum(coplanar.values()),flush=True)
