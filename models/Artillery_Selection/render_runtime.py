from pathlib import Path
import struct,json,hashlib,math
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(r'%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\WarSkylinesII\GroundModels')
OUT=Path(__file__).parent;names=['2S19MstaS','2S43Malva','PzH2000'];labels=['2S19 Msta-S','2S43 Malva','PzH 2000']
def load(name):
 d=ROOT/name;j=json.loads((d/'model.json').read_text());raw=(d/'meshes.bin').read_bytes();magic,version,count=struct.unpack_from('<Iii',raw);assert magic==0x314d4947 and count==len(j['meshes']);offset=12;meshes=[]
 for part in j['meshes']:
  nv,ni=struct.unpack_from('<ii',raw,offset);offset+=8
  a=np.frombuffer(raw,dtype='<f4',count=nv*8,offset=offset).reshape(nv,8).copy();offset+=nv*32
  indices=np.frombuffer(raw,dtype='<i4',count=ni,offset=offset).reshape(-1,3).copy();offset+=ni*4
  if part.get('lod',0)!=0:continue
  pivot=np.array([part['pivot'][k] for k in ['x','y','z']]) if part['name'] in ['turret','gun','recoil'] or part.get('animation')=='wheel' else np.zeros(3)
  a[:,:3]+=pivot;meshes.append((a,indices))
 assert offset==len(raw)
 tex=np.asarray(Image.open(d/'BaseColor.png').convert('RGB'),dtype=np.float32)/255
 normal=np.asarray(Image.open(d/'Normal.png').convert('RGB'),dtype=np.float32)/255*2-1
 return meshes,tex,normal,j
models=[load(n) for n in names]
def norm(v):return v/max(np.linalg.norm(v),1e-12)
def render(index,side=False):
 meshes,tex,nmap,j=models[index];W,H=1440,900
 eye=norm(np.array([-1.25,.85,1.55]) if not side else np.array([-1,.25,.16]));right=norm(np.cross(np.array([0,1,0]),eye));up=np.cross(eye,right)
 allp=np.concatenate([m[0][:,:3] for m in meshes]);center=(allp.min(0)+allp.max(0))/2
 projected=np.column_stack(((allp-center)@right,(allp-center)@up));span=np.ptp(projected,axis=0);scale=min((W-150)/span[0],(H-155)/span[1])
 image=np.ones((H,W,3),np.float32)*np.linspace(.93,.84,H)[:,None,None];depth=np.ones((H,W),np.float32)*-1e9
 key=norm(np.array([-3,7,5]));fill=norm(np.array([5,3,-2]));th,tw=tex.shape[:2]
 for a,faces in meshes:
  p=a[:,:3].astype(float);screen=np.column_stack(((p-center)@right*scale+W/2,H/2+25-(p-center)@up*scale));z=(p-center)@eye
  for ids in faces:
   v=screen[ids];xmin=max(0,int(np.floor(v[:,0].min())));xmax=min(W-1,int(np.ceil(v[:,0].max())));ymin=max(0,int(np.floor(v[:,1].min())));ymax=min(H-1,int(np.ceil(v[:,1].max())))
   if xmax<xmin or ymax<ymin:continue
   x,y=np.meshgrid(np.arange(xmin,xmax+1)+.5,np.arange(ymin,ymax+1)+.5)
   den=(v[1,1]-v[2,1])*(v[0,0]-v[2,0])+(v[2,0]-v[1,0])*(v[0,1]-v[2,1])
   if abs(den)<1e-9:continue
   b0=((v[1,1]-v[2,1])*(x-v[2,0])+(v[2,0]-v[1,0])*(y-v[2,1]))/den
   b1=((v[2,1]-v[0,1])*(x-v[2,0])+(v[0,0]-v[2,0])*(y-v[2,1]))/den;b2=1-b0-b1
   zz=b0*z[ids[0]]+b1*z[ids[1]]+b2*z[ids[2]];target=depth[ymin:ymax+1,xmin:xmax+1];mask=(b0>=-1e-6)&(b1>=-1e-6)&(b2>=-1e-6)&(zz>target)
   if not mask.any():continue
   weights=np.column_stack((b0[mask],b1[mask],b2[mask]));uv=weights@a[ids,6:8];ix=np.clip((uv[:,0]*(tw-1)).astype(int),0,tw-1);iy=np.clip(((1-uv[:,1])*(th-1)).astype(int),0,th-1)
   normals=weights@a[ids,3:6];normals/=np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1e-12)
   e1=p[ids[1]]-p[ids[0]];e2=p[ids[2]]-p[ids[0]];du1=a[ids[1],6:8]-a[ids[0],6:8];du2=a[ids[2],6:8]-a[ids[0],6:8];det=du1[0]*du2[1]-du1[1]*du2[0]
   if abs(det)>1e-9:
    tangent=norm((e1*du2[1]-e2*du1[1])/det);bitangent=norm((-e1*du2[0]+e2*du1[0])/det);nm=nmap[iy,ix];normals=normals*nm[:,2,None]+tangent*nm[:,0,None]+bitangent*nm[:,1,None];normals/=np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1e-12)
   shade=.45+.48*np.maximum(0,normals@key)+.15*np.maximum(0,normals@fill)
   color=np.clip((tex[iy,ix]**2.2*shade[:,None])**(1/2.2),0,1)
   image[ymin:ymax+1,xmin:xmax+1][mask]=color;target[mask]=zz[mask]
 im=Image.fromarray((image*255).astype('uint8'));draw=ImageDraw.Draw(im)
 try:font=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',34)
 except:font=ImageFont.load_default()
 draw.text((40,25),labels[index],font=font,fill=(35,39,44));path=OUT/(names[index]+('_side' if side else '')+'.png');im.save(path);print(path)
 return im
before={str(ROOT/n/f):hashlib.sha256((ROOT/n/f).read_bytes()).hexdigest() for n in names for f in ['model.json','meshes.bin','BaseColor.png','Normal.png']}
images=[]
for i in range(3):images.append(render(i));render(i,True)
sheet=Image.new('RGB',(1440,900*3))
for i,im in enumerate(images):sheet.paste(im,(0,i*900))
sheet.save(OUT/'All_Howitzers.png')
assert all(hashlib.sha256(Path(f).read_bytes()).hexdigest()==v for f,v in before.items())
(OUT/'PREVIEW_REPORT.json').write_text(json.dumps({'source':'Installed runtime LOD0 meshes and textures, read-only','renderer':'Local CPU orthographic textured preview; not CS2 shader validation','models':names,'sourceFilesUnchanged':True,'paidCalls':0},indent=2))
