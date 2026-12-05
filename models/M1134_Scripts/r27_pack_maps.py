from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np,json,shutil,hashlib,sys
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';P=O/'PBR_Source';D=O/'CS2_Import';records={}
for group in (['Body','Fittings','Wheels']if '--base-only'in sys.argv else['Body','Fittings','Wheels','Wheels_LOD1','Wheels_LOD2']):
 stem='M1134_R27_'+group;ims={key:Image.open(P/f'{stem}_{key}.png').convert('RGBA')for key in ['BaseColor','Normal','Roughness','Metallic','Coat','AO']};size=ims['BaseColor'].size;assert size[0]==size[1]and all(i.size==size for i in ims.values());w,h=size
 for key in ['BaseColor','Normal','Roughness','Metallic','Coat']:shutil.copy2(P/f'{stem}_{key}.png',D/f'{stem}_{key}.png')
 mask=np.zeros((h,w,4),np.uint8);mask[:,:,0]=np.asarray(ims['Metallic'])[:,:,0];mask[:,:,1]=np.asarray(ims['Coat'])[:,:,0];mask[:,:,3]=255-np.asarray(ims['Roughness'])[:,:,0];Image.fromarray(mask).save(D/f'{stem}_MaskMap.png')
 control=np.zeros_like(mask);Image.fromarray(control).save(D/f'{stem}_ControlMask.png');black=control.copy();black[:,:,3]=255;Image.fromarray(black).save(D/f'{stem}_Emissive.png')
 checked=np.array(Image.open(D/f'{stem}_MaskMap.png'));assert np.array_equal(checked,mask)
 records[group]={'size':list(size),'channels':{key:{'min':np.asarray(im)[:,:,:3].min(axis=(0,1)).tolist(),'max':np.asarray(im)[:,:,:3].max(axis=(0,1)).tolist(),'std':np.asarray(im)[:,:,:3].std(axis=(0,1)).tolist()}for key,im in ims.items()},'native_mask_byte_roundtrip':True,'control':'zero recolor masks, zero snow removal','emission':'black RGB; daylight nonemissive','AO':'actual local-source bake kept separate'}
 # Real map previews, no contrast enhancement.
 sheet=Image.new('RGB',(1800,650),(235,235,235));draw=ImageDraw.Draw(sheet)
 for i,key in enumerate(['BaseColor','Normal','Roughness']):
  image=ims[key].convert('RGB');image.thumbnail((580,580));sheet.paste(image,(i*600+(600-image.width)//2,45));draw.text((i*600+20,15),f'{group} {key} — actual map',fill=(20,20,20))
 sheet.save(O/'Renders'/f'{group}_ActualMaps.jpg',quality=95)
(O/'TEXTURE_VALIDATION.json').write_text(json.dumps(records,indent=2));print(len(records),'native channel sets checked')
