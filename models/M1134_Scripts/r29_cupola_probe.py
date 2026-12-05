import bpy,sys,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
O=L.O;bpy.ops.wm.open_mainfile(filepath=str(O/'Verification/LOD0_FBX_Reimport.blend'));L.studio();target=Vector((.58,.28,2.32));L.cam.location=target+Vector((-5,-4,2));L.cam.rotation_euler=(target-L.cam.location).to_track_quat('-Z','Y').to_euler();L.cam.data.ortho_scale=1.6;L.s.view_layers[0].update();vs=[];fs=[];owners=[]
for o in L.runtime():
 off=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices)
 for f in o.data.polygons:fs.append(tuple(off+i for i in f.vertices));owners.append((o.name,f.index))
tree=BVHTree.FromPolygons(vs,fs);rot=L.cam.matrix_world.to_3x3();rows=[]
for x in [700,710,720,730,740,750]:
 for y in [590,600,610,620,630]:
  origin=L.cam.location+rot@Vector(((x/1400-.5)*1.6,(.5-y/1000)*1.6*1000/1400,0));hit,no,idx,d=tree.ray_cast(origin,rot@Vector((0,0,-1)))
  rows.append({'pixel':[x,y],'hit':owners[idx]if hit else None,'point':list(hit)if hit else None})
(O/'CUPOLA_PROJECTION_INSPECTION.json').write_text(json.dumps(rows,indent=2));print([(r['pixel'],r['hit'])for r in rows],flush=True)
