import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;views=[('Front',(0,0,1.7),(0,12,.1),8),('Rear',(0,0,1.7),(0,-12,.1),8),('Left',(0,0,1.7),(-12,0,.001),8),('Right',(0,0,1.7),(12,0,.001),8),('Top',(0,0,1.6),(0,0,14),8),('Main',(0,0,1.7),(-8,11,6),8.2),('Wheel',(-1.3,2.05,.55),(-6,1.8,1),1.35),('Tread',(-1.3,2.05,.65),(-4,4,1.8),1.5),('Headlamp',(-1.1,2.7,1.8),(-3,7,2),1.4),('ToolBoard',(-1.35,-2.02,1.4),(-8,0,.3),2.65),('Mirror',(-1.5,1.25,2.1),(-5,-6,2),1.3),('Launcher',(-.1,-1.2,3),(5,-7,2),2.7),('Ramp',(0,-3.2,1.27),(-4,-8,2),3.4),('RoofFittings',(.2,.35,2.2),(-4,5,5),3.4),('Shoulder',(1.25,1.35,1.92),(6,-5,3),2.5),('Nose',(1.04,2.95,1.05),(5,7,1),2)]
views.extend([('Winch',(-1.35,.66,1.97),(-7,.7,1.3),1.25),('Cupola',(.58,.28,2.32),(-5,-4,2),1.6),('Mast',(0,-1.25,2.72),(-4,-3,-1),1.25),('WheelFace',(-1.3,2.05,.55),(-7,.25,.3),1.27)])
for label,file in[('R28',L.R/'M1134_R28_Visual_Correction/M1134_R28_EDITABLE.blend'),('R29',O/'Verification/LOD0_FBX_Reimport.blend')]:
 if '--r29-only'in sys.argv and label!='R29':continue
 if '--lods-only'in sys.argv:continue
 bpy.ops.wm.open_mainfile(filepath=str(file))
 for o in bpy.context.scene.objects:
  if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'))or o.get('LOD',0)!=0
 L.studio();L.s.cycles.samples=12;L.s.render.resolution_x=1400;L.s.render.resolution_y=1000
 for name,t,off,z in views:L.render(label+'_'+name,t,off,z)
 if label=='R29':
  normalnodes=[n for m in{m for o in L.runtime()for m in o.data.materials if m}for n in m.node_tree.nodes if n.type=='NORMAL_MAP']
  for n in normalnodes:n.inputs['Strength'].default_value=0
  for name,t,off,z in views:
   if name in['Wheel','Headlamp','Mirror','Shoulder','Nose']:L.render('R29_NormalOff_'+name,t,off,z)
  for n in normalnodes:n.inputs['Strength'].default_value=1
  gray=L.mat('Gray no textures no AO',(.22,.22,.22),.67);L.s.view_layers[0].material_override=gray
  for name,t,off,z in views:
   if name in['Main','Shoulder','Nose','Launcher']:L.render('R29_Gray_'+name,t,off,z)
  L.s.view_layers[0].material_override=None;wire=L.mat('Evaluated triangle wire',(.2,.2,.2));nt=wire.node_tree;p=nt.nodes.get('Principled BSDF');n=nt.nodes.new('ShaderNodeWireframe');n.inputs['Size'].default_value=.0015;mix=nt.nodes.new('ShaderNodeMixRGB');mix.inputs[1].default_value=(.27,.27,.27,1);mix.inputs[2].default_value=(.008,.008,.008,1);nt.links.new(n.outputs[0],mix.inputs[0]);nt.links.new(mix.outputs[0],p.inputs['Base Color']);L.s.view_layers[0].material_override=wire;L.render('R29_Wireframe',(0,0,1.7),(-8,11,6),8.2);L.s.view_layers[0].material_override=None
  L.s.render.resolution_x=2200;L.s.render.resolution_y=1600;L.s.cycles.samples=24;L.render('R29_Main_HighRes',(0,0,1.7),(-8,11,6),8.2)
# Actual projected bounds at identical framing, canvas and lighting per distance.
measure={};scales={}
def projected(obs):
 pts=[world_to_camera_view(L.s,L.cam,o.matrix_world@v.co)for o in obs for v in o.data.vertices];x0=min(p.x for p in pts)*L.s.render.resolution_x;x1=max(p.x for p in pts)*L.s.render.resolution_x;y0=min(p.y for p in pts)*L.s.render.resolution_y;y1=max(p.y for p in pts)*L.s.render.resolution_y;return[x0,y0,x1,y1]
for lod in range(3):
 bpy.ops.wm.open_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'));L.studio();L.s.cycles.samples=12;L.s.render.resolution_x=640;L.s.render.resolution_y=480;obs=[o for o in L.s.objects if o.type=='MESH'];L.cam.location=Vector((-8,11,9.7));L.cam.rotation_euler=(Vector((0,0,1.7))-L.cam.location).to_track_quat('-Z','Y').to_euler()
 for pixels in[300,150,60,40]:
  if lod==0:
   L.cam.data.ortho_scale=8.5;L.s.view_layers[0].update();b=projected(obs);scales[pixels]=8.5*(b[3]-b[1])/pixels
  L.cam.data.ortho_scale=scales[pixels];L.s.view_layers[0].update();b=projected(obs);measure[f'LOD{lod}_{pixels}']={'canvas_px':[640,480],'projected_bbox_px':b,'vehicle_width_px':b[2]-b[0],'vehicle_height_px':b[3]-b[1],'ortho_scale':scales[pixels]};L.render(f'LOD{lod}_VehicleHeight{pixels}',(0,0,1.7),(-8,11,8),scales[pixels])
(O/'SCREEN_SPACE_MEASUREMENTS.json').write_text(json.dumps(measure,indent=2));print('R28_MATCHED_RENDER_EVIDENCE_DONE',flush=True)
