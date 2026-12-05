import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';out=O/'Renders'
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'))
for lod in [1,2]:
 bpy.ops.wm.open_mainfile(filepath=str(O/('Verification/LOD'+str(lod)+'_FBX_Reimport.blend')));studio();s.cycles.samples=32;s.render.resolution_y=1050
 render('LOD'+str(lod)+'_Game_Distance',(0,0,1.65),(10,14,14),29)
