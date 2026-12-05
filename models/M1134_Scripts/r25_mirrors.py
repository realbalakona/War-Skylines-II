import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R25_Final';out=O/'Renders';bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'))
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
studio();s.cycles.samples=16;s.render.resolution_x=1200;s.render.resolution_y=850
for name,off in [('Side',(-6,0,1)),('Front',(-3,6,2)),('Top',(0,0,6))]:render('Mirror_'+name,(-1.48,1.55,2.04),off,1.25)
