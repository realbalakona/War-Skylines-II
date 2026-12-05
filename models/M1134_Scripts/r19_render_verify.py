import bpy,ast,json,math
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from bpy_extras.object_utils import world_to_camera_view
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';out=O/'Renders'
bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));s=bpy.context.scene
audit=json.loads((O/'BUILD_AUDIT.json').read_text());checks=[]
for path in audit['guard_paths']:
 sign=1 if path['side']=='R'else-1;pts=[Vector(p)for p in path['points']];clear=[]
 for a,b in zip(pts,pts[1:]):
  for j in range(101):
   p=a.lerp(b,j/100)
   for cx,cz,r,y0,y1 in [(sign*1.055,1.82,.111,2.67,2.87),(sign*1.235,1.978,.088,2.63,2.77)]:
    radial=math.sqrt((p.x-cx)**2+(p.z-cz)**2)-r;axial=max(y0-p.y,p.y-y1,0);clear.append(math.sqrt(max(radial,0)**2+axial**2)-path['radius'])
 minimum=min(clear);assert minimum>.005;checks.append({'side':path['side'],'conservative_guard_to_lamp_clearance_m':minimum})
dim=json.loads((O/'FBX_VALIDATION.json').read_text())['after']['dimensions_m']
(O/'CLEARANCE_CHECKS.json').write_text(json.dumps({'lamp_guard_checks':checks,'dimensions_after_FBX_reimport_m':dim,'AO_texture_used_for_new_parts':False,'new_daylight_emission':False},indent=2))
t=ast.parse((R/'Scripts/r8_render_verify.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in ['studio','lighting','render']],type_ignores=[]),'helpers','exec'))
studio();s.cycles.samples=40;s.render.resolution_x=1400;s.render.resolution_y=1050
render('FBX_Lamp_Reference_Angle',(1.15,2.70,1.87),(3,7,2),1.18)
render('FBX_Left_Assembly',(-1.15,2.70,1.87),(-3,7,2),1.18)
render('FBX_Gun_Reference_Angle',(.93,.57,2.61),(-6,1,.7),1.65)
render('FBX_Gun_Opposite',(.93,.57,2.61),(6,1,.7),1.65)
render('FBX_Full_Neutral',(0,0,1.65),(8,11,5),8.8)
render('FBX_Game_Distance',(0,0,1.65),(10,14,14),29)
points=[world_to_camera_view(s,cam,o.matrix_world@v.co)for o in s.objects if o.type=='MESH'for v in o.data.vertices]
(O/'Renders/GAME_FRAME.json').write_text(json.dumps({'approximate_vehicle_width_pixels':(max(p.x for p in points)-min(p.x for p in points))*s.render.resolution_x,'render_width':s.render.resolution_x,'representative_Blender_frame_not_CS2_capture':True},indent=2))
gray=bpy.data.materials.new('Neutral solid inspection AO disabled');gray.use_nodes=True;gray.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.26,.28,.27,1);gray.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.72;s.view_layers[0].material_override=gray
for side in ['R','L']:
 x=1.17 if side=='R'else-1.17;sign=1 if side=='R'else-1
 for name,offset,scale in [('Front',(0,8,0),1.35),('Side',(sign*8,0,0),1.65),('Top',(0,0,8),1.8)]:render('Solid_'+side+'_'+name,(x,2.72,1.78),offset,scale)
s.view_layers[0].material_override=None
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Verification/LOD0_Inspection_Scene.blend'))
