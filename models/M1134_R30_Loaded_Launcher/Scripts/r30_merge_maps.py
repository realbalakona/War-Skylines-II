"""Merge only loaded-end pixels into proven unused UV space; preserve other pixels."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
import numpy as np,json
R=next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1]);O=R/'M1134_R30_Loaded_Launcher'
uv=json.loads((O/'Work/UV_OCCUPANCY.json').read_text());regions={'Body':json.loads((O/'Work/CAP_ATLAS_REGIONS.json').read_text())}
for group,wanted in [('LOD1',48),('LOD2',24)]:
 im=Image.new('L',(1024,1024));d=ImageDraw.Draw(im)
 for t in uv[group]:d.polygon([(p[0]*1024,(1-p[1])*1024)for p in t],fill=255)
 a=np.asarray(im.filter(ImageFilter.MaxFilter(7)))>0;rects=[]
 for _ in range(2):
  found=None
  for w in range(wanted,7,-1):
   integ=np.pad(a.astype(int),((1,0),(1,0))).cumsum(0).cumsum(1);s=integ[w:,w:]-integ[:-w,w:]-integ[w:,:-w]+integ[:-w,:-w];ys,xs=np.where(s==0)
   if len(xs):found=[int(xs[0]),int(ys[0]),w,w];break
  assert found,(group,'no unused square');x,y,w,h=found;a[y:y+h,x:x+w]=1;rects.append(found)
 regions[group]=rects
keys=['BaseColor','Normal','Roughness','Metallic','Coat','AO'];evidence={}
for side in ['Front','Rear']:
 for key in keys:
  p=O/'PBR_Source'/f'M1134_R29_Loaded{side}_{key}.png';im=Image.open(p).convert('RGBA');a=np.asarray(im)
  if key=='Normal':assert a[:,:,:3].std(axis=(0,1)).max()>5,(side,'empty normal bake')
  if key=='BaseColor':assert np.min(a[:,:,1])<100,(side,'no source hits')
  # Retain these real, local bakes separately as editable source maps.
  im.save(O/'PBR_Source'/f'TOW_Loaded_{side}_{key}.png')
for group,rects in regions.items():
 for folder in ['PBR_Source','CS2_Import']:
  for key in keys:
   p=O/folder/f'M1134_R30_{group}_{key}.png';im=Image.open(p).convert('RGBA');before=np.asarray(im).copy();size=im.width
   for side,rect in zip(['Front','Rear'],rects):
    x,y,w,h=[round(v*size/1024)for v in rect];tile=Image.open(O/'PBR_Source'/f'TOW_Loaded_{side}_{key}.png').convert('RGBA').resize((w,h),Image.Resampling.LANCZOS)
    if key=='Normal':
     a=np.asarray(tile).astype(np.float32);n=a[:,:,:3]/127.5-1;n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),1e-6);a[:,:,:3]=(n+1)*127.5;tile=Image.fromarray(np.uint8(np.clip(a,0,255)))
    im.paste(tile,(x,y))
   im.save(p);after=np.asarray(im);mask=np.zeros(before.shape[:2],bool)
   for rect in rects:
    x,y,w,h=[round(v*size/1024)for v in rect];mask[y:y+h,x:x+w]=1
   assert np.array_equal(before[~mask],after[~mask]),(group,key,'unrelated texture changed')
   evidence[f'{folder}/{group}/{key}']={'size':size,'unrelated_pixels_unchanged':True}
  size=Image.open(O/folder/f'M1134_R30_{group}_Roughness.png').width
  rough=np.asarray(Image.open(O/folder/f'M1134_R30_{group}_Roughness.png').convert('RGBA'));metal=np.asarray(Image.open(O/folder/f'M1134_R30_{group}_Metallic.png').convert('RGBA'));coat=np.asarray(Image.open(O/folder/f'M1134_R30_{group}_Coat.png').convert('RGBA'))
  if folder=='CS2_Import':
   mask=np.zeros((size,size,4),np.uint8);mask[:,:,0]=metal[:,:,0];mask[:,:,1]=coat[:,:,0];mask[:,:,3]=255-rough[:,:,0];Image.fromarray(mask).save(O/folder/f'M1134_R30_{group}_MaskMap.png')
(O/'ATLAS_REGIONS.json').write_text(json.dumps(regions,indent=2));(O/'TEXTURE_EDIT_VALIDATION.json').write_text(json.dumps(evidence,indent=2));print(regions)
