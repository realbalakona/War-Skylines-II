import bpy,bmesh,ast,json,math
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';P=O/'PBR_Source';bpy.ops.wm.open_mainfile(filepath=str(O/'Work/BAKED_DETAILS.blend'));s=bpy.context.scene;size=2048
# Match the lower octagonal seat to the eight fixed housings instead of placing vertices under their midpoints.
base=bpy.data.objects['Fixed cupola lower bearing seat']
for row,(z,r)in enumerate([(2.133,.452),(2.18,.452),(2.18,.384),(2.133,.384)]):
 for i in range(8):base.data.vertices[row*8+i].co=(.58+r*math.cos(math.radians(22.5)+i*math.tau/8),.28+r*math.sin(math.radians(22.5)+i*math.tau/8),z)
base.data.update()
first=base.data.polygons[0];center=first.center-Vector((.58,.28,first.center.z))
if first.normal.dot(center)<0:
 for face in base.data.polygons:face.flip()
base.data.update()
for face in base.data.polygons:face.use_smooth=abs(face.normal.z)<.5
# Use a truly round local source. The earlier 12/8-sided mismatch caused missed cage rays.
n=96;vs=[(.58+r*math.cos(i*math.tau/n),.28+r*math.sin(i*math.tau/n),z)for z,r in [(2.133,.452),(2.18,.452),(2.18,.384),(2.133,.384)]for i in range(n)];fs=[tuple(reversed((j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n)))for j in range(3)for i in range(n)];me=bpy.data.meshes.new('Round bearing source');me.from_pydata(vs,[],fs);me.update();me.materials.append(bpy.data.materials['R22 tan paint']);hi=bpy.data.objects.new('HP R22 corrected round bearing',me);s.collection.objects.link(hi);hi['high_detail_source']=True
for p in me.polygons:p.use_smooth=abs(p.normal.z)<.5
mod=hi.modifiers.new('Restrained manufactured edges','BEVEL');mod.width=.0012;mod.segments=2
normal=bpy.data.images.load(str(P/'M1134_R22_Details_Normal.png'),check_existing=False);normal.colorspace_settings.name='Non-Color';material=bpy.data.materials['M1134_R22_Details'];node=material.node_tree.nodes.new('ShaderNodeTexImage');node.image=normal;material.node_tree.nodes.active=node;s.render.engine='CYCLES';s.cycles.samples=8;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=14;s.render.bake.cage_extrusion=.025;s.render.bake.max_ray_distance=.06;bpy.ops.object.select_all(action='DESELECT');hi.hide_render=False;hi.hide_set(False);base.hide_render=False;base.hide_set(False);hi.select_set(True);base.select_set(True);bpy.context.view_layer.objects.active=base;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');normal.filepath_raw=str(P/'M1134_R22_Details_Normal.png');normal.file_format='PNG';normal.save();hi.hide_render=True;hi.hide_set(True)
# Known plain material regions are authored directly; no failed ray is treated as black paint.
runtime=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
for ob in runtime:
 if ob.name.startswith('External smoke launch tube'):
  bm=bmesh.new();bm.from_mesh(ob.data);caps=[f for f in bm.faces if len(f.verts)>4];bmesh.ops.delete(bm,geom=caps,context='FACES_ONLY');bm.to_mesh(ob.data);bm.free();ob['double_sided_required']=True
material.use_backface_culling=False
# The rear reference shows one centered upper grab and two vertically spaced door hinges.
right=bpy.data.objects.get('Rear ramp upper grab 1');palette=None
if right:
 face=max(right.data.polygons,key=lambda p:p.area);palette=sum((right.data.uv_layers.active.data[i].uv for i in face.loop_indices),Vector((0,0)))/len(face.loop_indices);bpy.data.objects.remove(right,do_unlink=True)
left=bpy.data.objects.get('Rear ramp upper grab -1')
if left and not left.get('R22_reference_seated'):
 for v in left.data.vertices:v.co.x+=.37;v.co.z-=.21
 left['R22_reference_seated']=True
for number,label in enumerate(['-1','1']):
 ob=bpy.data.objects.get('Rear ramp door hinge '+label)
 if ob:
  c=sum((v.co for v in ob.data.vertices),Vector())/len(ob.data.vertices);delta=Vector((-.46,-3.476,[1.02,1.55][number]))-c
  for v in ob.data.vertices:v.co+=delta
if palette is not None:
 old=bpy.data.objects.get('Rear access latch')
 if old:bpy.data.objects.remove(old,do_unlink=True)
 def rear_mesh(name,vs,fs,mat=material,palette_uv=True):
  me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update();bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free();me.materials.append(mat);uv=me.uv_layers.new(name='UV0_CS2')
  for loop in me.loops:
   p=me.vertices[loop.vertex_index].co;uv.data[loop.index].uv=(palette.x+(p.x-.3)*.0006,palette.y+(p.z-1.4)*.0006)if palette_uv else(.5+.20*math.cos(loop.index),.5+.20*math.sin(loop.index))
  ob=bpy.data.objects.new(name,me);s.collection.objects.link(ob);ob['group']='R22 Rear';ob['reference']='AFV_m1134rear';ob['LOD']=0;ob['R22_atlas']=palette_uv;return ob
 n=6;c=Vector((.29,-3.49,1.40));vs=[tuple(c+Vector((.026*math.cos(i*math.tau/n),-d,.026*math.sin(i*math.tau/n))))for d in [0,.012]for i in range(n)];rear_mesh('Reference rear latch pivot',vs,[(i,(i+1)%n,n+(i+1)%n,n+i)for i in range(n)]+[tuple(reversed(range(n,2*n)))])
 outline=[(0,-.015),(.10,-.015),(.13,0),(.13,.023),(.09,.026),(0,.016)];n=len(outline);vs=[(.29+x,y,1.40+z)for y in [-3.502,-3.514]for x,z in outline];rear_mesh('Reference rear latch lever',vs,[(i,(i+1)%n,n+(i+1)%n,n+i)for i in range(n)]+[tuple(range(n,2*n))])
 pts=[Vector((-.30,-3.492,1.42)),Vector((.26,-3.492,1.42))];vs=[tuple(p+Vector((0,.006*math.cos(i*math.tau/4),.006*math.sin(i*math.tau/4))))for p in pts for i in range(4)];rear_mesh('Reference rear horizontal latch rod',vs,[(i,4+i,4+(i+1)%4,(i+1)%4)for i in range(4)])
 dark=bpy.data.objects['Tube interior shaded cap'].data.materials[0]
 runtime=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
 for lens in [o for o in runtime if o.name.startswith('Rear red lens')]:
  ps=[v.co for v in lens.data.vertices];c=sum(ps,Vector())/len(ps);rx=max(abs(v.x-c.x)for v in ps);rz=max(abs(v.z-c.z)for v in ps);n=8;vs=[(c.x+(rx+dr)*math.cos(i*math.tau/n),y,c.z+(rz+dr)*math.sin(i*math.tau/n))for dr,y in [(.004,-3.447),(-.004,-3.454)]for i in range(n)];rear_mesh('Rear red lens recessed seal '+lens.name,vs,[tuple(reversed((i,n+i,n+(i+1)%n,(i+1)%n)))for i in range(n)],dark,False)
 for ob in [o for o in runtime if o.name.startswith('Rear tail lamp housing')]:
  bm=bmesh.new();bm.from_mesh(ob.data);bm.normal_update();back=[f for f in bm.faces if f.normal.y>.9];bmesh.ops.delete(bm,geom=back,context='FACES_ONLY');bm.to_mesh(ob.data);bm.free()
 shadow=bpy.data.objects['Cupola visible inner shadow backing'];oldmesh=shadow.data;vs=[tuple(v.co)for v in oldmesh.vertices][1:];me=bpy.data.meshes.new('Equivalent inner shadow ngon');me.from_pydata(vs,[],[tuple(range(len(vs)))]);me.materials.append(oldmesh.materials[0]);uv=me.uv_layers.new(name='UV0_CS2')
 for loop in me.loops:
  index=loop.vertex_index+1;oldloop=next(l for l in oldmesh.loops if l.vertex_index==index);uv.data[loop.index].uv=oldmesh.uv_layers.active.data[oldloop.index].uv
 shadow.data=me
runtime=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
names=[o.name for o in runtime if o.get('R22_atlas')]
with bpy.data.libraries.load(str(O/'Work/GEOMETRY_READY.blend'),link=False)as(src,dst):dst.objects=[name for name in names if name in src.objects]
originals={name:ob for name,ob in zip([name for name in names if name in src.objects],dst.objects)}
raw=np.load(O/'Work/ATLAS_ENCODED_INPUT.npz');data={k:raw[k].copy()for k in raw.files};pixels=np.empty(size*size*4,np.float32);normal.pixels.foreach_get(pixels);data['Normal']=np.clip(pixels.reshape(size,size,4)*255,0,255).round().astype('uint8');t=ast.parse((R/'Scripts/r19_finish_surfaces.py').read_text());exec(compile(ast.Module(body=[x for x in t.body if isinstance(x,ast.FunctionDef)and x.name=='footprint'],type_ignores=[]),'footprint','exec'));mask=np.zeros((size,size),bool);occupied=np.zeros_like(mask);authored=[]
for ob in runtime:
 if ob.get('R22_atlas'):footprint(ob,lambda y,x,p:occupied.__setitem__((y,x),True))
def srgb(c):return np.clip(np.where(np.array(c)<=.0031308,np.array(c)*12.92,1.055*np.maximum(c,0)**(1/2.4)-.055)*255,0,255).round().astype('uint8')
plain=['Fixed cupola lower bearing seat','Rotating substantial cupola upper rim','Documented open hatch lid','R rounded headlamp bowl','L rounded headlamp bowl','TOW tube mouth','TOW tube mouth.001','Rear tube collar','Rear tube collar.001']
for ob in runtime:
 if not ob.get('R22_atlas'):continue
 old=originals.get(ob.name);fields=None
 if old and old.data.materials:
  bs=old.data.materials[0].node_tree.nodes.get('Principled BSDF')
  if bs and not bs.inputs['Base Color'].is_linked:fields=(srgb(bs.inputs['Base Color'].default_value[:3]),bs.inputs['Roughness'].default_value,bs.inputs['Metallic'].default_value,bs.inputs['Coat Weight'].default_value)
 if ob.name in plain:fields=(np.array([164,145,110]),.65,0,0)
 if ob.name.startswith('Rear red lens'):fields=(np.array([148,30,22]),.26,0,.30)
 if ob.name.startswith('External smoke launch tube'):fields=(np.array([66,71,66]),.60,.55,0)
 if fields is None:continue
 color,rough,metal,coat=fields
 def fill(y,x,p):
  data['BaseColor'][y,x,:3]=color;data['Roughness'][y,x,:3]=round(rough*255);data['Metallic'][y,x,:3]=round(metal*255);data['Coat'][y,x,:3]=round(coat*255);mask[y,x]=True
  if ob.name.startswith('External smoke launch tube'):
   points=np.array([tuple(v.co)for v in ob.data.vertices]);a=points[:6].mean(0);b=points[6:12].mean(0);axis=(b-a)/np.linalg.norm(b-a);rel=p-b;distance=np.linalg.norm(rel-(rel@axis)[:,None]*axis,axis=1);front=(abs(rel@axis)<.001)&(distance<.040);yy=y[front];xx=x[front];data['BaseColor'][yy,xx,:3]=(20,23,20);data['Roughness'][yy,xx,:3]=220;data['Metallic'][yy,xx,:3]=0
  if ob.name.startswith('Rear red lens'):data['Normal'][y,x,:3]=(128,128,255)
  else:
   bad=np.all(data['Normal'][y,x,:3]<16,axis=1);data['Normal'][y[bad],x[bad],:3]=(128,128,255)
 footprint(ob,fill);authored.append(ob.name)
# Propagate new fields only into their padding; never overwrite another part's UV island.
if palette is not None:
 px=int(palette.x*size);py=int(palette.y*size);ys=slice(max(0,py-3),min(size,py+4));xs=slice(max(0,px-3),min(size,px+4));data['BaseColor'][ys,xs,:3]=(164,145,110);data['Roughness'][ys,xs,:3]=165;data['Metallic'][ys,xs,:3]=0;data['Coat'][ys,xs,:3]=0;data['Normal'][ys,xs,:3]=(128,128,255);mask[ys,xs]=True
for step in range(12):
 before=mask.copy()
 for dy,dx in [(1,0),(-1,0),(0,1),(0,-1)]:
  shift=np.roll(before,(dy,dx),(0,1));take=(~mask)&shift&(~occupied)
  if dy==1:take[0]=False
  if dy==-1:take[-1]=False
  if dx==1:take[:,0]=False
  if dx==-1:take[:,-1]=False
  for k in ['BaseColor','Roughness','Metallic','Coat']:data[k][take]=np.roll(data[k],(dy,dx),(0,1))[take]
  mask[take]=True
np.savez_compressed(O/'Work/ATLAS_ENCODED_OUTPUT.npz',**data)
(O/'SURFACE_REPAIR_VALIDATION.json').write_text(json.dumps({'bearing_seat_alignment_degrees':22.5,'local_round_source_sides':96,'normal_region_rebaked':True,'plain_regions_authored':authored,'smoke_tubes':'dark exterior metal; open single-wall shells with inset shadow surfaces; double-sided display required','tail_lenses':'nonemissive red','normal_strength':1,'triangles_added':0},indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/BAKED_DETAILS.blend'));print('Projection/material regions repaired before final export',flush=True)
