from pathlib import Path
from PIL import Image
import numpy as np,json,shutil
R=Path(__file__).resolve().parents[1];O=R/'M1134_R26_Defect_Repair';D=O/'CS2_Import';P=O/'PBR_Source'
for stem in ['M1134_R26_CleanPaint','M1134_R26_Hull']:
 size=Image.open(D/f'{stem}_BaseColor.png').size
 # Preserve the sampled R25 desert-paint value in encoded sRGB PNG bytes.
 Image.new('RGBA',size,(173,155,115,255)).save(D/f'{stem}_BaseColor.png')
 rough=np.array(Image.open(D/f'{stem}_Roughness.png').convert('L'));metal=np.array(Image.open(D/f'{stem}_Metallic.png').convert('L'));z=np.zeros_like(metal)
 Image.fromarray(np.stack([metal,z,z,255-rough],axis=-1)).save(D/f'{stem}_MaskMap.png')
 for key,value in [('ControlMask',(0,0,0,255)),('Emissive',(0,0,0,255))]:Image.new('RGBA',size,value).save(D/f'{stem}_{key}.png')
 for key in ['BaseColor','Normal','Roughness','Metallic','MaskMap','ControlMask','Emissive']:
  f=D/f'{stem}_{key}.png';Image.open(f).convert('RGBA').save(f)
checks=[]
for f in D.glob('*_BaseColor.png'):
 stem=f.name.removesuffix('_BaseColor.png');size=Image.open(f).size
 for key in ['BaseColor','Normal','MaskMap','ControlMask','Emissive']:
  im=Image.open(D/f'{stem}_{key}.png');assert im.size==size and im.mode=='RGBA',(stem,key,im.size,im.mode)
 mask=np.array(Image.open(D/f'{stem}_MaskMap.png'));assert not mask[:,:,2].any()
 shutil.copy2(f,P/f.name);shutil.copy2(D/f'{stem}_Normal.png',P/f'{stem}_Normal.png')
 for key,a in [('Metallic',mask[:,:,0]),('Coat',mask[:,:,1]),('Roughness',255-mask[:,:,3])]:Image.fromarray(a).save(P/f'{stem}_{key}.png')
 Image.new('L',size,255).save(P/f'{stem}_AO.png');checks.append({'material':stem,'size':size,'mask_blue_zero':True,'AO':'white unbaked fallback'})
(O/'TEXTURE_CHECKS.json').write_text(json.dumps(checks,indent=2))
