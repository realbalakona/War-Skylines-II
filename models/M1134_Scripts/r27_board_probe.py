import bpy
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R=Path(__file__).resolve().parents[1];bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R27_Photo_Correction/Work/R27_HIGH_READY.blend'));o=bpy.data.objects['Continuous angular welded hull'];bt=BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[p.vertices[:]for p in o.data.polygons])
for z in[1.25,1.4,1.55]:print('HULL_BOARD',z,bt.ray_cast(Vector((-3,-1.8,z)),Vector((1,0,0)))[0],flush=True)
print('BOARD',[(tuple(bpy.data.objects['R27 port pioneer tool carrier'].matrix_world@v.co))for v in bpy.data.objects['R27 port pioneer tool carrier'].data.vertices],flush=True)
