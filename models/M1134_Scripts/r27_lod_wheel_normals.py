import bpy
from pathlib import Path
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';p=O/'M1134_R27_EDITABLE.blend';bpy.ops.wm.open_mainfile(filepath=str(p));counts={}
for o in bpy.context.scene.objects:
 if not o.name.startswith('Wheel_')or o.get('LOD',0)not in[1,2]or o.get('high_detail_source'):continue
 ref=bpy.data.objects[o.get('source_name')];bt=BVHTree.FromPolygons([ref.matrix_world@v.co for v in ref.data.vertices],[p.vertices[:]for p in ref.data.polygons]);n=0
 for f in o.data.polygons:
  hit=bt.find_nearest(o.matrix_world@f.center);normal=(o.matrix_world.to_3x3()@f.normal).normalized()
  if normal.dot(hit[1])<0:f.flip();n+=1
  f.use_smooth=len(f.vertices)==4
 o.data.update();o.data.normals_split_custom_set([(0,0,0)]*len(o.data.loops));o.data.update();counts[o.name]=n
bpy.ops.wm.save_as_mainfile(filepath=str(p));print('LOD_WHEEL_WINDING',counts,flush=True)
