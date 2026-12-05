import bpy,json,math,re,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';D=O/'CS2_Import';P=O/'PBR_Source'
bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));s=bpy.context.scene
parts=[o for o in s.objects if o.type=='MESH'and not o.get('high_detail_source')]
def stats(parts):
 dg=bpy.context.evaluated_depsgraph_get();count=0;vertices=0;points=[];groups={};bad=0
 for o in parts:
  e=o.evaluated_get(dg);me=e.to_mesh();me.calc_loop_triangles();n=len(me.loop_triangles);count+=n;vertices+=len(me.vertices);bad+=sum(t.area<1e-11 for t in me.loop_triangles);groups[o.get('group','Other')]=groups.get(o.get('group','Other'),0)+n;points.extend(o.matrix_world@v.co for v in me.vertices);e.to_mesh_clear()
 lo=[min(p[i]for p in points)for i in range(3)];hi=[max(p[i]for p in points)for i in range(3)]
 return {'triangles':count,'vertices':vertices,'degenerate_triangles':bad,'groups':groups,'bounds_min_m':lo,'bounds_max_m':hi,'dimensions_m':[hi[i]-lo[i]for i in range(3)],'materials':len({slot.material.name for o in parts for slot in o.material_slots if slot.material})}
def source_image(socket):
 if not socket.is_linked:return None
 n=socket.links[0].from_node
 if n.type=='TEX_IMAGE':return n.image
 if n.type=='NORMAL_MAP':return source_image(n.inputs['Color'])
 return None
def create_image(name,arr,color):
 h,w=arr.shape[:2];im=bpy.data.images.new(name,width=w,height=h,alpha=True);im.colorspace_settings.name='sRGB'if color else'Non-Color';arr=arr.astype(np.float32).copy()
 if color:arr[:,:,:3]=np.where(arr[:,:,:3]<=.0031308,12.92*arr[:,:,:3],1.055*np.maximum(arr[:,:,:3],0)**(1/2.4)-.055)
 im.pixels.foreach_set(arr.ravel());return im
def const_image(name,c,color=True):
 a=np.ones((1,1,4),np.float32);a[0,0,:len(c)]=c;return create_image(name,a,color)
def write(im,path):
 im.update();im.filepath_raw=str(path);im.file_format='PNG';im.save();encoded=path.read_bytes();im.pack(data=encoded,data_len=len(encoded));return im
def channels(im):
 w,h=im.size;arr=np.empty(w*h*4,np.float32);im.pixels.foreach_get(arr);arr=arr.reshape(h,w,4);return arr[::max(1,h//2048),::max(1,w//1024)].copy()
used=list({slot.material.name:slot.material for o in parts for slot in o.material_slots if slot.material}.values());converted={};cache={};bindings=[]
for index,m in enumerate(used):
 if m.name=='M1134_R20_Details':
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE'and n.image and n.label in ['BaseColor','Normal','Roughness','Metallic','Coat']:write(n.image,D/('M1134_R20_Details_'+n.label+'.png'))
  ims={n.label:n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE'and n.label}
  r=channels(ims['Roughness'])[:,:,0];mt=channels(ims['Metallic'])[:,:,0];ct=channels(ims['Coat'])[:,:,0]
  packed=np.stack([mt,ct,np.zeros_like(mt),1-r],axis=-1);write(create_image('M1134_R20_Details_MaskMap',packed,False),D/'M1134_R20_Details_MaskMap.png')
  for suffix in ['ControlMask','Emissive']:write(const_image('M1134_R20_Details_'+suffix,(0,0,0,1),False),D/('M1134_R20_Details_'+suffix+'.png'))
  converted[m.name]=m;bindings.append({'material':m.name,'maps':'M1134_R20_Details_*','profile':'opaque metallic/coat/gloss','UV':'UV0_CS2'});continue
 if not m.use_nodes:continue
 bs=m.node_tree.nodes.get('Principled BSDF')
 if not bs:continue
 bc=source_image(bs.inputs['Base Color']);normal=source_image(bs.inputs['Normal']);mask=next((n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE'and n.image and 'MaskMap'in n.image.name),None)
 roughim=source_image(bs.inputs['Roughness']);metalim=source_image(bs.inputs['Metallic']);rough=bs.inputs['Roughness'].default_value;metal=bs.inputs['Metallic'].default_value;coat=bs.inputs['Coat Weight'].default_value
 coatim=source_image(bs.inputs['Coat Weight'])
 roughlinked=bs.inputs['Roughness'].is_linked;metallinked=bs.inputs['Metallic'].is_linked
 key=(bc.as_pointer()if bc else tuple(bs.inputs['Base Color'].default_value),normal.as_pointer()if normal else None,mask.as_pointer()if mask else None,roughim.as_pointer()if roughim else None,metalim.as_pointer()if metalim else None,roughlinked,metallinked,rough,metal,coat)
 if key in cache:converted[m.name]=cache[key];continue
 stem='M1134_R20_Surface_'+str(index).zfill(2)
 raw=channels(mask)if mask else None
 if not bc:bc=const_image(stem+'_BaseColor',tuple(bs.inputs['Base Color'].default_value),True)
 if not normal:normal=const_image(stem+'_Normal',(.5,.5,1,1),False)
 bc=write(bc,D/(stem+'_BaseColor.png'));normal=write(normal,D/(stem+'_Normal.png'))
 if roughim:rdata=channels(roughim)[:,:,0]
 elif raw is not None and roughlinked:rdata=1-raw[:,:,3]
 else:rdata=np.array([[rough]],np.float32)
 if metalim:mdata=channels(metalim)[:,:,0]
 elif raw is not None and metallinked:mdata=raw[:,:,0]
 else:mdata=np.array([[metal]],np.float32)
 h=max(rdata.shape[0],mdata.shape[0]);w=max(rdata.shape[1],mdata.shape[1]);rdata=np.broadcast_to(rdata,(h,w));mdata=np.broadcast_to(mdata,(h,w))
 rr=np.ones((h,w,4),np.float32);rr[:,:,:3]=rdata[:,:,None];mm=rr.copy();mm[:,:,:3]=mdata[:,:,None]
 rgh=write(create_image(stem+'_Roughness',rr,False),P/(stem+'_Roughness.png'));met=write(create_image(stem+'_Metallic',mm,False),P/(stem+'_Metallic.png'))
 write(rgh,D/(stem+'_Roughness.png'));write(met,D/(stem+'_Metallic.png'))
 cdata=np.broadcast_to(channels(coatim)[:,:,0],(h,w))if coatim else np.full_like(mdata,coat);packed=np.stack([mdata,cdata,np.zeros_like(mdata),1-rdata],axis=-1);write(create_image(stem+'_MaskMap',packed,False),D/(stem+'_MaskMap.png'))
 for suffix in ['ControlMask','Emissive']:write(const_image(stem+'_'+suffix,(0,0,0,1),False),D/(stem+'_'+suffix+'.png'))
 c=bpy.data.materials.new(stem);c.use_nodes=True;n=c.node_tree.nodes;l=c.node_tree.links;p=n.get('Principled BSDF');p.inputs['Coat Weight'].default_value=coat;p.inputs['Emission Strength'].default_value=0
 for im,socket in [(bc,'Base Color'),(normal,'Normal'),(rgh,'Roughness'),(met,'Metallic')]:
  tex=n.new('ShaderNodeTexImage');tex.image=im;tex.label=socket
  if socket=='Normal':nm=n.new('ShaderNodeNormalMap');nm.uv_map='UV0_CS2';l.new(tex.outputs['Color'],nm.inputs['Color']);l.new(nm.outputs['Normal'],p.inputs[socket])
  else:l.new(tex.outputs['Color'],p.inputs[socket])
 converted[m.name]=c;cache[key]=c;bindings.append({'material':stem,'source_material':m.name,'maps':stem+'_*','roughness_resolution':[w,h],'profile':'opaque metallic/coat/gloss','UV':'UV0_CS2'})
for o in parts:
 for slot in o.material_slots:
  if slot.material and slot.material.name in converted:slot.material=converted[slot.material.name]
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R20_EDITABLE.blend'));pre=stats(parts);assert pre['triangles']<=7000
def select(parts):
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.hide_set(False);o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0]
select(parts)
for o in parts:
 if not any(m.type=='TRIANGULATE'for m in o.modifiers):o.modifiers.new('Export triangulation','TRIANGULATE')
bpy.ops.export_scene.fbx(filepath=str(D/'M1134_R20_LOD0.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',path_mode='RELATIVE',embed_textures=False,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,use_custom_props=True)
bpy.ops.export_scene.gltf(filepath=str(O/'M1134_R20_LOD0.glb'),export_format='GLB',use_selection=True,export_tangents=True,export_apply=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/'M1134_R20_LOD0.fbx'));imported=[o for o in bpy.context.scene.objects if o.type=='MESH'];post=stats(imported);assert post['triangles']==pre['triangles'];assert max(abs(a-b)for a,b in zip(pre['dimensions_m'],post['dimensions_m']))<.0001
matcheck=[]
for m in {slot.material.name:slot.material for o in imported for slot in o.material_slots if slot.material}.values():
 bs=m.node_tree.nodes.get('Principled BSDF');fields={}
 for name in ['Base Color','Normal','Roughness','Metallic']:
  im=source_image(bs.inputs[name]);loaded=bool(im and len(im.pixels)>0);fields[name]={'texture':im.name if im else None,'resolved':loaded,'constant':str(bs.inputs[name].default_value)if not im else None}
 matcheck.append({'material':m.name,'inputs':fields})
assert all(a['inputs']['Base Color']['resolved']and a['inputs']['Normal']['resolved']for a in matcheck)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'))
(O/'FBX_VALIDATION.json').write_text(json.dumps({'before':pre,'after':post,'material_checks':matcheck,'CS2_import_tested':False,'daylight_emission_disabled':True},indent=2));(O/'MATERIAL_BINDINGS.json').write_text(json.dumps(bindings,indent=2));print('FBX verified',post,flush=True)
