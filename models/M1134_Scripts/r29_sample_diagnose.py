import bpy,sys,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent));import r29_lib as L
bpy.ops.wm.open_mainfile(filepath=str(L.O/'Work/R29_SAMPLES_BAKED.blend'));obs=[bpy.data.objects[f'Wheel_{s}1_{k}']for s in['L','R']for k in['Tire','Rim']];vs=[];fs=[];owners=[]
for o in obs:
 for f in o.data.polygons:
  off=len(vs);vs.extend(Vector((*o.data.uv_layers.active.data[i].uv,0))for i in f.loop_indices);fs.append(tuple(range(off,len(vs))));owners.append((o.name,f.index))
bt=BVHTree.FromPolygons(vs,fs);overlaps=[]
for i,f in enumerate(fs):
 c=sum((vs[k]for k in f),Vector())/3
 hit,no,j,dist=bt.ray_cast(c+Vector((0,0,1)),Vector((0,0,-1)),2)
 if hit and owners[j]!=owners[i]:overlaps.append([owners[i],owners[j]])
print('UV_CENTROID_CROSS_HITS',len(overlaps),overlaps[:25])
for n in json.loads((L.O/'Work/SOURCE_PAIRS.json').read_text())['Wheel_L1_Tire']:
 if'tire marking'in n:
  o=bpy.data.objects[n];print('MARKER',o.name,len(o.data.polygons),[m.name for m in o.data.materials]);break
