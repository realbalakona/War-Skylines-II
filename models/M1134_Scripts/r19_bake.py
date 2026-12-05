import bpy,math,json
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/Geometry_High_Source.blend'));s=bpy.context.scene
audit=json.loads((O/'BUILD_AUDIT.json').read_text());assert audit['triangles']<5000
low=[bpy.data.objects[n]for n in audit['new_low_objects']];high=[bpy.data.objects[n]for n in audit['high_source_objects']]
# Generate UVs only where deliberate cylindrical/optical mappings do not exist.
for o in low:
 if not o.data.uv_layers:
  bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.01);bpy.ops.object.mode_set(mode='OBJECT')
 o.data.uv_layers.active.name='UV0_CS2'
bpy.ops.object.select_all(action='DESELECT')
for o in low:o.select_set(True)
bpy.context.view_layer.objects.active=low[0];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.object.mode_set(mode='OBJECT')
for o in low:
 factor=2.8 if 'lens'in o.name.lower()else 2 if any(x in o.name.lower()for x in ['receiver','heat shield','stock'])else 1
 if factor!=1:
  uv=o.data.uv_layers.active;center=sum((p.uv for p in uv.data),Vector((0,0)))/len(uv.data)
  for p in uv.data:p.uv=center+(p.uv-center)*factor
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.pack_islands(rotate=True,margin=.006);bpy.ops.object.mode_set(mode='OBJECT')
# Joined target is only for baking; editable rigid parts retain their pivots and UVs.
bpy.ops.object.select_all(action='DESELECT');copies=[]
for o in low:
 c=o.copy();c.data=o.data.copy();s.collection.objects.link(c);c.name='BAKE '+o.name;c.select_set(True);copies.append(c)
bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object;target.name='BAKE atlas target'
for o in low:o.hide_render=True
for o in high:o.hide_set(False);o.hide_render=False
s.render.engine='CYCLES';s.cycles.samples=12;s.cycles.use_denoising=False
s.render.bake.use_selected_to_active=True;s.render.bake.cage_extrusion=.008;s.render.bake.max_ray_distance=.03;s.render.bake.margin=12;s.render.bake.use_clear=False
materials=list({m.name:m for o in high for m in o.data.materials if m}.values())
allm=list({m.name:m for m in list(target.data.materials)+materials if m}.values())
size=2048;images={}
for key in ['BaseColor','Normal','Roughness','Metallic','Coat','NightEmission']:
 im=bpy.data.images.new('M1134_R19_Details_'+key,width=size,height=size,alpha=True)
 im.colorspace_settings.name='sRGB'if key in ['BaseColor','NightEmission']else'Non-Color'
 fill=(.5,.5,1,1)if key=='Normal'else(0,0,0,1)
 import numpy as np
 arr=np.empty((size,size,4),np.float32);arr[:]=fill;im.pixels.foreach_set(arr.ravel());images[key]=im
def select_target(im):
 bpy.ops.object.select_all(action='DESELECT')
 for o in high:o.select_set(True)
 target.select_set(True);bpy.context.view_layer.objects.active=target
 for m in allm:
  n=m.node_tree.nodes.get('BAKE destination')or m.node_tree.nodes.new('ShaderNodeTexImage');n.name='BAKE destination';n.image=im;m.node_tree.nodes.active=n
select_target(images['Normal']);bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');print('NORMAL baked from local high source',flush=True)
saved=[]
for m in materials:
 out=next(n for n in m.node_tree.nodes if n.type=='OUTPUT_MATERIAL');old=[(l.from_socket,l.to_socket)for l in out.inputs['Surface'].links];e=m.node_tree.nodes.new('ShaderNodeEmission');m.node_tree.links.new(e.outputs[0],out.inputs['Surface']);saved.append((m,out,e,old))
for key in ['BaseColor','Roughness','Metallic','Coat','NightEmission']:
 for m,out,e,old in saved:
  if key=='BaseColor':v=m.get('base',(.37,.285,.155))
  elif key=='NightEmission':v=m.get('night',(0,0,0))
  else:v=(m.get(key.lower(),0),)*3
  e.inputs['Color'].default_value=(*v,1);e.inputs['Strength'].default_value=1
 select_target(images[key]);bpy.ops.object.bake(type='EMIT');print(key,'baked',flush=True)
for m,out,e,old in saved:
 for a,b in old:m.node_tree.links.new(a,b)
 m.node_tree.nodes.remove(e)
for key,im in images.items():
 im.filepath_raw=str(O/'PBR_Source'/('M1134_R19_Details_'+key+'.png'));im.file_format='PNG';im.save();im.pack()
mat=bpy.data.materials.new('M1134_R19_Details');mat.use_nodes=True;n=mat.node_tree.nodes;l=mat.node_tree.links;bs=n.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=0
for key,socket in [('BaseColor','Base Color'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight'),('Normal','Normal')]:
 t=n.new('ShaderNodeTexImage');t.image=images[key];t.label=key
 if key=='Normal':nm=n.new('ShaderNodeNormalMap');nm.uv_map='UV0_CS2';l.new(t.outputs['Color'],nm.inputs['Color']);l.new(nm.outputs['Normal'],bs.inputs['Normal'])
 else:l.new(t.outputs['Color'],bs.inputs[socket])
for o in low:o.data.materials.clear();o.data.materials.append(mat);o.hide_render=False
bpy.data.objects.remove(target,do_unlink=True)
for o in high:o.hide_render=True;o.hide_set(True)
# Native opaque-CS2 profile: R metallic, G coat, B unused, A gloss.
def pix(im):return np.array(im.pixels[:],dtype=np.float32).reshape(size,size,4)
rough=pix(images['Roughness'])[:,:,0];metal=pix(images['Metallic'])[:,:,0];coat=pix(images['Coat'])[:,:,0]
for key,arr in [('MaskMap',np.stack([metal,coat,np.zeros_like(metal),1-rough],axis=-1)),('ControlMask',np.zeros((size,size,4),np.float32)),('Emissive',np.zeros((size,size,4),np.float32))]:
 if key!='MaskMap':arr[:,:,3]=1
 im=bpy.data.images.new('M1134_R19_Details_'+key,width=size,height=size);im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(arr.ravel());im.filepath_raw=str(O/'CS2_Import'/('M1134_R19_Details_'+key+'.png'));im.file_format='PNG';im.save();im.pack()
for key in ['BaseColor','Normal']:
 im=images[key];im.filepath_raw=str(O/'CS2_Import'/('M1134_R19_Details_'+key+'.png'));im.save();im.pack()
(O/'BAKE_VALIDATION.json').write_text(json.dumps({'size':[size,size],'normal_method':'Cycles tangent selected-to-active, local high-detail source','source_triangles':sum(len(o.data.polygons)for o in high),'new_parts':len(low),'padding_pixels':12,'normal_green':'+Y','daylight_emission':0,'cs2_mask_channels':['metallic','coat','unused','gloss'],'high_source_excluded_from_export':True},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
