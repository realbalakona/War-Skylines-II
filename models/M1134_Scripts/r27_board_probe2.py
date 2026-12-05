import bpy
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R27_Photo_Correction/Work/R27_HIGH_READY.blend'));vs=[];fs=[];owners=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH'or o.get('high_detail_source'):continue
 start=len(vs);vs.extend(o.matrix_world@v.co for v in o.data.vertices)
 for p in o.data.polygons:fs.append(tuple(start+i for i in p.vertices));owners.append(o.name)
bt=BVHTree.FromPolygons(vs,fs)
for y,z in[(-1.36,1.49),(-2.1,1.49),(-2.76,1.49),(-1.85,1.32)]:
 hit,no,idx,dist=bt.ray_cast(Vector((-3,y,z)),Vector((1,0,0)));print('FIRST',y,z,owners[idx],tuple(hit),flush=True)
