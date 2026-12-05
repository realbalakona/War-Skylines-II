"""Render-only framing repair; no geometry or export changes."""
import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';out=O/'Renders'
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
for name,file in [('Before_Shackle','Work/R22_LOD0_ONLY.blend'),('FBX_Shackle','Verification/LOD0_FBX_Reimport.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(O/file));studio();s.world.node_tree.nodes['Background'].inputs[1].default_value=.75;s.cycles.samples=28;s.render.resolution_x=1800;s.render.resolution_y=1200;render(name,(.74,3.38,1.035),(3,6,2.5),1.10)
print('Both towing-shackle comparisons fully framed',flush=True)
