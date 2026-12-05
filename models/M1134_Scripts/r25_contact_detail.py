import bpy,json
from pathlib import Path
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];O=R/'M1134_R25_Final';bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));parts=[o for o in bpy.context.scene.objects if o.type=='MESH'];feet=[o for o in parts if o.name.startswith('Rack retainer seated foot')];vs=[];fs=[]
for o in feet:
 start=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend(tuple(start+i for i in f.vertices)for f in o.data.polygons)
tree=BVHTree.FromPolygons(vs,fs);r={}
for o in parts:
 if not o.name.startswith('Rack full depth vertical retainer'):continue
 n=0
 for e in o.data.edges:
  a,b=[o.matrix_world@o.data.vertices[i].co for i in e.vertices];v=b-a
  if v.length>1e-5 and tree.ray_cast(a+v.normalized()*1e-6,v.normalized(),v.length-2e-6)[0]is not None:n+=1
 r[o.name]={'edges_meeting_seated_foot':n}
assert all(x['edges_meeting_seated_foot']>0 for x in r.values()),r
(O/'RACK_FOOT_CONTACT.json').write_text(json.dumps(r,indent=2));print('All retainers meet their seated feet',r,flush=True)
