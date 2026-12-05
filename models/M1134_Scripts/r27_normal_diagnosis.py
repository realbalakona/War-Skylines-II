import bpy
from pathlib import Path
from mathutils import Vector
R=Path(__file__).resolve().parents[1];bpy.ops.wm.open_mainfile(filepath=str(R/'M1134_R27_Photo_Correction/Work/R27_BAKED.blend'))
for side in ['L','R']:
 for name in ['Wheel_'+side+'1_Rim','HP R27 round Wheel_'+side+'1_Rim']:
  o=bpy.data.objects[name];print(name,[(tuple(round(x,3)for x in o.matrix_world@p.center),tuple(round(x,3)for x in o.matrix_world.to_3x3()@p.normal))for p in list(o.data.polygons)[:2]],flush=True)
