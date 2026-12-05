import bpy,ast,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/FITTED.blend'));s=bpy.context.scene
def funcs(file,names):
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting']);studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=20;s.render.resolution_x=1000;s.render.resolution_y=750
for name,target,off,scale in [('Cupola',(.58,.28,2.28),(4,5,2.5),1.3),('Smoke',(.88,-.89,3.12),(4,4,2.6),1.05),('Guide',(0,2.5,1.95),(3,5,2.5),1.0),('Rack',(-1.45,-1.95,1.85),(-6,3,2),2.85),('Shackle',(.74,3.38,1.15),(3,6,2.5),.95),('Rear',(.02,-3.04,1.9),(3,-7,4),2.1),('Ramp',(-.04,-3.48,1.30),(2,-7,2),1.65),('Full',(0,0,1.65),(8,11,6.5),8.8)]:render('Preview_'+name,target,off,scale)
print('R23 source previews ready',flush=True)
