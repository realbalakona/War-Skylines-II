import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R26_Defect_Repair'
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/CORRECTED.blend'))
receiver=bpy.data.objects['M240B shaped lower receiver'];v=[receiver.matrix_world@x.co for x in receiver.data.vertices];center=sum(v,Vector())/len(v);tree=BVHTree.FromPolygons(v,[tuple(p.vertices)for p in receiver.data.polygons]);adjust=[]
for o in bpy.context.scene.objects:
 if not o.name.startswith('Receiver supported cradle'):continue
 points=[o.matrix_world@v.co for v in o.data.vertices];zmax=max(p.z for p in points)
 for vert,p in zip(o.data.vertices,points):
  if p.z>zmax-.012:
   hit=tree.find_nearest(p)[0];q=hit+(center-hit).normalized()*.0015;adjust.append((q-p).length);vert.co=o.matrix_world.inverted()@q
 o.data.update()
(O/'Work/CRADLE_SEATING.json').write_text(json.dumps({'upper_vertices_seated':len(adjust),'max_final_adjustment_m':max(adjust),'intentional_overlap_m':.0015},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/CORRECTED.blend'))
