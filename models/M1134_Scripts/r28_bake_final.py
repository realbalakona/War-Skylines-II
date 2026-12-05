import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_FINAL_GEOMETRY.blend'));P=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());sources={k:[bpy.data.objects[n]for n in ns]for k,ns in P.items()};low=L.runtime()
body=[o for o in low if o.get('group')in ['Hull','Launcher','R27 smoke','R27 racks','R27 tool carrier','R27 launcher','R27 roof','Side equipment','R23 racks','R22 Exterior']or max(o.dimensions)>.95 and o.get('group')!='Wheels'];fittings=[o for o in low if o not in body and o.get('group')!='Wheels'];wheels=[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']];records={}
for label,parts,size in [('Body',body,4096),('Fittings',fittings,2048),('Wheels',wheels,2048)]:
 for o in parts:
  if not sources.get(o.name):sources[o.name]=[L.copyhigh(o)]
 ims=L.baked_pair(label,parts,sources,size,cage=.012 if label=='Wheels'else .025);m=L.material_maps(label,ims)
 for o in parts:o.data.materials.clear();o.data.materials.append(m)
 records[label]={'parts':len(parts),'resolution':size,'padding_pixels':12,'runtime_normal_strength':1,'source_selection':'paired exploded source, frozen per-object procedural coordinates','AO':'separate real local-source bake; not in base color'}
 bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Work/R28_BAKED_{label}.blend'))
for side in['L','R']:
 for kind in['Tire','Rim']:
  src=bpy.data.objects[f'Wheel_{side}1_{kind}']
  for i in[2,3,4]:
   ob=bpy.data.objects[f'Wheel_{side}{i}_{kind}']
   for u in list(ob.data.uv_layers):ob.data.uv_layers.remove(u)
   uv=ob.data.uv_layers.new(name='UV0_CS2');assert len(uv.data)==len(src.data.uv_layers.active.data)
   for a,b in zip(uv.data,src.data.uv_layers.active.data):a.uv=b.uv
   ob.data.materials.clear();ob.data.materials.append(src.data.materials[0])
for o in low:o['R28_EXPORT']=True;o['LOD']=0;o.hide_render=False;o.hide_set(False)
assert sum(L.tri(o)for o in low)<=7000
(O/'BAKE_REPORT.json').write_text(json.dumps(records,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_BAKED.blend'));print('R28_FINAL_THREE_ATLAS_BAKE',sum(L.tri(o)for o in low),flush=True)
# Diagnostic listing for distance representation planning.
(O/'Work/RUNTIME_OBJECTS.json').write_text(json.dumps([{'name':o.name,'group':o.get('group','Other'),'triangles':L.tri(o),'origin':list(o.location),'bounds':[[min((o.matrix_world@v.co)[k]for v in o.data.vertices),max((o.matrix_world@v.co)[k]for v in o.data.vertices)]for k in range(3)]}for o in low],indent=2))
