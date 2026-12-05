"""Exploded, local six-channel bake. Original sources remain editable and hidden."""
import bpy,ast,json,math,sys
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';P=O/'PBR_Source';D=O/'CS2_Import';P.mkdir(exist_ok=True);D.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(O/('Work/R27_BAKED.blend'if '--wheels-only'in sys.argv else('Work/R27_BAKED.blend'if '--body-only'in sys.argv else'Work/R27_HIGH_READY.blend'))));s=bpy.context.scene;data=json.loads((O/'Work/HIGH_DETAIL_SOURCES.json').read_text());low=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')and len(o.data.polygons)]
for im in bpy.data.images:
 if 'BaseColor'in im.name:im.colorspace_settings.name='sRGB'
 elif any(k in im.name for k in ['Normal','MaskMap','Roughness','Metallic','ControlMask']):im.colorspace_settings.name='Non-Color'
for o in low:
 bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
 o['R27_EXPORT']=True;o['LOD']=0
# Freeze render/export triangulation before calculating tangent-space bakes.
for o in low:
 bpy.context.view_layer.objects.active=o;mod=o.modifiers.new('Frozen bake triangulation','TRIANGULATE');mod.keep_custom_normals=True;bpy.ops.object.modifier_apply(modifier=mod.name)
representatives=[o for o in low if o.name in ['Wheel_L1_Tire','Wheel_R1_Tire','Wheel_L1_Rim','Wheel_R1_Rim']]
body=[o for o in low if o.get('group')in ['Hull','Launcher','R27 smoke','R27 racks','R27 tool carrier','R27 launcher','R27 roof','Side equipment','R23 racks','R22 Exterior']or max(o.dimensions)>.95 and o.get('group')!='Wheels']
fittings=[o for o in low if o not in body and o.get('group')!='Wheels']
groups=[('Body',body,4096),('Fittings',fittings,2048),('Wheels',representatives,2048)];records={};newmats={}
if '--wheels-only'in sys.argv:groups=groups[-1:];records=json.loads((O/'BAKE_REPORT.json').read_text())
if '--body-only'in sys.argv:groups=groups[:1];records=json.loads((O/'BAKE_REPORT.json').read_text())
# Lathed rim profile runs from the outer lip inward: reverse its source normals
# to match the actual outward low-poly surface, before tangent-space baking.
for h in s.objects:
 if h.name.startswith('HP R27 round Wheel_')and h.name.endswith('_Rim')and not h.get('R27_rim_normal_fixed'):
  for face in h.data.polygons:face.flip()
  h.data.update();h['R27_rim_normal_fixed']=True
def select(obs):
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:o.hide_set(False);o.select_set(True)
 bpy.context.view_layer.objects.active=obs[0]
def unwrap(obs):
 for o in obs:
  select([o])
  for uv in list(o.data.uv_layers):o.data.uv_layers.remove(uv)
  o.data.uv_layers.new(name='UV0_CS2');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(55),island_margin=.004,area_weight=1);bpy.ops.object.mode_set(mode='OBJECT')
 select(obs);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin=.006);bpy.ops.object.mode_set(mode='OBJECT')
def write_float(im,path,color=False):
 w,h=im.size;arr=np.empty(w*h*4,np.float32);im.pixels.foreach_get(arr);arr=arr.reshape(h,w,4);assert np.isfinite(arr).all(),im.name
 if color:arr[:,:,:3]=np.where(arr[:,:,:3]<=.0031308,arr[:,:,:3]*12.92,1.055*np.maximum(arr[:,:,:3],0)**(1/2.4)-.055)
 arr=np.clip(arr,0,1);arr[:,:,3]=1
 encoded=bpy.data.images.new(path.stem,width=w,height=h,alpha=True,float_buffer=False);encoded.colorspace_settings.name='sRGB'if color else'Non-Color';encoded.pixels.foreach_set(arr.ravel());encoded.filepath_raw=str(path);encoded.file_format='PNG';encoded.save();encoded.reload();raw=path.read_bytes();encoded.pack(data=raw,data_len=len(raw));return encoded
for label,parts,size in groups:
 print('UNWRAP',label,len(parts),flush=True)
 if '--wheels-only'not in sys.argv:unwrap(parts)
 # A common 20-m grid separates every target/source set. Rays cannot hit a
 # neighboring guard, opposite hull face, or an unrelated component.
 for o in s.objects:
  if o.type in ['MESH','CURVE','FONT']:o.hide_render=True
 copies=[];high=[];temp=[]
 for index,part in enumerate(parts):
  offset=Matrix.Translation((index%12*20,index//12*20,15));a=part.copy();a.data=part.data.copy();s.collection.objects.link(a);a.name='BAKE LOW '+part.name;a.matrix_world=offset@part.matrix_world;a.hide_render=False;a.hide_set(False);copies.append(a);temp.append(a)
  sources=data['sources'].get(part.name,[])
  if not sources:raise RuntimeError('No source for '+part.name)
  for name in sources:
   source=bpy.data.objects.get(name)
   if not source:raise RuntimeError('Missing '+name)
   h=source.copy();h.data=source.data.copy();s.collection.objects.link(h);h.name='BAKE HIGH '+name;h.matrix_world=offset@source.matrix_world;h.hide_render=False;h.hide_set(False);high.append(h);temp.append(h)
 select(copies);bpy.ops.object.join();target=bpy.context.object;temp=high+[target];target.data.materials.clear();tm=bpy.data.materials.new('R27 temporary target '+label);tm.use_nodes=True;target.data.materials.append(tm)
 
 # Collapse the exploded high source into one evaluated bake mesh, avoiding
 # hundreds of separate source passes. Original detail objects are untouched.
 dg=bpy.context.evaluated_depsgraph_get()
 for h in high:
  if h.modifiers:
   evaluated=h.evaluated_get(dg);h.data=bpy.data.meshes.new_from_object(evaluated);h.modifiers.clear()
 select(high);bpy.ops.object.join();high=[bpy.context.object];temp=high+[target];print('BAKE_SOURCE_JOINED',label,len(high[0].data.polygons),flush=True)
 s.render.engine='CYCLES';s.cycles.samples=1;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=24 if size==4096 else 16;s.render.bake.cage_extrusion=.035;s.render.bake.max_ray_distance=.12
 def bake(key,kind,default):
  s.cycles.samples=8 if kind=='AO'else 1;print('BAKING',label,key,flush=True)
  im=bpy.data.images.new('LINEAR R27 '+label+' '+key,width=size,height=size,alpha=True,float_buffer=True);im.colorspace_settings.name='Non-Color';im.generated_color=default;n=tm.node_tree.nodes.new('ShaderNodeTexImage');n.image=im;tm.node_tree.nodes.active=n
  select(high+[target]);bpy.context.view_layer.objects.active=target;bpy.ops.object.bake(type=kind,normal_space='TANGENT',normal_r='POS_X',normal_g='POS_Y',normal_b='POS_Z');result=write_float(im,P/f'M1134_R27_{label}_{key}.png',key=='BaseColor');tm.node_tree.nodes.remove(n);bpy.data.images.remove(im);print('BAKED',label,key,flush=True);return result
 ims={'Normal':bake('Normal','NORMAL',(.5,.5,1,1))}
 mats={m for h in high for m in h.data.materials if m and m.use_nodes};saved=[]
 for m in mats:
  nt=m.node_tree;output=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL');old=output.inputs['Surface'].links[0].from_socket if output.inputs['Surface'].is_linked else None;bs=next((n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'),None);em=nt.nodes.new('ShaderNodeEmission');saved.append((m,output,old,bs,em));nt.links.new(em.outputs[0],output.inputs['Surface'])
 for key,socket,default in [('BaseColor','Base Color',(.37,.285,.155,1)),('Roughness','Roughness',(.65,.65,.65,1)),('Metallic','Metallic',(0,0,0,1)),('Coat','Coat Weight',(0,0,0,1))]:
  for m,output,old,bs,em in saved:
   nt=m.node_tree
   for link in list(em.inputs['Color'].links):nt.links.remove(link)
   if bs and bs.inputs[socket].is_linked:nt.links.new(bs.inputs[socket].links[0].from_socket,em.inputs['Color'])
   else:
    val=bs.inputs[socket].default_value if bs else default;em.inputs['Color'].default_value=tuple(val)if hasattr(val,'__len__')else(val,val,val,1)
  ims[key]=bake(key,'EMIT',default)
 for m,output,old,bs,em in saved:
  if old:m.node_tree.links.new(old,output.inputs['Surface'])
  m.node_tree.nodes.remove(em)
 ims['AO']=bake('AO','AO',(1,1,1,1))
 for o in list(temp):
  if o.name in bpy.data.objects:bpy.data.objects.remove(o,do_unlink=True)
 # Only the local source AO is saved; it is deliberately not multiplied into
 # base color or secretly placed in a native mask channel.
 m=bpy.data.materials.new('M1134_R27_'+label);m.use_nodes=True;m.use_backface_culling=False;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Alpha'].default_value=1;bs.inputs['Emission Strength'].default_value=0
 for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
  n=nt.nodes.new('ShaderNodeTexImage');n.image=ims[key]
  if key=='Normal':nn=nt.nodes.new('ShaderNodeNormalMap');nn.uv_map='UV0_CS2';nt.links.new(n.outputs['Color'],nn.inputs['Color']);nt.links.new(nn.outputs['Normal'],bs.inputs[socket])
  else:nt.links.new(n.outputs['Color'],bs.inputs[socket])
 for part in parts:part.data.materials.clear();part.data.materials.append(m)
 newmats[label]=m;records[label]={'parts':len(parts),'size':size,'padding_px':24 if size==4096 else 16,'sources':len(high),'AO':'actual local exploded-source AO, separate, not multiplied into base color','color_encoding':'linear float bake explicitly encoded to sRGB PNG; data maps linear'}
 bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Work/R27_BAKE_{label}.blend'))
for side in ['L','R']:
 for kind in ['Tire','Rim']:
  src=bpy.data.objects[f'Wheel_{side}1_{kind}']
  for i in [2,3,4]:
   ob=bpy.data.objects[f'Wheel_{side}{i}_{kind}']
   for layer in list(ob.data.uv_layers):ob.data.uv_layers.remove(layer)
   uv=ob.data.uv_layers.new(name='UV0_CS2');assert len(uv.data)==len(src.data.uv_layers.active.data)
   for a,b in zip(uv.data,src.data.uv_layers.active.data):a.uv=b.uv
   ob.data.materials.clear();ob.data.materials.append(newmats.get('Wheels',src.data.materials[0]))
for o in s.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'));o.hide_set(bool(o.get('high_detail_source')))
for im in bpy.data.images:
 if im.source=='FILE'and not im.packed_file:
  path=Path(bpy.path.abspath(im.filepath))
  if path.exists():raw=path.read_bytes();im.pack(data=raw,data_len=len(raw))
(O/'BAKE_REPORT.json').write_text(json.dumps(records,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R27_BAKED.blend'));print('R27_THREE_ATLASES_BAKED',flush=True)

