import bpy,math,json,ast
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));s=bpy.context.scene
mat=bpy.data.materials['M1134_R19_Details'];bs=mat.node_tree.nodes['Principled BSDF'];images={n.label:n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE'and n.label};normal=images['Normal'];size=normal.size[0]
rot=Matrix.Rotation(math.radians(10),4,'X');origin=Vector((.93,.39,2.58));inv=rot.inverted()
sources=[]
def mesh(name,vs,fs):
 me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new(name,me);s.collection.objects.link(o);o['high_detail_source']=True;sources.append(o);return o
def gun_profile(name,profile,x0,x1,bevel=.001):
 n=len(profile);vs=[tuple(rot@Vector((x,y,z))+origin)for x in [x0,x1]for y,z in profile];fs=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)]
 o=mesh(name,vs,fs)
 if bevel:
  b=o.modifiers.new('Controlled source edge radius','BEVEL');b.width=bevel;b.segments=3
 return o
def local_sphere(name,p,scale):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,location=rot@Vector(p)+origin);o=bpy.context.object;o.name=name;o.scale=scale;o.rotation_euler=rot.to_euler();o['high_detail_source']=True;sources.append(o);return o
receiver=bpy.data.objects['M240B receiver stepped exterior'];stock=bpy.data.objects['M240B shaped fixed stock']
for o in [receiver,stock]:
 h=o.copy();h.data=o.data.copy();s.collection.objects.link(h);h.name='HP final '+o.name;h['high_detail_source']=True;h.hide_set(False);h.hide_render=False;b=h.modifiers.new('Manufactured edge radius','BEVEL');b.width=.0013;b.segments=3;sources.append(h)
# Reference 009: broad receiver side plate, stepped top-cover boundary and rivet row.
# Different sides are kept distinct: the photograph-supported richer panel is on the inspected side.
gun_profile('HP final inspected receiver cover',[(-.13,-.016),(.19,-.016),(.19,.038),(.10,.038),(.09,.050),(-.13,.050)],-.039,-.035,.0011)
gun_profile('HP final opposite receiver cover',[(-.12,-.014),(.14,-.014),(.14,.025),(-.12,.025)],.035,.038,.0009)
gun_profile('HP final top feed cover',[(-.13,.051),(.15,.051),(.18,.060),(.17,.065),(-.13,.065)],-.032,.032,.001)
for side in [-1,1]:
 for y,z in [(-.105,-.019),(-.035,-.019),(.035,-.019),(.105,-.019),(.175,-.010),(-.105,.043),(.175,.033)]:local_sphere('HP final receiver rivet',(side*.039,y,z),(.0018,.0021,.0021))
 # Molded butt ribs stay within the existing stock silhouette and are baked, not exported geometry.
 for j in range(5):
  y=-.405+j*.014;gun_profile('HP final stock molded rib',[(y,-.068),(y+.003,-.068),(y+.014,-.029),(y+.010,-.028)],side*.024,side*.0255,.0006)
gun_sources=list(sources)
# Fine concentric molded indicator fluting: low amplitude, no coarse target rings.
amber_targets=[];amber_sources=[]
for side in ['R','L']:
 low=bpy.data.objects[side+' amber molded lens'];amber_targets.append(low);cx=sum(v.co.x for v in low.data.vertices)/len(low.data.vertices);n=96;k=170;rad=.080;vs=[(cx,2.758+.005,1.978)]
 for j in range(1,k+1):
  r=rad*j/k;y=2.758+.005*(1-(r/rad)**2)+.00012*math.cos(r/rad*math.tau*28)*math.sin(math.pi*r/rad)**.3
  vs.extend((cx+r*math.cos(i*math.tau/n),y,1.978+r*math.sin(i*math.tau/n))for i in range(n))
 fs=[(0,1+i,1+(i+1)%n)for i in range(n)]
 for j in range(k-1):
  a=1+j*n;b=a+n;fs.extend((a+i,b+i,b+(i+1)%n,a+(i+1)%n)for i in range(n))
 h=mesh('HP final '+side+' molded amber fluting',vs,[tuple(reversed(f))for f in fs])
 for p in h.data.polygons:p.use_smooth=True
 amber_sources.append(h)
links=[(l.from_socket,l.to_socket)for l in bs.inputs['Normal'].links]
for l in list(bs.inputs['Normal'].links):mat.node_tree.links.remove(l)
dest=mat.node_tree.nodes.new('ShaderNodeTexImage');dest.image=normal;mat.node_tree.nodes.active=dest
s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=10;s.render.bake.max_ray_distance=.025
for targets,high,cage in [([receiver,stock],gun_sources,.009),(amber_targets,amber_sources,.009)]:
 bpy.ops.object.select_all(action='DESELECT');copies=[]
 for low in targets:
  h=low.copy();h.data=low.data.copy();s.collection.objects.link(h);h.hide_set(False);h.hide_render=False;h.select_set(True);copies.append(h)
 bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object
 for h in high:h.hide_set(False);h.hide_render=False;h.select_set(True)
 target.select_set(True);bpy.context.view_layer.objects.active=target;mat.node_tree.nodes.active=dest;s.render.bake.cage_extrusion=cage;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');print('Final normal sources baked:',[o.name for o in targets],flush=True);bpy.data.objects.remove(target,do_unlink=True)
 for h in high:h.hide_set(True);h.hide_render=True
for a,b in links:mat.node_tree.links.new(a,b)
mat.node_tree.nodes.remove(dest)
for o in sources:o.hide_set(True);o.hide_render=True
normal.update();normal.filepath_raw=str(O/'PBR_Source/M1134_R19_Details_Normal.png');normal.file_format='PNG';normal.save();data=Path(normal.filepath_raw).read_bytes();normal.pack(data=data,data_len=len(data))
# A restrained receiver-cover material boundary supports the baked relief, without fake wear.
t=ast.parse((R/'Scripts/r19_finish_surfaces.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='footprint'],type_ignores=[]),'raster_helper','exec'))
bc=images['BaseColor'];arr=np.array(bc.pixels[:],np.float32).reshape(size,size,4)
def tint(y,x,p):
 q=(p-np.array(origin))@np.array(inv.to_3x3()).T;inside=(q[:,0]<-.034)&(q[:,1]>-.13)&(q[:,1]<.19)&(q[:,2]>-.016)&(q[:,2]<.043)
 c=np.array([.068,.076,.067]);c=np.where(c<=.0031308,12.92*c,1.055*c**(1/2.4)-.055);arr[y[inside],x[inside],:3]=c
footprint(receiver,tint);bc.pixels.foreach_set(arr.ravel());bc.update();bc.filepath_raw=str(O/'PBR_Source/M1134_R19_Details_BaseColor.png');bc.file_format='PNG';bc.save();data=Path(bc.filepath_raw).read_bytes();bc.pack(data=data,data_len=len(data))
(O/'FINAL_DETAIL_BAKE.json').write_text(json.dumps({'new_high_sources':[o.name for o in sources],'normal_strength':1,'source_reference':'Primeportal M1134_009 receiver, stock; M1134_056 indicator','added_exported_triangles':0,'method':'Local high-detail sources selected-to-active tangent normal bake'},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
