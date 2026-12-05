import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';out=O/'Renders'
for f,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/f).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),f,'exec'),globals())
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));studio();s.cycles.samples=12;s.render.resolution_x=1500;s.render.resolution_y=1100
for side in[-1,1]:
 for label,off in [('Front',(0,7,.2)),('Side',(side*7,0,.1)),('Top',(.001,.001,7))]:render(f'R27_Mirror{side}_{label}',(side*1.5,1.25,2.10),off,1.15)
render('R27_ToolBoard',(-1.35,-2.02,1.40),(-8,0,.3),2.65);render('R27_WheelOpposite',(1.3,2.05,.55),(6,1.8,1),1.35)
# Photograph comparison estimates: lens/elevation approximated, not solved camera calibration.
for name,target,off,scale in [('PP033',(0,0,1.6),(-9,12,2.6),8),('PP032',(0,.15,1.6),(-4,14,2.7),8),('PP003',(0,-.2,1.6),(8,-12,3.2),8)]:
 cam.data.type='PERSP';cam.data.lens=58;render('R27_PhotoAngle_'+name,target,off,scale)
print('DETAIL_AND_REFERENCE_VIEWS_DONE',flush=True)
