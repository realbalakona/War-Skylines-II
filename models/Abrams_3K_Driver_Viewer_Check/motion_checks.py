from pathlib import Path
import json,struct,math,numpy as np,bpy
from mathutils.bvhtree import BVHTree
from mathutils import Vector
D=Path(__file__).resolve().parent;P=D.parent
s=(P/'Independent_3K_Review/review_motion.py').read_text()
s=s[s.index('def unpack'):s.index('states=')]
a=s.index(' tex=np.array');b=s.index(' return parts,',a)
s=s[:a]+' tex=normal=None\n'+s[b:];exec(s)
def bvh(a,f):
 return BVHTree.FromPolygons(a.tolist(),f.tolist(),all_triangles=True)
cases=[('rest',0,0),('forward',.14,0),('reverse',-.07,0),('turn',.07,.12),('wrap',14.855253,0)]
r={}
for model,folder in [('reference',P/'Abrams_R4_2_LOD1_Candidate'),('previous',P/'Abrams_Optimized_3K'),('selected',D)]:
 for variant in ('APS','NoAPS'):
  for lod in (0,1,2):
   root=folder/'Runtime'/variant/'M1A2Abrams';obj=unpack(root,lod)
   report={}
   for poseName,travel,turn in cases:
    parts=pose(obj,travel,turn)[0];tracks=[];wheels=[];touching={};widths={};wheelpts={};trackpts={}
    for (m,_,_),(a,f) in zip(obj[0],parts):
     if m['name'].startswith('track') or m['animation']=='wheel':
      arr=a[:,:3];side=arr[:,0].mean()>0
      if m['animation']=='wheel':wheelpts[m['name']]=(side,arr[:,1:3]);wheels.append((side,m['name'],bvh(arr,f)));widths[m['name']]=round(float(np.ptp(arr[:,0])),4)
      else:trackpts.setdefault(side,[]).append(arr[:,1:3]);tracks.append((side,m['name'],bvh(arr,f)))
    for side,n,tree in wheels:
     hits=[tn for ts,tn,t in tracks if side==ts and tree.overlap(t)]
     if hits:touching[n]=hits
    angles=np.arange(360)*np.pi/180;axes=np.stack([np.cos(angles),np.sin(angles)])
    edges={side:(np.unique(np.vstack(arrs),axis=0)@axes).max(0) for side,arrs in trackpts.items()}
    protrusion={n:round(float(max(0,((v@axes).max(0)-edges[side]).max()))*1000,2) for n,(side,v) in wheelpts.items()}
    report[poseName]={'maxOutsideTrackOutlineMm':max(protrusion.values(),default=0),'wheelCount':len(wheels),'wheelTrackContacts':touching,'minWheelWidthM':min(widths.values(),default=0),'maxWheelWidthM':max(widths.values(),default=0)}
   r[variant+model+str(lod)]=report
 
att={}
for variant in ('APS','NoAPS'):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/'FBX'/variant/('M1A2Abrams_'+variant+'_LOD0.fbx')),use_image_search=False)
 obs={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'};mesh={}
 for n,o in obs.items():
  m=o.data;m.calc_loop_triangles();pts=[o.matrix_world@v.co for v in m.vertices]
  mesh[n]=pts,BVHTree.FromPolygons(pts,[tuple(t.vertices) for t in m.loop_triangles],all_triangles=True)
 def dist(n,k):
  v,a=mesh[n];w,b=mesh[k]
  if a.overlap(b):return 0.
  return min([b.find_nearest(p)[3] for p in v]+[a.find_nearest(p)[3] for p in w])
 # Trace actual rendered surface contact from each receiver to a stable hatch/roof part.
 from heapq import heappop,heappush
 def chain(prefix,start):
  names=[k for k in obs if 'ammo' not in k and k.startswith((prefix,'Commander_Hatch','Loader_Hatch','Turret_Roof','Turret_Armored'))]
  goal=[n for n in obs if n.startswith(('Commander_Hatch','Loader_Hatch','Turret_Roof','Turret_Armored'))];queue=[(0.,0,start,[start],[])];seen=set()
  while queue:
   mx,c,k,path,g=heappop(queue)
   if k in seen:continue
   seen.add(k)
   if k in goal:return {'path':path,'surfaceSeparationMm':g,'greatestGapMm':round(mx*1000,3)}
   for n in names:
    if n in seen:continue
    dd=dist(k,n);heappush(queue,(max(mx,dd),c+1,n,path+[n],g+[round(dd*1000,3)]))
 att[variant]=[chain('M240_','M240_receiver'),chain('M2_','M2_receiver_lower')]
(D/'MOTION_AND_MOUNTS.json').write_text(json.dumps({'poses':r,'mounts':att},indent=2))
print(att)
for k in r:print(k,[len(v['wheelTrackContacts']) for v in r[k].values()],r[k]['rest']['minWheelWidthM'])


