import bpy,bmesh,ast,math,json,shutil
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';A=R/'M1134_R21_Hatch_Relationship';P=O/'PBR_Source';D=O/'CS2_Import';P.mkdir(exist_ok=True);D.mkdir(exist_ok=True)
for folder in ['PBR_Source','CS2_Import']:
 for f in(A/folder).glob('*.png'):
  if not(O/folder/f.name).exists():shutil.copy2(f,O/folder/f.name)
bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'));s=bpy.context.scene;parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')];affected=[o for o in parts if o.get('R22_atlas')];paint=bpy.data.materials['R22 tan paint'];steel=bpy.data.materials['R22 dark exposed metal'];black=bpy.data.materials['R22 recess and rubber'];temp=[];source_extra={};size=2048
def hpmesh(name,vs,fs,material=paint):
 me=bpy.data.meshes.new(name);me.from_pydata([tuple(v)for v in vs],[],fs);me.update();ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob);me.materials.append(material);ob['high_detail_source']=True;ob.hide_set(True);ob.hide_render=True
 for p in me.polygons:p.use_smooth=True
 return ob
def hptube(name,points,r,n=12,material=paint):
 pts=list(map(Vector,points));vs=[]
 for j,p in enumerate(pts):
  axis=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized();u=axis.cross(Vector((0,0,1))).normalized()
  if u.length<.01:u=Vector((1,0,0))
  v=axis.cross(u).normalized();vs.extend(p+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for i in range(n))
 ob=hpmesh(name,vs,[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i)for j in range(len(pts)-1)for i in range(n)],material);return ob
def hpbox(name,c,ds,material=paint,T=None):
 c=Vector(c);vs=[c+Vector((i*ds[0]/2,j*ds[1]/2,k*ds[2]/2))for i,j,k in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
 if T:vs=[T@v for v in vs]
 ob=hpmesh(name,vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],material);mod=ob.modifiers.new('Local manufactured edge','BEVEL');mod.width=.001;mod.segments=2;return ob
def stud(name,c,axis,r=.008,depth=.003,material=paint):
 axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1))).normalized()
 if u.length<.01:u=Vector((1,0,0))
 v=axis.cross(u).normalized();c=Vector(c);n=12;vs=[c+axis*d+r*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for d in [0,depth]for i in range(n)];ob=hpmesh(name,vs,[(i,(i+1)%n,n+(i+1)%n,n+i)for i in range(n)]+[tuple(range(n,2*n))],material);mod=ob.modifiers.new('Rounded washer/bolt source','BEVEL');mod.width=.0006;mod.segments=2;return ob
def add(part,ob):source_extra.setdefault(part.name,[]).append(ob)
# Fasteners are grouped on photographed plates, not scattered uniformly over the vehicle.
for part in affected:
 if part.name in ['Restored gunner roof hatch','Restored rear loader hexagonal hatch','Closed driver armored hatch','Upper glacis access plate']:
  faces=[p for p in part.data.polygons if p.normal.z>.8];face=max(faces,key=lambda p:p.area);pts=[part.matrix_world@part.data.vertices[i].co for i in face.vertices];c=sum(pts,Vector())/len(pts);ids=[0,2,4]if 'loader'in part.name.lower()else list(range(0,len(pts),max(1,len(pts)//4)))[:4]
  for i in ids:add(part,stud('HP photographed hatch fastener',c*.18+pts[i]*.82,(0,0,1),.009,.0035))
 if part.name in ['Rear armored ramp','Ramp pedestrian access']:
  points=[(-.77,.81),(.77,.81),(-.77,1.66),(.77,1.66),(-.50,1.90),(.50,1.90)]if part.name=='Rear armored ramp'else[(-.39,.88),(.35,.88),(-.39,1.65),(.35,1.65)]
  y=min((part.matrix_world@v.co).y for v in part.data.vertices)
  for x,z in points:add(part,stud('HP rear photographed washer',(x,y-.0004,z),(0,-1,0),.012,.004))
 if part.name=='Ramp pedestrian access':
  add(part,hpbox('HP rear access upper plate',(-.02,-3.48,1.66),(.70,.004,.20)))
 if part.name=='M240B separate top feed cover':
  G=Matrix.Translation((.58,.28,0))@Matrix.Rotation(math.radians(20),4,'Z')@Matrix.Translation((-.58,-.28,0));T=G@Matrix.Translation((.93,.39,2.70))@Matrix.Rotation(math.radians(10),4,'X');add(part,hpbox('HP M240 photographed side feed-cover edge',(-.039,.025,.050),(.004,.22,.018),steel,T));add(part,hpbox('HP M240 feed cover latch',(-.043,.14,.046),(.006,.027,.030),steel,T))
 if 'spring envelope'in part.name.lower():
  p=[part.matrix_world@v.co for v in part.data.vertices];lo=min(v.x for v in p);hi=max(v.x for v in p);cy=sum(v.y for v in p)/len(p);cz=sum(v.z for v in p)/len(p);rr=max(math.hypot(v.y-cy,v.z-cz)for v in p);turns=max(4,round((hi-lo)/.028));pts=[(lo+(hi-lo)*i/(turns*16),cy+(rr-.004)*math.cos(i*math.tau/16),cz+(rr-.004)*math.sin(i*math.tau/16))for i in range(turns*16+1)];add(part,hptube('HP reference spring coil',pts,.004,n=6,material=steel))
 if part.name=='ETS closed protective sensor door':
  add(part,stud('HP sensor door catch',(.438,-.3129,3.08),(0,-1,0),.012,.004));add(part,hpbox('HP sensor door upper external stop',(.74,-.316,3.26),(.05,.012,.018)))
 if part.name.startswith('Rear red lens'):
  # Fine concentric molding, with restrained relief, not a target graphic.
  pts=[part.matrix_world@v.co for v in part.data.vertices];c=sum(pts,Vector())/len(pts)
  for r in [.018,.031,.044]:add(part,hptube('HP tail lens subtle molding',[c+Vector((r*math.cos(i*math.tau/32),-.0005,r*math.sin(i*math.tau/32)))for i in range(33)],.0007,n=4,material=part.data.materials[0]))
# Original UV sources are retained before the affected parts receive their new atlas.
high_for={}
for part in affected:
 existing=bpy.data.objects.get('HP R22 '+part.name)
 if part.get('tube_points')and'spring envelope'not in part.name.lower():
  h=hptube('HP R22 round source '+part.name,json.loads(part['tube_points']),float(part['tube_radius']),material=part.data.materials[0])
 elif existing:h=existing
 else:
  h=part.copy();h.data=part.data.copy();s.collection.objects.link(h);h.name='HP R22 source '+part.name;h['high_detail_source']=True;h.hide_set(True);h.hide_render=True
  mod=h.modifiers.new('Selective local bevel source','BEVEL');mod.width=.0012;mod.segments=2;mod.limit_method='ANGLE';mod.angle_limit=.65
 sources=[h]+source_extra.get(part.name,[])
 if part.name.startswith('External smoke launch tube'):
  # Retain the full local hollow source and add the dark backing that the low face represents.
  ps=[part.matrix_world@v.co for v in part.data.vertices];a=sum(ps[:6],Vector())/6;b=sum(ps[6:12],Vector())/6;axis=(b-a).normalized();u=(ps[6]-b).normalized();v=axis.cross(u);c=b-axis*.025;sources.append(hpmesh('HP smoke interior backing',[c+.032*(math.cos(i*math.tau/24)*u+math.sin(i*math.tau/24)*v)for i in range(24)],[tuple(range(24))],black))
 high_for[part.name]=sources
for part in affected:
 bpy.ops.object.select_all(action='DESELECT');part.hide_set(False);part.select_set(True);bpy.context.view_layer.objects.active=part
 for uv in list(part.data.uv_layers):part.data.uv_layers.remove(uv)
 part.data.uv_layers.new(name='UV0_CS2');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.05,island_margin=.01);bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
for part in affected:part.select_set(True)
bpy.context.view_layer.objects.active=affected[0];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin=.007);bpy.ops.object.mode_set(mode='OBJECT')
for ob in s.objects:
 if ob.type=='MESH':ob.hide_render=True
copies=[];high=[]
for index,part in enumerate(affected):
 off=Vector((index%12*5,index//12*5,10));low=part.copy();low.data=part.data.copy();s.collection.objects.link(low);low.name='BAKE low '+part.name;low.matrix_world=Matrix.Translation(off)@part.matrix_world;low.hide_set(False);low.hide_render=False;copies.append(low);temp.append(low)
 for src in high_for[part.name]:
  hi=src.copy();hi.data=src.data.copy();s.collection.objects.link(hi);hi.matrix_world=Matrix.Translation(off)@src.matrix_world;hi.hide_set(False);hi.hide_render=False;high.append(hi);temp.append(hi)
bpy.ops.object.select_all(action='DESELECT')
for ob in copies:ob.select_set(True)
bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object;temp=high+[target];target.data.materials.clear();targetmat=bpy.data.materials.new('R22 temporary bake target');targetmat.use_nodes=True;target.data.materials.append(targetmat)
s.render.engine='CYCLES';s.cycles.samples=12;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=14;s.render.bake.cage_extrusion=.026;s.render.bake.max_ray_distance=.09
def image(name,w,h,color=False,normal=False):
 im=bpy.data.images.new(name,width=w,height=h,alpha=True);im.colorspace_settings.name='sRGB'if color else'Non-Color';im.generated_color=(.5,.5,1,1)if normal else(0,0,0,1);return im
def active(im):
 n=targetmat.node_tree.nodes.new('ShaderNodeTexImage');n.image=im;targetmat.node_tree.nodes.active=n
def bake(im,kind):
 active(im);bpy.ops.object.select_all(action='DESELECT')
 for o in high:o.select_set(True)
 target.select_set(True);bpy.context.view_layer.objects.active=target;bpy.ops.object.bake(type=kind,normal_space='TANGENT');im.filepath_raw=str(P/(im.name+'.png'));im.file_format='PNG';im.save();print('Baked',im.name,flush=True)
normal=image('M1134_R22_Details_Normal',size,size,normal=True);bake(normal,'NORMAL');ims={'Normal':normal}
materials={m for o in high for m in o.data.materials if m and m.use_nodes};saved=[]
for material in materials:
 nodes=material.node_tree.nodes;out=next(n for n in nodes if n.type=='OUTPUT_MATERIAL');old=out.inputs['Surface'].links[0].from_socket if out.inputs['Surface'].is_linked else None;bs=nodes.get('Principled BSDF');em=nodes.new('ShaderNodeEmission');saved.append((material,out,old,bs,em));material.node_tree.links.new(em.outputs[0],out.inputs['Surface'])
for key,socket in [('BaseColor','Base Color'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
 for material,out,old,bs,em in saved:
  for link in list(em.inputs['Color'].links):material.node_tree.links.remove(link)
  if bs and bs.inputs[socket].is_linked:material.node_tree.links.new(bs.inputs[socket].links[0].from_socket,em.inputs['Color'])
  else:
   val=bs.inputs[socket].default_value if bs else(.37,.285,.155,1);em.inputs['Color'].default_value=tuple(val)if hasattr(val,'__len__')else(val,val,val,1)
 im=image('M1134_R22_Details_'+key,size,size,color=key=='BaseColor');bake(im,'EMIT');ims[key]=im
for material,out,old,bs,em in saved:
 if old:material.node_tree.links.new(old,out.inputs['Surface'])
 material.node_tree.nodes.remove(em)
ao=image('M1134_R22_Details_AO',size,size);bake(ao,'AO');ims['AO']=ao
for ob in list(temp):
 if ob.name in bpy.data.objects:bpy.data.objects.remove(ob,do_unlink=True)
material=bpy.data.materials.new('M1134_R22_Details');material.use_nodes=True;n=material.node_tree.nodes;l=material.node_tree.links;bs=n.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=0
for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
 node=n.new('ShaderNodeTexImage');node.image=ims[key];node.label=key
 if key=='Normal':nm=n.new('ShaderNodeNormalMap');nm.uv_map='UV0_CS2';l.new(node.outputs[0],nm.inputs['Color']);l.new(nm.outputs[0],bs.inputs[socket])
 else:l.new(node.outputs[0],bs.inputs[socket])
for part in affected:part.data.materials.clear();part.data.materials.append(material)
for o in s.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'));o.hide_set(bool(o.get('high_detail_source')))
(O/'BAKE_VALIDATION.json').write_text(json.dumps({'affected_parts':len(affected),'atlas':[size,size],'padding_pixels':14,'normal_space':'Tangent +Y','normal_strength':1,'method':'Exploded selected-to-active local high detail; original sources retained','maps':list(ims),'AO_not_multiplied_into_basecolor':True},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BAKED_DETAILS.blend'));print('R22 grouped bake complete',flush=True)
