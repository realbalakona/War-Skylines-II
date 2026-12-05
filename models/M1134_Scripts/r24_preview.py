import bpy,ast,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R24_Tube_Guide_Repair';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED.blend'))
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=20;s.render.resolution_x=1000;s.render.resolution_y=750
for name,target,off,scale in [('Guide',(0,2.5,1.87),(3,5,2.5),1.13),('Smoke',(.99,-.85,3.10),(4,4,2.6),1.35),('Cable',(.41,-1.15,2.42),(5,3,1.6),1.25),('Full',(0,0,1.65),(8,11,6.5),8.8)]:render('Preview_'+name,target,off,scale)
print('R24 source previews ready',flush=True)
