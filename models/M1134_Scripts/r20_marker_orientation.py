import bpy,math
from pathlib import Path
from mathutils import Vector,Matrix
R=Path(__file__).resolve().parents[1];O=R/'M1134_R20_Rebuild'
for file in ['Work/GEOMETRY.blend','M1134_R20_EDITABLE.blend']:
 bpy.ops.wm.open_mainfile(filepath=str(O/file))
 for o in bpy.context.scene.objects:
  name=o.name.removeprefix('HP ')
  for side,sign in [('R',1),('L',-1)]:
   if o.type=='MESH'and name.startswith(side+' side marker'):
    c=Vector((sign*1.265,2.81,1.75));m=Matrix.Rotation(-sign*math.pi/2,4,'Z')
    for v in o.data.vertices:v.co=m@(v.co-c)+c
 bpy.ops.wm.save_as_mainfile(filepath=str(O/file))
