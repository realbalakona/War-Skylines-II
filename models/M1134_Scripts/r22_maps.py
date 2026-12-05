from pathlib import Path
from PIL import Image
import numpy as np,json,hashlib,shutil
R=Path(__file__).resolve().parents[1];O=R/'M1134_R22_Exterior_Audit';P=O/'PBR_Source';D=O/'CS2_Import'
mapping=json.loads((O/'BODY_BAKE_MAPPING.json').read_text());delta=Image.open(O/'Work/BODY_DETAIL_DELTA.png').convert('RGB');out={}
for material,info in mapping['materials'].items():
 src=Image.open(P/info['source_normal']).convert('RGB');w,h=src.size;dn=delta.resize((w,h),Image.Resampling.BICUBIC);result=np.asarray(src).copy()
 for y in range(0,h,128):
  box=(0,y,w,min(h,y+128));a=np.asarray(src.crop(box)).astype(np.float32)/127.5-1;b=np.asarray(dn.crop(box)).astype(np.float32)/127.5-1;mask=((abs(b[:,:,0])>.012)|(abs(b[:,:,1])>.012)|(b[:,:,2]<.98))&(b[:,:,2]>.20);t=a.copy();t[:,:,2]+=1;u=b*np.array([-1,-1,1],np.float32);r=t*(np.sum(t*u,axis=-1)/np.maximum(t[:,:,2],.001))[:,:,None]-u;r/=np.maximum(np.linalg.norm(r,axis=-1)[:,:,None],1e-6);values=np.clip((r+1)*127.5,0,255).round().astype('uint8');result[y:y+values.shape[0]][mask]=values[mask]
 path=P/info['new_normal'];Image.fromarray(result).save(path);out[material]={'source':info['source_normal'],'composed':path.name,'resolution':[w,h]}
 # Native copy matches the inherited square material inputs.
 n=Image.open(path).resize((4096,4096),Image.Resampling.LANCZOS);a=np.asarray(n).astype(np.float32)/127.5-1;a/=np.maximum(np.linalg.norm(a,axis=-1)[:,:,None],1e-6);Image.fromarray(np.clip((a+1)*127.5,0,255).round().astype('uint8')).save(D/path.name)
stem='M1134_R22_Details'
for key in ['BaseColor','Normal','Roughness','Metallic','Coat','AO']:shutil.copy2(P/(stem+'_'+key+'.png'),D/(stem+'_'+key+'.png'))
metal=np.array(Image.open(P/(stem+'_Metallic.png')).convert('L'));coat=np.array(Image.open(P/(stem+'_Coat.png')).convert('L'));rough=np.array(Image.open(P/(stem+'_Roughness.png')).convert('L'));Image.fromarray(np.stack([metal,coat,np.zeros_like(metal),255-rough],axis=-1),'RGBA').save(D/(stem+'_MaskMap.png'));Image.new('RGBA',(2048,2048),(0,0,0,255)).save(D/(stem+'_ControlMask.png'));Image.new('RGB',(2048,2048),(0,0,0)).save(D/(stem+'_Emissive.png'))
(O/'MAP_VALIDATION.json').write_text(json.dumps({'body_normals':out,'composition':'Reoriented normal mapping, original pixels retained outside modeled relief','new_atlas':[2048,2048],'mask_channels':['metallic','coat','unused=0','gloss=1-roughness'],'new_paid_operations':0},indent=2));print('R22 body detail normals composed; native masks prepared')
