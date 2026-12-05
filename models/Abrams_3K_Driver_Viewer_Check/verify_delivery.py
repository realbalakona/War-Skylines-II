from pathlib import Path
from collections import Counter
import json,hashlib,numpy as np,struct,math
from PIL import Image,ImageDraw,ImageFont
D=Path(__file__).resolve().parent;B=D.parent/'Abrams_R4_2_LOD1_Candidate';M=D/'Models/M1A2Abrams'
def readj(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
report={};prev=readj(D.parent/'Abrams_R4_2_DrivePhase/asset-before.json')
items=[x for x in prev if B in Path(x['Path']).parents];assert items and all(sha(Path(x['Path'])).upper()==x['Hash'].upper() for x in items)
report['acceptedFilesMatchingPriorHashes']=len(items)
src=readj(D/'SCENE_VERIFICATION.json');fb=readj(D/'FBX_REIMPORT.json');run=readj(D/'RUNTIME_CHECKS.json')
for name,x in src['sourceImages'].items():assert x['packed'] and sha(M/name)==x['sha256']
# Read the packed vertex/index buffers and evaluate the 2D axle outlines in half-degree steps.
lib=(B/'verify_package.py').read_text();exec(lib[lib.index('def load'):lib.index('for var in')])
for var in ['APS','NoAPS']:
 bd=B/'Runtime'/var/'M1A2Abrams';cd=D/'Runtime'/var/'M1A2Abrams'
 old=readj(bd/'model.json');new=readj(cd/'model.json');a=load(bd);b=load(cd)
 assert set(a)<=set(b)
 meta=('name','parent','animation','pivot','radius','trackPath')
 assert all(all(a[k][0][m]==b[k][0][m] for m in meta) for k in a)
 assert all(all(b[2,role][0][field]==b[0,role][0][field] for field in ('pivot','radius','animation','parent')) for level,role in b if level==2 and role.startswith('wheel_'))
 ref=readj(D.parent/'Abrams_R4_2_DrivePhase'/'Manifests'/var/'M1A2Abrams/model.json')
 assert new['driveSprockets']==ref['driveSprockets']
 delta={k:max(abs(old[k][axis]-new[k][axis]) for axis in 'xyz') for k in ('turretPivot','gunPivot','muzzleOffset','exhaustPosition','boundsMin','boundsMax')}
 assert max(delta[k] for k in ('turretPivot','gunPivot','muzzleOffset'))<1e-5,delta
 errors={};counts=src['evaluatedSource'][var];assert counts==run[var]['lodTriangles'] and counts[0]<=3000 and 1000<=counts[1]<counts[0] and counts[2]<600
 neg=0
 for (level,role),(head,t,raw) in b.items():
  cr=np.cross(t[:,1,:3]-t[:,0,:3],t[:,2,:3]-t[:,0,:3]);neg+=int(((cr*t[:,:,3:6].mean(1)).sum(1)<-1e-10).sum())
  if level<2 and role.startswith('wheel_'):
   oldr=outline(a[0,role][1]);newr=outline(t)
   errors[f'{level}/{role}']=round(float(abs(oldr-newr).max()*1000),3)
 for lev,n in enumerate(counts):
  key=f'M1A2Abrams_{var}_LOD{lev}';f=fb[key];s=src['FBX'][key]
  assert n==s['triangles']==f['triangles'] and not any(f[k] for k in ('empty','missingUVorMaterial','degenerate','duplicateWithinMesh'))
  assert (s['frontalGlass'],s['obliqueGlass'],s['surfaceIntersections'])==(25,9,0)
  assert not any(s[k] for k in ('opposedNormals','duplicateWorldTris','zeroUVArea'))
  for name in ('BaseColor','Normal','Metallic','Roughness','Emissive'):
   fn='M1A2Abrams_'+name+'.png';p=M/fn if (M/fn).is_file() else M/'PBR'/fn
   assert s['images'][fn]['sha256']==sha(p)
 assert neg==0
 assert run[var]['invalidNormals']==run[var]['degenerate']==run[var]['uvOutsideUnitSquare']==0
 report[var]={'equalRoleMetadataAcrossAllLods':len(b),'maxAxisDifferenceMetres':delta,'worstProjectedWheelRadiusChangeMm':errors,'runtimeOpposedNormals':neg,'drivePhase':new['driveSprockets']}
(D/'DELIVERY_CHECKS.json').write_text(json.dumps(report,indent=2))
print('Preserved baseline files:',len(items))
for k in ('APS','NoAPS'):print(k,report[k]['maxAxisDifferenceMetres'],max(report[k]['worstProjectedWheelRadiusChangeMm'].values()))
