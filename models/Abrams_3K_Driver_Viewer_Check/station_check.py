from pathlib import Path
import bpy,csv,json,numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
D=Path(__file__).resolve().parent
ledger=list(csv.DictReader((D/'budget.csv').read_text(encoding='utf-8-sig').splitlines()));out={}
for var in ('APS','NoAPS'):
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(D/'FBX'/var/f'M1A2Abrams_{var}_LOD0.fbx'),use_image_search=False)
 obs={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'}
 expected={r['component'] for r in ledger if int(r['LOD0']) and (var=='APS' or r['APS only']!='True')}
 assert expected==set(obs),(expected-set(obs),set(obs)-expected)
 ge={}
 for n,o in obs.items():
  m=o.data;m.calc_loop_triangles();v=[o.matrix_world@x.co for x in m.vertices];f=[tuple(x.vertices) for x in m.loop_triangles];ge[n]=(v,BVHTree.FromPolygons(v,f,all_triangles=True))
 def gap(n,k):
  a,t=ge[n];b,u=ge[k]
  if t.overlap(u):return 0.
  return min([t.find_nearest(x)[3] for x in b]+[u.find_nearest(x)[3] for x in a])*1000
 result={}
 for n in ['M2_ammo_carrier','M2_ammo_can','M240_ammo_can','M2_station_optic_bracket','M2_heavy_barrel','M240_barrel_flash_hider']+[n for n in obs if 'Vision_block' in n]:
  best=sorted((round(gap(n,k),2),k) for k in ge if n!=k)[:4];result[n]=best
 # Compute barrel direction from the two circular ends in FBX, in world space.
 def axis(p):
  a=np.array([list(x) for x in p]);hi=a[a[:,1]>a[:,1].max()-.0005];lo=a[a[:,1]<a[:,1].min()+.0005]
  center=lambda ring:(ring.min(0)+ring.max(0))*.5
  t=center(hi)-center(lo);return (t/np.linalg.norm(t)).tolist()
 direction=axis(ge['Gun_120mm_barrel'][0])
 out[var]={'ledgerObjects':len(expected),'muzzleAxisFbx':direction,'contactsNearestMm':result}
(D/'station_check.json').write_text(json.dumps(out,indent=2));print(out['APS'])

