import bpy,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
trees=[BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons])for o in bpy.context.scene.objects if o.type=='MESH'and o.get('group')=='Hull'];changes=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH'or o.get('high_detail_source')or not any(x in o.name for x in ['lamp yoke cheek','indicator folded support']):continue
 for v in o.data.vertices:
  if v.co.z>1.75:continue
  p=o.matrix_world@v.co;hits=[b.ray_cast(Vector((p.x,p.y,6)),Vector((0,0,-1)))[0]for b in trees];hits=[h for h in hits if h is not None];assert hits,o.name;z=max(h.z for h in hits)+.006;changes.append({'object':o.name,'vertex':v.index,'old_z_m':v.co.z,'hull_fitted_z_m':z});v.co.z=z
(O/'SUPPORT_CONTACT_REPAIR.json').write_text(json.dumps(changes,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));print('Lamp support base vertices fitted to hull',len(changes),flush=True)
