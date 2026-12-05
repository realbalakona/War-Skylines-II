from pathlib import Path
import json,shutil,hashlib
import numpy as np
from PIL import Image,ImageOps
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild';D=O/'CS2_Import';P=O/'PBR_Source';bindings=json.loads((O/'MATERIAL_BINDINGS.json').read_text());stems={b['maps'].removesuffix('_*')for b in bindings}|{'M1134_R20_Inherited_LOD1','M1134_R20_Inherited_LOD2'};report=[]
old=json.loads((O/'NATIVE_TEXTURE_VALIDATION.json').read_text())if(O/'NATIVE_TEXTURE_VALIDATION.json').exists()else[];previous={r['set']:r.get('output_sha256',{})for r in old}
for stem in sorted(stems):
 maps={}
 for key in ['BaseColor','Normal','Roughness','Metallic','Coat','ControlMask','Emissive','MaskMap']:
  f=D/(stem+'_'+key+'.png')
  if f.exists():
   target=P/f.name
   digest=hashlib.sha256(f.read_bytes()).hexdigest()
   if not target.exists()or digest!=previous.get(stem,{}).get(key):shutil.copy2(f,target)
   maps[key]=Image.open(target).copy()
 bc=maps['BaseColor'];target=4096 if max(bc.size)>2048 else 2048 if max(bc.size)>64 else 64
 source_size=list(bc.size);size=(target,target)
 for key in ['BaseColor','Normal','Roughness','Metallic','Coat']:
  if key not in maps:continue
  im=maps[key].convert('RGBA'if key in ['BaseColor','Normal']else'L')
  if im.size!=size:
   im=im.resize(size,Image.Resampling.LANCZOS)
   if key=='Normal':
    a=np.asarray(im,dtype=np.float32);v=a[:,:,:3]/127.5-1;v/=np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),.001);a[:,:,:3]=(v+1)*127.5;im=Image.fromarray(np.clip(a,0,255).astype('uint8'),'RGBA')
  maps[key]=im;im.save(D/(stem+'_'+key+'.png'))
 rough=maps['Roughness'].convert('L');metal=maps['Metallic'].convert('L');coat=maps['Coat'].convert('L')if'Coat'in maps else maps['MaskMap'].getchannel('G').resize(size,Image.Resampling.LANCZOS)
 packed=Image.merge('RGBA',(metal,coat,Image.new('L',size,0),ImageOps.invert(rough)));packed.save(D/(stem+'_MaskMap.png'));Image.new('RGBA',size,(0,0,0,255)).save(D/(stem+'_ControlMask.png'));Image.new('RGB',size,0).save(D/(stem+'_Emissive.png'))
 a=np.asarray(packed);assert np.array_equal(a[:,:,0],np.asarray(metal));assert np.array_equal(a[:,:,3],255-np.asarray(rough))
 for key in ['BaseColor','Normal','MaskMap','ControlMask','Emissive']:assert Image.open(D/(stem+'_'+key+'.png')).size==size
 report.append({'set':stem,'PBR_source_basecolor_size':source_size,'native_all_maps_size':list(size),'mask_RGBA':'metallic, coat, unused, glossiness','byte_packing_verified':True,'daylight_emission':0,'output_sha256':{key:hashlib.sha256((D/(stem+'_'+key+'.png')).read_bytes()).hexdigest()for key in maps if(D/(stem+'_'+key+'.png')).exists()}})
(O/'NATIVE_TEXTURE_VALIDATION.json').write_text(json.dumps(report,indent=2));print('Native square texture sets verified',len(report))
