import bpy,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=next((p for p in Path(__file__).resolve().parents if(p/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend').is_file()),Path(__file__).resolve().parents[1]);O=R/'M1134_R30_Loaded_Launcher';bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R29_Accuracy_Restoration/M1134_R29_EDITABLE.blend'));data={}
for lod in [1,2]:
 obs=[o for o in bpy.context.scene.objects if o.type=='MESH'and not o.get('high_detail_source')and o.get('LOD')==lod and o.data.polygons];vs=[];fs=[];names=[]
 for o in obs:
  n=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices);fs.extend([tuple(n+i for i in f.vertices)for f in o.data.polygons]);names.extend([o.name]*len(o.data.polygons))
 b=BVHTree.FromPolygons(vs,fs);row=[]
 for x in [.06,-.4]:
  for origin,direction in [((x,0,3.015),(0,-1,0)),((x,-2.5,3.015),(0,1,0))]:
   p,n,f,d=b.ray_cast(Vector(origin),Vector(direction),2.5);row.append({'x':x,'origin':origin,'hit':list(p)if p else None,'object':names[f]if f is not None else None})
 data[lod]=row
(O/'Work/DISTANCE_PORTS_BEFORE.json').write_text(json.dumps(data,indent=2));print(data)
