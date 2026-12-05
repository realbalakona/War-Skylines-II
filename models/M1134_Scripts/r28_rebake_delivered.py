"""Rebake the delivered LOD0 from its editable local high sources; no service calls."""
import bpy,sys,json,shutil
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;src=O/'M1134_R28_EDITABLE.blend';bpy.ops.wm.open_mainfile(filepath=str(src));parts=L.runtime();P=json.loads((O/'DELIVERED_SOURCE_PAIRS.json').read_text());sources={name:[bpy.data.objects[n]for n in ns]for name,ns in P.items()}
if '--rebake'not in sys.argv:
 print('Opened delivered editable, LOD0 triangles:',sum(L.tri(o)for o in parts));assert sum(L.tri(o)for o in parts)<=7000;assert all(sources.get(o.name)for o in parts);print('All source-target pairs resolved. Add -- --rebake in a COPY of the package to regenerate PBR maps.');raise SystemExit(0)
# Final UVs and fixed triangulation remain unchanged. Outputs go into this copy's PBR_Source.
for label,size in[('Body',4096),('Fittings',2048),('Wheels',2048)]:
 group=[o for o in parts if(label=='Wheels'and o.name in[f'Wheel_{s}1_{k}'for s in['L','R']for k in['Tire','Rim']])or(label!='Wheels'and o.data.materials and o.data.materials[0].name.startswith('M1134_R28_'+label))]
 ims=L.baked_pair(label,group,sources,size,unwrap=False,cage=.012 if label=='Wheels'else .025);m=L.material_maps(label,ims)
 for ob in parts:
  if ob in group or(label=='Wheels'and ob.get('group')=='Wheels'):ob.data.materials.clear();ob.data.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=str(O/'M1134_R28_REBAKED.blend'));print('Rebaked editable saved separately; original delivered Blend retained. Run the packer on this package copy to recreate packed maps.')
