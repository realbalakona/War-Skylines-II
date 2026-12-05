from pathlib import Path
from PIL import Image
import numpy as np,json,shutil
R=Path(__file__).resolve().parents[1];A=R/'M1134_R24_Tube_Guide_Repair';O=R/'M1134_R25_Final';D=O/'CS2_Import';P=O/'PBR_Source'
for folder in ['CS2_Import','PBR_Source']:
 for f in(A/folder).glob('*.png'):shutil.copy2(f,O/folder/f.name)
for stem,color,metal in [('M1134_R25_Paint',(164,145,110),0),('M1134_R25_Steel',(60,65,60),89)]:
 for key,value in [('BaseColor',(*color,255)),('Normal',(128,128,255,255)),('Roughness',(166,166,166,255)),('Metallic',(metal,metal,metal,255)),('Coat',(0,0,0,255)),('AO',(255,255,255,255))]:Image.new('RGBA',(64,64),value).save(P/f'{stem}_{key}.png');shutil.copy2(P/f'{stem}_{key}.png',D/f'{stem}_{key}.png')
records=[]
for base in D.glob('*_BaseColor.png'):
 stem=base.name.removesuffix('_BaseColor.png');size=Image.open(base).size;oldmask=D/f'{stem}_MaskMap.png';old=np.array(Image.open(oldmask).convert('RGBA').resize(size,Image.Resampling.BILINEAR))if oldmask.exists()else np.zeros((*size[::-1],4),np.uint8)
 def channel(key,fallback):
  path=D/f'{stem}_{key}.png'
  if not path.exists():path=P/f'{stem}_{key}.png'
  return np.array(Image.open(path).convert('L').resize(size,Image.Resampling.BILINEAR))if path.exists()else fallback
 mt=channel('Metallic',old[:,:,0]);ct=channel('Coat',old[:,:,1]);rr=channel('Roughness',255-old[:,:,3]);packed=np.stack([mt,ct,np.zeros_like(mt),255-rr],axis=-1);Image.fromarray(packed).save(oldmask)
 for key in ['BaseColor','Normal']:
  f=D/f'{stem}_{key}.png';im=Image.open(f).convert('RGBA');im=im.resize(size,Image.Resampling.BILINEAR)if im.size!=size else im
  if key=='Normal':im.putalpha(255)
  im.save(f)
 for key,value in [('ControlMask',(0,0,0,255)),('Emissive',(0,0,0,255))]:
  f=D/f'{stem}_{key}.png'
  if f.exists():Image.open(f).convert('RGBA').resize(size,Image.Resampling.NEAREST).save(f)
  else:Image.new('RGBA',size,value).save(f)
 actual=np.array(Image.open(oldmask));assert np.array_equal(actual,packed);records.append({'stem':stem,'size':size,'RGBA8':True,'mask_verified_pixelwise':True})
(O/'TEXTURE_VALIDATION.json').write_text(json.dumps({'source':'https://github.com/Macwelshman/MW-CS2-PBR-Material#exporting-a-cs2-texture-set','checked':'2026-11-17','official_wiki':'HTTP401; direct official-document verification unavailable','channels':{'MaskMap':'R metallic G coat B zero A 1-roughness','ControlMask':'RGB color masks A snow removal','Normal':'OpenGL +Y, linear','Emissive':'RGB emission, A solid'},'sets':records},indent=2));print('Native channel packing decoded and checked',len(records))
