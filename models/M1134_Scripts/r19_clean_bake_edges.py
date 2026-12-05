import bpy,ast,json,math
import numpy as np
from pathlib import Path
def pack_current(im):
 im.update();im.save();encoded=Path(im.filepath_raw).read_bytes();im.pack(data=encoded,data_len=len(encoded))
R=Path(__file__).resolve().parents[1];O=R/'M1134_R19_Focused_Rebuild';bpy.ops.wm.open_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
mat=bpy.data.materials['M1134_R19_Details'];images={n.label:n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE'and n.label};size=images['Normal'].size[0];data={k:np.array(v.pixels[:],np.float32).reshape(size,size,4)for k,v in images.items()}
t=ast.parse((R/'Scripts/r19_finish_surfaces.py').read_text());exec(compile(ast.Module(body=[n for n in t.body if isinstance(n,ast.FunctionDef)and n.name=='footprint'],type_ignores=[]),'uv_mask','exec'))
names=json.loads((O/'BUILD_AUDIT.json').read_text())['new_low_objects']
def srgb(a):return np.where(a<=.0031308,12.92*a,1.055*np.maximum(a,0)**(1/2.4)-.055)
for name in names:
 o=bpy.data.objects[name]
 if any(p in name for p in ['fluted headlamp lens','rounded heat shield']):continue
 if 'amber molded lens'in name:
  cx=sum(v.co.x for v in o.data.vertices)/len(o.data.vertices)
  def apply_amber(y,x,p):
   rr=np.sqrt((p[:,0]-cx)**2+(p[:,2]-1.978)**2)/.08;v=.97-.14*rr**8+.018*np.cos(rr*math.tau*28);data['BaseColor'][y,x,:3]=srgb(np.array([.53,.11,.004])*v[:,None]);data['Roughness'][y,x,:3]=.24;data['Metallic'][y,x,:3]=0;data['Coat'][y,x,:3]=.35
  footprint(o,apply_amber);continue
 if any(p in name for p in ['stock','pistol grip','carrying handle']):c=(.019,.022,.018);rough=.77;metal=0;coat=0
 elif name.startswith('M240B')and o.get('group')=='R19 M240B':c=(.055,.064,.056);rough=.46;metal=.52;coat=0
 elif 'apertures'in name:c=(.008,.010,.009);rough=.78;metal=0;coat=0
 elif 'indicator shell'in name:c=(.21,.164,.09);rough=.60;metal=0;coat=0
 else:c=(.37,.285,.155);rough=.64;metal=0;coat=0
 def apply(y,x,p):
  data['BaseColor'][y,x,:3]=srgb(np.array(c));data['Roughness'][y,x,:3]=rough;data['Metallic'][y,x,:3]=metal;data['Coat'][y,x,:3]=coat
 footprint(o,apply)
# Rebuild mask packing from these corrected scalar regions.
for key,im in images.items():
 im.pixels.foreach_set(data[key].ravel());im.filepath_raw=str(O/'PBR_Source'/('M1134_R19_Details_'+key+'.png'));im.file_format='PNG';pack_current(im)
for key in ['BaseColor','Normal']:
 im=images[key];im.filepath_raw=str(O/'CS2_Import'/('M1134_R19_Details_'+key+'.png'));pack_current(im)
mask=np.stack([data['Metallic'][:,:,0],data['Coat'][:,:,0],np.zeros((size,size)),1-data['Roughness'][:,:,0]],axis=-1).astype(np.float32)
prior=bpy.data.images.get('M1134_R19_Details_MaskMap')
if prior:bpy.data.images.remove(prior)
im=bpy.data.images.new('M1134_R19_Details_MaskMap',width=size,height=size,alpha=True);im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(mask.ravel());im.filepath_raw=str(O/'CS2_Import/M1134_R19_Details_MaskMap.png');im.file_format='PNG';pack_current(im);im.use_fake_user=True
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R19_EDITABLE.blend'))
