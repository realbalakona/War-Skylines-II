import bpy,json
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED.blend'));s=bpy.context.scene
body=bpy.data.objects['Continuous angular welded hull'];tree=BVHTree.FromPolygons([body.matrix_world@v.co for v in body.data.vertices],[tuple(f.vertices)for f in body.data.polygons]);hit,n,_,_=tree.ray_cast(Vector((0,2.55,5)),Vector((0,0,-1)));assert hit is not None
parts=[o for o in s.objects if o.type=='MESH'and o.get('group')=='R23 cable guide'and not o.get('high_detail_source')];p=Vector((0,2.55,1.815));rot=Vector((0,0,1)).rotation_difference(n).to_matrix().to_4x4();T=Matrix.Translation(hit+n*.018)@rot@Matrix.Translation(-p)
for o in parts:o.matrix_world=T@o.matrix_world
# Apply the identical rigid fitting to the retained source geometry, preserving bake directions.
audit=json.loads((O/'BUILD_AUDIT.json').read_text())
for o in parts:
 for name in audit['source_names'].get(o.name,[]):
  h=bpy.data.objects.get(name)
  if h:h.matrix_world=T@h.matrix_world
for h in s.objects:
 if h.get('high_detail_source')and h.name.startswith('HP guide mounting washer'):h.matrix_world=T@h.matrix_world
result={'hull_contact_center_m':list(hit),'hull_normal':list(n),'nominal_base_spacing_m':.018,'method':'Rigid transform of complete guide assembly to actual approved hull slope; no hull change'}
(O/'ATTACHMENT_FIT.json').write_text(json.dumps(result,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/FITTED.blend'));print('Guide assembly seated to hull slope',result,flush=True)
