import bpy,ast,json,math
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY.blend'));s=bpy.context.scene
parts=[o for o in s.objects if o.type=='MESH'and all(m and m.name.startswith('R20 ')for m in o.data.materials)]
for o in parts:
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.1,island_margin=.01);bpy.ops.object.mode_set(mode='OBJECT');o.data.uv_layers.active.name='UV0_CS2'
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin=.006);bpy.ops.object.mode_set(mode='OBJECT')
high=[]
for o in parts:
 h=o.copy();h.data=o.data.copy();s.collection.objects.link(h);h.name='HP '+o.name;h['high_detail_source']=True;high.append(h)
 if 'vision'in o.name.lower()or 'shadow'in o.name.lower():continue
 mod=h.modifiers.new('Local manufactured edge source','BEVEL');mod.width=.0011 if 'M240B'in o.name else .0014;mod.segments=2;mod.limit_method='ANGLE';mod.angle_limit=.55
def stud(name,center,axis,r,depth):
 axis=Vector(axis);bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r,depth=depth,location=Vector(center)+axis*depth/2);o=bpy.context.object;o.name='HP '+name;o.rotation_euler=axis.to_track_quat('Z','Y').to_euler();o['high_detail_source']=True;high.append(o);b=o.modifiers.new('Soft casting source edge','BEVEL');b.width=.0007;b.segments=2
for j in range(8):
 a=(j+.5)*math.tau/8;stud('rim bolt',(.58+.432*math.cos(a),.28+.432*math.sin(a),2.407),(0,0,1),.008,.004)
for x,sign in [(.863,-1),(.997,1)]:stud('second mount bearing feature',(x,.620,2.527),(sign,0,0),.014,.0025)
rot=Matrix.Rotation(math.radians(10),4,'X');origin=Vector((.93,.39,2.70))
for sign in [-1,1]:
 for y in [-.12,-.055,.01,.075,.14]:stud('receiver lower rivet',rot@Vector((sign*.0375,y,-.014))+origin,rot@Vector((sign,0,0)),.0022,.0014)
# Real selected-to-active tangent-space bake; the source is local geometry, not painted imitation.
size=2048;normal=bpy.data.images.new('M1134_R20_Details_Normal',width=size,height=size,alpha=True);normal.colorspace_settings.name='Non-Color';a=np.ones((size,size,4),np.float32);a[:,:,:3]=(.5,.5,1);normal.pixels.foreach_set(a.ravel())
bpy.ops.object.select_all(action='DESELECT');copies=[]
for o in parts:
 c=o.copy();c.data=o.data.copy();s.collection.objects.link(c);c.select_set(True);copies.append(c)
bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object;target.name='BAKE R20 target'
materials={m.name:m for o in high+[target]for m in o.data.materials if m}
for m in materials.values():n=m.node_tree.nodes.new('ShaderNodeTexImage');n.image=normal;m.node_tree.nodes.active=n
for o in high:o.hide_set(False);o.hide_render=False;o.select_set(True)
target.select_set(True);bpy.context.view_layer.objects.active=target;s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=12;s.render.bake.cage_extrusion=.004;s.render.bake.max_ray_distance=.014;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');print('R20 normal bake complete',flush=True)
for m in materials.values():
 for n in list(m.node_tree.nodes):
  if n.type=='TEX_IMAGE'and n.image==normal:m.node_tree.nodes.remove(n)
bpy.data.objects.remove(target,do_unlink=True)
for o in high:o.hide_set(True);o.hide_render=True
# Rasterize material fields into the same UV atlas. No directional light or AO is painted into color.
arrays={key:np.ones((size,size,4),np.float32)for key in ['BaseColor','Roughness','Metallic','Coat']};used=np.zeros((size,size),bool)
for k,a in arrays.items():a[:,:,:3]=0
t=ast.parse((R/'Scripts/r19_finish_surfaces.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='footprint'],type_ignores=[]),'uv_helper','exec'))
for o in parts:
 m=o.data.materials[0];b=m.node_tree.nodes.get('Principled BSDF');c=np.array(b.inputs['Base Color'].default_value[:3]);c=np.where(c<=.0031308,12.92*c,1.055*np.maximum(c,0)**(1/2.4)-.055);r=b.inputs['Roughness'].default_value;metal=b.inputs['Metallic'].default_value;coat=b.inputs['Coat Weight'].default_value
 def fill(y,x,p):arrays['BaseColor'][y,x,:3]=c;arrays['Roughness'][y,x,:3]=r;arrays['Metallic'][y,x,:3]=metal;arrays['Coat'][y,x,:3]=coat;used[y,x]=True
 footprint(o,fill)
for step in range(12):
 source=used.copy()
 for dy,dx in [(1,0),(-1,0),(0,1),(0,-1)]:
  shifted=np.roll(source,(dy,dx),(0,1));take=(~used)&shifted
  if dy==1:take[0]=False
  if dy==-1:take[-1]=False
  if dx==1:take[:,0]=False
  if dx==-1:take[:,-1]=False
  for data in arrays.values():data[take]=np.roll(data,(dy,dx),(0,1))[take]
  used[take]=True
def save(im,path):
 im.update();im.filepath_raw=str(path);im.file_format='PNG';im.save();data=path.read_bytes();im.pack(data=data,data_len=len(data))
images={'Normal':normal}
for key,data in arrays.items():
 im=bpy.data.images.new('M1134_R20_Details_'+key,width=size,height=size,alpha=True);im.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';im.pixels.foreach_set(data.ravel());images[key]=im
for key,im in images.items():save(im,O/'PBR_Source'/('M1134_R20_Details_'+key+'.png'))
mat=bpy.data.materials.new('M1134_R20_Details');mat.use_nodes=True;n=mat.node_tree.nodes;l=mat.node_tree.links;b=n.get('Principled BSDF');b.inputs['Emission Strength'].default_value=0
for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
 t=n.new('ShaderNodeTexImage');t.label=key;t.image=images[key]
 if key=='Normal':nm=n.new('ShaderNodeNormalMap');nm.uv_map='UV0_CS2';l.new(t.outputs['Color'],nm.inputs['Color']);l.new(nm.outputs['Normal'],b.inputs[socket])
 else:l.new(t.outputs['Color'],b.inputs[socket])
for o in parts:o.data.materials.clear();o.data.materials.append(mat)
(O/'BAKE_VALIDATION.json').write_text(json.dumps({'atlas':[size,size],'parts':len(parts),'high_detail_objects':len(high),'padding_pixels':12,'normal_method':'Cycles selected-to-active, local bevel and hardware source','normal_space':'Tangent +Y','strength':1,'AO_in_color':False},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'))
