import bpy,json,numpy as np
from pathlib import Path
O=Path(__file__).resolve().parent;report={}
for path in sorted((O/'FBX').glob('*/*.fbx')):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
 os=[o for o in bpy.context.scene.objects if o.type=='MESH'];count=deg=dup=0;empty=[];bad=[];pts=[]
 for o in os:
  me=o.data;me.calc_loop_triangles();count+=len(me.loop_triangles)
  if not len(me.loop_triangles):empty.append(o.name);continue
  if not me.uv_layers.active or not len(me.materials):bad.append(o.name)
  p=np.array([tuple(o.matrix_world@v.co) for v in me.vertices]);pts.append(p)
  a=p[[list(f.vertices) for f in me.loop_triangles]]
  deg+=int((np.linalg.norm(np.cross(a[:,1]-a[:,0],a[:,2]-a[:,0]),axis=1)<1e-10).sum())
  keys=[tuple(sorted(tuple(q) for q in row)) for row in a.round(6)];dup+=len(keys)-len(set(keys))
 p=np.vstack(pts);entry=dict(triangles=count,bounds=[p.min(0).tolist(),p.max(0).tolist()],objects=len(os),empty=empty,missingUVorMaterial=bad,degenerate=deg,duplicateWithinMesh=dup,images=[(i.name,bool(i.packed_file)) for i in bpy.data.images if i.type=='IMAGE'])
 entry['distinctMaterials']=sorted({slot.material.name for ob in os for slot in ob.material_slots if slot.material});entry['maxSlotsPerObject']=max(len(ob.material_slots) for ob in os)
 report[path.stem]=entry
(O/'FBX_REIMPORT.json').write_text(json.dumps(report,indent=2))

