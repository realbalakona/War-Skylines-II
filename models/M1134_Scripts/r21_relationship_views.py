import bpy,ast
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R21_Hatch_Relationship';out=O/'Renders'
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'))
before=R/'M1134_R20_Rebuild/Verification/LOD0_FBX_Reimport.blend'
if not before.exists():before=O/'Backup/R20_LOD0_UNCHANGED.blend'
for pose,file in [('R20',before),('R21_OPEN',O/'Verification/OPEN_LOD0_FBX_Reimport.blend'),('R21_CLOSED',O/'Verification/CLOSED_LOD0_FBX_Reimport.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(file));studio();s.cycles.samples=24;s.render.resolution_x=1400;s.render.resolution_y=1100;m=bpy.data.materials.new('Neutral gray - no AO maps');m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.21,.235,.245,1);m.node_tree.nodes.get('Principled BSDF').inputs['Roughness'].default_value=.72;s.view_layers[0].material_override=m
 for name,ofs in [('Front',(0,10,0)),('Side',(10,0,0)),('Top',(0,0,10))]:render(pose+'_'+name,(0,-.45,2.55),ofs,4.6)
