import bpy,ast,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R22_LOD0_ONLY.blend'));s=bpy.context.scene
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting']);studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=24;s.render.resolution_x=1800;s.render.resolution_y=1200
views=[('Shackle',(.74,3.38,1.15),(3,6,2.5),.95),('Rack',(-1.45,-1.95,1.85),(-6,3,2),2.85),('Guide',(0,2.5,1.95),(3,5,2.5),1.0),('Cupola',(.58,.28,2.28),(4,5,2.5),1.3),('Smoke',(.88,-.89,3.12),(4,4,2.6),1.05),('Rear',(.02,-3.04,1.9),(3,-7,4),2.1),('Ramp',(-.04,-3.48,1.30),(2,-7,2),1.65)]
for name,target,off,scale in views:render('Before_'+name,target,off,scale)
# Isolate the cause of black rectangles: texture/normal vs the physical lower shell.
for m in bpy.data.materials:
 if not m.use_nodes:continue
 for n in m.node_tree.nodes:
  if n.type=='NORMAL_MAP':n.inputs['Strength'].default_value=0
render('Diagnosis_Cupola_NormalOff',(.58,.28,2.28),(4,5,2.5),1.3)
gray=bpy.data.materials.new('QA uniform gray');gray.use_nodes=True;gray.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.20,.22,.23,1);gray.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.65;s.view_layers[0].material_override=gray
render('Diagnosis_Cupola_Gray',(.58,.28,2.28),(4,5,2.5),1.3)
details={}
for name in ['Fixed vision housing 0','Fixed cupola lower bearing seat','Rack perforated channel web','Documented open hatch lid','ETS pitched twin enclosure','Cable guide shaped hood','Reference rear latch pivot']:
 o=bpy.data.objects.get(name)
 if o:details[name]={'verts':[list(o.matrix_world@v.co)for v in o.data.vertices],'faces':[list(p.vertices)for p in o.data.polygons],'materials':[m.name for m in o.data.materials], 'UVs':[[list(u.uv)for u in layer.data]for layer in o.data.uv_layers]}
(O/'TARGET_MESH_DETAILS.json').write_text(json.dumps(details,indent=2));print('R23 before crops and cupola diagnosis ready',flush=True)
