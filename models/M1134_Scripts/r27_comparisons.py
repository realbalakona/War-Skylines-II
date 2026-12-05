from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import json
R=Path(__file__).resolve().parents[1];O=R/'M1134_R27_Photo_Correction';D=O/'Renders';F=O/'Comparisons';F.mkdir(exist_ok=True);font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',25);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',20);title=ImageFont.truetype('C:/Windows/Fonts/seguisb.ttf',34)
def fit(path,w,h):
 im=Image.open(path).convert('RGB');im.thumbnail((w,h),Image.Resampling.LANCZOS);return im
def pairs(name,views,gray=False):
 W=3000;cw=1500;rh=1160;im=Image.new('RGB',(W,100+rh*len(views)),(238,238,238));dr=ImageDraw.Draw(im);dr.text((28,20),name+' — same camera, lighting and exposure',font=title,fill='black')
 for j,(stem,label)in enumerate(views):
  for i,version in enumerate(['R26','R27']):
   path=D/f'{version}_{"Gray_"if gray else""}{stem}.png';pic=fit(path,cw,1100);x=i*cw;y=100+j*rh;im.paste(pic,(x+(cw-pic.width)//2,y+45));dr.text((x+24,y+8),version+' | '+label,font=font,fill='black')
 im.save(F/(name+'.jpg'),quality=94)
pairs('01_Overall_Before_After',[('FrontThreeQuarter','front three-quarter'),('RearThreeQuarter','rear three-quarter')]);pairs('02_Orthographic_Before_After',[('Front','front'),('Rear','rear'),('SideMinus','tool-board side'),('SidePlus','opposite side'),('Roof','roof')]);pairs('03_Main_Corrections',[('Smoke','smoke banks, front'),('SmokeRear','smoke banks, rear'),('Rack','rack and tool carrier'),('Wheel','wheel relief and tread')]);pairs('04_Fittings',[('Lights','front lighting'),('Cable','guide and cable return'),('Mirror','mirror'),('Ramp','rear ramp/carriers')]);pairs('05_Gray_Repair_Inspection',[('Shoulder','shoulder, no textures/AO'),('Nose','nose, no textures/AO'),('Rims','launcher rims, no textures/AO')],True)
im=Image.new('RGB',(3000,2350),(238,238,238));dr=ImageDraw.Draw(im);dr.text((25,15),'Normal-map comparison — identical final mesh/camera/light',font=title,fill='black')
for j,view in enumerate(['Wheel','Launcher']):
 for i,prefix in enumerate(['R27_NormalOff','R27']):
  pic=fit(D/f'{prefix}_{view}.png',1500,1100);im.paste(pic,(i*1500,100+j*1120));dr.text((i*1500+25,66+j*1120),view+(' | normals OFF'if i==0 else' | normals ON'),font=font,fill='black')
im.save(F/'06_Normal_On_Off.jpg',quality=95)
counts=[json.loads((O/'FBX_VALIDATION.json').read_text())[str(i)]['reimport']['triangles']for i in range(3)]
im=Image.new('RGB',(3000,880),(238,238,238));dr=ImageDraw.Draw(im);dr.text((20,12),'Matching LOD geometry/material view — Blender FBX reimports',font=title,fill='black')
for i in range(3):im.paste(fit(D/f'LOD{i}_Matched.png',1000,750),(i*1000,100));dr.text((i*1000+24,66),f'LOD{i} | {counts[i]:,} triangles',font=font,fill='black')
im.save(F/'07_LOD_Matching.jpg',quality=95)
im=Image.new('RGB',(1920,1300),(238,238,238));dr=ImageDraw.Draw(im);dr.text((24,12),'LOD screen-size checks — images shown at original pixel sizes',font=title,fill='black');y=90
for size in[600,320,160]:
 for i in range(3):
  pic=Image.open(D/f'LOD{i}_Screen{size}.png').convert('RGB');x=i*640+(640-size)//2;im.paste(pic,(x,y+35));dr.text((i*640+20,y),f'LOD{i} | {size}px canvas',font=small,fill='black')
 y+=size+60
im.save(F/'08_LOD_Screen_Sizes.png')
refs=R/'M1134_R22_Exterior_Audit/References';im=Image.new('RGB',(3000,2200),(238,238,238));dr=ImageDraw.Draw(im);dr.text((25,15),'Photo comparison — approximate lens/elevation, NOT calibrated',font=title,fill='black')
for j,num in enumerate(['033','032','003']):
 for i,path in enumerate([refs/f'PP_{num}.jpg',D/f'R27_PhotoAngle_PP{num}.png']):
  pic=fit(path,1470,650);x=i*1500;y=110+j*690;im.paste(pic,(x+(1500-pic.width)//2,y));dr.text((x+20,y-30),f'PP{num} | Hans-Hermann Buehling / Primeportal'if i==0 else'R27 | reference pose estimate',font=small,fill='black')
im.save(F/'09_Photo_Configuration_Comparison.jpg',quality=95)
im=Image.new('RGB',(2400,1800),(238,238,238));dr=ImageDraw.Draw(im)
for j,(name,label)in enumerate([('Front','Front'),('Rear','Rear'),('SideMinus','Tool-board side'),('SidePlus','Opposite side'),('Roof','Roof'),('FrontThreeQuarter','Three-quarter')]):
 x=(j%2)*1200;y=(j//2)*600;pic=fit(D/f'R27_{name}.png',1200,550);im.paste(pic,(x+(1200-pic.width)//2,y+40));dr.text((x+20,y+6),label,font=font,fill='black')
im.save(F/'10_Final_Exterior_Views.jpg',quality=95)
# Count evidence: number the distinct photographed groups, not inferred missiles.
pic=Image.open(O/'References/PP002_smoke_crop.png').convert('RGB');dr=ImageDraw.Draw(pic)
for n,pos,anchor in[(1,(680,10),(746,130)),(2,(870,75),(949,260)),(3,(1110,5),(1195,233)),(4,(1275,510),(1287,420))]:
 dr.line([pos,anchor],fill=(245,170,40),width=4);dr.ellipse((pos[0]-18,pos[1]-2,pos[0]+18,pos[1]+35),fill='white',outline='black',width=2);dr.text((pos[0]-8,pos[1]),str(n),font=font,fill='black')
pic.save(F/'11_Four_Bank_Photo_Evidence.jpg',quality=96)
print('COMPARISONS_WRITTEN')
