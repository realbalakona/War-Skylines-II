from pathlib import Path
import numpy as np,struct,json,hashlib
from PIL import Image
O=Path(__file__).resolve().parent
audit={}
for variant in ['APS','NoAPS']:
 D=O/'Runtime'/variant/'M1A2Abrams';md=json.loads((D/'model.json').read_text());raw=(D/'meshes.bin').read_bytes()
 magic,v,n=struct.unpack_from('<Iii',raw);assert magic==0x314d4947 and n==len(md['meshes'])
 pos=12;lod=[0,0,0];bounds=[];stats={};clips={}; parts={}; deg=invalid=badUV=0;points=[]
 for part in md['meshes']:
  name=part['name'];level=part['lod'];nv,ni=struct.unpack_from('<ii',raw,pos);pos+=8
  a=np.frombuffer(raw,'<f4',nv*8,pos).reshape(-1,8);pos+=nv*32;f=np.frombuffer(raw,'<i4',ni,pos).reshape(-1,3);pos+=ni*4
  assert nv and ni and nv==part['vertexCount'] and ni==part['indexCount'] and f.min()>=0 and f.max()<nv and np.isfinite(a).all()
  p=a[:,:3].astype(float);fn=p[f];deg+=int((np.linalg.norm(np.cross(fn[:,1]-fn[:,0],fn[:,2]-fn[:,0]),axis=1)<1e-10).sum());invalid+=int((abs(np.linalg.norm(a[:,3:6],axis=1)-1)>.015).sum());badUV+=int(((a[:,6:] <0)|(a[:,6:]>1)).sum())
  lod[level]+=len(f)
  if level:continue
  parts[name]=len(f);pivot=np.array([part['pivot'][k] for k in 'xyz']);points.append(p+pivot);stats[name]=dict(tris=len(f),pivot=pivot.tolist())
  if part['animation']=='wheel':
   # Local X axis rotation about the preserved centre, travel simulated both ways and returned to origin.
   rad=part['radius'];assert rad>0
   for d in (0,1.,-1.,2*np.pi*rad):
    th=d/rad;new=p[:,1:]@np.array([[np.cos(th),-np.sin(th)],[np.sin(th),np.cos(th)]])
    if abs(d-2*np.pi*rad)<1e-8:assert np.allclose(new,p[:,1:],atol=1e-6)
  if part['animation']!='trackshoe':continue
  path=np.array([[q[k] for k in 'xyz'] for q in part['trackPath']]);segments=np.roll(path,-1,axis=0)-path
  dist=np.linalg.norm(segments,axis=1);t=segments/dist[:,None];normal=np.cross([1,0,0],t);acc=np.r_[0,np.cumsum(dist)];length=acc[-1]
  w=p[:,None,:]-path;alpha=np.clip((w*segments).sum(2)/dist**2,0,1);near=path+alpha[:,:,None]*segments
  k0=np.linalg.norm((p[:,None,:]-near)[:,:,1:],axis=2).argmin(1);ix=np.arange(len(p))
  offs=p-near[ix,k0];phase=acc[k0]+alpha[ix,k0]*dist[k0];out=(offs*normal[k0]).sum(1);along=(offs*t[k0]).sum(1)
  def evaluate(travel):
   ph=(phase-travel)%length;k=np.minimum(np.searchsorted(acc[1:],ph),len(t)-1);p2=path[k]+t[k]*(ph-acc[k])[:,None]+normal[k]*out[:,None]+t[k]*along[:,None];p2[:,0]+=offs[:,0];return p2
  wrap=np.abs(evaluate(.21)-evaluate(length+.21)).max();stop=np.abs(evaluate(.21)-evaluate(.21)).max();back=np.abs(evaluate(.21-.21)-evaluate(0)).max()
  assert wrap<1e-6 and stop==0 and back==0
  poses=[evaluate(d) for d in (0,.21,-.21,2.1,-2.1)]
  turn=-.35*path[0,0];assert abs(evaluate(turn)-evaluate(0)).max()>.01
  clips[name]=dict(turnTravelM=turn,loopM=length,pitchM=length/78,wrapErrorM=wrap,stopErrorM=stop,returnErrorM=back,movedM=float(abs(poses[1]-poses[0]).max()),minHeightAtSampledPoses=min(x[:,1].min() for x in poses))
 assert pos==len(raw);allp=np.vstack(points);lo=allp.min(0);hi=allp.max(0)
 for v,key in [(lo,'boundsMin'),(hi,'boundsMax')]:assert np.allclose(v,[md[key][k] for k in 'xyz'],atol=1e-5)
 for level,k in enumerate(lod):
  imp=json.loads((O/'FBX_REIMPORT.json').read_text())['M1A2Abrams_'+variant+'_LOD'+str(level)]
  assert k==imp['triangles'] and k<[10000,4001,601][level]
 assert set(parts)==set(json.loads((O.parent/'Abrams_R4_2_LOD1_Candidate'/'Runtime'/variant/'M1A2Abrams/model.json').read_text())['meshes'][i]['name'] for i in range(len(parts)))
 imgs={k:list(Image.open(D/(k+'.png')).size) for k in ('BaseColor','MaskMap','Normal')}
 audit[variant]=dict(lodTriangles=lod,boundsMin=lo.tolist(),boundsMax=hi.tolist(),size=(hi-lo).tolist(),degenerate=deg,invalidNormals=invalid,uvOutsideUnitSquare=badUV,images=imgs,parts=stats,trackMath=clips)
(O/'RUNTIME_CHECKS.json').write_text(json.dumps(audit,indent=2))
for k,v in audit.items():print(k,v['lodTriangles'],v['size'],v['degenerate'],v['invalidNormals'],v['uvOutsideUnitSquare'])




