import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';out=O/'Renders'
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'))
studio();s.cycles.samples=32;s.render.resolution_x=1300;s.render.resolution_y=1000
render('Preview_Lamps',(1.15,2.70,1.87),(3,7,2),1.10)
render('Preview_Gun',(.93,.57,2.61),(-6,1,.7),1.65)
render('Preview_Full',(0,0,1.65),(8,11,5),8.8)
