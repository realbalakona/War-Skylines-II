import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY.blend'))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'));studio();s.cycles.samples=24;s.render.resolution_x=1200;s.render.resolution_y=900
render('PREVIEW_Lights',(-1.15,2.70,1.80),(-3,7,2),1.1)
render('PREVIEW_Cupola',(.63,.26,2.65),(4,5,2.5),1.75)
render('PREVIEW_Gun',(.93,.57,2.72),(-6,1,.7),1.65)
render('PREVIEW_Launcher',(0,-1.15,3.0),(5,8,4),2.4)
render('PREVIEW_Full',(0,0,1.65),(8,11,5),8.8)
