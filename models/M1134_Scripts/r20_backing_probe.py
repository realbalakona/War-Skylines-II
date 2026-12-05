import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'));studio();s.cycles.samples=16;s.render.resolution_x=1200;s.render.resolution_y=900
for o in s.objects:
 if o.type=='MESH':o.hide_render=o.get('group')!='Launcher' or bool(o.get('high_detail_source'))
render('BACKING_PROBE',(0,-1.15,3.05),(5,8,4),2.4)
