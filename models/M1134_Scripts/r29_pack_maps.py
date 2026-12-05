from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np,json,shutil
R=Path(__file__).resolve().parents[1];O=R/'M1134_R29_Accuracy_Restoration';P=O/'PBR_Source';D=O/'CS2_Import';records={}
for group in['Body','Fittings','Wheels','LOD1','LOD2']:
 stem='M1134_R29_'+group;ims={k:Image.open(P/f'{stem}_{k}.png').convert('RGBA')for k in['BaseColor','Normal','Roughness','Metallic','Coat','AO']};source_size=ims['BaseColor'].size;size=512 if group=='LOD2'else source_size[0]
 ims={k:im.resize((size,size),Image.Resampling.LANCZOS)if im.width!=size else im for k,im in ims.items()}
 # Renormalize only downsampled normals, preserving their documented +Y convention.
 if size!=source_size[0]:
  a=np.array(ims['Normal']).astype(np.float32);n=a[:,:,:3]/127.5-1;n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-7);a[:,:,:3]=(n+1)*127.5;ims['Normal']=Image.fromarray(np.uint8(np.clip(a,0,255)))
 for k,im in ims.items():im.save(D/f'{stem}_{k}.png')
 mask=np.zeros((size,size,4),np.uint8);mask[:,:,0]=np.array(ims['Metallic'])[:,:,0];mask[:,:,1]=np.array(ims['Coat'])[:,:,0];mask[:,:,3]=255-np.array(ims['Roughness'])[:,:,0];Image.fromarray(mask).save(D/f'{stem}_MaskMap.png');control=np.zeros_like(mask);Image.fromarray(control).save(D/f'{stem}_ControlMask.png');em=control.copy();em[:,:,3]=255;Image.fromarray(em).save(D/f'{stem}_Emissive.png');assert np.array_equal(np.array(Image.open(D/f'{stem}_MaskMap.png')),mask)
 records[group]={'PBR_source_resolution':source_size,'native_resolution':[size,size],'mask_RGBA':['Metallic','Coat','0','1-Roughness'],'control_RGBA':['0 recolor1','0 recolor2','0 recolor3','0 snow removal'],'emissive':'black, nonemissive daylight','base_alpha':255,'AO':'separate; no arbitrary mask channel','normal':'tangent OpenGL +Y, Non-Color','profile_status':'prepared opaque metallic/coat/gloss map contract, not certified for CS2 vehicle shader'}
 sheet=Image.new('RGB',(1800,650),(235,235,235));d=ImageDraw.Draw(sheet)
 for i,k in enumerate(['BaseColor','Normal','Roughness']):
  im=Image.open(P/f'{stem}_{k}.png').convert('RGB');im.thumbnail((580,580));sheet.paste(im,(i*600+(600-im.width)//2,50));d.text((i*600+20,15),group+' '+k,fill=(15,15,15))
 sheet.save(O/'Renders'/f'{group}_ActualMaps.jpg',quality=94)
(O/'TEXTURE_VALIDATION.json').write_text(json.dumps(records,indent=2));print('R28_FIVE_MAP_SETS_PACKED')
