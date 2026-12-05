import bpy,math,json
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild'
def pack_current(im):
 im.update();im.save();encoded=Path(im.filepath_raw).read_bytes();im.pack(data=encoded,data_len=len(encoded))
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'));s=bpy.context.scene
audit=json.loads((O/'BUILD_AUDIT.json').read_text());low=[bpy.data.objects[n]for n in audit['new_low_objects']];high=[bpy.data.objects[n]for n in audit['high_source_objects']]
mat=bpy.data.materials['M1134_R19_Details'];bs=mat.node_tree.nodes['Principled BSDF'];images={n.label:n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE'and n.label};size=images['Normal'].size[0]
normal=images['Normal'];oldlinks=[(l.from_socket,l.to_socket)for l in bs.inputs['Normal'].links]
for l in list(bs.inputs['Normal'].links):mat.node_tree.links.remove(l)
dest=mat.node_tree.nodes.new('ShaderNodeTexImage');dest.image=normal;mat.node_tree.nodes.active=dest
s.render.engine='CYCLES';s.cycles.samples=4;s.render.bake.use_selected_to_active=True;s.render.bake.use_clear=False;s.render.bake.margin=12;s.render.bake.max_ray_distance=.06
groups=[(['R main lamp bowl','L main lamp bowl'],['HP R main bowl','HP L main bowl'],.028),(['R indicator shell','L indicator shell'],['HP R indicator shell','HP L indicator shell'],.022),(['M240B receiver stepped exterior'],[o.name for o in high if 'receiver'in o.name.lower()],.006)]
for names,hps,cage in groups:
 bpy.ops.object.select_all(action='DESELECT');copies=[]
 for name in names:
  o=bpy.data.objects[name];p=o.copy();p.data=o.data.copy();s.collection.objects.link(p);p.hide_render=False;p.hide_set(False);p.select_set(True);copies.append(p)
 bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();target=bpy.context.object
 for o in high:o.hide_render=True;o.hide_set(True)
 for name in hps:
  p=bpy.data.objects[name];p.hide_set(False);p.hide_render=False;p.select_set(True)
 target.select_set(True);bpy.context.view_layer.objects.active=target;mat.node_tree.nodes.active=dest;s.render.bake.cage_extrusion=cage;bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT');print('Rebaked matching source:',names,flush=True);bpy.data.objects.remove(target,do_unlink=True)
for a,b in oldlinks:mat.node_tree.links.new(a,b)
mat.node_tree.nodes.remove(dest)
for o in high:o.hide_render=True;o.hide_set(True)
# Seat pintle and grip. These unpatterned end extensions keep their baked UVs.
rot=Matrix.Rotation(math.radians(10),4,'X');inv=rot.inverted();origin=Vector((.93,.39,2.58))
for o in list(s.objects):
 if 'M240B mount pintle'in o.name:
  for v in o.data.vertices:
   if v.co.z>2.55:v.co.z=2.589
 if 'M240B pistol grip'in o.name:
  for v in o.data.vertices:
   q=inv@(v.co-origin)
   if q.z>-.04:q.z=-.028
   v.co=rot@q+origin
# Hull-fitted pressed mounting beds, no floating flat boards.
body=[BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[tuple(p.vertices)for p in o.data.polygons])for o in s.objects if o.type=='MESH'and o.get('group')=='Hull']
def floor(x,y):
 hits=[b.ray_cast(Vector((x,y,6)),Vector((0,0,-1)))[0]for b in body];hits=[h for h in hits if h is not None];return max(h.z for h in hits)
for o in list(s.objects):
 if 'sloped cluster mounting bed'in o.name:
  for v in o.data.vertices:v.co.z=floor(v.co.x,v.co.y)+.006
# Restore inherited support colors that used an unrepresentative atlas sample after reduction.
paint=bpy.data.materials['R19 painted housing'];steel=bpy.data.materials['R19 phosphate steel'];black=bpy.data.materials['R19 optical seal']
for o in s.objects:
 if o.type!='MESH'or o in low or o in high:continue
 m=paint if o.name.startswith(('Antenna foot','Rear tube collar'))else steel if o.name.startswith('Towing shackle')else black if o.name.startswith(('Visible suspension strut','TOW dark inner sleeve'))else None
 if m:o.data.materials.clear();o.data.materials.append(m)
# Rasterize only affected atlas triangles. Existing paint/rubber/body maps are untouched.
def pixels(im):return np.array(im.pixels[:],np.float32).reshape(size,size,4)
data={k:pixels(v)for k,v in images.items()};normaldata=data['Normal'];invalid=(normaldata[:,:,:3]<.04).all(axis=-1);normaldata[invalid,:3]=(.5,.5,1)
source=bpy.data.images.load(str(O/'PBR_Source/Local_Optical_Reflector_Source.png'),check_existing=True);sw,sh=source.size;photo=np.array(source.pixels[:],np.float32).reshape(sh,sw,4)
def footprint(o,callback):
 me=o.data;me.calc_loop_triangles();uv=me.uv_layers.active
 for t in me.loop_triangles:
  q=np.array([tuple(uv.data[i].uv)for i in t.loops])*size;world=np.array([tuple(o.matrix_world@me.vertices[i].co)for i in t.vertices]);lo=np.maximum(np.floor(q.min(axis=0)).astype(int),0);hi=np.minimum(np.ceil(q.max(axis=0)).astype(int),size-1)
  if (hi<lo).any():continue
  yy,xx=np.mgrid[lo[1]:hi[1]+1,lo[0]:hi[0]+1];p=np.stack([xx+.5,yy+.5],axis=-1);m=np.column_stack([q[1]-q[0],q[2]-q[0]])
  if abs(np.linalg.det(m))<1e-8:continue
  b=(p-q[0])@np.linalg.inv(m).T;a,c=b[:,:,0],b[:,:,1];inside=(a>=0)&(c>=0)&(a+c<=1);pos=world[0]+a[:,:,None]*(world[1]-world[0])+c[:,:,None]*(world[2]-world[0]);callback(yy[inside],xx[inside],pos[inside])
for o in low:
 if 'fluted headlamp lens'in o.name:
  cx=sum(v.co.x for v in o.data.vertices)/len(o.data.vertices);cz=1.82
  def apply(y,x,p):
   u=np.clip((.5-(p[:,0]-cx)/.19)*(sw-1),0,sw-1);v=np.clip((.5+(p[:,2]-cz)/.19)*(sh-1),0,sh-1);i=u.astype(int);j=v.astype(int);sample=photo[j,i,:3];data['BaseColor'][y,x,:3]=sample*.88;data['Roughness'][y,x,:3]=.23;data['Metallic'][y,x,:3]=.08;data['Coat'][y,x,:3]=.30
  footprint(o,apply)
 elif 'amber molded lens'in o.name:
  cx=sum(v.co.x for v in o.data.vertices)/len(o.data.vertices)
  def apply(y,x,p):
   rr=np.sqrt((p[:,0]-cx)**2+(p[:,2]-1.978)**2)/.080;variation=(.97-.14*rr**8+.018*np.cos(rr*math.tau*28));data['BaseColor'][y,x,:3]=np.array([.53,.11,.004])*variation[:,None];data['Roughness'][y,x,:3]=.24;data['Metallic'][y,x,:3]=0;data['Coat'][y,x,:3]=.35
  footprint(o,apply)
for key,im in images.items():
 im.pixels.foreach_set(data[key].ravel());im.filepath_raw=str(O/'PBR_Source'/('M1134_R19_Details_'+key+'.png'));im.file_format='PNG';pack_current(im)
for key in ['BaseColor','Normal']:
 im=images[key];im.filepath_raw=str(O/'CS2_Import'/('M1134_R19_Details_'+key+'.png'));pack_current(im)
mask=np.stack([data['Metallic'][:,:,0],data['Coat'][:,:,0],np.zeros((size,size)),1-data['Roughness'][:,:,0]],axis=-1).astype(np.float32)
im=bpy.data.images.get('M1134_R19_Details_MaskMap')or bpy.data.images.new('M1134_R19_Details_MaskMap',width=size,height=size);im.use_fake_user=True;im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(mask.ravel());im.file_format='PNG';im.filepath_raw=str(O/'CS2_Import/M1134_R19_Details_MaskMap.png');pack_current(im)
(O/'SURFACE_REPAIR.json').write_text(json.dumps({'matching_source_normal_rebakes':[x[0]for x in groups],'opaque_lens_source':'Work/Local_Optical_Source.blend','source_contains_true_glass_and_metal_reflector':True,'actual_export_transparency':False,'daylight_emission':0,'pintle_top_z_m':2.589,'atlas_only_affected_triangles_updated':True},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
