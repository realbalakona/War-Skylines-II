import bpy,ast,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'));s=bpy.context.scene
for name in ['Rear ramp recessed gasket','Rear armored ramp']:
 o=bpy.data.objects[name];print(name,[tuple(v.co)for v in o.data.vertices],flush=True)
for o in s.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'));studio();s.cycles.samples=16;s.render.resolution_x=1400;s.render.resolution_y=1100;s.world.node_tree.nodes['Background'].inputs[1].default_value=.85
m=bpy.data.materials.new('Gray no texture AO');m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.20,.23,.245,1);m.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.74;s.view_layers[0].material_override=m
for name,target,offset,scale in [('Front_Quarter',(0,0,1.6),(8,11,7),8.8),('Left_Quarter',(0,0,1.6),(-8,11,7),8.8),('Rear_Quarter',(0,-1.3,1.7),(5,-10,8),6.5),('Roof',(0,0,1.6),(0,0,12),10)]:render('R22_Gray_'+name,target,offset,scale)
