import bpy,ast,sys,json,math
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';out=O/'Renders';out.mkdir(exist_ok=True)
for file,names in [('r8_render_verify.py',['studio','render']),('r22_finalize.py',['lighting'])]:
 t=ast.parse((R/'Scripts'/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
views=[('Front',(0,.1,1.75),(0,12,1),7.9),('Rear',(0,-.15,1.75),(0,-12,1),7.9),('SideMinus',(0,0,1.75),(-12,0,.001),8.2),('SidePlus',(0,0,1.75),(12,0,.001),8.2),('Roof',(0,0,1.5),(0,0,14),8.3),('FrontThreeQuarter',(0,0,1.7),(-8,11,6),8.4),('RearThreeQuarter',(0,0,1.7),(8,-11,6),8.4),('Smoke',(1,-.65,3),(6,5,2),1.95),('SmokeRear',(1,-1,3),(5,-6,2),2),('Launcher',(-.10,-1.20,3),(5,-7,2),2.7),('Rack',(-1.38,-1.84,1.67),(-7,1.1,1.5),3.6),('OppositeRack',(1.4,-1.8,1.8),(7,-1,1),3.5),('Wheel',(-1.3,2.05,.55),(-6,1.8,1),1.35),('Mirror',(-1.5,1.25,2.10),(-5,-6,2),1.3),('Lights',(-1.10,2.74,1.75),(-3,7,2),1.3),('Cable',(0,2.17,1.78),(-4,6,3),1.45),('Ramp',(0,-3.2,1.27),(-4,-8,2),3.4),('RoofFittings',(.2,.35,2.2),(-4,5,5),3.4),('Shoulder',(1.25,1.35,1.92),(6,-5,3),2.5),('Nose',(1.04,2.95,1.05),(5,7,1),2),('Rims',(-.17,-2.25,3.01),(-3,-6,1.8),1.55)]
preview='--preview'in sys.argv
sources=[('R27',O/'Verification/LOD0_FBX_Reimport.blend')]if preview or '--final-textures'in sys.argv else [('R26',R/'M1134_R26_Defect_Repair/M1134_R26_EDITABLE.blend'),('R27',O/'Verification/LOD0_FBX_Reimport.blend')]
if '--lods-only'in sys.argv:sources=[]
for label,path in sources:
 bpy.ops.wm.open_mainfile(filepath=str(path));studio();s.cycles.samples=12;s.render.resolution_x=1500;s.render.resolution_y=1100;s.view_settings.look='AgX - Medium High Contrast'
 for o in s.objects:
  if o.get('high_detail_source'):o.hide_render=True
 for name,t,off,z in views:
  if preview and name not in ['FrontThreeQuarter','Smoke','Wheel','Rack','Lights']:continue
  render(label+'_'+name,t,off,z)
 if preview:continue
 if '--final-textures'in sys.argv:
  s.render.resolution_x=2200;s.render.resolution_y=1600;s.cycles.samples=24;render('R27_Main',(0,0,1.70),(-8,11,6),8.5)
  continue
 gray=bpy.data.materials.new('Gray inspection no textures no baked AO');gray.use_nodes=True;bs=gray.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.22,.22,.22,1);bs.inputs['Roughness'].default_value=.67;s.view_layers[0].material_override=gray
 for name,t,off,z in views:
  if name in ['Front','Rear','SideMinus','SidePlus','Roof','FrontThreeQuarter','Shoulder','Nose','Rims','Rack','Smoke','SmokeRear','Mirror']:render(label+'_Gray_'+name,t,off,z)
 s.view_layers[0].material_override=None
 if label=='R27':
  # Same wheel/lighting/UVs: normal strength alone changes.
  nms=[n for m in bpy.data.materials if m.use_nodes for n in m.node_tree.nodes if n.type=='NORMAL_MAP'];strength=[n.inputs['Strength'].default_value for n in nms]
  for n in nms:n.inputs['Strength'].default_value=0
  for name,t,off,z in views:
   if name in ['Wheel','Launcher','Shoulder','Nose','Rims']:render('R27_NormalOff_'+name,t,off,z)
  for n,v in zip(nms,strength):n.inputs['Strength'].default_value=v
  s.render.resolution_x=2200;s.render.resolution_y=1600;s.cycles.samples=24;render('R27_Main',(0,0,1.70),(-8,11,6),8.5)
  wire=bpy.data.materials.new('Wireframe evaluated triangles');wire.use_nodes=True;nt=wire.node_tree;bs=nt.nodes.get('Principled BSDF');wn=nt.nodes.new('ShaderNodeWireframe');wn.inputs['Size'].default_value=.0018;mix=nt.nodes.new('ShaderNodeMixRGB');mix.inputs[1].default_value=(.25,.25,.25,1);mix.inputs[2].default_value=(.008,.008,.008,1);nt.links.new(wn.outputs[0],mix.inputs[0]);nt.links.new(mix.outputs[0],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.7;s.view_layers[0].material_override=wire;render('R27_Wireframe',(0,0,1.7),(-8,11,6),8.5)
if not preview:
 for lod in range(3):
  bpy.ops.wm.open_mainfile(filepath=str(O/f'Verification/LOD{lod}_FBX_Reimport.blend'));studio();s.cycles.samples=16;s.render.resolution_x=1000;s.render.resolution_y=750
  render(f'LOD{lod}_Matched',(0,0,1.7),(-8,11,6),8.5)
  for size,ortho in [(600,11),(320,16),(160,24)]:
   s.render.resolution_x=size;s.render.resolution_y=size;render(f'LOD{lod}_Screen{size}',(0,0,1.7),(-8,11,8),ortho)
print('R27_RENDERED',flush=True)
