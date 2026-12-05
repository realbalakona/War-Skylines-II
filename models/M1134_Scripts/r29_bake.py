import bpy,sys,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L;import r29_checks as C
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R29_GEOMETRY_READY.blend'));P=json.loads((O/'Work/SOURCE_PAIRS.json').read_text());sources={k:[bpy.data.objects[n]for n in ns]for k,ns in P.items()};low=L.runtime();body=[o for o in low if o.get('group')in ['Hull','Launcher','R27 smoke','R27 racks','R27 tool carrier','R27 launcher','R27 roof','Side equipment','R23 racks','R22 Exterior']or max(o.dimensions)>.95 and o.get('group')!='Wheels'];fittings=[o for o in low if o not in body and o.get('group')!='Wheels'];wheels=[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']];reports={}
for label,parts,size,cage in[('Body',body,4096,.025),('Fittings',fittings,2048,.04),('Wheels',wheels,2048,.025)]:
 for o in parts:
  if not sources.get(o.name):raise RuntimeError('Missing source '+o.name)
 ims=L.baked_pair(label,parts,sources,size,cage=cage);m=L.material_maps(label,ims)
 for o in parts:o.data.materials.clear();o.data.materials.append(m)
 if label=='Wheels':
  for side in['L','R']:
   for kind in['Tire','Rim']:
    src=bpy.data.objects[f'Wheel_{side}1_{kind}']
    for i in[2,3,4]:
     ob=bpy.data.objects[f'Wheel_{side}{i}_{kind}']
     for layer in list(ob.data.uv_layers):ob.data.uv_layers.remove(layer)
     uv=ob.data.uv_layers.new(name='UV0_CS2');assert len(uv.data)==len(src.data.uv_layers.active.data)
     for a,b in zip(uv.data,src.data.uv_layers.active.data):a.uv=b.uv
     ob.data.materials.clear();ob.data.materials.append(m)
 reports[label]={'parts_baked':len(parts),'resolution':size,'normal_strength':1,'source_method':'paired exploded sources; hard rim courses split for reliable cage; frozen per-object source coordinates','AO':'actual source bake, separate; not multiplied into BaseColor','padding_px':12,'density_weights':{o.name:o.get('R29_texel_weight',1)for o in parts if o.get('R29_texel_weight',1)!=1}}
 C.checkpoint('R29_After_'+label+'_Bake',render=True);bpy.ops.wm.save_as_mainfile(filepath=str(O/f'Work/R29_BAKE_{label}.blend'))
assert sum(L.tri(o)for o in low)<=7000
(O/'BAKE_REPORT.json').write_text(json.dumps(reports,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R29_BAKED.blend'));print('R29_THREE_ATLASES_AND_PRESERVATION_PASSED',sum(L.tri(o)for o in low),flush=True)
