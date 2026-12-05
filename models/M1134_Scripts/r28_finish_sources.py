import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent));import r28_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Work/R28_BAKED.blend'));P=json.loads((O/'Work/R28_SOURCE_PAIRS.json').read_text());paint=bpy.data.materials['R28 maintained tan paint']
for side in['L','R']:
 name=f'Wheel_{side}1_Rim';o=bpy.data.objects[name];h=L.copyhigh(o);h.data.materials.clear();h.data.materials.append(paint);P[name]=[h.name]+[n for n in P[name]if 'matched rim profile'not in n and 'round Wheel'not in n]
# Source detail is surface-seated and reference-led. A shallow perimeter lip and
# the photographed fastener rows on the casing, not a decorative grid.
enc=bpy.data.objects['ETS pitched twin enclosure'];P[enc.name]=[n for n in P[enc.name]if 'photographed fastener'not in n]
from mathutils.bvhtree import BVHTree
bt=BVHTree.FromPolygons([enc.matrix_world@v.co for v in enc.data.vertices],[p.vertices[:]for p in enc.data.polygons])
for sign in[-1,1]:
 a=Vector((sign,0,0))
 for y,z in[(y,z)for y in[-2.02,-1.73,-1.44,-1.15,-.86,-.57]for z in[2.89,3.19]]:
  hit=bt.ray_cast(Vector((sign*3,y,z)),-a,6)[0]
  if hit is None:continue
  h=L.lathe('HP R28 casing perimeter fastening',hit+a*.0005,a,[(0,.009,12),(.004,.009,12)],paint,True,True);P[enc.name].append(h.name)
# Bake only affected final atlases in their frozen UVs.
low=L.runtime();sources={k:[bpy.data.objects[n]for n in ns]for k,ns in P.items()};body=[o for o in low if o.data.materials[0].name=='M1134_R28_Body'];wheels=[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']]
for label,parts,size in [('Body',body,4096),('Wheels',wheels,2048)]:
 ims=L.baked_pair(label,parts,sources,size,unwrap=False,cage=.012 if label=='Wheels'else .025);old=bpy.data.materials['M1134_R28_'+label];m=L.material_maps(label,ims);old.name+=' source previous';m.name='M1134_R28_'+label
 for o in low:
  if (label=='Body'and o in body)or(label=='Wheels'and o.get('group')=='Wheels'):o.data.materials.clear();o.data.materials.append(m)
(O/'Work/R28_SOURCE_PAIRS.json').write_text(json.dumps(P,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(O/'Work/R28_BAKED.blend'));print('FINAL_SOURCE_ALIGNMENT_REBAKED',flush=True)
