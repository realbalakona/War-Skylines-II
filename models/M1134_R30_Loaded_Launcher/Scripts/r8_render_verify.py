import bpy,json,math
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[1];out=ROOT/'M1134_Samples_R8'
def studio():
 global s,cam
 s=bpy.context.scene
 for o in list(s.objects):
  if o.type in ['LIGHT','CAMERA']:bpy.data.objects.remove(o,do_unlink=True)
 s.render.engine='CYCLES';s.cycles.samples=48;s.cycles.use_denoising=True
 s.world=bpy.data.worlds.new('R8 neutral fill');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.55,.55,.55,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.55
 cd=bpy.data.cameras.new('Inspection camera');cam=bpy.data.objects.new('Inspection camera',cd);s.collection.objects.link(cam);s.camera=cam;cd.type='ORTHO'
 s.render.resolution_x=1400;s.render.resolution_y=1000;s.render.resolution_percentage=100;s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
 s.render.image_settings.file_format='PNG';s.render.film_transparent=False
def lighting(target):
 for o in list(s.objects):
  if o.type=='LIGHT':bpy.data.objects.remove(o,do_unlink=True)
 for name,offset,power,size in [('Neutral key',(3,-4,5),850,4),('Neutral fill',(4,5,3),650,5)]:
  d=bpy.data.lights.new(name,'AREA');d.energy=power;d.size=size;o=bpy.data.objects.new(name,d);s.collection.objects.link(o);o.location=target+Vector(offset);o.rotation_euler=(target-o.location).to_track_quat('-Z','Y').to_euler()
def render(name,target,offset,scale):
 target=Vector(target);cam.location=target+Vector(offset);cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=scale;lighting(target);s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
def samples(prefix):
 studio();parts=[o for o in s.objects if o.type=='MESH'and not o.name.startswith('HP ')]
 for o in s.objects:
  if o.name.startswith('HP '):o.hide_render=True
 for typ in ['Wheel','Tread','Launcher']:
  for o in parts:o.hide_render=('ETS pitched'not in o.name)if typ=='Launcher'else('ETS pitched'in o.name)
  if typ=='Launcher':render(prefix+'_'+typ,(.84,-1.25,3.05),(6,3,1.7),2.15)
  else:render(prefix+'_'+typ,(1.30,2.05,.55),(4,5,2)if typ=='Tread'else(6,1.8,1),1.5)
 for o in parts:o.hide_render=False
def count():
 dg=bpy.context.evaluated_depsgraph_get();result={}
 for o in bpy.context.scene.objects:
  if o.type=='MESH'and not o.name.startswith('HP '):
   e=o.evaluated_get(dg);me=e.to_mesh();me.calc_loop_triangles();result[o.name]=len(me.loop_triangles);e.to_mesh_clear()
 return result
audit={}
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'M1134_Samples_R7/R7_SAMPLES_WITH_HIGH_DETAIL_SOURCE.blend'));samples('R7_Neutral')
bpy.ops.wm.open_mainfile(filepath=str(out/'R8_SAMPLE_SOURCE.blend'));samples('R8_Neutral');audit['sample_triangles']=count()
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=str(out/'R8_SAMPLES.glb'));samples('R8_Reimport')
audit['reimport_sample_triangles']=count();assert sum(audit['reimport_sample_triangles'].values())==438
audit['normal_nodes']=[]
for m in bpy.data.materials:
 if not m.use_nodes:continue
 for n in m.node_tree.nodes:
  if n.type=='NORMAL_MAP':
   im=n.inputs['Color'].links[0].from_node.image
   assert im.colorspace_settings.name=='Non-Color'and n.space=='TANGENT'and n.inputs['Strength'].default_value==1
   audit['normal_nodes'].append([m.name,im.name,list(im.size),n.space,n.inputs['Strength'].default_value])
bpy.ops.wm.save_as_mainfile(filepath=str(out/'R8_SAMPLE_REIMPORT.blend'))
# Mount ONLY the reviewed front-right wheel. Other wheels and launcher retain R6.
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'M1134/M1134_ATGM_EDITABLE.blend'))
names=['Tire.004','Recessed wheel rim.004']
for name in names:bpy.data.objects.remove(bpy.data.objects[name],do_unlink=True)
with bpy.data.libraries.load(str(out/'R8_SAMPLE_SOURCE.blend'),link=False)as(src,dst):dst.objects=names
for o in dst.objects:bpy.context.scene.collection.objects.link(o);o.hide_render=False;o.hide_set(False)
audit['full_vehicle_triangles']=count();assert sum(audit['full_vehicle_triangles'].values())<5000
studio();render('Mounted_Close',(1.2,1.65,.85),(6,4.5,2),3.6);render('Mounted_Full',(0,0,1.5),(8,11,6),9)
# Representative RTS framing, not an assertion about the user's game camera.
render('Mounted_RTS',(0,0,1.5),(10,14,14),25)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'R8_MOUNTED_WHEEL_REVIEW.blend'))
bpy.ops.object.select_all(action='DESELECT')
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.hide_set(False);o.select_set(True)
bpy.ops.export_scene.gltf(filepath=str(out/'R8_MOUNTED_WHEEL_REVIEW.glb'),export_format='GLB',use_selection=True,export_tangents=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.gltf(filepath=str(out/'R8_MOUNTED_WHEEL_REVIEW.glb'));audit['full_vehicle_reimport_triangles']=count();assert sum(audit['full_vehicle_reimport_triangles'].values())==4946
studio();render('Mounted_Reimport_Close',(1.2,1.65,.85),(6,4.5,2),3.6);render('Mounted_Reimport_RTS',(0,0,1.5),(10,14,14),25)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'R8_MOUNTED_REIMPORT.blend'))
(out/'VALIDATION.json').write_text(json.dumps(audit,indent=2));print('R8 rendering and reimport complete; full vehicle 4946 triangles',flush=True)
