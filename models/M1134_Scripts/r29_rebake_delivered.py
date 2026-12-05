"""Portable final-source rebake: Blender -b --python Scripts/r29_rebake_delivered.py -- --group Wheels.

Writes a new Rebuilt folder. Does not need historical work Blends or edit delivery.
Omit --group to rebake the three LOD0 atlases. Distance LOD history is separate.
"""
import bpy,sys,json,argparse
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
ap=argparse.ArgumentParser();ap.add_argument('--group',choices=['Body','Fittings','Wheels','all'],default='all');ap.add_argument('--audit-only',action='store_true');args=ap.parse_args(sys.argv[sys.argv.index('--')+1:]if'--'in sys.argv else[])
root=L.O;bpy.ops.wm.open_mainfile(filepath=str(root/'M1134_R29_EDITABLE.blend'));pairs=json.loads((root/'DELIVERED_SOURCE_PAIRS.json').read_text());sources={k:[bpy.data.objects[n]for n in ns]for k,ns in pairs.items()};groups={g:[]for g in ['Body','Fittings','Wheels']}
for ob in L.runtime():
 material=ob.data.materials[0].name;key=next(g for g in groups if material.startswith('M1134_R29_'+g));groups[key].append(ob)
groups['Wheels']=[bpy.data.objects[f'Wheel_{s}1_{k}']for s in ['L','R']for k in ['Tire','Rim']]
for g,obs in groups.items():
 for ob in obs:assert sources.get(ob.name)and all(len(h.data.polygons)for h in sources[ob.name]),ob.name
print('DELIVERED_REBAKE_SOURCE_GRAPH_VERIFIED',{g:len(obs)for g,obs in groups.items()},flush=True)
if args.audit_only:raise SystemExit(0)
out=root/'Rebuilt';out.mkdir(exist_ok=True);(out/'PBR_Source').mkdir(exist_ok=True);L.O=out
for group,size,cage in [('Body',4096,.025),('Fittings',2048,.04),('Wheels',2048,.025)]:
 if args.group not in ['all',group]:continue
 obs=groups[group];ims=L.baked_pair(group,obs,sources,size,cage=cage,unwrap=False);mat=L.material_maps(group,ims)
 for ob in obs:ob.data.materials.clear();ob.data.materials.append(mat)
 if group=='Wheels':
  for s in ['L','R']:
   for kind in ['Tire','Rim']:
    src=bpy.data.objects[f'Wheel_{s}1_{kind}']
    for i in [2,3,4]:
     ob=bpy.data.objects[f'Wheel_{s}{i}_{kind}'];ob.data.materials.clear();ob.data.materials.append(mat)
assert sum(L.tri(o)for o in L.runtime())<=7000
bpy.ops.wm.save_as_mainfile(filepath=str(out/'M1134_R29_REBAKED.blend'));print('NEW_REBAKED_COPY_SAVED',flush=True)
