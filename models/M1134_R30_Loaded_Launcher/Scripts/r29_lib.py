"""R29 shared local modeling, paired baking and inspection helpers."""
import bpy,ast,math,json
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
R=next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1]);O=R if(R/'M1134_R29_EDITABLE.blend').exists()else R/'M1134_R29_Accuracy_Restoration'
def funcs(file,names):
 t=ast.parse((Path(__file__).resolve().parent/file).read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name in names],type_ignores=[]),file,'exec'),globals())
funcs('r8_render_verify.py',['studio','render']);funcs('r22_finalize.py',['lighting']);out=O/'Renders'
def select(obs):
 bpy.ops.object.select_all(action='DESELECT')
 for o in obs:o.hide_set(False);o.select_set(True)
 bpy.context.view_layer.objects.active=obs[0]
def mat(name,color,rough=.65,metal=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;return m
def mesh(name,vs,fs,m=None,group='R28 detail',hp=False):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(o)
 if m:me.materials.append(m)
 o['group']=group;o['high_detail_source']=hp;o.hide_render=hp;o.hide_set(hp)
 if not hp:o['LOD']=0;o['R29_EXPORT']=True
 return o
def copyhigh(o):
 h=o.copy();h.data=o.data.copy();bpy.context.scene.collection.objects.link(h);h.name='HP R29 '+o.name;h['high_detail_source']=True;h.hide_render=True;h.hide_set(True);return h
def tri(o):o.data.calc_loop_triangles();return len(o.data.loop_triangles)
def runtime():return[o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')and o.get('LOD',0)==0 and len(o.data.polygons)]
def lathe(name,c,axis,profile,material,cap=False,hp=False):
 c=Vector(c);axis=Vector(axis).normalized();u=Vector((0,1,0))if abs(axis.x)>.9 else Vector((1,0,0));u=(u-axis*u.dot(axis)).normalized();v=axis.cross(u);vs=[];rings=[];fs=[]
 for d,r,n in profile:
  rings.append((len(vs),n));vs.extend(c+axis*d+r*(u*math.cos(j*math.tau/n)+v*math.sin(j*math.tau/n))for j in range(n))
 for (a,na),(b,nb)in zip(rings,rings[1:]):
  i=j=0
  while i<na or j<nb:
   ta=(i+1)/na if i<na else 2;tb=(j+1)/nb if j<nb else 2
   if abs(ta-tb)<1e-8:fs.append((a+i%na,a+(i+1)%na,b+(j+1)%nb,b+j%nb));i+=1;j+=1
   elif ta<tb:fs.append((a+i%na,a+(i+1)%na,b+j%nb));i+=1
   else:fs.append((a+i%na,b+(j+1)%nb,b+j%nb));j+=1
 if cap:fs.append(tuple(range(rings[-1][0],len(vs))))
 o=mesh(name,vs,fs,material,hp=hp)
 for p in o.data.polygons:p.use_smooth=len(p.vertices)<=4
 return o

def baked_pair(label,parts,sources,size=2048,normal_only=False,seed_image=None,unwrap=True,cage=.035,explode=True):
 s=bpy.context.scene
 if unwrap:
  for o in parts:
   select([o]);isrim=o.name.startswith('Wheel_')and o.name.endswith('Rim');iscyl=bool(o.get('R29_tire_profile'))
   if isrim:
    counts=list(o.get('R28_profile_counts',[24,24,8,8,8,8]));ring=[i for i,n in enumerate(counts)for j in range(n)];starts=set(o.get('R29_seam_vertices',list(np.cumsum([0]+counts)[:-1])));attribute=o.data.attributes.get('R29_course');facecourse={f.index:attribute.data[f.index].value if attribute else min(ring[i]for i in f.vertices)for f in o.data.polygons};links={}
    for f in o.data.polygons:
     for e in f.edge_keys:links.setdefault(tuple(sorted(e)),set()).add(facecourse[f.index])
    for e in o.data.edges:e.use_seam=len(links.get(tuple(sorted(e.vertices)),[]))>1 or all(i in starts for i in e.vertices)
   for uv in list(o.data.uv_layers):o.data.uv_layers.remove(uv)
   layer=o.data.uv_layers.new(name='UV0_CS2')
   if iscyl:
    profile=json.loads(o['R29_tire_profile']);axis=Vector((-1,0,0))if o.location.x<0 else Vector((1,0,0));u=Vector((0,1,0));v=axis.cross(u);dist=[0]
    for a,b in zip(profile,profile[1:]):dist.append(dist[-1]+math.hypot(b[0]-a[0],b[1]-a[1]))
    courses=[i for i,(_,_,n)in enumerate(profile)for j in range(n)]
    for f in o.data.polygons:
     coords=[]
     for li in f.loop_indices:
      idx=o.data.loops[li].vertex_index;p=o.matrix_world@o.data.vertices[idx].co-o.location;angle=(math.atan2(p.dot(v),p.dot(u))%math.tau)/math.tau;coords.append([li,angle,dist[courses[idx]]/dist[-1]])
     if max(a[1]for a in coords)-min(a[1]for a in coords)>.5:
      for a in coords:
       if a[1]<.5:a[1]+=1
     for li,x,y in coords:layer.data[li].uv=(x,y)
   else:
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    if isrim:bpy.ops.uv.unwrap(method='ANGLE_BASED',margin=.006)
    else:bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.003)
    bpy.ops.object.mode_set(mode='OBJECT')
  select(parts);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.object.mode_set(mode='OBJECT')
  for o in parts:
   weight=o.get('R29_texel_weight',1)
   if weight!=1:
    for a in o.data.uv_layers.active.data:a.uv*=weight
  select(parts);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.pack_islands(rotate=True,margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
 # Freeze local evaluated geometry for both source and target before combining.
 copies=[];hs=[]
 for o in s.objects:
  if o.type=='MESH':o.hide_render=True
 dg=bpy.context.evaluated_depsgraph_get()
 for original in {h for o in parts for h in sources[o.name]}:
  me=original.data
  if not me.vertices:continue
  lo=[min(v.co[k]for v in me.vertices)for k in range(3)];hi=[max(v.co[k]for v in me.vertices)for k in range(3)];attr=me.attributes.get('R28_Local')or me.attributes.new(name='R28_Local',type='FLOAT_VECTOR',domain='POINT')
  for v,value in zip(me.vertices,attr.data):value.vector=tuple((v.co[k]-lo[k])/max(hi[k]-lo[k],1e-8)for k in range(3))
 for i,o in enumerate(parts):
  T=Matrix.Translation((i%12*20,i//12*20,15))if explode else Matrix.Identity(4);a=o.copy();a.data=bpy.data.meshes.new_from_object(o.evaluated_get(dg));a.modifiers.clear();s.collection.objects.link(a);a.matrix_world=T@o.matrix_world;a.hide_render=False;copies.append(a)
  for h in sources[o.name]:
   b=h.copy();b.data=bpy.data.meshes.new_from_object(h.evaluated_get(dg));b.modifiers.clear();s.collection.objects.link(b);b.matrix_world=T@h.matrix_world;b.hide_render=False;hs.append(b)
 # Freeze per-source normalized coordinates as a vertex attribute. Joining the
 # exploded sources must not replace each lens's coordinates with a 200-m box.
 for h in hs:
  me=h.data;lo=[min(v.co[k]for v in me.vertices)for k in range(3)];hi=[max(v.co[k]for v in me.vertices)for k in range(3)];attr=me.attributes.get('R28_Local')or me.attributes.new(name='R28_Local',type='FLOAT_VECTOR',domain='POINT')
  for v,value in zip(me.vertices,attr.data):value.vector=tuple((v.co[k]-lo[k])/max(hi[k]-lo[k],1e-8)for k in range(3))
 for m in {m for h in hs for m in h.data.materials if m and m.name.startswith(('R28','R29'))}:
  nt=m.node_tree;attribute=nt.nodes.get('R28 frozen source coordinates')
  if not attribute:attribute=nt.nodes.new('ShaderNodeAttribute');attribute.name='R28 frozen source coordinates';attribute.attribute_name='R28_Local'
  for n in list(nt.nodes):
   if n.type=='TEX_COORD':
    for link in list(n.outputs['Generated'].links):nt.links.new(attribute.outputs['Vector'],link.to_socket)
   if n.type=='TEX_NOISE'and not n.inputs['Vector'].is_linked:nt.links.new(attribute.outputs['Vector'],n.inputs['Vector'])
 select(copies);bpy.ops.object.join();target=bpy.context.object;target.data.materials.clear();tm=mat('Temporary bake',(0,0,0));target.data.materials.append(tm);select(hs);bpy.ops.object.join();hi=bpy.context.object;hs=[hi]
 s.render.engine='CYCLES';s.cycles.samples=1;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=12;s.render.bake.cage_extrusion=cage;s.render.bake.max_ray_distance=cage*3
 def bake(key,kind,default):
  print('BAKING',label,key,flush=True);s.cycles.samples=12 if kind=='AO'else 1;im=bpy.data.images.new('R28 linear '+label+key,width=size,height=size,alpha=True,float_buffer=True);im.colorspace_settings.name='Non-Color';im.generated_color=default
  if seed_image:
   raw=np.empty(size*size*4,np.float32);seed_image.pixels.foreach_get(raw);im.pixels.foreach_set(raw)
  tex=tm.node_tree.nodes.new('ShaderNodeTexImage');tex.image=im;tm.node_tree.nodes.active=tex;select([hi,target]);bpy.context.view_layer.objects.active=target;bpy.ops.object.bake(type=kind,normal_space='TANGENT');arr=np.empty(size*size*4,np.float32);im.pixels.foreach_get(arr);arr=arr.reshape(size,size,4)
  if key=='BaseColor':arr[:,:,:3]=np.where(arr[:,:,:3]<=.0031308,arr[:,:,:3]*12.92,1.055*np.maximum(arr[:,:,:3],0)**(1/2.4)-.055)
  arr=np.clip(arr,0,1);arr[:,:,3]=1;enc=bpy.data.images.new(f'M1134_R29_{label}_{key}',width=size,height=size,alpha=True);enc.colorspace_settings.name='sRGB'if key=='BaseColor'else'Non-Color';enc.pixels.foreach_set(arr.ravel());path=O/'PBR_Source'/f'M1134_R29_{label}_{key}.png';enc.filepath_raw=str(path);enc.file_format='PNG';enc.save();enc.reload();enc.pack();tm.node_tree.nodes.remove(tex);bpy.data.images.remove(im);return enc
 ims={'Normal':bake('Normal','NORMAL',(.5,.5,1,1))}
 if not normal_only:
  saved=[]
  for m in set(hi.data.materials):
   if not m or not m.use_nodes:continue
   nt=m.node_tree;outn=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL');old=outn.inputs['Surface'].links[0].from_socket if outn.inputs['Surface'].is_linked else None;bs=next((n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'),None);em=nt.nodes.new('ShaderNodeEmission');nt.links.new(em.outputs[0],outn.inputs['Surface']);saved.append((m,outn,old,bs,em))
  for key,socket in [('BaseColor','Base Color'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
   for m,outn,old,bs,em in saved:
    for l in list(em.inputs['Color'].links):m.node_tree.links.remove(l)
    if bs and bs.inputs[socket].is_linked:m.node_tree.links.new(bs.inputs[socket].links[0].from_socket,em.inputs['Color'])
    else:
     val=bs.inputs[socket].default_value if bs else 0;em.inputs['Color'].default_value=tuple(val)if hasattr(val,'__len__')else(val,val,val,1)
   ims[key]=bake(key,'EMIT',(.37,.285,.155,1)if key=='BaseColor'else(.65,.65,.65,1))
  for m,outn,old,bs,em in saved:
   if old:m.node_tree.links.new(old,outn.inputs['Surface'])
   m.node_tree.nodes.remove(em)
  ims['AO']=bake('AO','AO',(1,1,1,1))
 for ob in[hi,target]:bpy.data.objects.remove(ob,do_unlink=True)
 for o in s.objects:
  if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'))or o.get('LOD',0)!=0;o.hide_set(o.hide_render)
 return ims

def material_maps(label,ims):
 m=mat('M1134_R29_'+label,(.37,.285,.155));nt=m.node_tree;p=nt.nodes.get('Principled BSDF');m.use_backface_culling=False
 for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
  n=nt.nodes.new('ShaderNodeTexImage');n.image=ims[key]
  if key=='Normal':nn=nt.nodes.new('ShaderNodeNormalMap');nn.uv_map='UV0_CS2';nt.links.new(n.outputs['Color'],nn.inputs['Color']);nt.links.new(nn.outputs[0],p.inputs[socket])
  else:nt.links.new(n.outputs['Color'],p.inputs[socket])
 return m

