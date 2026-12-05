import bpy,ast,json,math
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R23_Focused_Exterior';P=O/'PBR_Source';D=O/'CS2_Import';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/GEOMETRY_READY.blend'));s=bpy.context.scene
audit=json.loads((O/'BUILD_AUDIT.json').read_text());affected=[bpy.data.objects[n]for n in audit['affected']];high_for={n:[bpy.data.objects[k]for k in names]for n,names in audit['source_names'].items()};temp=[];size=2048
paint=bpy.data.materials['R23 reference paint'];steel=bpy.data.materials['R23 restrained exposed steel']
def hpmesh(name,vs,fs,m):
 me=bpy.data.meshes.new(name);me.from_pydata([tuple(v)for v in vs],[],fs);me.update();me.materials.append(m);h=bpy.data.objects.new(name,me);s.collection.objects.link(h);h['high_detail_source']=True;h.hide_set(True);h.hide_render=True
 for f in me.polygons:f.use_smooth=True
 return h
def coil(name,c,axis,length,r,wire,turns,m):
 axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1)))
 if u.length<.1:u=Vector((1,0,0))
 u.normalize();v=axis.cross(u);pts=[Vector(c)+axis*(length*i/(turns*24))+r*(math.cos(i*math.tau/24)*u+math.sin(i*math.tau/24)*v)for i in range(turns*24+1)];vs=[]
 for i,p in enumerate(pts):
  tang=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized();a=tang.cross(axis).normalized();b=tang.cross(a);vs.extend(p+wire*(math.cos(j*math.tau/6)*a+math.sin(j*math.tau/6)*b)for j in range(6))
 return hpmesh(name,vs,[(i*6+j,i*6+(j+1)%6,(i+1)*6+(j+1)%6,(i+1)*6+j)for i in range(len(pts)-1)for j in range(6)],m)
def stud(name,c,axis,r,depth,m):
 axis=Vector(axis).normalized();u=axis.cross(Vector((0,0,1)))
 if u.length<.1:u=Vector((1,0,0))
 u.normalize();v=axis.cross(u);n=12;vs=[Vector(c)+axis*d+rad*(math.cos(i*math.tau/n)*u+math.sin(i*math.tau/n)*v)for d,rad in [(0,r),(depth,r*.85)]for i in range(n)];return hpmesh(name,vs,[(i,(i+1)%n,n+(i+1)%n,n+i)for i in range(n)]+[tuple(range(n,2*n))],m)
for o in affected:
 if o.name=='Rear loader major spring barrel':high_for[o.name].append(coil('HP loader outer coil',(-.225,-3.021,2.224),(1,0,0),.45,.0475,.0028,12,paint))
 if o.name.startswith('Cable guide broad flared'):
  for x,y in [(-.31,2.65),(.31,2.65),(-.14,2.41),(.14,2.41)]:high_for[o.name].append(stud('HP guide mounting washer',(x,y,1.830 if y<2.5 else 1.827),(0,0,1),.014,.003,paint))
 if o.name.startswith('Rack full depth vertical retainer'):
  ps=[v.co for v in o.data.vertices];sign=1 if ps[0].x>0 else-1;y=sum(p.y for p in ps)/len(ps);high_for[o.name].append(stud('HP rack strap mounting pad',(sign*1.552,y,1.657),(sign,0,0),.026,.0025,paint))
# Pack changed parts only. Preserve all approved source images and UVs elsewhere.
for o in affected:
 bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.select_set(True);bpy.context.view_layer.objects.active=o
 for uv in list(o.data.uv_layers):o.data.uv_layers.remove(uv)
 o.data.uv_layers.new(name='UV0_CS2');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=1.05,island_margin=.008);bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT')
for o in affected:o.select_set(True)
bpy.context.view_layer.objects.active=affected[0];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(rotate=True,margin=.007);bpy.ops.object.mode_set(mode='OBJECT')
for o in s.objects:
 if o.type=='MESH':o.hide_render=True
copies=[];high=[]
for index,part in enumerate(affected):
 off=Vector((index%12*5,index//12*5,10));low=part.copy();low.data=part.data.copy();s.collection.objects.link(low);low.name='BAKE R23 '+part.name;low.matrix_world=Matrix.Translation(off)@part.matrix_world;low.hide_set(False);low.hide_render=False;copies.append(low);temp.append(low)
 for src in high_for[part.name]:
  h=src.copy();h.data=src.data.copy();s.collection.objects.link(h);h.matrix_world=Matrix.Translation(off)@src.matrix_world;h.hide_set(False);h.hide_render=False;high.append(h);temp.append(h)
bpy.ops.object.select_all(action='DESELECT')
for o in copies:o.select_set(True)
bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object;temp=high+[target];target.data.materials.clear();targetmat=bpy.data.materials.new('R23 temporary bake target');targetmat.use_nodes=True;target.data.materials.append(targetmat)
s.render.engine='CYCLES';s.cycles.samples=12;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=14;s.render.bake.cage_extrusion=.05;s.render.bake.max_ray_distance=.13
# Reuse the proven six-channel emission-transfer / selected-to-active bake helper.
t=ast.parse((R/'Scripts/r22_bake.py').read_text());nodes=t.body;start=next(i for i,n in enumerate(nodes)if isinstance(n,ast.FunctionDef)and n.name=='image');end=next(i for i,n in enumerate(nodes[start:],start)if isinstance(n,ast.For)and ast.unparse(n.target)=='ob'and ast.unparse(n.iter)=='list(temp)')
code=ast.unparse(ast.Module(body=nodes[start:end],type_ignores=[])).replace('M1134_R22_Details','M1134_R23_Details');exec(compile(code,'six channel local bake','exec'),globals())
for ob in list(temp):
 if ob.name in bpy.data.objects:bpy.data.objects.remove(ob,do_unlink=True)
m=bpy.data.materials.new('M1134_R23_Details');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF');bs.inputs['Emission Strength'].default_value=0;m.use_backface_culling=False
for key,socket in [('BaseColor','Base Color'),('Normal','Normal'),('Roughness','Roughness'),('Metallic','Metallic'),('Coat','Coat Weight')]:
 n=nt.nodes.new('ShaderNodeTexImage');n.image=ims[key];n.label=key
 if key=='Normal':normal=nt.nodes.new('ShaderNodeNormalMap');normal.uv_map='UV0_CS2';nt.links.new(n.outputs[0],normal.inputs['Color']);nt.links.new(normal.outputs[0],bs.inputs[socket])
 else:nt.links.new(n.outputs[0],bs.inputs[socket])
for o in affected:o.data.materials.clear();o.data.materials.append(m)
for o in s.objects:
 if o.type=='MESH':o.hide_render=bool(o.get('high_detail_source'));o.hide_set(bool(o.get('high_detail_source')))
(O/'BAKE_VALIDATION.json').write_text(json.dumps({'affected_parts':len(affected),'atlas':[2048,2048],'padding':14,'normal_space':'Tangent +Y','normal_strength':1,'AO_separate':True,'method':'local modeled high-detail, exploded selected-to-active; sparse photographed fasteners and loader spring relief'},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BAKED.blend'));print('R23 grouped local bake finished',flush=True)
